"""Card portrait automation for gf-sdwebui: turnaround sheet -> 500x600 transparent card portrait.

Pipeline (mirrors the hand-made Asra_01 / Sernia_01 workflow):
  1. locate figure columns: ControlNet pose template columns (x ratios) refined by the
     white-background gap between figures; fallback = white-threshold column segmentation
  2. pick the FRONT figure: the pose template's front slot(s) (config card.frontSlots) scored by the
     WD14 anime tagger (looking_at_viewer vs from_behind/from_side); drafts without a front full
     body are skipped
  3. background removal with rembg (default isnet-anime, Apache-2.0 weights; MIT code)
  4. keep the main connected component (+ attached props), decontaminate white fringe
  5. fit to 500x600: figure height ~570, top margin 8, horizontal centre ~242 (measured from
     Asra_01 / Sernia_01 / Magki_01)
  6. preview = runtime layering of CardBase.prefab (BaseColor 130x150 <- Tier*_Default,
     Character stretch rect inset (-20,-56) offset y-2 => 480x576 @ (20,20) in 520x600 px)

Heavy deps (numpy, rembg, onnxruntime) are imported lazily; install with requirements-cutout.txt.
"""
from __future__ import annotations

import json
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

CARD_W, CARD_H = 500, 600
BG_W, BG_H = 520, 600
# CardBase.prefab: BaseColor 130x150 (centre); Character anchors 0..1 of 140x200 base, sizeDelta (-20,-56), pos (0,-2)
CHAR_RECT = (20, 20, 480, 576)  # x, y, w, h in 520x600 background pixels (x4 scale)
TIERS = ["TierS", "TierA", "TierB", "TierC", "TierD", "TierE"]

# Standard framing (500x600 portrait). GfPortraitCrop / CardReadabilityRules.PortraitBustUv crops a
# top-centred square of side 0.38*600 = 228 px (x 136..364, y 0..228): the head must sit inside it.
FRAME = {"headTop": 14, "feet": 582, "headCx": 250, "sideMargin": 6, "mechTop": 20, "mechWidth": 470}
BUST_REGION = (136, 0, 364, 228)
BUST_SIZE = 256


def _np():
    import numpy as np
    return np


def pose_columns(pose_path: Path, gap: int = 8) -> list[tuple[float, float]]:
    """Return figure x-ranges (ratio of width) from an openpose skeleton image."""
    np = _np()
    a = np.asarray(Image.open(pose_path).convert("L"))
    col = (a > 30).sum(0)
    xs = np.nonzero(col)[0]
    if len(xs) == 0:
        return []
    segs, s, p = [], xs[0], xs[0]
    for x in xs[1:]:
        if x - p > gap:
            segs.append((s, p))
            s = x
        p = x
    segs.append((s, p))
    w = a.shape[1]
    return [(float(s) / w, float(e + 1) / w) for s, e in segs]


def pose_front_slots(pose_path: Path, ratio: float = 0.9) -> list[int]:
    """Figures whose head carries full face keypoints (eyes+nose+ears, magenta in openpose
    colouring) = front views. forward_first.png -> [2] (slot 0 is ears-only = back);
    backward_first.png -> [0]. Ordered by face-keypoint mass, best first."""
    np = _np()
    a = np.asarray(Image.open(pose_path).convert("RGB")).astype(int)
    cols = pose_columns(pose_path)
    W = a.shape[1]
    m = (a[..., 0] > 150) & (a[..., 2] > 100) & (a[..., 1] < 90)
    mass = []
    for i, (x0, x1) in enumerate(cols):
        sub = m[:, int(x0 * W):int(x1 * W) + 1]
        ys = np.nonzero(sub.any(1))[0]
        if len(ys) == 0:
            mass.append(0)
            continue
        head = sub[: ys.min() + int(a.shape[0] * 0.12)]  # face points sit at the top of each figure
        mass.append(int(head.sum()))
    if not mass or max(mass) == 0:
        return [0]
    best = max(mass)
    slots = [i for i, v in enumerate(mass) if v >= best * ratio]
    return sorted(slots, key=lambda i: -mass[i])


def nonwhite_mask(img: Image.Image, thr: int = 236):
    np = _np()
    a = np.asarray(img.convert("RGB")).astype(np.int16)
    return (a.min(axis=2) < thr)


