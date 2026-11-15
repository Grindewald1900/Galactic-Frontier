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


def slug(text: str) -> str:
    s = re.sub(r"[^a-zA-Z0-9_-]+", "_", text.strip().lower()).strip("_")
    return s or "asset"


def fill_workflow(template: dict, prompt: str, negative: str, seed: int, width: int, height: int, ckpt: str | None) -> dict:
    wf = deepcopy(template)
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
        elif ctype == "EmptyLatentImage":
            if width <= 128 and height <= 128:
                inputs["width"] = 512
                inputs["height"] = 512
            else:
                inputs["width"] = int(width)
                inputs["height"] = int(height)
        elif ctype == "CheckpointLoaderSimple" and ckpt:
            inputs["ckpt_name"] = ckpt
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


def wait_history(base: str, prompt_id: str, timeout_sec: float = 300.0) -> dict:
    deadline = time.time() + timeout_sec
    while time.time() < deadline:
        with urllib.request.urlopen(base.rstrip("/") + f"/history/{prompt_id}", timeout=30) as resp:
            hist = json.loads(resp.read().decode("utf-8"))
        if prompt_id in hist:
            return hist[prompt_id]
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
    img = img.resize((width, height), Image.Resampling.LANCZOS)
    dest.parent.mkdir(parents=True, exist_ok=True)
    img.save(dest)


def append_sources(sources_md: Path, entry: str) -> None:
    sources_md.parent.mkdir(parents=True, exist_ok=True)
    if not sources_md.exists():
        sources_md.write_text("# Placeholder Art Sources\n\n", encoding="utf-8")
    with sources_md.open("a", encoding="utf-8") as f:
        f.write(entry)


def run_one(cfg: dict, asset_type: str, subject: str, dry_run: bool, force: bool, seed_override: int | None, ckpt_override: str | None) -> int:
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
    name = f"{asset_type}_{slug(subject)}_s{seed}.png"
    out_path = out_dir / name
    workflow_path = ROOT / spec["workflow"]
    template = json.loads(workflow_path.read_text(encoding="utf-8"))
    ckpt = ckpt_override
    if not ckpt:
        for node in template.values():
            if isinstance(node, dict) and node.get("class_type") == "CheckpointLoaderSimple":
                ckpt = node.get("inputs", {}).get("ckpt_name")
    workflow = fill_workflow(template, prompt, negative, seed, width, height, ckpt)

    online = api_reachable(cfg["apiBase"])
    if dry_run or (not online and not force):
        print("=== gf-comfy dry-run ===")
        print(f"api: {cfg['apiBase']} reachable={online}")
        print(f"type: {asset_type} model={ckpt}")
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
    print(f"submitted prompt_id={prompt_id}")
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
        f"- model: `{ckpt}`\n"
        f"- workflow: `{workflow_path.relative_to(REPO).as_posix()}`\n"
        f"- seed: `{seed}`\n"
        f"- prompt: {prompt}\n"
        f"- negative: {negative}\n"
    )
    append_sources(REPO / cfg["sourcesMd"], entry)
    print(f"wrote {out_path.relative_to(REPO)}")
    return 0


def main() -> int:
    parser = argparse.ArgumentParser(description="GF ComfyUI art generator (dry-run if offline)")
    parser.add_argument("--type", required=True, choices=["icon", "portrait", "card-art", "background"])
    parser.add_argument("--subject", required=True, help="Subject phrase after the style prefix")
    parser.add_argument("--seed", type=int, default=None)
    parser.add_argument("--ckpt", default=None, help="Override checkpoint filename")
    parser.add_argument("--dry-run", action="store_true", help="Never call ComfyUI")
    parser.add_argument("--force", action="store_true", help="Fail if ComfyUI offline instead of dry-run")
    args = parser.parse_args()
    cfg = load_config()
    return run_one(cfg, args.type, args.subject, args.dry_run, args.force, args.seed, args.ckpt)


if __name__ == "__main__":
    raise SystemExit(main())
