"""`bg` command: battle backgrounds, one per sector (gen -> auto pick -> contact sheets -> install).

  run.ps1 bg list
  run.ps1 bg gen   [sector ...] [--seeds 6] [--restore-checkpoint]
  run.ps1 bg pick  [sector ...]            # re-score drafts, rebuild contact sheets + picks overview
  run.ps1 bg install [sector ...] [--pick outer=s123] [--upscaler "R-ESRGAN 4x+"|Lanczos]

Drafts: <battleBackground.outputRoot>/<sector>/bg_<sector>_s<seed>.png (+ manifest.json, _scores.json,
contact_sheet.jpg). Installed: Assets/Resources/Images/Backgrounds/Battle/bg_battle_<sector>.png
(1920x1080 Sprite, no mipmaps, max 2048) + .meta + Assets/Art/Backgrounds/SOURCES.md entry.
Never touches Images/Placeholder/bg_* or Background2.
"""
from __future__ import annotations

import base64
import io
import json
import re
import shutil
import time
import zlib
from datetime import datetime
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter, ImageFont

import gf_sdwebui as g

PERSON_TAGS = ("1girl", "1boy", "solo", "multiple_girls", "multiple_boys", "2girls", "2boys", "male_focus",
               "spacesuit", "helmet", "humanoid_robot")
TEXT_TAGS = ("text", "english_text", "watermark", "signature", "logo", "speech_bubble", "artist_name",
             "copyright_name", "web_address", "border")
EMBLEM_TAGS = ("anchor", "anchor_symbol", "emblem")


def bg_cfg(cfg: dict) -> dict:
    b = cfg.get("battleBackground")
    if not b:
        raise g.ToolError("config.json 缺少 battleBackground 段")
    return b


def sector_list(b: dict, ids: list[str]) -> list[str]:
    all_ = list(b["sectors"].keys())
    if not ids:
        return all_
    bad = [s for s in ids if s not in b["sectors"]]
    if bad:
        raise g.ToolError(f"未知星区: {', '.join(bad)}；可选: {', '.join(all_)}")
    return ids


def sector_entry(b: dict, sector: str) -> dict:
    sec = b["sectors"][sector]
    return {"id": f"bg_{sector}", "profile": b.get("profile", "bg"), "tags": sec["tags"],
            "negativeExtra": sec.get("negativeExtra", ""), "nameZh": sec.get("nameZh", sector)}


def sector_seeds(sector: str, count: int, offset: int = 0) -> list[int]:
    base = zlib.crc32(f"bg_{sector}".encode("utf-8"))
    return [(base + i * 104729) % 4294967295 for i in range(offset, offset + count)]


def out_root(cfg: dict, args) -> Path:
    r = Path(getattr(args, "out", None) or bg_cfg(cfg)["outputRoot"])
    g.check_output_root(r)
    return r


# ---------------------------------------------------------------- composition guide
DEPTH_BLOBS = [  # cx, cy, rx, ry (fractions of the frame), depth 0-255: near masses at the edges only
    (-0.02, 0.30, 0.16, 0.42, 235), (0.06, 0.80, 0.14, 0.30, 255), (0.10, 0.10, 0.09, 0.12, 170),
    (1.02, 0.35, 0.15, 0.40, 235), (0.95, 0.85, 0.15, 0.28, 255), (0.91, 0.08, 0.08, 0.10, 160),
    (0.24, 1.04, 0.10, 0.10, 190), (0.78, 1.05, 0.09, 0.09, 190),
]