def white_segments(mask, min_w: int = 20, gap: int = 6) -> list[tuple[int, int]]:
    np = _np()
    col = mask.sum(0) > max(2, mask.shape[0] * 0.004)
    xs = np.nonzero(col)[0]
    if len(xs) == 0:
        return []
    segs, s, p = [], xs[0], xs[0]
    for x in xs[1:]:
        if x - p > gap:
            segs.append((s, p + 1))
            s = x
        p = x
    segs.append((s, p + 1))
    return [(a, b) for a, b in segs if b - a >= min_w]


def figure_box(sheet: Image.Image, figure: int, pose_path: Path | None, search: int = 60) -> tuple[int, int, int, int]:
    """Crop box (x0,0,x1,H) around figure #`figure` (0-based, left to right)."""
    np = _np()
    W, H = sheet.size
    mask = nonwhite_mask(sheet)
    colsum = mask.sum(0).astype(float)
    cols = pose_columns(pose_path) if pose_path and pose_path.exists() else []
    if cols and figure < len(cols):
        centers = [(a + b) / 2 * W for a, b in cols]
        bounds = [0] + [(centers[i] + centers[i + 1]) / 2 for i in range(len(centers) - 1)] + [W]
        lo, hi = bounds[figure], bounds[figure + 1]

        def refine(x):
            if x <= 0 or x >= W:
                return int(x)
            a, b = int(max(1, x - search)), int(min(W - 1, x + search))
            seg = colsum[a:b]
            # prefer the emptiest column nearest the template midpoint
            best = np.flatnonzero(seg <= seg.min() + 1)
            return int(a + best[np.argmin(abs(best + a - x))])

        return refine(lo), 0, refine(hi), H
    segs = white_segments(mask)
    if not segs:
        raise RuntimeError("找不到人物：白底分割为空")
    if figure >= len(segs):
        raise RuntimeError(f"只检测到 {len(segs)} 个人物，--figure {figure} 越界")
    a, b = segs[figure]
    pad = 12
    return max(0, a - pad), 0, min(W, b + pad), H


_SESSIONS: dict = {}


def remove_bg(img: Image.Image, model: str) -> Image.Image:
    from rembg import new_session, remove
    if model not in _SESSIONS:
        _SESSIONS[model] = new_session(model)
    return remove(img.convert("RGB"), session=_SESSIONS[model]).convert("RGBA")


def clean_alpha(rgba: Image.Image, keep_ratio: float = 0.04, alpha_floor: int = 8) -> Image.Image:
    """Keep the main component (+ big attached pieces), drop specks, defringe white halo."""
    np = _np()
    import cv2
    a = np.asarray(rgba).astype(np.float32)
    alpha = a[..., 3]
    alpha[alpha < alpha_floor] = 0
    alpha[alpha >= 248] = 255  # isnet interior is 254 -> make it truly opaque
    solid = (alpha > 64).astype(np.uint8)
    n, lab, stats, _ = cv2.connectedComponentsWithStats(cv2.dilate(solid, np.ones((5, 5), np.uint8)), 8)
    if n > 1:
        areas = stats[1:, cv2.CC_STAT_AREA]
        big = areas.max()
        keep = np.zeros(n, bool)
        keep[1:] = areas >= big * keep_ratio
        alpha[~keep[lab]] = 0
    # white-background decontamination: I = a*F + (1-a)*255  =>  F = (I - (1-a)*255)/a
    an = alpha / 255.0
    semi = (an > 0.02) & (an < 0.98)
    for c in range(3):
        ch = a[..., c]
        f = (ch - (1 - an) * 255.0) / np.maximum(an, 1e-3)
        ch[semi] = np.clip(f[semi], 0, 255)
    a[..., 3] = alpha
    return Image.fromarray(a.astype(np.uint8), "RGBA")


def feather_alpha(img: Image.Image, px: float) -> Image.Image:
    """Inward-only feather: alpha = min(alpha, blur(alpha)). Softens the outer ~px ring without
    growing the silhouette (pixels outside the mask carry no valid colour)."""
    if px <= 0:
        return img
    np = _np()
    import cv2
    a = np.asarray(img).copy()
    al = a[..., 3].astype(np.float32)
    bl = cv2.GaussianBlur(al, (0, 0), sigmaX=max(0.3, px * 0.75))
    a[..., 3] = np.minimum(al, bl).round().clip(0, 255).astype(np.uint8)
    return Image.fromarray(a, "RGBA")


