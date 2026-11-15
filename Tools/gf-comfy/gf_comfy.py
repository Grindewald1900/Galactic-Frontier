#!/usr/bin/env python3
"""Galactic Frontier ComfyUI helper. Never starts Comfy Desktop; dry-runs when offline."""

from __future__ import annotations

import argparse
import json
import re
import sys
import time
import urllib.error
import urllib.parse
import urllib.request
from copy import deepcopy
from datetime import datetime, timezone
from pathlib import Path

ROOT = Path(__file__).resolve().parent
REPO = ROOT.parent.parent
CONFIG_PATH = ROOT / "config.json"


def load_config() -> dict:
    with CONFIG_PATH.open("r", encoding="utf-8") as f:
        return json.load(f)


def api_reachable(base: str, timeout: float = 1.5) -> bool:
    try:
        with urllib.request.urlopen(base.rstrip("/") + "/system_stats", timeout=timeout) as resp:
            return 200 <= resp.status < 300
    except Exception:
        return False


def free_comfy(base: str, unload_models: bool = True, free_memory: bool = True) -> None:
    body = json.dumps({"unload_models": unload_models, "free_memory": free_memory}).encode("utf-8")
    req = urllib.request.Request(
        base.rstrip("/") + "/free",
        data=body,
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=60) as resp:
        resp.read()
    print(f"posted /free unload_models={unload_models} free_memory={free_memory}")


def slug(text: str) -> str:
    s = re.sub(r"[^a-zA-Z0-9_-]+", "_", text.strip().lower()).strip("_")
    return s or "asset"


def detect_engine(template: dict) -> str:
    for node in template.values():
        if isinstance(node, dict) and node.get("class_type") == "UNETLoader":
            return "z_image"
        if isinstance(node, dict) and node.get("class_type") == "CheckpointLoaderSimple":
            return "checkpoint"
    return "checkpoint"


def model_label(template: dict, ckpt: str | None) -> str:
    for node in template.values():
        if not isinstance(node, dict):
            continue
        ctype = node.get("class_type")
        inputs = node.get("inputs") or {}
        if ctype == "UNETLoader":
            return str(inputs.get("unet_name") or "z_image_turbo")
        if ctype == "CheckpointLoaderSimple":
            return str(ckpt or inputs.get("ckpt_name") or "checkpoint")
    return ckpt or "unknown"


def fill_workflow(
    template: dict,
    prompt: str,
    negative: str,
    seed: int,
    width: int,
    height: int,
    ckpt: str | None,
) -> dict:
    wf = deepcopy(template)
    gen_w, gen_h = width, height
    # Icons generate larger then downscale; z_image / SDXL latents prefer multiples of 16/8.
    if width <= 128 and height <= 128:
        gen_w, gen_h = 512, 512
    elif width == 1920 and height == 1080:
        # Keep latent cost reasonable on 32GB hosts; final resize restores 1920×1080.
        gen_w, gen_h = 1280, 720

    for node in wf.values():
        if not isinstance(node, dict):
            continue
        ctype = node.get("class_type")
        inputs = node.setdefault("inputs", {})
        if ctype == "CLIPTextEncode":
            text = inputs.get("text", "")
            if "PROMPT_PLACEHOLDER" in str(text):
                inputs["text"] = prompt
            elif "NEGATIVE_PLACEHOLDER" in str(text):
                inputs["text"] = negative
        elif ctype == "KSampler" and "seed" in inputs:
            inputs["seed"] = int(seed)
        elif ctype in ("EmptyLatentImage", "EmptySD3LatentImage"):
            inputs["width"] = int(gen_w)
            inputs["height"] = int(gen_h)
        elif ctype == "CheckpointLoaderSimple" and ckpt:
            inputs["ckpt_name"] = ckpt
        elif ctype == "UNETLoader" and ckpt and ckpt.endswith(".safetensors"):
            # Allow --ckpt to override unet filename for z_image engine.
            if "turbo" in ckpt or "anima" in ckpt or "z_image" in ckpt:
                inputs["unet_name"] = ckpt
    return wf


def post_prompt(base: str, workflow: dict) -> str:
    body = json.dumps({"prompt": workflow}).encode("utf-8")
    req = urllib.request.Request(
        base.rstrip("/") + "/prompt",
        data=body,
        headers={"Content-Type": "application/json"},
        method="POST",
    )
    with urllib.request.urlopen(req, timeout=60) as resp:
        data = json.loads(resp.read().decode("utf-8"))
    prompt_id = data.get("prompt_id")
    if not prompt_id:
        raise RuntimeError(f"No prompt_id in response: {data}")
    return prompt_id


