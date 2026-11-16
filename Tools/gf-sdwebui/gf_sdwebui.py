#!/usr/bin/env python3
"""gf-sdwebui: batch character turnaround drafts via A1111 WebUI (sd-webui-aki) API.

Reproduces the hand-made Galactic Frontier recipe (AWPainting + CharTurner LoRA +
OpenPose ControlNet + hires fix). Drafts only: writes to outputRoot (default
K:\\Galactic Frontier\\Drafts), never into Assets/. Installing a draft is manual.

  python gf_sdwebui.py list [--group hero|enemy|repro]
  python gf_sdwebui.py check
  python gf_sdwebui.py gen asra_repro cole --seeds 2 [--dry-run] [--wait 600]
  python gf_sdwebui.py gen --group enemy --seeds 4
  python gf_sdwebui.py sheet cole
  python gf_sdwebui.py compare Drafts/asra_repro/asra_repro_s1462563513.png "K:/Galactic Frontier/01-Asra/Asra (56).png"
"""
from __future__ import annotations

import argparse
import base64
import io
import json
import os
import sys
import time
import zlib
from datetime import datetime
from pathlib import Path

import requests
from PIL import Image, ImageDraw, ImageFont, PngImagePlugin

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
PROJECT_ROOT = HERE.parent.parent
DEFAULT_CONFIG = HERE / "config.json"
DEFAULT_CHARS = HERE / "characters.json"


class ToolError(Exception):
    pass


# ---------------------------------------------------------------- io helpers
def load_json(path: Path) -> dict:
    with open(path, "r", encoding="utf-8") as f:
        return json.load(f)


def write_json(path: Path, data) -> None:
    tmp = path.with_suffix(path.suffix + ".tmp")
    with open(tmp, "w", encoding="utf-8") as f:
        json.dump(data, f, ensure_ascii=False, indent=2)
    os.replace(tmp, path)


def log(msg: str) -> None:
    print(msg, flush=True)


# ---------------------------------------------------------------- api
class WebUi:
    def __init__(self, base: str, timeout: float):
        self.base = base.rstrip("/")
        self.timeout = timeout

    def reachable(self) -> bool:
        try:
            r = requests.get(self.base + "/sdapi/v1/sd-models", timeout=5)
            return r.status_code == 200
        except requests.RequestException:
            return False

    def get(self, path: str):
        r = requests.get(self.base + path, timeout=60)
        if r.status_code == 404:
            raise ToolError(f"GET {path} -> 404（扩展未安装或 WebUI 没带 --api？）")
        r.raise_for_status()
        return r.json()

    def post(self, path: str, payload: dict):
        r = requests.post(self.base + path, json=payload, timeout=self.timeout)
        if r.status_code != 200:
            raise ToolError(f"POST {path} -> HTTP {r.status_code}: {r.text[:800]}")
        return r.json()


def wait_for_api(api: WebUi, wait_sec: float) -> bool:
    if api.reachable():
        return True
    if wait_sec <= 0:
        return False
    log(f"[wait] {api.base} 未响应，最多等待 {int(wait_sec)} 秒…")
    deadline = time.time() + wait_sec
    while time.time() < deadline:
        time.sleep(10)
        if api.reachable():
            log("[wait] WebUI API 已就绪")
            return True
    return False


def free_comfy(base: str) -> None:
    try:
        r = requests.post(base.rstrip("/") + "/free",
                          json={"unload_models": True, "free_memory": True}, timeout=10)
        log(f"[comfy] POST /free -> {r.status_code}（释放 ComfyUI 显存）")
    except requests.RequestException:
        log("[comfy] ComfyUI 未运行，跳过 /free")


# ---------------------------------------------------------------- resolve names
def _norm(s: str) -> str:
    return s.strip().lower().replace("\\", "/")