def fit_card(rgba: Image.Image, height: int = 570, top: int = 8, cx: float = 242, side_margin: int = 6,
             feather: float = 1.0) -> tuple[Image.Image, dict]:
    bbox = rgba.getchannel("A").point(lambda v: 255 if v > 16 else 0).getbbox()
    if not bbox:
        raise RuntimeError("抠图结果为空")
    fig = rgba.crop(bbox)
    fw, fh = fig.size
    scale = height / fh
    if fw * scale > CARD_W - 2 * side_margin:
        scale = (CARD_W - 2 * side_margin) / fw
    nw, nh = max(1, round(fw * scale)), max(1, round(fh * scale))
    fig = fig.resize((nw, nh), Image.LANCZOS)
    x = round(cx - nw / 2)
    x = min(max(x, side_margin), CARD_W - side_margin - nw)
    out = Image.new("RGBA", (CARD_W, CARD_H), (0, 0, 0, 0))
    out.alpha_composite(fig, (x, top))
    out = feather_alpha(out, feather)
    return out, {"scale": round(scale, 4), "srcBox": bbox, "dstBox": [x, top, x + nw, top + nh], "feather": feather}


def head_metrics(rgba: Image.Image) -> dict:
    """Head position of a cut-out figure from its alpha mask (no ML): the head top is the first
    row whose widest opaque run is >= 4.5% of the figure height (thin weapon tips / antennae /
    hair strands above the head are narrower); head centre x = mean centre of the widest run over
    the next 8% of the height. Returns pixel coords in `rgba`."""
    np = _np()
    a = np.asarray(rgba.getchannel("A")) > 128
    ys = np.nonzero(a.any(1))[0]
    xs = np.nonzero(a.any(0))[0]
    if len(ys) == 0:
        raise RuntimeError("抠图结果为空")
    y0, y1, x0, x1 = int(ys[0]), int(ys[-1]), int(xs[0]), int(xs[-1])
    H = y1 - y0 + 1

    def widest(row):
        r = np.concatenate([[0], row.astype(np.int8), [0]])
        d = np.diff(r)
        s, e = np.nonzero(d == 1)[0], np.nonzero(d == -1)[0]
        if len(s) == 0:
            return 0, 0.0
        k = int(np.argmax(e - s))
        return int(e[k] - s[k]), float((s[k] + e[k] - 1) / 2)

    thr = max(3, 0.045 * H)
    top = y0
    for y in range(y0, y0 + int(H * 0.35)):
        w, _ = widest(a[y])
        if w >= thr:
            top = y
            break
    cs, ws = [], []
    for y in range(top, min(y1, top + max(2, int(H * 0.08)))):
        w, c = widest(a[y])
        if w:
            cs.append(c)
            ws.append(w)
    cx = float(np.median(cs)) if cs else (x0 + x1) / 2
    return {"bbox": [x0, y0, x1 + 1, y1 + 1], "headTop": int(top), "headCx": round(cx, 1),
            "headW": int(max(ws)) if ws else 0, "height": int(H)}