def wait_history(base: str, prompt_id: str, timeout_sec: float = 600.0) -> dict:
    deadline = time.time() + timeout_sec
    while time.time() < deadline:
        with urllib.request.urlopen(base.rstrip("/") + f"/history/{prompt_id}", timeout=30) as resp:
            hist = json.loads(resp.read().decode("utf-8"))
        if prompt_id in hist:
            entry = hist[prompt_id]
            status = (entry.get("status") or {}).get("status_str")
            if status == "error":
                raise RuntimeError(f"ComfyUI prompt error: {entry.get('status')}")
            if entry.get("outputs"):
                return entry
        time.sleep(1.0)
    raise TimeoutError(f"Timed out waiting for history {prompt_id}")


def download_view(base: str, image_info: dict, dest: Path) -> None:
    qs = urllib.parse.urlencode(
        {
            "filename": image_info["filename"],
            "subfolder": image_info.get("subfolder", ""),
            "type": image_info.get("type", "output"),
        }
    )
    url = base.rstrip("/") + "/view?" + qs
    with urllib.request.urlopen(url, timeout=120) as resp:
        dest.write_bytes(resp.read())


def process_image(src: Path, dest: Path, width: int, height: int, do_rembg: bool) -> None:
    from PIL import Image

    img = Image.open(src).convert("RGBA")
    if do_rembg:
        try:
            from rembg import remove

            img = remove(img)
            if not isinstance(img, Image.Image):
                img = Image.open(src).convert("RGBA")
                img = remove(img)
        except Exception as exc:  # noqa: BLE001
            print(f"[warn] rembg failed ({exc}); keeping original.", file=sys.stderr)
    if img.size != (width, height):
        img = img.resize((width, height), Image.Resampling.LANCZOS)
    dest.parent.mkdir(parents=True, exist_ok=True)
    img.save(dest)


def append_sources(sources_md: Path, entry: str) -> None:
    sources_md.parent.mkdir(parents=True, exist_ok=True)
    if not sources_md.exists():
        sources_md.write_text("# Placeholder Art Sources\n\n", encoding="utf-8")
    with sources_md.open("a", encoding="utf-8") as f:
        f.write(entry)


def resolve_workflow(cfg: dict, asset_type: str, engine: str | None) -> Path:
    types = cfg["types"]
    spec = types[asset_type]
    engines = cfg.get("engines") or {}
    chosen = engine or spec.get("defaultEngine") or cfg.get("defaultEngine") or "illustrious"
    if chosen in engines and asset_type in engines[chosen].get("workflows", {}):
        return ROOT / engines[chosen]["workflows"][asset_type]
    return ROOT / spec["workflow"]


def run_one(
    cfg: dict,
    asset_type: str,
    subject: str,
    dry_run: bool,
    force: bool,
    seed_override: int | None,
    ckpt_override: str | None,
    engine: str | None,
    out_name: str | None,
) -> int:
    types = cfg["types"]
    if asset_type not in types:
        print(f"Unknown type {asset_type}. Choose from: {', '.join(types)}", file=sys.stderr)
        return 2
    spec = types[asset_type]
    prompt = f"{spec['stylePrefix']} {subject}".strip()
    negative = spec["negative"]
    seed = int(seed_override if seed_override is not None else spec["seed"])
    width, height = int(spec["width"]), int(spec["height"])
    out_dir = REPO / cfg["outputRoot"] / asset_type
    name = out_name or f"{asset_type}_{slug(subject)}_s{seed}.png"
    out_path = out_dir / name
    workflow_path = resolve_workflow(cfg, asset_type, engine)
    template = json.loads(workflow_path.read_text(encoding="utf-8"))
    engine_used = detect_engine(template)
    ckpt = ckpt_override
    if not ckpt and engine_used == "checkpoint":
        for node in template.values():
            if isinstance(node, dict) and node.get("class_type") == "CheckpointLoaderSimple":
                ckpt = node.get("inputs", {}).get("ckpt_name")
    workflow = fill_workflow(template, prompt, negative, seed, width, height, ckpt)
    model = model_label(workflow, ckpt)

    online = api_reachable(cfg["apiBase"])
    if dry_run or (not online and not force):
        print("=== gf-comfy dry-run ===")
        print(f"api: {cfg['apiBase']} reachable={online}")
        print(f"type: {asset_type} engine={engine_used} model={model}")
        print(f"subject: {subject}")
        print(f"size: {width}x{height} seed={seed} rembg={spec.get('rembg')}")
        print(f"prompt: {prompt}")
        print(f"negative: {negative}")
        print(f"workflow: {workflow_path.relative_to(REPO)}")
        print(f"would write: {out_path.relative_to(REPO)}")
        if not online:
            print("ComfyUI offline — skipped /prompt (tooling complete).")
        return 0

    if not online:
        print("ComfyUI offline and --force set.", file=sys.stderr)
        return 1

    prompt_id = post_prompt(cfg["apiBase"], workflow)
    print(f"submitted prompt_id={prompt_id} model={model}")
    hist = wait_history(cfg["apiBase"], prompt_id)
    outputs = hist.get("outputs") or {}
    images = []
    for node_out in outputs.values():
        images.extend(node_out.get("images") or [])
    if not images:
        print("No images in history outputs.", file=sys.stderr)
        return 1

    raw = out_dir / f"_raw_{name}"
    out_dir.mkdir(parents=True, exist_ok=True)
    download_view(cfg["apiBase"], images[0], raw)
    process_image(raw, out_path, width, height, bool(spec.get("rembg")))
    raw.unlink(missing_ok=True)

    ts = datetime.now(timezone.utc).strftime("%Y-%m-%d %H:%M UTC")
    entry = (
        f"\n### Generated `{out_path.relative_to(REPO).as_posix()}` ({ts})\n"
        f"- type: `{asset_type}`\n"
        f"- engine: `{engine_used}`\n"
        f"- model: `{model}`\n"
        f"- workflow: `{workflow_path.relative_to(REPO).as_posix()}`\n"
        f"- seed: `{seed}`\n"
        f"- rembg: `{bool(spec.get('rembg'))}`\n"
        f"- prompt: {prompt}\n"
        f"- negative: {negative}\n"
    )
    append_sources(REPO / cfg["sourcesMd"], entry)
    print(f"wrote {out_path.relative_to(REPO)}")
    return 0


