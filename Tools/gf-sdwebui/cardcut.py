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
        baked: bool = False, feather: float = 1.0, suffix: str = "", log=print) -> dict:
    sheet = Image.open(sheet_path).convert("RGB")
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
    card, fit = fit_card(cut, height=height, top=top, cx=cx, feather=feather)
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
    log(f"[cutout] {name}: fig#{figure} {scores if len(scores) > 1 else ''} crop {box} scale {fit['scale']} -> {portrait.name}, {preview.name}"
        + (f"  IoU vs {compare.name} = {info['compare']['alphaIoU']}" if "compare" in info else ""))
    return info
