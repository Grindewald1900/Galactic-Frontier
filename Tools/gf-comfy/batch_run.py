#!/usr/bin/env python3
"""Batch runner for gf_comfy jobs from a JSON manifest."""

from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parent
sys.path.insert(0, str(ROOT))
import gf_comfy  # noqa: E402


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--manifest", required=True)
    parser.add_argument("--type", required=True, choices=["icon", "portrait", "card-art", "background"])
    parser.add_argument("--engine", default=None)
    parser.add_argument("--force", action="store_true")
    parser.add_argument("--dry-run", action="store_true")
    parser.add_argument("--free-every", type=int, default=8, help="Call /free every N jobs (0=never until end)")
    parser.add_argument("--free-end", action="store_true", default=True)
    parser.add_argument("--no-free-end", action="store_true")
    args = parser.parse_args()
    cfg = gf_comfy.load_config()
    jobs = json.loads(Path(args.manifest).read_text(encoding="utf-8"))
    fails = 0
    for i, job in enumerate(jobs, 1):
        subject = job["subject"]
        seed = job.get("seed")
        key = job.get("key")
        out_name = job.get("out_name")
        if not out_name and key:
            out_name = f"{args.type}_{key}_s{seed}.png" if seed else f"{args.type}_{key}.png"
        print(f"\n=== [{i}/{len(jobs)}] {key or subject} ===")
        code = gf_comfy.run_one(
            cfg,
            args.type,
            subject,
            args.dry_run,
            args.force,
            seed,
            None,
            args.engine or job.get("engine"),
            out_name,
        )
        if code != 0:
            fails += 1
            print(f"[fail] {key or subject} code={code}", file=sys.stderr)
        if args.free_every and i % args.free_every == 0 and not args.dry_run:
            if gf_comfy.api_reachable(cfg["apiBase"]):
                gf_comfy.free_comfy(cfg["apiBase"])
    if not args.no_free_end and not args.dry_run and gf_comfy.api_reachable(cfg["apiBase"]):
        gf_comfy.free_comfy(cfg["apiBase"])
    print(f"\nbatch done fails={fails}/{len(jobs)}")
    return 1 if fails else 0


if __name__ == "__main__":
    raise SystemExit(main())