def resolve_names(api: WebUi, cfg: dict, needs: dict) -> dict:
    """Validate configured names against the live WebUI; return canonical names."""
    errors, out = [], {}

    models = api.get("/sdapi/v1/sd-models")
    want = _norm(cfg["model"]["checkpoint"])
    hit = None
    for m in models:
        names = {_norm(m.get("model_name", "")), _norm(m.get("title", "")),
                 _norm(Path(m.get("filename", "")).stem), _norm(Path(m.get("filename", "")).name)}
        if want in names or _norm(m.get("title", "")).startswith(want):
            hit = m
            break
    if hit:
        out["checkpoint"] = hit["title"]
    else:
        errors.append(f"checkpoint '{cfg['model']['checkpoint']}' 不在 /sdapi/v1/sd-models；可选: "
                      + ", ".join(m.get("model_name", "?") for m in models[:20]))

    vaes = {v.get("model_name", "") for v in api.get("/sdapi/v1/sd-vae")}
    out["vae"] = {}
    for vae in sorted(needs["vaes"]):
        if vae in ("Automatic", "None"):
            out["vae"][vae] = vae
            continue
        match = next((v for v in vaes if _norm(Path(v).name) == _norm(Path(vae).name)), None)
        if match:
            out["vae"][vae] = match
        else:
            errors.append(f"VAE '{vae}' 不在 /sdapi/v1/sd-vae；可选: {', '.join(sorted(vaes))}")

    if needs["loras"]:
        loras = api.get("/sdapi/v1/loras")
        names = {_norm(l.get("name", "")) for l in loras} | {_norm(l.get("alias", "")) for l in loras}
        for lo in sorted(needs["loras"]):
            if _norm(lo) not in names:
                errors.append(f"LoRA '{lo}' 不在 /sdapi/v1/loras（共 {len(loras)} 个）")

    out["controlnet"] = {}
    if needs["cn_models"]:
        try:
            cn_list = api.get("/controlnet/model_list").get("model_list", [])
        except ToolError as e:
            cn_list = []
            errors.append(f"ControlNet 扩展不可用: {e}")
        for cm in sorted(needs["cn_models"]):
            match = next((c for c in cn_list if _norm(c) == _norm(cm) or _norm(c).startswith(_norm(cm) + " ")), None)
            if match:
                out["controlnet"][cm] = match
            elif cn_list:
                errors.append(f"ControlNet 模型 '{cm}' 不在 /controlnet/model_list；可选: {', '.join(cn_list)}")

    ups = {u.get("name", "") for u in api.get("/sdapi/v1/upscalers")}
    try:
        ups |= {u.get("name", "") for u in api.get("/sdapi/v1/latent-upscale-modes")}
    except (ToolError, requests.RequestException):
        pass
    for u in sorted(needs["upscalers"]):
        if u not in ups:
            errors.append(f"hires upscaler '{u}' 不可用；可选: {', '.join(sorted(ups))}")

    samplers = {s.get("name", "") for s in api.get("/sdapi/v1/samplers")}
    for s in sorted(needs["samplers"]):
        if s not in samplers:
            errors.append(f"sampler '{s}' 不可用；可选: {', '.join(sorted(samplers))}")

    if errors:
        raise ToolError("WebUI 名称校验失败:\n  - " + "\n  - ".join(errors))
    return out


# ---------------------------------------------------------------- jobs
def character_seeds(ch: dict, count: int, cli_seeds: list[int] | None, offset: int = 0) -> list[int]:
    if cli_seeds:
        return list(cli_seeds)
    if ch.get("seeds"):
        return [int(s) for s in ch["seeds"]]
    n = int(ch.get("seedCount", count))
    base = zlib.crc32(ch["id"].encode("utf-8"))
    return [(base + i * 104729) % 4294967295 for i in range(offset, offset + n)]


def build_prompt(profile: dict, ch: dict) -> str:
    if ch.get("prompt"):
        return ch["prompt"]
    lora_cfg = ch.get("lora", profile.get("lora"))
    lora = ""
    if lora_cfg:
        lora = f"<lora:{lora_cfg['name']}:{lora_cfg.get('weight', 0.5)}>,"
    tags = ch.get("tags", "").strip()
    if tags and not tags.endswith(","):
        tags += ","
    if ch.get("extra"):
        tags += ch["extra"].strip().rstrip(",") + ","
    fill = {"subject": ch.get("subject", profile.get("defaultSubject", "1girl")), "tags": tags, "lora": lora}
    lines = [ln.format(**fill) for ln in profile["promptLines"]]
    return "\n".join(ln for ln in lines if ln.strip())


def build_negative(cfg: dict, profile: dict, ch: dict) -> str:
    """Global negative + profile negativeExtra + maleNegative (subject has 1boy) + entry negativeExtra."""
    if ch.get("negativePrompt"):
        return ch["negativePrompt"]
    neg = cfg["negativePrompt"] + profile.get("negativeExtra", "")
    subject = ch.get("subject", profile.get("defaultSubject", ""))
    if "1boy" in subject:
        neg += cfg.get("maleNegative", "")
    neg += ch.get("negativeExtra", "")
    return neg