def fit_standard(rgba: Image.Image, mech: bool = False, feather: float = 1.0, frame: dict | None = None
                 ) -> tuple[Image.Image, dict]:
    """Standard framing for every AI portrait: humans - head top at FRAME.headTop, feet (alpha bottom)
    at FRAME.feet, head centre at x=FRAME.headCx (shrunk if props above the head or the width would
    leave the card); mechs - bbox scaled to fit (mechTop..feet, mechWidth) and centred at headCx."""
    f = dict(FRAME, **(frame or {}))
    m = head_metrics(rgba)
    x0, y0, x1, y1 = m["bbox"]
    fig = rgba.crop((x0, y0, x1, y1))
    fw, fh = fig.size
    side = f["sideMargin"]
    if mech:
        scale = min((f["feet"] - f["mechTop"]) / fh, f["mechWidth"] / fw)
        anchor_x = fw / 2
        top_y = f["feet"] - fh * scale
    else:
        head_off = m["headTop"] - y0                     # props above the head (px, source)
        scale = (f["feet"] - f["headTop"]) / max(1, fh - head_off)
        if (f["headTop"] - head_off * scale) < 0:          # keep weapon tips / ears inside the card
            scale = f["feet"] / fh
        anchor_x = m["headCx"] - x0
        top_y = f["feet"] - fh * scale
    # width: the head anchor stays at headCx unless the figure would leave the card
    left_need = anchor_x * scale
    right_need = (fw - anchor_x) * scale
    cx = f["headCx"]
    room_l, room_r = cx - side, CARD_W - side - cx
    if left_need > room_l or right_need > room_r:
        if fw * scale > CARD_W - 2 * side:
            scale = (CARD_W - 2 * side) / fw
            top_y = f["feet"] - fh * scale
            left_need = anchor_x * scale
    nw, nh = max(1, round(fw * scale)), max(1, round(fh * scale))
    x = round(cx - anchor_x * scale)
    x = min(max(x, side), CARD_W - side - nw)
    y = round(top_y)
    out = Image.new("RGBA", (CARD_W, CARD_H), (0, 0, 0, 0))
    out.alpha_composite(fig.resize((nw, nh), Image.LANCZOS), (x, y))
    out = feather_alpha(out, feather)
    head_top = round(y + (m["headTop"] - y0) * scale)
    head_cx = round(x + (m["headCx"] - x0) * scale, 1)
    head_w = round(m["headW"] * scale)
    info = {"framing": "mech" if mech else "standard", "scale": round(scale, 4), "srcBox": m["bbox"],
            "dstBox": [x, y, x + nw, y + nh], "feather": feather,
            "head": {"top": head_top, "cx": head_cx, "w": head_w}}
    info["headInBust"] = bool(mech or head_in_bust(head_top, head_cx, head_w, nh))
    return out, info


def head_in_bust(head_top: float, head_cx: float, head_w: float, fig_h: float) -> bool:
    """Head box (top .. top + ~13% of figure height, cx +- w/2) inside the GfPortraitCrop square."""
    bx0, by0, bx1, by1 = BUST_REGION
    hh = max(head_w, 0.13 * fig_h)
    return (bx0 <= head_cx - head_w / 2 and head_cx + head_w / 2 <= bx1
            and by0 <= head_top and head_top + hh <= by1)


def measure_portrait(path: Path) -> dict:
    """Head metrics of an installed 500x600 portrait (for the framing audit)."""
    im = Image.open(path).convert("RGBA")
    m = head_metrics(im)
    x0, y0, x1, y1 = m["bbox"]
    m["inBust"] = head_in_bust(m["headTop"], m["headCx"], m["headW"], y1 - y0)
    m["feet"] = y1
    return m


def make_bust(card: Image.Image, fit: dict, size: int = BUST_SIZE) -> Image.Image:
    """Dedicated head-and-shoulders sprite (size x size, transparent) from a framed portrait:
    humans - square of side 0.40*figure height centred on the head, starting 0.04*h above it;
    mechs - top-centred square of the figure (side = min(w, 0.6*h))."""
    x0, y0, x1, y1 = fit["dstBox"]
    w, h = x1 - x0, y1 - y0
    if fit.get("framing") == "mech":
        sidepx = min(w, 0.6 * h)
        cx, top = (x0 + x1) / 2, y0
    else:
        sidepx = 0.40 * h
        cx, top = fit["head"]["cx"], fit["head"]["top"] - 0.04 * h
    left = cx - sidepx / 2
    box = tuple(round(v) for v in (left, top, left + sidepx, top + sidepx))
    pad = Image.new("RGBA", (CARD_W + 400, CARD_H + 400), (0, 0, 0, 0))
    pad.alpha_composite(card, (200, 200))
    crop = pad.crop((box[0] + 200, box[1] + 200, box[2] + 200, box[3] + 200))
    return crop.resize((size, size), Image.LANCZOS)


def largest_figure_box(sheet: Image.Image, pad: int = 16) -> tuple[int, int, int, int]:
    """Single-view sheet (mech_single) or fallback: bbox of the biggest non-white blob."""
    np = _np()
    import cv2
    mask = nonwhite_mask(sheet).astype(np.uint8)
    mask = cv2.dilate(mask, np.ones((9, 9), np.uint8))
    n, lab, stats, _ = cv2.connectedComponentsWithStats(mask, 8)
    if n <= 1:
        raise RuntimeError("找不到主体：白底分割为空")
    k = 1 + int(np.argmax(stats[1:, cv2.CC_STAT_AREA]))
    x, y, w, h = stats[k, :4]
    W, H = sheet.size
    return int(max(0, x - pad)), int(max(0, y - pad)), int(min(W, x + w + pad)), int(min(H, y + h + pad))


