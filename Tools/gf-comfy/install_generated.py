#!/usr/bin/env python3
"""Copy Generated/<type> assets into Art/Placeholder + Resources runtime paths."""

from __future__ import annotations

import argparse
import shutil
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent.parent
GEN = REPO / "Assets" / "Art" / "Placeholder" / "Generated"
ART = REPO / "Assets" / "Art" / "Placeholder"
RES_PH = REPO / "Assets" / "Resources" / "Images" / "Placeholder"
RES_CHAR = REPO / "Assets" / "Resources" / "Images" / "Cards" / "Characters"
RES_ART = REPO / "Assets" / "Resources" / "Images" / "Cards" / "Art"


def copy(src: Path, *dests: Path) -> None:
    for d in dests:
        d.parent.mkdir(parents=True, exist_ok=True)
        shutil.copy2(src, d)
        print(f"  {src.name} -> {d.relative_to(REPO)}")


def key_from_stem(stem: str, prefix: str) -> str:
    """icon_res_scrap_s44001 → res_scrap (seed is last _sNNNN)."""
    import re

    m = re.match(rf"^{re.escape(prefix)}(.+)_s\d+$", stem)
    if not m:
        raise ValueError(f"Cannot parse key from {stem} (prefix={prefix})")
    return m.group(1)


def install_icons() -> int:
    n = 0
    for src in sorted((GEN / "icon").glob("icon_*_s44*.png")):
        key = key_from_stem(src.stem, "icon_")
        copy(src, ART / f"{key}.png", RES_PH / f"{key}.png")
        n += 1
    return n


def install_portraits() -> int:
    n = 0
    for src in sorted((GEN / "portrait").glob("portrait_*_s45*.png")):
        key = key_from_stem(src.stem, "portrait_")
        copy(src, ART / f"{key}.png", RES_PH / f"{key}.png", RES_CHAR / f"{key}.png")
        n += 1
    return n


def install_card_art() -> int:
    n = 0
    for src in sorted((GEN / "card-art").glob("card-art_*_s46*.png")):
        key = key_from_stem(src.stem, "card-art_")
        # Runtime no longer reads Images/Cards/Art (hand-made Tier*_Default backgrounds are used);
        # generated plates stay under Art/Placeholder for review only.
        copy(src, ART / f"{key}.png")
        n += 1
    return n


def install_backgrounds() -> int:
    n = 0
    for src in sorted((GEN / "background").glob("background_*_s47*.png")):
        key = key_from_stem(src.stem, "background_")
        copy(src, ART / f"{key}.png", RES_PH / f"{key}.png")
        n += 1
    return n


def main() -> int:
    parser = argparse.ArgumentParser()
    parser.add_argument("--what", choices=["icons", "portraits", "card-art", "backgrounds", "all"], default="all")
    args = parser.parse_args()
    total = 0
    if args.what in ("icons", "all"):
        print("icons:")
        total += install_icons()
    if args.what in ("portraits", "all"):
        print("portraits:")
        total += install_portraits()
    if args.what in ("card-art", "all"):
        print("card-art:")
        total += install_card_art()
    if args.what in ("backgrounds", "all"):
        print("backgrounds:")
        total += install_backgrounds()
    print(f"installed {total}")
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