def job_settings(cfg: dict, ch: dict) -> dict:
    profile = cfg["profiles"].get(ch.get("profile", "turnaround"))
    if profile is None:
        raise ToolError(f"{ch['id']}: profile '{ch.get('profile')}' 不在 config.json profiles")
    ov = ch.get("overrides", {})
    hires = dict(profile.get("hires", {}))
    cn = dict(profile.get("controlnet", {}) or {})
    if "pose" in ch:
        cn["pose"] = ch["pose"]
    lora_cfg = ch.get("lora", profile.get("lora"))
    s = {
        "profile": ch.get("profile", "turnaround"),
        "prompt": build_prompt(profile, ch),
        "negative": build_negative(cfg, profile, ch),
        "sampler": ov.get("sampler", profile["sampler"]),
        "scheduler": ov.get("scheduler", profile["scheduler"]),
        "steps": int(ov.get("steps", profile["steps"])),
        "cfgScale": float(ov.get("cfgScale", profile["cfgScale"])),
        "width": int(ov.get("width", profile["width"])),
        "height": int(ov.get("height", profile["height"])),
        "vae": ov.get("vae", cfg["model"]["vae"]),
        "clipSkip": int(ov.get("clipSkip", cfg["model"].get("clipSkip", 2))),
        "hires": {
            "enabled": bool(ov.get("hires", hires.get("enabled", False))),
            "scale": float(ov.get("hiresScale", hires.get("scale", 2))),
            "upscaler": ov.get("hiresUpscaler", hires.get("upscaler", "Latent")),
            "denoise": float(ov.get("denoise", hires.get("denoise", 0.6))),
            "secondPassSteps": int(ov.get("hiresSteps", hires.get("secondPassSteps", 0))),
        },
        "controlnet": cn if cn.get("enabled") else None,
        "loras": [lora_cfg["name"]] if lora_cfg and not ch.get("prompt") else [],
    }
    if ch.get("prompt") and "<lora:" in ch["prompt"]:
        import re
        s["loras"] = re.findall(r"<lora:([^:>]+)", ch["prompt"])
    return s


def pose_b64(pose: str) -> str:
    p = Path(pose)
    if not p.is_absolute():
        p = HERE / p
    if not p.exists():
        raise ToolError(f"姿势图不存在: {p}")
    return base64.b64encode(p.read_bytes()).decode("ascii")


def build_payload(s: dict, seed: int, names: dict | None) -> dict:
    dry = names is None
    names = names or {}
    ckpt = names.get("checkpoint")
    vae = names.get("vae", {}).get(s["vae"], s["vae"])
    payload = {
        "prompt": s["prompt"],
        "negative_prompt": s["negative"],
        "seed": seed,
        "steps": s["steps"],
        "cfg_scale": s["cfgScale"],
        "width": s["width"],
        "height": s["height"],
        "sampler_name": s["sampler"],
        "scheduler": s["scheduler"],
        "batch_size": 1,
        "n_iter": 1,
        "send_images": True,
        "save_images": False,
        "override_settings": {"sd_vae": vae, "CLIP_stop_at_last_layers": s["clipSkip"]},
        "override_settings_restore_afterwards": False,
    }
    if ckpt:
        payload["override_settings"]["sd_model_checkpoint"] = ckpt
    h = s["hires"]
    if h["enabled"]:
        payload.update({
            "enable_hr": True,
            "hr_scale": h["scale"],
            "hr_upscaler": h["upscaler"],
            "denoising_strength": h["denoise"],
            "hr_second_pass_steps": h["secondPassSteps"],
        })
    cn = s["controlnet"]
    if cn:
        model = names.get("controlnet", {}).get(cn["model"], cn["model"])
        payload["alwayson_scripts"] = {"controlnet": {"args": [{
            "enabled": True,
            "image": f"<base64 of {cn['pose']}>" if dry else pose_b64(cn["pose"]),
            "module": cn.get("module", "none"),
            "model": model,
            "weight": cn.get("weight", 1.0),
            "resize_mode": cn.get("resizeMode", "Crop and Resize"),
            "control_mode": cn.get("controlMode", "Balanced"),
            "processor_res": cn.get("processorRes", 512),
            "threshold_a": cn.get("thresholdA", 0.5),
            "threshold_b": cn.get("thresholdB", 0.5),
            "guidance_start": cn.get("guidanceStart", 0.0),
            "guidance_end": cn.get("guidanceEnd", 1.0),
            "pixel_perfect": cn.get("pixelPerfect", False),
            "save_detected_map": False,
        }]}}
    return payload


# ---------------------------------------------------------------- output
def check_output_root(root: Path) -> None:
    assets = (PROJECT_ROOT / "Assets").resolve()
    try:
        r = root.resolve()
    except OSError:
        r = root
    if r == assets or assets in r.parents:
        raise ToolError(f"拒绝写入 {root}：草稿不能进 Assets/，请手动挑选后再安装。")