def make_depth_guide(path: Path, w: int = 768, h: int = 432) -> Path:
    """ControlNet depth map: black (far, empty) centre band, near masses at left/right edges and
    bottom corners. Steers every sector to the same layout."""
    np = _np()
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    d = np.zeros((h, w))
    for cx, cy, rx, ry, dep in DEPTH_BLOBS:
        r = ((xx / w - cx) / rx) ** 2 + ((yy / h - cy) / ry) ** 2
        d = np.maximum(d, np.clip(1 - r, 0, 1) ** 0.35 * dep)
    rng = np.random.default_rng(1729)  # fixed: same guide on every machine
    noise = np.asarray(Image.fromarray((rng.random((h // 24, w // 24)) * 255).astype("uint8"))
                       .resize((w, h), Image.BICUBIC), dtype=float) / 255.0
    d = np.where(d > 0, d * (0.55 + 0.6 * noise), 0)  # break the blobs into irregular debris masses
    d[d < 70] = 0
    img = Image.fromarray(np.clip(d, 0, 255).astype("uint8")).filter(ImageFilter.GaussianBlur(3)).convert("RGB")
    path.parent.mkdir(parents=True, exist_ok=True)
    img.save(path)
    return path


def ensure_guide(cfg: dict, b: dict) -> None:
    cn = cfg["profiles"][b.get("profile", "bg")].get("controlnet") or {}
    if cn.get("enabled") and cn.get("pose"):
        p = Path(cn["pose"])
        p = p if p.is_absolute() else g.HERE / p
        if not p.exists():
            g.log(f"[bg] 生成构图深度图 {make_depth_guide(p)}")


def _fractal(np, rng, w, h, octaves=4, base=6):
    acc = np.zeros((h, w))
    amp, tot = 1.0, 0.0
    for o in range(octaves):
        cw, chh = max(2, base * 2 ** o), max(2, round(base * 2 ** o * h / w))
        layer = Image.fromarray((rng.random((chh, cw)) * 255).astype("uint8")).resize((w, h), Image.BICUBIC)
        acc += amp * np.asarray(layer, dtype=float) / 255.0
        tot += amp
        amp *= 0.5
    return acc / tot


def make_init_image(guide: Path, palette: dict, seed: int, b: dict, w: int = 768, h: int = 432) -> Image.Image:
    """Colour/luminance layout sketch for img2img: calm mid-dark nebula across the card band,
    craggy lit masses (debris / structures) only at the left/right edges and bottom corners in
    the sector palette, sparse stars. img2img keeps this low-frequency layout while the model
    paints the detail. `guide` (the depth map) only weights where masses may appear."""
    np = _np()
    ini = b.get("init", {})
    rng = np.random.default_rng(seed)
    dark, mid, acc = (np.array(palette[k], dtype=float) for k in ("dark", "mid", "accent"))
    yy, xx = np.mgrid[0:h, 0:w].astype(float)
    # background: dark base + soft nebula everywhere (lighter at the edges)
    neb = _fractal(np, rng, w, h, octaves=4, base=3)
    neb = np.clip((neb - 0.35) * 1.8, 0, 1)
    ex = np.clip((np.abs(xx / w - 0.5) * 2 - 0.55) / 0.35, 0, 1)
    wneb = neb * (ini.get("centreNebula", 0.45) + 0.45 * ex)
    img = dark * (1 - wneb[..., None]) + mid * wneb[..., None]
    # masses: craggy noise gated by the depth guide (edges / bottom corners only)
    d = np.asarray(Image.open(guide).convert("L").resize((w, h), Image.BILINEAR), dtype=float) / 255.0
    d = np.asarray(Image.fromarray((d * 255).astype("uint8")).filter(ImageFilter.GaussianBlur(w / 40)), dtype=float) / 255.0
    tex = _fractal(np, rng, w, h, octaves=5, base=5)
    mass = np.clip((d * (0.6 + tex) - 0.32) * 3.5, 0, 1)
    shade = _fractal(np, rng, w, h, octaves=3, base=10)
    body = dark * 0.6 + (mid - dark * 0.6) * (0.2 + 0.6 * shade)[..., None]
    gy, gx = np.gradient(mass)
    rim = np.clip(np.hypot(gx, gy) * ini.get("rim", 10), 0, 1) * (shade > 0.42)  # lit silhouette edges
    body = body * (1 - rim[..., None] * 0.85) + acc * (rim[..., None] * 0.85)
    img = img * (1 - mass[..., None]) + body * mass[..., None]
    n = int(w * h / 450)
    sx, sy = rng.integers(0, w, n), rng.integers(0, h, n)
    br = rng.random(n) ** 3 * 190 + 50
    img[sy, sx] = np.maximum(img[sy, sx], br[:, None])
    return Image.fromarray(np.clip(img, 0, 255).astype("uint8")).filter(ImageFilter.GaussianBlur(0.7))


def _b64(im: Image.Image) -> str:
    buf = io.BytesIO()
    im.save(buf, format="PNG")
    return base64.b64encode(buf.getvalue()).decode("ascii")


def _decode(b64s: str) -> Image.Image:
    return Image.open(io.BytesIO(base64.b64decode(b64s.split(",", 1)[-1])))


def img2img_job(api, cfg, b, st, seed, names, sector, out: Path) -> tuple[str, str]:
    """mode img2img: layout sketch -> img2img (base res, depth CN) -> R-ESRGAN x2 -> img2img
    second pass at 2x (the hires-fix equivalent). Returns (png b64, infotext)."""
    i2i = b.get("img2img", {})
    cn = cfg["profiles"][b.get("profile", "bg")].get("controlnet") or {}
    guide = Path(cn.get("pose", "poses/bg_depth_edges.png"))
    guide = guide if guide.is_absolute() else g.HERE / guide
    init = make_init_image(guide, b["sectors"][sector]["palette"], seed, b, st["width"], st["height"])
    init.save(out.with_name("_init_" + out.name))
    p1 = g.build_payload(st, seed, names)
    for k in ("enable_hr", "hr_scale", "hr_upscaler", "hr_second_pass_steps"):
        p1.pop(k, None)
    p1.update({"init_images": [_b64(init)], "denoising_strength": float(i2i.get("denoise", 0.72)),
               "resize_mode": 0, "include_init_images": False})
    r1 = api.post("/sdapi/v1/img2img", p1)
    base = _decode(r1["images"][0]).convert("RGB")
    scale = float(st["hires"]["scale"])
    W2, H2 = int(st["width"] * scale), int(st["height"] * scale)
    up = api.post("/sdapi/v1/extra-single-image", {
        "image": _b64(base), "resize_mode": 1, "upscaling_resize_w": W2, "upscaling_resize_h": H2,
        "upscaling_crop": True, "upscaler_1": st["hires"]["upscaler"], "upscaler_2": "None"})
    big = _decode(up["image"]).convert("RGB")
    p2 = dict(p1)
    p2.pop("alwayson_scripts", None)
    p2.update({"init_images": [_b64(big)], "width": W2, "height": H2,
               "denoising_strength": float(st["hires"]["denoise"]),
               "steps": int(i2i.get("secondPassSteps", st["steps"]))})
    r2 = api.post("/sdapi/v1/img2img", p2)
    info = json.loads(r2.get("info") or "{}")
    infotext = (info.get("infotexts") or [""])[0]
    infotext += f", GF bg pipeline: img2img sketch denoise {p1['denoising_strength']} + depth CN -> {st['hires']['upscaler']} x{scale:g} -> img2img {p2['denoising_strength']}"
    return r2["images"][0], infotext


# ---------------------------------------------------------------- scoring
def _np():
    import numpy
    return numpy


def _wd_probs(img: Image.Image) -> dict | None:
    try:
        import cardcut as cc
    except Exception:  # noqa: BLE001
        return None
    m = cc._wd_load()
    if not m:
        return None
    np = _np()
    sess, names = m
    inp = sess.get_inputs()[0]
    S = inp.shape[1]
    a = np.asarray(img.convert("RGB").resize((S, S), Image.BICUBIC), dtype=np.float32)[:, :, ::-1]
    p = sess.run(None, {inp.name: np.ascontiguousarray(a[None])})[0][0]
    want = set(PERSON_TAGS + TEXT_TAGS + EMBLEM_TAGS + ("no_humans", "scenery", "space", "starry_sky"))
    return {t: round(float(p[i]), 3) for i, t in enumerate(names) if t in want}


def score_image(path: Path, b: dict) -> dict:
    """Higher is better. Card band (config band) should be calm (low edge energy vs. the whole frame),
    mid-dark, without a bright hotspot; WD14 penalises people / text / emblems."""
    np = _np()
    sc = b.get("scoring", {})
    x0, y0, x1, y1 = sc.get("band", [0.12, 0.20, 0.88, 0.85])
    im = Image.open(path).convert("RGB")
    small = im.resize((480, 270), Image.BILINEAR).filter(ImageFilter.GaussianBlur(1))
    L = np.asarray(small.convert("L"), dtype=np.float32) / 255.0
    gy, gx = np.gradient(L)
    gm = np.hypot(gx, gy)
    H, W = L.shape
    bs = (slice(int(H * y0), int(H * y1)), slice(int(W * x0), int(W * x1)))
    band_g, all_g = float(gm[bs].mean()), float(gm.mean()) + 1e-6
    detail_ratio = band_g / all_g
    band_l, all_l = float(L[bs].mean()), float(L.mean())
    lo, hi = sc.get("bandLuma", [0.14, 0.38])
    luma_pen = max(0.0, lo - band_l) + max(0.0, band_l - hi)
    lo2, hi2 = sc.get("frameLuma", [0.12, 0.42])
    luma_pen += max(0.0, lo2 - all_l) + max(0.0, all_l - hi2)
    blk = L[bs]
    bh, bw = blk.shape[0] // 9, blk.shape[1] // 16
    means = blk[:bh * 9, :bw * 16].reshape(9, bh, 16, bw).mean((1, 3))
    hot = float(max(0.0, means.max() - sc.get("hotspotLuma", 0.62)))
    tags = _wd_probs(im)
    person = max((tags or {}).get(t, 0.0) for t in PERSON_TAGS) if tags else 0.0
    text = max((tags or {}).get(t, 0.0) for t in TEXT_TAGS) if tags else 0.0
    emblem = max((tags or {}).get(t, 0.0) for t in EMBLEM_TAGS) if tags else 0.0
    score = (10.0 - 4.0 * detail_ratio - 60.0 * band_g - 30.0 * luma_pen - 8.0 * hot
             - 8.0 * person - 6.0 * text - 4.0 * emblem)
    return {"file": path.name, "score": round(score, 3), "detailRatio": round(detail_ratio, 3),
            "bandGrad": round(band_g, 4), "bandLuma": round(band_l, 3), "frameLuma": round(all_l, 3),
            "hotspot": round(hot, 3), "person": person, "text": text, "emblem": emblem,
            "tagger": tags is not None}


def runtime_preview(im: Image.Image, b: dict) -> Image.Image:
    """Approximate the battle backdrop: blur + darken (defaults 'medium' blur, 60%)."""
    p = b.get("preview", {})
    out = im.convert("RGB").filter(ImageFilter.GaussianBlur(p.get("blur", 6) * im.width / 1920))
    return Image.blend(out, Image.new("RGB", out.size, (0, 0, 0)), p.get("darken", 0.6))


def _font(size):
    for name in ("msyh.ttc", "simhei.ttf", "NotoSansCJK-Regular.ttc", "arial.ttf", "DejaVuSans.ttf"):
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default()


def _band_box(b, w, h):
    x0, y0, x1, y1 = b.get("scoring", {}).get("band", [0.12, 0.20, 0.88, 0.85])
    return (int(w * x0), int(h * y0), int(w * x1), int(h * y1))


def contact_sheet(sec_dir: Path, sector: str, rows: list[dict], pick: str | None, b: dict) -> Path:
    tw, th = 640, 360
    cols = 3
    n = len(rows)
    r = (n + cols - 1) // cols
    cell_h = th * 2 + 34
    sheet = Image.new("RGB", (cols * tw + (cols + 1) * 8, r * cell_h + 48), (28, 30, 36))
    d = ImageDraw.Draw(sheet)
    f, tf = _font(16), _font(22)
    nz = b["sectors"][sector].get("nameZh", "")
    d.text((8, 10), f"bg_{sector}  {nz}   上：原图（虚线=卡牌区）  下：运行时预览（模糊+压暗）  绿框=自动选中", fill=(240, 240, 240), font=tf)
    for i, row in enumerate(rows):
        im = Image.open(sec_dir / row["file"]).convert("RGB").resize((tw, th), Image.LANCZOS)
        pv = runtime_preview(im, b)
        x = 8 + (i % cols) * (tw + 8)
        y = 48 + (i // cols) * cell_h
        sheet.paste(im, (x, y))
        sheet.paste(pv, (x, y + th))
        bx = _band_box(b, tw, th)
        d.rectangle((x + bx[0], y + bx[1], x + bx[2], y + bx[3]), outline=(255, 255, 255), width=1)
        if row["file"] == pick:
            d.rectangle((x - 4, y - 4, x + tw + 3, y + 2 * th + 3), outline=(60, 230, 90), width=5)
        seed = re.search(r"_s(\d+)", row["file"]).group(1)
        d.text((x + 4, y + 2 * th + 6),
               f"#{i + 1} s{seed}  score {row['score']:.2f}  细节比 {row['detailRatio']:.2f}  亮度 {row['bandLuma']:.2f}"
               + ("  ⚠人物" if row["person"] > 0.35 else "") + ("  ⚠文字" if row["text"] > 0.35 else ""),
               fill=(220, 220, 220), font=f)
    out = sec_dir / "contact_sheet.jpg"
    sheet.save(out, quality=88)
    return out


def picks_overview(root: Path, picks: dict, b: dict) -> Path:
    tw, th = 960, 540
    secs = [s for s in b["sectors"] if s in picks]
    sheet = Image.new("RGB", (2 * tw + 24, len(secs) * (th + 34) + 48), (28, 30, 36))
    d = ImageDraw.Draw(sheet)
    d.text((8, 10), "战斗背景自动选图：左 原图   右 运行时预览（模糊+60% 压暗）", fill=(240, 240, 240), font=_font(22))
    f = _font(18)
    for i, s in enumerate(secs):
        im = Image.open(root / s / picks[s]).convert("RGB").resize((tw, th), Image.LANCZOS)
        y = 48 + i * (th + 34)
        sheet.paste(im, (8, y))
        sheet.paste(runtime_preview(im, b), (16 + tw, y))
        d.text((12, y + th + 6), f"{s}  {b['sectors'][s].get('nameZh', '')}   {picks[s]}", fill=(220, 220, 220), font=f)
    out = root / "_picks_overview.jpg"
    sheet.save(out, quality=85)
    return out


def score_sector(root: Path, sector: str, b: dict, log=g.log) -> tuple[list[dict], str | None]:
    sec_dir = root / sector
    files = sorted(p for p in sec_dir.glob(f"bg_{sector}_s*.png"))
    rows = [score_image(p, b) for p in files]
    rows.sort(key=lambda r: -r["score"])
    pick = rows[0]["file"] if rows else None
    g.write_json(sec_dir / "_scores.json", {"sector": sector, "pick": pick, "rows": rows,
                                            "updated": datetime.now().isoformat(timespec="seconds")})
    if rows:
        sheet = contact_sheet(sec_dir, sector, rows, pick, b)
        log(f"[bg] {sector}: {len(rows)} 张，自动选 {pick}（score {rows[0]['score']:.2f}） 联系表 {sheet}")
    return rows, pick


# ---------------------------------------------------------------- commands
def cmd_list(cfg, args):
    b = bg_cfg(cfg)
    for s, sec in b["sectors"].items():
        print(f"{s:<8} {sec.get('nameZh', ''):<6} {sec['tags'][:90]}")
    return 0


def cmd_gen(cfg, args):
    b = bg_cfg(cfg)
    secs = sector_list(b, args.sectors)
    root = out_root(cfg, args)
    count = args.seeds or int(b.get("seedsPerSector", 6))
    api = g.WebUi(cfg["apiBase"], cfg.get("requestTimeoutSec", 900))
    entries = [sector_entry(b, s) for s in secs]
    ensure_guide(cfg, b)
    jobs = []
    for s, ch in zip(secs, entries):
        st = g.job_settings(cfg, ch)
        for seed in (args.seed or sector_seeds(s, count, args.seed_offset)):
            jobs.append((s, ch, st, seed))
    g.log(f"[bg] {len(secs)} 个星区, {len(jobs)} 张 -> {root}")
    if args.dry_run:
        for s, ch, st, seed in jobs:
            print(json.dumps({"sector": s, "seed": seed, "payload": g.build_payload(st, seed, None)}, ensure_ascii=False))
        return 0
    if not g.wait_for_api(api, args.wait):
        g.log(f"[bg] {cfg['apiBase']} 不可达。请在绘世启动器开启 API 后重跑。")
        return 3
    if cfg.get("freeComfyBeforeRun", True) and not args.no_free_comfy:
        g.free_comfy(cfg.get("comfyApiBase", "http://127.0.0.1:8188"))
    names = g.resolve_names(api, cfg, g.collect_needs(cfg, entries))
    previous = None
    if args.restore_checkpoint:
        o = api.get("/sdapi/v1/options")
        previous = {"sd_model_checkpoint": o.get("sd_model_checkpoint"), "sd_vae": o.get("sd_vae")}
        g.log(f"[bg] 记住当前 checkpoint={previous['sd_model_checkpoint']} vae={previous['sd_vae']}，结束后切回")
    failures = 0
    done: dict[str, list] = {}
    try:
        for i, (s, ch, st, seed) in enumerate(jobs, 1):
            d = root / s
            d.mkdir(parents=True, exist_ok=True)
            out = d / f"bg_{s}_s{seed}.png"
            if out.exists() and not args.force:
                g.log(f"[{i}/{len(jobs)}] {out.name} 已存在，跳过")
                continue
            payload = g.build_payload(st, seed, names)
            t0, res = time.time(), None
            for attempt in range(args.retries + 1):
                try:
                    if b.get("mode") == "img2img":
                        img_b64, itxt = img2img_job(api, cfg, b, st, seed, names, s, out)
                        res = {"images": [img_b64], "info": json.dumps({"infotexts": [itxt]})}
                    else:
                        res = api.post("/sdapi/v1/txt2img", payload)
                    break
                except (g.ToolError, g.requests.RequestException) as e:
                    g.log(f"[{i}/{len(jobs)}] {s} s{seed} 失败（第 {attempt + 1} 次）: {e}")
                    time.sleep(15)
                    g.wait_for_api(api, 300)
            if res is None:
                failures += 1
                continue
            info = json.loads(res.get("info") or "{}")
            infotext = (info.get("infotexts") or [""])[0]
            size = g.save_png(res["images"][0], out, infotext)
            g.log(f"[{i}/{len(jobs)}] {out}  {size[0]}x{size[1]}  {time.time() - t0:.1f}s")
            done.setdefault(s, []).append({"file": out.name, "seed": seed, "size": f"{size[0]}x{size[1]}",
                                           "created": datetime.now().isoformat(timespec="seconds"),
                                           "infotext": infotext})
    finally:
        if previous and previous.get("sd_model_checkpoint"):
            g.restore_checkpoint(api, previous)
    for s, items in done.items():
        mp = root / s / "manifest.json"
        data = g.load_json(mp) if mp.exists() else {"sector": s, "items": []}
        by = {e["file"]: e for e in data["items"]}
        by.update({e["file"]: e for e in items})
        data["items"] = sorted(by.values(), key=lambda e: e["file"])
        g.write_json(mp, data)
    if not args.no_pick:
        _pick_all(cfg, b, root, secs)
    return 1 if failures else 0


def _pick_all(cfg, b, root, secs):
    picks = {}
    for s in secs:
        _, p = score_sector(root, s, b)
        if p:
            picks[s] = p
    allp = {}
    for s in b["sectors"]:
        sp = root / s / "_scores.json"
        if sp.exists():
            allp[s] = g.load_json(sp)["pick"]
    allp.update(picks)
    if allp:
        g.log(f"[bg] 选图总览 {picks_overview(root, allp, b)}")
    return picks


def cmd_pick(cfg, args):
    b = bg_cfg(cfg)
    _pick_all(cfg, b, out_root(cfg, args), sector_list(b, args.sectors))
    return 0


def _resolve_pick(root: Path, sector: str, spec: str | None) -> Path:
    d = root / sector
    if spec:
        if spec.startswith("s") and spec[1:].isdigit():
            p = d / f"bg_{sector}_{spec}.png"
        else:
            p = d / spec if not Path(spec).is_absolute() else Path(spec)
    else:
        sp = d / "_scores.json"
        if not sp.exists():
            raise g.ToolError(f"{sector}: 没有 _scores.json，先跑 bg pick")
        p = d / g.load_json(sp)["pick"]
    if not p.exists():
        raise g.ToolError(f"{sector}: 找不到 {p}")
    return p


def upscale(cfg, src: Path, w: int, h: int, upscaler: str) -> Image.Image:
    im = Image.open(src).convert("RGB")
    if upscaler.lower() == "lanczos" or im.size == (w, h):
        return im.resize((w, h), Image.LANCZOS)
    if "animesharp" in upscaler.lower():
        raise g.ToolError("4x-AnimeSharp 是 CC BY-NC-SA，禁止使用")
    api = g.WebUi(cfg["apiBase"], cfg.get("requestTimeoutSec", 900))
    if not api.reachable():
        g.log(f"[bg] WebUI 不可达，{src.name} 改用 Lanczos 放大")
        return im.resize((w, h), Image.LANCZOS)
    buf = io.BytesIO()
    im.save(buf, format="PNG")
    res = api.post("/sdapi/v1/extra-single-image", {
        "image": base64.b64encode(buf.getvalue()).decode("ascii"), "resize_mode": 1,
        "upscaling_resize_w": w, "upscaling_resize_h": h, "upscaling_crop": True,
        "upscaler_1": upscaler, "upscaler_2": "None", "extras_upscaler_2_visibility": 0,
        "gfpgan_visibility": 0, "codeformer_visibility": 0, "show_extras_results": True})
    out = Image.open(io.BytesIO(base64.b64decode(res["image"].split(",", 1)[-1]))).convert("RGB")
    if out.size != (w, h):
        out = out.resize((w, h), Image.LANCZOS)
    return out


def _meta(guid: str | None, max_size: int) -> str:
    import cardinstall as ci
    t = ci.meta_text(guid, max_size)
    # opaque full-screen plate: no alpha, normal-quality compression (BC1 on desktop)
    t = t.replace("  alphaUsage: 1\n", "  alphaUsage: 0\n").replace("  alphaIsTransparency: 1\n", "  alphaIsTransparency: 0\n")
    return t.replace("    textureCompression: 0\n", "    textureCompression: 1\n")


def _folder_meta(path: Path) -> None:
    import uuid
    m = path.with_name(path.name + ".meta")
    if not m.exists():
        m.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nfolderAsset: yes\nDefaultImporter:\n"
                     "  externalObjects: {}\n  userData: \n  assetBundleName: \n  assetBundleVariant: \n",
                     encoding="utf-8", newline="\n")


def _ensure_dirs(dest_dir: Path) -> None:
    assets = (g.PROJECT_ROOT / "Assets").resolve()
    chain = []
    p = dest_dir.resolve()
    while p != assets and assets in p.parents:
        chain.append(p)
        p = p.parent
    for d in reversed(chain):
        d.mkdir(exist_ok=True)
        _folder_meta(d)


def cmd_install(cfg, args):
    import cardinstall as ci
    b = bg_cfg(cfg)
    secs = sector_list(b, args.sectors)
    root = out_root(cfg, args)
    W, H = b.get("finalSize", [1920, 1080])
    upscaler = args.upscaler or b.get("upscaler", "R-ESRGAN 4x+")
    dest_dir = g.PROJECT_ROOT / b.get("installDir", "Assets/Resources/Images/Backgrounds/Battle")
    sources = g.PROJECT_ROOT / b.get("sourcesFile", "Assets/Art/Backgrounds/SOURCES.md")
    protected = [g.PROJECT_ROOT / p for p in b.get("protected", [])]
    max_size = int(b.get("maxTextureSize", 2048))
    picks = dict(x.split("=", 1) for x in (args.pick or []))
    _ensure_dirs(dest_dir)
    _ensure_dirs(sources.parent)
    stamp = datetime.now().strftime("%Y%m%d-%H%M%S")
    entries, installed = [], []
    for s in secs:
        src = _resolve_pick(root, s, picks.get(s))
        dest = dest_dir / f"bg_battle_{s}.png"
        if any(dest.resolve() == p.resolve() for p in protected) or "Placeholder" in dest.parts:
            raise g.ToolError(f"拒绝覆盖受保护文件 {dest}")
        meta = dest.with_name(dest.name + ".meta")
        bk = []
        if dest.exists():
            bk = ci.backup([dest, meta], root / "_install_backup" / f"{stamp}_{s}")
        img = upscale(cfg, src, W, H, upscaler)
        meta.write_text(_meta(ci.existing_guid(meta), max_size), encoding="utf-8", newline="\n")
        tmp = dest.with_name(dest.name + ".tmp")
        img.save(tmp, format="PNG", optimize=True)
        tmp.replace(dest)
        with Image.open(src) as im0:
            info = ci.parse_infotext(im0.info.get("parameters", ""))
        seed = re.search(r"_s(\d+)", src.name).group(1)
        rel = dest.relative_to(g.PROJECT_ROOT).as_posix()
        g.log(f"[bg] 写入 {rel}  {W}x{H}  ({dest.stat().st_size // 1024} KB)  <- {src.name}")
        installed.append(rel)
        entries.append(
            f"\n## bg_battle_{s}.png  ({datetime.now():%Y-%m-%d %H:%M})\n\n"
            f"- 星区: {b['sectors'][s].get('nameZh', s)} `{s}` → `{rel}`（战斗背景 {W}x{H}，运行时模糊+压暗）\n"
            f"- 草稿: `{src}`  seed `{seed}`  profile `{b.get('profile', 'bg')}`\n"
            f"- 生成: {info['model']} [{info['modelHash']}]  VAE {info['vae'] or '-'}  {info['sampler']} {info['steps']} steps "
            f"CFG {info['cfg']} {info['size']} hires x{cfg['profiles'][b.get('profile', 'bg')]['hires']['scale']:g}"
            f"（{cfg['profiles'][b.get('profile', 'bg')]['hires']['upscaler']}）→ {upscaler} 放大到 {W}x{H}\n"
            f"- 提示词: `{b['sectors'][s]['tags']}`\n"
            f"- 许可: **AWPainting 仅限个人商用；公司/团体使用需作者书面授权**；VAE vae-ft-mse（CreativeML OpenRAIL-M）；"
            f"Real-ESRGAN BSD-3；未使用 4x-AnimeSharp\n"
            + (f"- 覆盖前备份: `{root / '_install_backup' / f'{stamp}_{s}'}`\n" if bk else ""))
    if not sources.exists():
        sources.write_text("# Battle background sources\n\n由 `Tools/gf-sdwebui/run.ps1 bg install` 自动追加。"
                           "每条记录对应 `Resources/Images/Backgrounds/Battle` 中的一张战斗背景。\n",
                           encoding="utf-8", newline="\n")
        m = sources.with_name(sources.name + ".meta")
        if not m.exists():
            import uuid
            m.write_text(f"fileFormatVersion: 2\nguid: {uuid.uuid4().hex}\nTextScriptImporter:\n  externalObjects: {{}}\n"
                         "  userData: \n  assetBundleName: \n  assetBundleVariant: \n", encoding="utf-8", newline="\n")
    with sources.open("a", encoding="utf-8", newline="\n") as f:
        f.write("".join(entries))
    g.log(f"[bg] SOURCES 追加 {sources}")
    if args.no_editor:
        return 0
    if ci.unity_ready(g.PROJECT_ROOT):
        for rel in installed:
            res = ci.apply_and_verify(g.PROJECT_ROOT, rel, max_size, log=g.log)
            g.log(f"[bg] 编辑器导入设置 {rel} {'OK' if res.get('ok') else '不一致'}: {res.get('diff') or res.get('error') or 'match'}")
    else:
        g.log("[bg] Unity 编辑器未就绪：.meta 已写好，下次打开/刷新时按该设置导入")
    return 0


def add_parser(sub) -> None:
    p = sub.add_parser("bg", help="战斗背景：每个星区一张（gen / pick / install / list）")
    p.add_argument("action", choices=["list", "gen", "pick", "install"])
    p.add_argument("sectors", nargs="*", help="outer mining convoy rift abyss anchor（默认全部）")
    p.add_argument("--seeds", type=int, help="每个星区张数（默认 battleBackground.seedsPerSector）")
    p.add_argument("--seed", type=int, action="append", help="指定种子（可重复）")
    p.add_argument("--seed-offset", type=int, default=0, help="派生种子从第 K 个开始（重抽）")
    p.add_argument("--out", help="草稿根目录（默认 battleBackground.outputRoot）")
    p.add_argument("--dry-run", action="store_true")
    p.add_argument("--wait", type=float, default=0)
    p.add_argument("--force", action="store_true")
    p.add_argument("--retries", type=int, default=2)
    p.add_argument("--no-free-comfy", action="store_true")
    p.add_argument("--no-pick", action="store_true", help="gen 后不自动打分/联系表")
    p.add_argument("--restore-checkpoint", action="store_true")
    p.add_argument("--pick", action="append", help="install：sector=s<seed> 或 sector=文件名（默认自动选中的）")
    p.add_argument("--upscaler", help="install 放大器：R-ESRGAN 4x+（默认）或 Lanczos；禁止 4x-AnimeSharp")
    p.add_argument("--no-editor", action="store_true")


def run(cfg, args) -> int:
    return {"list": cmd_list, "gen": cmd_gen, "pick": cmd_pick, "install": cmd_install}[args.action](cfg, args)