def rembg_paths(paths: list[Path], width: int | None, height: int | None) -> int:
    from PIL import Image
    from rembg import remove

    ok = 0
    for path in paths:
        if not path.is_file():
            print(f"[skip] missing {path}", file=sys.stderr)
            continue
        img = Image.open(path).convert("RGBA")
        out = remove(img)
        if not isinstance(out, Image.Image):
            out = remove(Image.open(path).convert("RGBA"))
        w = width or out.size[0]
        h = height or out.size[1]
        if out.size != (w, h):
            out = out.resize((w, h), Image.Resampling.LANCZOS)
        out.save(path)
        print(f"rembg {path.relative_to(REPO) if path.is_relative_to(REPO) else path}")
        ok += 1
    return 0 if ok else 1


def main() -> int:
    parser = argparse.ArgumentParser(description="GF ComfyUI art generator (dry-run if offline)")
    parser.add_argument("--type", choices=["icon", "portrait", "card-art", "background"], default=None)
    parser.add_argument("--subject", default=None, help="Subject phrase after the style prefix")
    parser.add_argument("--seed", type=int, default=None)
    parser.add_argument("--ckpt", default=None, help="Override checkpoint / unet filename")
    parser.add_argument(
        "--engine",
        choices=["illustrious", "z_image"],
        default=None,
        help="Workflow engine (default from config per type)",
    )
    parser.add_argument("--out-name", default=None, help="Override output filename")
    parser.add_argument("--dry-run", action="store_true", help="Never call ComfyUI")
    parser.add_argument("--force", action="store_true", help="Fail if ComfyUI offline instead of dry-run")
    parser.add_argument("--free", action="store_true", help="POST /free to unload models and free VRAM/RAM")
    parser.add_argument(
        "--rembg-only",
        nargs="+",
        default=None,
        help="Apply rembg (+ optional resize) to existing PNG paths, no generation",
    )
    parser.add_argument("--width", type=int, default=None, help="With --rembg-only, output width")
    parser.add_argument("--height", type=int, default=None, help="With --rembg-only, output height")
    args = parser.parse_args()
    cfg = load_config()

    if args.free:
        if not api_reachable(cfg["apiBase"]):
            print("ComfyUI offline; cannot /free.", file=sys.stderr)
            return 1
        free_comfy(cfg["apiBase"])
        return 0

    if args.rembg_only:
        paths = [Path(p) for p in args.rembg_only]
        return rembg_paths(paths, args.width, args.height)

    if not args.type or not args.subject:
        parser.error("--type and --subject are required unless --free / --rembg-only")
    return run_one(
        cfg,
        args.type,
        args.subject,
        args.dry_run,
        args.force,
        args.seed,
        args.ckpt,
        args.engine,
        args.out_name,
    )


if __name__ == "__main__":
    raise SystemExit(main())