def save_png(b64: str, path: Path, infotext: str) -> tuple[int, int]:
    img = Image.open(io.BytesIO(base64.b64decode(b64.split(",", 1)[-1])))
    meta = PngImagePlugin.PngInfo()
    meta.add_text("parameters", infotext)
    img.save(path, format="PNG", pnginfo=meta)
    return img.size


def make_contact_sheet(char_dir: Path, title: str) -> Path | None:
    pngs = sorted(p for p in char_dir.glob("*.png") if not p.name.startswith("_"))
    if not pngs:
        return None
    thumb_w = 768
    cols = 2 if len(pngs) > 1 else 1
    thumbs = []
    for p in pngs:
        im = Image.open(p).convert("RGB")
        h = round(im.height * thumb_w / im.width)
        thumbs.append((p.stem, im.resize((thumb_w, h), Image.LANCZOS)))
    cell_h = max(t.height for _, t in thumbs) + 28
    rows = (len(thumbs) + cols - 1) // cols
    sheet = Image.new("RGB", (cols * thumb_w + (cols + 1) * 8, rows * cell_h + 40 + 8), (32, 34, 40))
    d = ImageDraw.Draw(sheet)
    font = tfont = None
    for name in ("msyh.ttc", "simhei.ttf", "NotoSansCJK-Regular.ttc", "arial.ttf"):  # CJK first for nameZh
        try:
            font, tfont = ImageFont.truetype(name, 18), ImageFont.truetype(name, 22)
            break
        except OSError:
            continue
    if font is None:
        font = tfont = ImageFont.load_default()
    d.text((8, 8), title, fill=(240, 240, 240), font=tfont)
    for i, (name, t) in enumerate(thumbs):
        x = 8 + (i % cols) * (thumb_w + 8)
        y = 40 + (i // cols) * cell_h
        sheet.paste(t, (x, y))
        d.text((x + 4, y + t.height + 4), name, fill=(220, 220, 220), font=font)
    out = char_dir / "contact_sheet.jpg"
    sheet.save(out, quality=90)
    return out


def update_manifest(char_dir: Path, ch: dict, entries: list[dict]) -> None:
    path = char_dir / "manifest.json"
    data = load_json(path) if path.exists() else {"id": ch["id"], "items": []}
    data.update({k: ch.get(k) for k in ("portraitKey", "nameZh", "group", "profile", "reference") if ch.get(k)})
    by_file = {e["file"]: e for e in data.get("items", [])}
    for e in entries:
        by_file[e["file"]] = e
    data["items"] = sorted(by_file.values(), key=lambda e: e["file"])
    data["updated"] = datetime.now().isoformat(timespec="seconds")
    write_json(path, data)


# ---------------------------------------------------------------- commands
def select_characters(chars: list[dict], ids: list[str], group: str | None, all_: bool) -> list[dict]:
    by_id = {c["id"].lower(): c for c in chars}
    if ids:
        missing = [i for i in ids if i.lower() not in by_id]
        if missing:
            raise ToolError(f"characters.json 里没有: {', '.join(missing)}（用 list 查看）")
        return [by_id[i.lower()] for i in ids]
    if group:
        return [c for c in chars if c.get("group") == group]
    if all_:
        return [c for c in chars if c.get("group") != "repro"]
    raise ToolError("请给出角色 id，或 --group hero|enemy|repro，或 --all")


def cmd_list(cfg, chars, args):
    for c in chars:
        if args.group and c.get("group") != args.group:
            continue
        print(f"{c['id']:<22} {c.get('group',''):<6} {c.get('profile','turnaround'):<10} "
              f"{c.get('nameZh','')}  {c.get('tags', c.get('prompt',''))[:70].replace(chr(10),' ')}")
    return 0


def collect_needs(cfg, selected):
    needs = {"vaes": set(), "loras": set(), "cn_models": set(), "upscalers": set(), "samplers": set()}
    for ch in selected:
        s = job_settings(cfg, ch)
        needs["vaes"].add(s["vae"])
        needs["loras"].update(s["loras"])
        needs["samplers"].add(s["sampler"])
        if s["hires"]["enabled"]:
            needs["upscalers"].add(s["hires"]["upscaler"])
        if s["controlnet"]:
            needs["cn_models"].add(s["controlnet"]["model"])
    return needs


def cmd_check(cfg, chars, args):
    api = WebUi(cfg["apiBase"], cfg.get("requestTimeoutSec", 900))
    if not wait_for_api(api, args.wait):
        log(f"[check] {cfg['apiBase']} 不可达。请在绘世启动器勾选「启用 API」(--api) 后启动 WebUI。")
        return 2
    names = resolve_names(api, cfg, collect_needs(cfg, chars))
    log("[check] OK")
    log(json.dumps(names, ensure_ascii=False, indent=2))
    return 0


def cmd_gen(cfg, chars, args):
    selected = select_characters(chars, args.ids, args.group, args.all)
    count = args.seeds if args.seeds is not None else int(cfg.get("seedsPerCharacter", 4))
    out_root = Path(args.out or cfg["outputRoot"])
    check_output_root(out_root)
    api = WebUi(cfg["apiBase"], cfg.get("requestTimeoutSec", 900))

    jobs = []
    for ch in selected:
        s = job_settings(cfg, ch)
        seeds = character_seeds(ch, count, args.seed, args.seed_offset)
        for seed in seeds:
            jobs.append((ch, s, seed))
    log(f"[gen] {len(selected)} 个角色, {len(jobs)} 张 -> {out_root}")

    online = False if args.dry_run else wait_for_api(api, args.wait)
    if not online:
        if not args.dry_run:
            log(f"[gen] {cfg['apiBase']} 不可达（等待 {args.wait}s），改为 dry-run 打印 payload。"
                "请在绘世启动器开启 API 后重跑。")
        for ch, s, seed in jobs:
            p = build_payload(s, seed, None)
            print(json.dumps({"id": ch["id"], "out": str(out_root / ch["id"] / f"{ch['id']}_s{seed}.png"),
                              "payload": p}, ensure_ascii=False, indent=2))
        return 0 if args.dry_run else 3

    if cfg.get("freeComfyBeforeRun", True) and not args.no_free_comfy:
        free_comfy(cfg.get("comfyApiBase", "http://127.0.0.1:8188"))
    names = resolve_names(api, cfg, collect_needs(cfg, selected))
    log(f"[gen] checkpoint={names['checkpoint']}")
    previous = None
    if args.restore_checkpoint:
        opts = api.get("/sdapi/v1/options")
        previous = {"sd_model_checkpoint": opts.get("sd_model_checkpoint"), "sd_vae": opts.get("sd_vae")}
        log(f"[gen] 记住当前 checkpoint={previous['sd_model_checkpoint']} vae={previous['sd_vae']}，结束后切回")
    try:
        return _run_jobs(cfg, args, api, names, jobs, selected, out_root)
    finally:
        if previous and previous.get("sd_model_checkpoint"):
            restore_checkpoint(api, previous)


def restore_checkpoint(api: WebUi, previous: dict) -> None:
    try:
        api.post("/sdapi/v1/options", {k: v for k, v in previous.items() if v})
        now = api.get("/sdapi/v1/options").get("sd_model_checkpoint")
        log(f"[gen] 已切回 checkpoint={now}")
    except (ToolError, requests.RequestException) as e:
        log(f"[gen] 切回 checkpoint 失败: {e}")


def _run_jobs(cfg, args, api, names, jobs, selected, out_root) -> int:
    done_by_char: dict[str, list[dict]] = {}
    failures = 0
    for i, (ch, s, seed) in enumerate(jobs, 1):
        char_dir = out_root / ch["id"]
        char_dir.mkdir(parents=True, exist_ok=True)
        out = char_dir / f"{ch['id']}_s{seed}.png"
        if out.exists() and not args.force:
            log(f"[{i}/{len(jobs)}] {out.name} 已存在，跳过（--force 覆盖）")
            try:  # still list it in manifest/sheet (e.g. resuming after a crash)
                with Image.open(out) as im:
                    done_by_char.setdefault(ch["id"], []).append({
                        "file": out.name, "seed": seed, "size": f"{im.width}x{im.height}",
                        "created": datetime.fromtimestamp(out.stat().st_mtime).isoformat(timespec="seconds"),
                        "profile": s["profile"], "pose": (s["controlnet"] or {}).get("pose"),
                        "infotext": im.info.get("parameters", ""),
                    })
            except OSError:
                pass
            continue
        payload = build_payload(s, seed, names)
        t0 = time.time()
        res = None
        for attempt in range(args.retries + 1):
            try:
                res = api.post("/sdapi/v1/txt2img", payload)
                break
            except (ToolError, requests.RequestException) as e:
                log(f"[{i}/{len(jobs)}] {ch['id']} seed {seed} 失败（第 {attempt + 1} 次）: {e}")
                if attempt < args.retries:
                    time.sleep(15)
                    wait_for_api(api, 300)
        if res is None:
            failures += 1
            continue
        info = json.loads(res.get("info") or "{}")
        infotexts = info.get("infotexts") or [""]
        size = save_png(res["images"][0], out, infotexts[0])
        dt = time.time() - t0
        log(f"[{i}/{len(jobs)}] {out}  {size[0]}x{size[1]}  {dt:.1f}s")
        done_by_char.setdefault(ch["id"], []).append({
            "file": out.name, "seed": seed, "size": f"{size[0]}x{size[1]}",
            "created": datetime.now().isoformat(timespec="seconds"), "seconds": round(dt, 1),
            "profile": s["profile"], "pose": (s["controlnet"] or {}).get("pose"),
            "infotext": infotexts[0],
        })

    by_id = {c["id"]: c for c in selected}
    for cid, entries in done_by_char.items():
        char_dir = out_root / cid
        update_manifest(char_dir, by_id[cid], entries)
        sheet = make_contact_sheet(char_dir, f"{cid}  {by_id[cid].get('nameZh','')}  ({by_id[cid].get('profile','turnaround')})")
        log(f"[sheet] {sheet}")

    if args.unload_after:
        try:
            api.post("/sdapi/v1/unload-checkpoint", {})
            log("[gen] 已卸载 WebUI checkpoint（释放显存）")
        except (ToolError, requests.RequestException) as e:
            log(f"[gen] unload-checkpoint 失败: {e}")
    return 1 if failures else 0


def cmd_overview(cfg, chars, args):
    """One JPG grid: each character = its first N drafts side by side, labelled id + nameZh."""
    out_root = Path(args.root or cfg["outputRoot"])
    selected = select_characters(chars, args.ids, args.group, args.all)
    cells = []
    for ch in selected:
        pngs = sorted(p for p in (out_root / ch["id"]).glob("*.png"))[: args.per_char]
        if pngs:
            cells.append((ch, pngs))
    if not cells:
        raise ToolError("没有可用的草稿 PNG")
    tw = args.thumb
    th = round(tw * 640 / 1536)
    pad, label_h = 8, 30
    cell_w = args.per_char * tw + (args.per_char - 1) * 4
    cols = args.cols
    rows = (len(cells) + cols - 1) // cols
    W = cols * cell_w + (cols + 1) * pad * 2
    H = rows * (th + label_h + pad) + pad + 50
    sheet = Image.new("RGB", (W, H), (32, 34, 40))
    d = ImageDraw.Draw(sheet)
    font = tfont = None
    for name in ("msyh.ttc", "simhei.ttf", "arial.ttf"):
        try:
            font, tfont = ImageFont.truetype(name, 20), ImageFont.truetype(name, 28)
            break
        except OSError:
            continue
    font = font or ImageFont.load_default()
    tfont = tfont or font
    d.text((pad * 2, 10), args.title or f"gf-sdwebui overview ({len(cells)})", fill=(240, 240, 240), font=tfont)
    for i, (ch, pngs) in enumerate(cells):
        x = pad * 2 + (i % cols) * (cell_w + pad * 2)
        y = 50 + (i // cols) * (th + label_h + pad)
        label = f"{ch['id']}  {ch.get('nameZh', '')}  {ch.get('class', '')}{'/' + ch['faction'] if ch.get('faction') else ''}"
        d.text((x, y + 2), label, fill=(230, 230, 230), font=font)
        for j, p in enumerate(pngs):
            im = Image.open(p).convert("RGB").resize((tw, th), Image.LANCZOS)
            sheet.paste(im, (x + j * (tw + 4), y + label_h))
    out = Path(args.out)
    sheet.save(out, quality=args.quality, optimize=True)
    log(f"[overview] {out}  {W}x{H}  {out.stat().st_size / 1e6:.1f} MB  ({len(cells)} 个角色)")
    return 0


def cmd_sheet(cfg, chars, args):
    out_root = Path(args.out or cfg["outputRoot"])
    for cid in args.ids:
        ch = next((c for c in chars if c["id"] == cid), {})
        sheet = make_contact_sheet(out_root / cid, f"{cid}  {ch.get('nameZh', '')}  ({ch.get('profile', 'turnaround')})")
        log(f"[sheet] {sheet or '无 PNG: ' + str(out_root / cid)}")
    return 0


def cmd_compare(cfg, chars, args):
    """Pixel diff of a draft vs a reference (e.g. asra_repro vs Asra (56).png)."""
    a = Image.open(args.image).convert("RGB")
    b = Image.open(args.reference).convert("RGB")
    if a.size != b.size:
        log(f"[compare] 尺寸不同 {a.size} vs {b.size}，把参考图缩放到 {a.size}")
        b = b.resize(a.size, Image.LANCZOS)
    pa, pb = a.tobytes(), b.tobytes()
    n = len(pa)
    se = sum((x - y) * (x - y) for x, y in zip(pa, pb))
    mse = se / n
    import math
    psnr = float("inf") if mse == 0 else 10 * math.log10(255 * 255 / mse)
    log(f"[compare] MSE={mse:.1f}  PSNR={psnr:.2f} dB  ({'几乎一致' if psnr >= 30 else '接近' if psnr >= 22 else '不同'})")
    if args.out:
        w, h = a.size
        side = Image.new("RGB", (w, h * 2 + 8), (32, 34, 40))
        side.paste(a, (0, 0))
        side.paste(b, (0, h + 8))
        side.save(args.out, quality=90)
        log(f"[compare] 上=生成 下=参考 -> {args.out}")
    return 0


def cmd_cutout(cfg, chars, args):
    """Turnaround draft -> 500x600 transparent card portrait + preview on Tier*_Default (cardcut.py)."""
    try:
        import cardcut
    except ImportError as e:
        raise ToolError(f"cutout 依赖缺失（{e}）：.venv\\Scripts\\python -m pip install -r requirements-cutout.txt") from e
    card = cfg.get("card", {})
    out_root = Path(args.out or cfg["outputRoot"])
    bg_dir = Path(card.get("backgroundDir", "Assets/Resources/Images/Cards/Background"))
    bg_dir = bg_dir if bg_dir.is_absolute() else PROJECT_ROOT / bg_dir
    tier = args.tier or card.get("defaultTier", "TierS")
    height = args.height or card.get("figureHeight", 570)
    top = card.get("topMargin", 8) if args.top is None else args.top
    cx = card.get("centerX", 242)
    model = args.model or card.get("rembgModel", "isnet-anime")
    by_id = {c["id"]: c for c in chars}
    jobs = []
    for cid in args.ids:
        ch = by_id.get(cid)
        if ch is None:
            raise ToolError(f"未知角色 id: {cid}")
        s = job_settings(cfg, ch)
        pose = HERE / s["controlnet"]["pose"] if s["controlnet"] and s["controlnet"].get("pose") else None
        if args.sheet:
            sheets = [Path(args.sheet)]
        else:
            pngs = sorted((out_root / cid).glob(f"{cid}_s*.png"))
            if args.pick:
                sel = []
                for k in args.pick:
                    m = [q for q in pngs if q.stem == k or q.stem.endswith("_" + k) or q.name == k]
                    if not m and k.isdigit() and int(k) < len(pngs):
                        m = [pngs[int(k)]]
                    if not m:
                        raise ToolError(f"{cid}: 找不到草稿 {k}（可用: {', '.join(q.stem for q in pngs)}）")
                    sel += m
                pngs = sel
            sheets = pngs
        if not sheets:
            raise ToolError(f"{cid}: 没有草稿 PNG")
        fig = args.figure if args.figure is not None else ch.get("cardFigure", card.get("figure", "auto"))
        if fig == "auto":
            # turnaround drafts: figure order is usually back, side, FRONT, side (+close-up), but the
            # old Asra sheets have the front first -> score both candidates for a visible face
            fig = card.get("frontCandidates", [2, 0]) if pose else card.get("mechFigure", 0)
        baked = args.baked or (ch.get("group") == "enemy" and not args.no_baked)
        for sp in sheets:
            jobs.append((ch, sp, pose, fig, baked))
    for ch, sp, pose, fig, baked in jobs:
        out_dir = out_root / ch["id"] / "card"
        check_output_root(out_dir)
        cardcut.run(sp, out_dir, ch.get("portraitKey", ch["id"]), figure=fig, pose=pose, model=model,
                    bg_dir=bg_dir, tier=tier, height=height, top=top, cx=cx,
                    compare=Path(args.compare) if args.compare else None, baked=baked, log=log)
    return 0


def main(argv=None) -> int:
    ap = argparse.ArgumentParser(description="Galactic Frontier SD WebUI turnaround drafts")
    ap.add_argument("--config", default=str(DEFAULT_CONFIG))
    ap.add_argument("--characters", default=str(DEFAULT_CHARS))
    sub = ap.add_subparsers(dest="cmd", required=True)

    p = sub.add_parser("list", help="列出 characters.json")
    p.add_argument("--group", choices=["hero", "enemy", "repro"])

    p = sub.add_parser("check", help="检查 API 与模型/LoRA/ControlNet 名称")
    p.add_argument("--wait", type=float, default=0, help="API 未就绪时最多等待秒数")

    p = sub.add_parser("gen", help="生成草稿")
    p.add_argument("ids", nargs="*")
    p.add_argument("--group", choices=["hero", "enemy", "repro"])
    p.add_argument("--all", action="store_true", help="所有 hero+enemy")
    p.add_argument("--seeds", type=int, help="每个角色张数（默认 config.seedsPerCharacter）")
    p.add_argument("--seed", type=int, action="append", help="指定种子（可重复）")
    p.add_argument("--out", help="输出根目录（默认 config.outputRoot）")
    p.add_argument("--dry-run", action="store_true", help="只打印 payload")
    p.add_argument("--wait", type=float, default=0, help="API 未就绪时最多等待秒数")
    p.add_argument("--force", action="store_true", help="覆盖已存在的同名 PNG")
    p.add_argument("--no-free-comfy", action="store_true", help="不调用 ComfyUI /free")
    p.add_argument("--unload-after", action="store_true", help="结束后卸载 WebUI 模型释放显存")
    p.add_argument("--restore-checkpoint", action="store_true", help="结束后（含中断）切回运行前的 checkpoint/VAE")
    p.add_argument("--retries", type=int, default=2, help="单张失败重试次数（默认 2）")
    p.add_argument("--seed-offset", type=int, default=0,
                   help="派生种子从第 K 个开始（重抽：已有 2 张时用 --seed-offset 2 得到新种子，旧图保留）")

    p = sub.add_parser("overview", help="多角色总览 JPG（每个角色前 N 张草稿并排）")
    p.add_argument("ids", nargs="*")
    p.add_argument("--group", choices=["hero", "enemy", "repro"])
    p.add_argument("--all", action="store_true")
    p.add_argument("--out", required=True)
    p.add_argument("--root", help="草稿根目录（默认 config.outputRoot）")
    p.add_argument("--per-char", type=int, default=2)
    p.add_argument("--cols", type=int, default=3)
    p.add_argument("--thumb", type=int, default=480)
    p.add_argument("--quality", type=int, default=85)
    p.add_argument("--title")

    p = sub.add_parser("sheet", help="重建某角色的 contact_sheet.jpg")
    p.add_argument("ids", nargs="+")
    p.add_argument("--out")

    p = sub.add_parser("compare", help="草稿与参考图做像素对比（复刻校验）")
    p.add_argument("image")
    p.add_argument("reference")
    p.add_argument("--out", help="输出上下对比 jpg")

    p = sub.add_parser("cutout", help="草稿 -> 500x600 透明卡牌立绘 + Tier 背景预览（rembg 抠图）")
    p.add_argument("ids", nargs="+")
    p.add_argument("--pick", action="append", help="草稿：s<seed> / 文件名 / 序号（可重复；默认该角色全部草稿）")
    p.add_argument("--sheet", help="直接指定一张三视图 PNG（如旧的手工原图）")
    p.add_argument("--figure", type=int, help="取第几个人物（0 起；默认 auto=在 frontCandidates 中按脸部肤色挑正面）")
    p.add_argument("--tier", help="预览用的 Tier 背景（默认 config.card.defaultTier）")
    p.add_argument("--model", help="rembg 模型（默认 isnet-anime；可选 birefnet-general / u2net）")
    p.add_argument("--height", type=int, help="人物高度 px（默认 570）")
    p.add_argument("--top", type=int, help="顶部留白 px（默认 8）")
    p.add_argument("--baked", action="store_true", help="同时输出烘焙在 Tier 背景上的不透明版（敌人默认开）")
    p.add_argument("--no-baked", action="store_true")
    p.add_argument("--compare", help="与手工立绘对比（如 Assets/.../Asra_01.png，只读）")
    p.add_argument("--out", help="草稿根目录（默认 config.outputRoot）")

    args = ap.parse_args(argv)
    try:
        cfg = load_json(Path(args.config))
        chars = load_json(Path(args.characters))["characters"]
        return {"list": cmd_list, "check": cmd_check, "gen": cmd_gen, "sheet": cmd_sheet,
                "compare": cmd_compare, "overview": cmd_overview, "cutout": cmd_cutout}[args.cmd](cfg, chars, args)
    except ToolError as e:
        print(f"[error] {e}", file=sys.stderr)
        return 2


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8", errors="replace")
        sys.stderr.reconfigure(encoding="utf-8", errors="replace")
    sys.exit(main())