def is_single_view(sheet: Image.Image) -> bool:
    return sheet.height >= sheet.width * 0.9


MECH_GOOD = ("no_humans", "robot", "mecha", "science_fiction")
MECH_BAD = ("1girl", "1boy", "multiple_views", "humanoid_robot", "android", "reference_sheet")


def wd_tags(crop: Image.Image, tags) -> dict | None:
    m = _wd_load()
    if not m:
        return None
    np = _np()
    sess, names = m
    inp = sess.get_inputs()[0]
    S = inp.shape[1]
    img = crop.convert("RGB")
    w, h = img.size
    side = max(w, h)
    sq = Image.new("RGB", (side, side), (255, 255, 255))
    sq.paste(img, ((side - w) // 2, (side - h) // 2))
    a = np.asarray(sq.resize((S, S), Image.BICUBIC), dtype=np.float32)[:, :, ::-1]
    p = sess.run(None, {inp.name: np.ascontiguousarray(a[None])})[0][0]
    return {t: round(float(p[names.index(t)]), 3) for t in tags if t in names}


def mech_quality(sheet: Image.Image, cut: Image.Image, box) -> dict:
    """Auto-pick score for mech drafts (no face): WD14 no_humans/robot minus human/multi-view tags,
    minus penalties for a subject touching the frame (cropped), extra blobs (multi views) or a
    mostly semi-transparent cutout (background removal failed)."""
    np = _np()
    t = wd_tags(sheet.crop(box), MECH_GOOD + MECH_BAD) or {}
    good = t.get("no_humans", 0) + 0.5 * max(t.get("robot", 0), t.get("mecha", 0))
    bad = max([t.get(k, 0) for k in MECH_BAD] + [0])
    W, H = sheet.size
    x0, y0, x1, y1 = box
    touch = sum([x0 <= 2, y0 <= 2, x1 >= W - 2, y1 >= H - 2])
    al = np.asarray(cut.getchannel("A")) > 128
    fill = float(al.mean())
    blobs = 0
    try:
        import cv2
        n, _, st, _ = cv2.connectedComponentsWithStats(al.astype(np.uint8), 8)
        if n > 1:
            areas = st[1:, cv2.CC_STAT_AREA]
            blobs = int((areas >= areas.max() * 0.15).sum()) - 1
    except Exception:  # noqa: BLE001
        pass
    # rembg failures leave a ghostly, mostly semi-transparent subject: share of soft alpha pixels
    a = np.asarray(cut.getchannel("A"))
    on = a > 20
    soft = float(((a > 20) & (a < 235)).sum() / max(int(on.sum()), 1))
    score = (good - bad - 0.25 * touch - 0.2 * blobs - (0.3 if fill < 0.08 else 0)
             - max(0.0, soft - 0.3) / 0.7)
    return {"score": round(score, 3), "tags": t, "touch": touch, "blobs": blobs, "fill": round(fill, 3),
            "soft": round(soft, 3)}


def compose_preview(portrait: Image.Image, bg_path: Path) -> Image.Image:
    bg = Image.open(bg_path).convert("RGBA").resize((BG_W, BG_H), Image.LANCZOS)
    x, y, w, h = CHAR_RECT
    bg.alpha_composite(portrait.resize((w, h), Image.LANCZOS), (x, y))
    return bg


def _font(size):
    for n in ("msyh.ttc", "simhei.ttf", "arial.ttf"):
        try:
            return ImageFont.truetype(n, size)
        except OSError:
            pass
    return ImageFont.load_default()


def review_sheet(panels: list[tuple[str, Image.Image]], out: Path, height: int = 600) -> Path:
    ims = []
    for label, im in panels:
        im = im.convert("RGBA")
        im = im.resize((round(im.width * height / im.height), height), Image.LANCZOS)
        chk = Image.new("RGBA", im.size, (200, 200, 200, 255))
        d = ImageDraw.Draw(chk)
        for yy in range(0, im.height, 16):
            for xx in range(0, im.width, 16):
                if (xx // 16 + yy // 16) % 2:
                    d.rectangle([xx, yy, xx + 15, yy + 15], fill=(235, 235, 235, 255))
        chk.alpha_composite(im)
        ims.append((label, chk))
    W = sum(i.width for _, i in ims) + 10 * (len(ims) + 1)
    sheet = Image.new("RGB", (W, height + 44), (32, 34, 40))
    d = ImageDraw.Draw(sheet)
    f = _font(20)
    x = 10
    for label, im in ims:
        sheet.paste(im.convert("RGB"), (x, 36))
        d.text((x, 8), label, fill=(235, 235, 235), font=f)
        x += im.width + 10
    sheet.save(out, quality=90)
    return out


def alpha_iou(a: Image.Image, b: Image.Image) -> float:
    np = _np()
    ma = np.asarray(a.getchannel("A")) > 64
    mb = np.asarray(b.convert("RGBA").resize(a.size).getchannel("A")) > 64
    return float((ma & mb).sum() / max(1, (ma | mb).sum()))


FRONT_THRESHOLD = 0.20      # WD14 tagger: looking_at_viewer - max(from_behind, from_side)
SKIN_THRESHOLD = 0.10       # fallback heuristic (no tagger model)
WD_REPO = "SmilingWolf/wd-v1-4-moat-tagger-v2"  # Apache-2.0
WD_HOSTS = ("https://huggingface.co", "https://hf-mirror.com")
_WD: dict = {}


def _wd_dir() -> Path:
    return Path.home() / ".u2net" / WD_REPO.split("/")[1]


def _wd_load():
    """Lazy-load (and on first use download, ~330 MB) the WD14 anime tagger ONNX."""
    if "sess" in _WD:
        return _WD["sess"]
    import csv
    import urllib.request
    d = _wd_dir()
    d.mkdir(parents=True, exist_ok=True)
    for fn in ("selected_tags.csv", "model.onnx"):
        if (d / fn).exists() and (d / fn).stat().st_size > 0:
            continue
        for host in WD_HOSTS:
            try:
                tmp = d / (fn + ".part")
                urllib.request.urlretrieve(f"{host}/{WD_REPO}/resolve/main/{fn}", tmp)
                tmp.replace(d / fn)
                break
            except OSError:
                continue
    try:
        import onnxruntime as ort
        sess = ort.InferenceSession(str(d / "model.onnx"), providers=["CPUExecutionProvider"])
        names = [r["name"] for r in csv.DictReader(open(d / "selected_tags.csv", encoding="utf-8"))]
    except Exception:  # noqa: BLE001 - fall back to the skin heuristic
        _WD["sess"] = None
        return None
    _WD["sess"] = (sess, names)
    return _WD["sess"]


def view_tags(crop: Image.Image) -> dict | None:
    """WD14 tagger probabilities for the view tags of one figure crop."""
    m = _wd_load()
    if not m:
        return None
    np = _np()
    sess, names = m
    inp = sess.get_inputs()[0]
    S = inp.shape[1]
    img = crop.convert("RGB")
    w, h = img.size
    side = max(w, h)
    sq = Image.new("RGB", (side, side), (255, 255, 255))
    sq.paste(img, ((side - w) // 2, (side - h) // 2))
    a = np.asarray(sq.resize((S, S), Image.BICUBIC), dtype=np.float32)[:, :, ::-1]
    p = sess.run(None, {inp.name: np.ascontiguousarray(a[None])})[0][0]
    return {t: round(float(p[names.index(t)]), 3) for t in ("looking_at_viewer", "from_behind", "from_side")}


def skin_score(crop: Image.Image) -> float:
    """Fallback heuristic: skin-tone fraction in the face window. Weak (fails on dark skin,
    masks; back views with visible necks score high) - only used when the tagger is missing."""
    np = _np()
    import cv2
    a = np.asarray(crop.convert("RGB"))
    m = a.min(2) < 236
    ys, xs = np.nonzero(m)
    if len(ys) == 0:
        return 0.0
    y0, y1 = ys.min(), ys.max()
    h = max(1, y1 - y0)
    top = m[y0:y0 + max(1, int(h * 0.03))]
    cx = np.nonzero(top.any(0))[0].mean()
    hw = max(4, int(h * 0.06))
    sl = (slice(y0 + int(h * 0.04), y0 + int(h * 0.11)), slice(max(0, int(cx - hw)), int(cx + hw)))
    reg, rm = np.ascontiguousarray(a[sl]), m[sl]
    if rm.sum() == 0:
        return 0.0
    hsv = cv2.cvtColor(reg, cv2.COLOR_RGB2HSV).astype(int)
    H, S, V = hsv[..., 0], hsv[..., 1], hsv[..., 2]
    skin = ((H <= 14) | (H >= 170)) & (S >= 20) & (S <= 150) & (V >= 150) & rm
    return float(skin.sum() / rm.sum())


def face_score(crop: Image.Image) -> float:
    """Front-view score of a figure crop, normalised so >= FRONT_THRESHOLD means usable front.
    Tagger: looking_at_viewer - max(from_behind, from_side) (test set: fronts >= 0.42,
    backs/sides <= 0.13). Fallback: skin heuristic rescaled to the same threshold."""
    t = view_tags(crop)
    if t is not None:
        return t["looking_at_viewer"] - max(t["from_behind"], t["from_side"])
    return skin_score(crop) * FRONT_THRESHOLD / SKIN_THRESHOLD


def score_sheet(sheet: Image.Image, pose: Path | None, cands: list[int]) -> dict:
    out = {}
    for fi in cands:
        try:
            out[fi] = round(face_score(sheet.crop(figure_box(sheet, fi, pose))), 3)
        except RuntimeError:
            pass
    return out


def run(sheet_path: Path, out_dir: Path, name: str, *, figure: int, pose: Path | None, model: str,
        bg_dir: Path, tier: str, height: int, top: int, cx: float, compare: Path | None = None,
        baked: bool = False, feather: float = 1.0, suffix: str = "", log=print,
        framing: str = "standard", mech: bool = False, bust: bool = True) -> dict:
    sheet = Image.open(sheet_path).convert("RGB")
    if mech:
        return _run_mech(sheet, sheet_path, out_dir, name, figure=figure, model=model, bg_dir=bg_dir, tier=tier,
                         baked=baked, feather=feather, suffix=suffix, log=log, framing=framing, bust=bust,
                         height=height, top=top, cx=cx)
    auto = isinstance(figure, (list, tuple))
    cands = list(figure) if auto else [figure]
    scores, boxes = {}, {}
    for fi in cands:
        try:
            boxes[fi] = figure_box(sheet, fi, pose)
        except RuntimeError:
            continue
        scores[fi] = round(face_score(sheet.crop(boxes[fi])), 3)
    if not boxes:
        raise RuntimeError("没有可用的人物候选")
    if auto:
        fronts = [fi for fi in cands if scores.get(fi, 0) >= FRONT_THRESHOLD]
        if not fronts:
            log(f"[cutout] {name}: {sheet_path.name} 没有正面全身（脸部分数 {scores}），跳过；换一张草稿或 --figure N 强制")
            return {"sheet": str(sheet_path), "skipped": "no front view", "faceScores": scores}
        figure = max(fronts, key=lambda f: scores[f])
    box = boxes[figure]
    crop = sheet.crop(box)
    cut = clean_alpha(remove_bg(crop, model))
    if framing == "standard":
        card, fit = fit_standard(cut, mech=False, feather=feather)
    else:
        card, fit = fit_card(cut, height=height, top=top, cx=cx, feather=feather)
    return _finish(sheet_path, out_dir, name, crop, box, card, fit, {"figure": figure, "faceScores": scores},
                   model=model, bg_dir=bg_dir, tier=tier, baked=baked, suffix=suffix, compare=compare,
                   bust=bust, log=log)


def _run_mech(sheet, sheet_path, out_dir, name, *, figure, model, bg_dir, tier, baked, feather, suffix, log,
              framing, bust, height, top, cx) -> dict:
    """mech mode: no front view to find. Single-view sheets (mech_single) -> the biggest subject;
    old multi-view sheets -> every figure column is cut and the best mech_quality one wins
    (or --figure N)."""
    if is_single_view(sheet):
        boxes = {0: largest_figure_box(sheet)}
    else:
        segs = white_segments(nonwhite_mask(sheet))
        H = sheet.height
        boxes = {i: (int(max(0, a - 12)), 0, int(min(sheet.width, b + 12)), H) for i, (a, b) in enumerate(segs)}
        if isinstance(figure, int) and figure in boxes:
            boxes = {figure: boxes[figure]}
    if not boxes:
        raise RuntimeError("找不到主体")
    best = None
    for fi, box in boxes.items():
        crop = sheet.crop(box)
        cut = clean_alpha(remove_bg(crop, model))
        q = mech_quality(sheet, cut, box)
        if best is None or q["score"] > best[3]["score"]:
            best = (fi, box, cut, q, crop)
    fi, box, cut, q, crop = best
    if framing == "standard":
        card, fit = fit_standard(cut, mech=True, feather=feather)
    else:
        card, fit = fit_card(cut, height=height, top=top, cx=cx, feather=feather)
    return _finish(sheet_path, out_dir, name, crop, box, card, fit,
                   {"figure": fi, "faceScores": {}, "mechQuality": q, "singleView": is_single_view(sheet)},
                   model=model, bg_dir=bg_dir, tier=tier, baked=baked, suffix=suffix, compare=None,
                   bust=bust, log=log)


def _finish(sheet_path, out_dir, name, crop, box, card, fit, extra, *, model, bg_dir, tier, baked, suffix,
            compare, bust, log) -> dict:
    figure = extra.get("figure")
    scores = extra.get("faceScores", {})
    out_dir.mkdir(parents=True, exist_ok=True)
    tag = sheet_path.stem.rsplit("_", 1)[-1]
    tag = tag if tag[:1] == "s" and tag[1:].isdigit() else ""
    stem = (f"{name}_{tag}" if tag else name) + suffix
    portrait = out_dir / ((f"{name}_01_{tag}" if tag else f"{name}_01") + suffix + ".png")
    card.save(portrait, optimize=True)
    bg = bg_dir / f"{tier}_Default.png"
    prev = compose_preview(card, bg)
    preview = out_dir / f"{stem}_preview_{tier}.png"
    prev.convert("RGB").save(preview)
    panels = [(f"sheet crop x{box[0]}-{box[2]}", crop), ("cutout 500x600", card), (f"preview {tier}", prev)]
    others = [t for t in TIERS if t != tier and (bg_dir / f"{t}_Default.png").exists()][:2]
    for t in others:
        panels.append((t, compose_preview(card, bg_dir / f"{t}_Default.png")))
    info = {"sheet": str(sheet_path), "seedTag": tag, "name": name, "figure": figure, "faceScores": scores, "cropBox": list(box), "model": model,
            "fit": fit, "portrait": str(portrait), "preview": str(preview), "tier": tier}
    info.update({k: v for k, v in extra.items() if k not in ("figure", "faceScores")})
    if bust:
        bimg = make_bust(card, fit)
        bpath = out_dir / ((f"{name}_01_{tag}" if tag else f"{name}_01") + suffix + "_bust.png")
        bimg.save(bpath, optimize=True)
        info["bust"] = str(bpath)
        panels.append(("bust", bimg))
    if baked:
        bk = out_dir / f"{stem}_baked_{tier}.png"
        prev.convert("RGB").save(bk)
        info["baked"] = str(bk)
    if compare and compare.exists():
        ref = Image.open(compare).convert("RGBA")
        info["compare"] = {"reference": str(compare), "alphaIoU": round(alpha_iou(card, ref), 3),
                           "refBox": ref.getchannel("A").point(lambda v: 255 if v > 16 else 0).getbbox(),
                           "newBox": card.getchannel("A").point(lambda v: 255 if v > 16 else 0).getbbox()}
        panels.append(("hand-made " + compare.name, ref))
        panels.append((f"hand-made {tier}", compose_preview(ref, bg)))
    review = out_dir / f"{stem}_review.jpg"
    review_sheet(panels, review)
    info["review"] = str(review)
    (out_dir / f"{stem}_card.json").write_text(json.dumps(info, ensure_ascii=False, indent=2), encoding="utf-8")
    log(f"[cutout] {name}: fig#{figure} {scores if len(scores) > 1 else ''}"
        + (f"mech q={extra['mechQuality']['score']} " if "mechQuality" in extra else "")
        + f"crop {box} {fit.get('framing', 'legacy')} scale {fit['scale']}"
        + ("" if fit.get("headInBust", True) else " HEAD-OUTSIDE-BUST")
        + f" -> {portrait.name}, {preview.name}"
        + (f"  IoU vs {compare.name} = {info['compare']['alphaIoU']}" if "compare" in info else ""))
    return info
