#!/usr/bin/env python3
# -*- coding: utf-8 -*-
"""Galactic Frontier placeholder item-icon generator (Pillow, HPND licence).

Reads an item list (JSON or CSV) and renders square PNG placeholder icons:
rarity-coloured frame, category colour + glyph, tier shape (T1 circle, T2 square,
T3 hexagon, T4 diamond, T5 star), a short 1-2 char label and tier pips.
Naming/path convention: Documentation/zh-CN/31-longterm-economy-and-equipment.md section 5.3
  Assets/Resources/Images/Placeholder/<iconKey>.png, 64x64.

Usage:
  python Tools/gf-icons/gf_icons.py                       # all items in items.json, skip existing PNGs
  python Tools/gf-icons/gf_icons.py --force               # overwrite PNGs it is allowed to write
  python Tools/gf-icons/gf_icons.py --items my.csv --only res_,bp_ --contact sheet.png
  python Tools/gf-icons/gf_icons.py --list-missing        # items whose PNG does not exist yet
Never overwrites existing PNGs unless --force; never writes protected names
(Tier*_Default*, Asra/Sernia/Magki/Ibalon/Luna art, tier_* badges, bg_*, enemy_*).
"""
import argparse, csv, json, math, os, sys
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
REPO = os.path.abspath(os.path.join(HERE, "..", ".."))
DEFAULT_OUT = os.path.join(REPO, "Assets", "Resources", "Images", "Placeholder")
SS = 4  # supersample factor

RARITY = {  # CharacterTier colours (frame)
    "E": (150, 156, 168), "D": (96, 190, 110), "C": (80, 160, 235), "B": (176, 106, 232),
    "A": (245, 160, 50), "S": (240, 80, 70), "SS": (255, 215, 90),
}
NEUTRAL_FRAME = (88, 100, 124)
CATEGORY = {  # base colour per category
    "raw": (196, 150, 84), "refined": (150, 170, 190), "component": (232, 130, 70),
    "advanced": (122, 110, 235), "relic": (240, 200, 80), "consumable": (90, 200, 160),
    "chip": (70, 190, 235), "fragment": (170, 140, 210), "equipment": (110, 140, 190),
    "blueprint": (60, 130, 220), "outfit": (225, 100, 170), "generic": (112, 120, 136),
}
PROTECTED_PREFIXES = ("tier", "asra", "sernia", "magki", "ibalon", "luna", "bg_", "enemy_", "quest_", "ui_")

FONT_CANDIDATES = [
    "C:/Windows/Fonts/msyhbd.ttc", "C:/Windows/Fonts/msyh.ttc", "C:/Windows/Fonts/simhei.ttf",
    "/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc", "/usr/share/fonts/truetype/noto/NotoSansCJK-Bold.ttc",
    "/usr/share/fonts/truetype/wqy/wqy-zenhei.ttc", "/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",
    "C:/Windows/Fonts/arialbd.ttf",
]

def find_font(user):
    for p in ([user] if user else []) + FONT_CANDIDATES:
        if p and os.path.exists(p):
            return p
    return None

def font_at(path, size):
    if path:
        try:
            return ImageFont.truetype(path, size)
        except Exception:
            pass
    return ImageFont.load_default()

def shade(c, f):
    return tuple(max(0, min(255, int(v * f))) for v in c)

def poly_points(cx, cy, r, n, rot=-90):
    return [(cx + r * math.cos(math.radians(rot + 360 * i / n)), cy + r * math.sin(math.radians(rot + 360 * i / n))) for i in range(n)]

def star_points(cx, cy, r, n=5):
    pts = []
    for i in range(n * 2):
        rr = r if i % 2 == 0 else r * 0.5
        a = math.radians(-90 + 180 * i / n)
        pts.append((cx + rr * math.cos(a), cy + rr * math.sin(a)))
    return pts

def draw_shape(d, tier, cx, cy, r, fill, outline, w):
    if tier <= 1:
        d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=fill, outline=outline, width=w)
    elif tier == 2:
        d.rounded_rectangle([cx - r * .9, cy - r * .9, cx + r * .9, cy + r * .9], radius=r * .25, fill=fill, outline=outline, width=w)
    elif tier == 3:
        d.polygon(poly_points(cx, cy, r * 1.05, 6, 0), fill=fill, outline=outline, width=w)
    elif tier == 4:
        d.polygon(poly_points(cx, cy, r * 1.15, 4), fill=fill, outline=outline, width=w)
    else:
        d.polygon(star_points(cx, cy, r * 1.2), fill=fill, outline=outline, width=w)

def draw_glyph(d, cat, x, y, s, col):
    """Tiny category glyph inside box (x,y,s,s)."""
    w = max(2, int(s * .14))
    if cat in ("equipment",):      # sword
        d.line([x + s * .2, y + s * .8, x + s * .8, y + s * .2], fill=col, width=w)
        d.line([x + s * .15, y + s * .55, x + s * .45, y + s * .85], fill=col, width=w)
    elif cat == "blueprint":       # grid sheet
        d.rectangle([x + s * .15, y + s * .15, x + s * .85, y + s * .85], outline=col, width=w)
        d.line([x + s * .5, y + s * .15, x + s * .5, y + s * .85], fill=col, width=max(1, w // 2))
        d.line([x + s * .15, y + s * .5, x + s * .85, y + s * .5], fill=col, width=max(1, w // 2))
    elif cat == "outfit":          # shirt
        d.polygon([(x + s * .1, y + s * .3), (x + s * .35, y + s * .15), (x + s * .65, y + s * .15), (x + s * .9, y + s * .3),
                   (x + s * .78, y + s * .5), (x + s * .7, y + s * .42), (x + s * .7, y + s * .88), (x + s * .3, y + s * .88),
                   (x + s * .3, y + s * .42), (x + s * .22, y + s * .5)], fill=col)
    elif cat in ("consumable", "chip"):  # plus / chip pins
        if cat == "chip":
            d.rectangle([x + s * .25, y + s * .25, x + s * .75, y + s * .75], outline=col, width=w)
            for k in (.35, .65):
                d.line([x + s * k, y + s * .1, x + s * k, y + s * .25], fill=col, width=w)
                d.line([x + s * k, y + s * .75, x + s * k, y + s * .9], fill=col, width=w)
        else:
            d.line([x + s * .5, y + s * .15, x + s * .5, y + s * .85], fill=col, width=w + 1)
            d.line([x + s * .15, y + s * .5, x + s * .85, y + s * .5], fill=col, width=w + 1)
    elif cat == "fragment":        # shard
        d.polygon([(x + s * .2, y + s * .8), (x + s * .45, y + s * .15), (x + s * .85, y + s * .6)], fill=col)
    elif cat == "relic":           # ring
        d.ellipse([x + s * .2, y + s * .2, x + s * .8, y + s * .8], outline=col, width=w)
    elif cat == "advanced":        # diamond
        d.polygon([(x + s * .5, y + s * .1), (x + s * .9, y + s * .5), (x + s * .5, y + s * .9), (x + s * .1, y + s * .5)], outline=col, width=w)
    elif cat == "component":       # gear-ish
        d.ellipse([x + s * .25, y + s * .25, x + s * .75, y + s * .75], outline=col, width=w)
        d.ellipse([x + s * .42, y + s * .42, x + s * .58, y + s * .58], fill=col)
    elif cat == "refined":         # ingot
        d.polygon([(x + s * .2, y + s * .75), (x + s * .35, y + s * .35), (x + s * .85, y + s * .35), (x + s * .75, y + s * .75)], outline=col, width=w)
    else:                          # raw: rock
        d.polygon([(x + s * .15, y + s * .75), (x + s * .3, y + s * .3), (x + s * .6, y + s * .15), (x + s * .85, y + s * .55), (x + s * .7, y + s * .85)], outline=col, width=w)

def render(item, size, font_path):
    S = size * SS
    img = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    d = ImageDraw.Draw(img)
    cat = item.get("category", "generic")
    base = CATEGORY.get(cat, CATEGORY["generic"])
    rar = (item.get("rarity") or "").upper()
    frame = RARITY.get(rar, NEUTRAL_FRAME)
    tier = int(item.get("tier", 1) or 1)
    m = S * .03
    # plate + rarity frame
    d.rounded_rectangle([m, m, S - m, S - m], radius=S * .16, fill=(24, 28, 40, 255), outline=frame + (255,), width=int(S * .06))
    # subtle top highlight
    d.rounded_rectangle([S * .1, S * .1, S * .9, S * .3], radius=S * .1, fill=shade(base, .35) + (70,))
    cx, cy = S / 2, S * .46
    draw_shape(d, tier, cx, cy, S * .30, shade(base, .95) + (255,), shade(base, .55) + (255,), int(S * .035))
    # label
    label = str(item.get("label") or item["key"][:2]).strip()[:2] or "?"
    fs = int(S * (.30 if len(label) >= 2 else .38))
    f = font_at(font_path, fs)
    try:
        d.text((cx, cy), label, font=f, fill=(255, 255, 255, 255), anchor="mm", stroke_width=max(2, int(S * .028)), stroke_fill=shade(base, .25) + (255,))
    except Exception:
        d.text((cx - fs / 2, cy - fs / 2), label, font=f, fill=(255, 255, 255, 255))
    # category glyph top-left
    gs = S * .22
    draw_glyph(d, cat, S * .12, S * .1, gs, (235, 240, 250, 235))
    # tier pips bottom
    n = max(1, min(5, tier))
    pr = S * .035
    gap = S * .095
    x0 = cx - gap * (n - 1) / 2
    py_ = S * .865
    for i in range(n):
        px = x0 + gap * i
        d.ellipse([px - pr, py_ - pr, px + pr, py_ + pr], fill=(250, 235, 160, 255), outline=(60, 50, 20, 255), width=max(1, int(S * .01)))
    return img.resize((size, size), Image.LANCZOS)

def load_items(path):
    if path.lower().endswith(".csv"):
        with open(path, encoding="utf-8-sig", newline="") as fh:
            return list(csv.DictReader(fh))
    with open(path, encoding="utf-8") as fh:
        data = json.load(fh)
    return data["items"] if isinstance(data, dict) else data

def is_protected(key):
    k = key.lower()
    return k.startswith(PROTECTED_PREFIXES) or "_default" in k

def contact_sheet(entries, out_path, font_path, cell=96, cols=10):
    cap = font_at(font_path, 10)
    rows = (len(entries) + cols - 1) // cols
    W, H = cols * (cell + 8) + 8, rows * (cell + 26) + 8
    sheet = Image.new("RGBA", (W, H), (14, 16, 24, 255))
    dd = ImageDraw.Draw(sheet)
    for i, (key, im) in enumerate(entries):
        x, y = 8 + (i % cols) * (cell + 8), 8 + (i // cols) * (cell + 26)
        sheet.paste(im.resize((cell, cell), Image.NEAREST if im.size[0] < cell else Image.LANCZOS), (x, y), im.resize((cell, cell), Image.LANCZOS))
        dd.text((x, y + cell + 3), key[:17], font=cap, fill=(200, 210, 225, 255))
    sheet.convert("RGB").save(out_path)

def main():
    ap = argparse.ArgumentParser(description="GF placeholder item icon generator")
    ap.add_argument("--items", default=os.path.join(HERE, "items.json"))
    ap.add_argument("--out", default=DEFAULT_OUT)
    ap.add_argument("--size", type=int, default=64, help="icon size in px (doc 31 s5.3: 64)")
    ap.add_argument("--force", action="store_true", help="overwrite existing PNGs (still skips protected names)")
    ap.add_argument("--only", default="", help="comma list of key prefixes to render")
    ap.add_argument("--font", default="")
    ap.add_argument("--contact", default="", help="write a contact sheet PNG of everything rendered/selected")
    ap.add_argument("--list-missing", action="store_true")
    a = ap.parse_args()
    items = load_items(a.items)
    only = tuple(x for x in a.only.split(",") if x)
    if only:
        items = [i for i in items if i["key"].startswith(only)]
    os.makedirs(a.out, exist_ok=True)
    if a.list_missing:
        miss = [i["key"] for i in items if not os.path.exists(os.path.join(a.out, i["key"] + ".png"))]
        print("\n".join(miss)); print("missing:", len(miss)); return 0
    fp = find_font(a.font)
    if not fp:
        print("warning: no CJK font found, labels may be missing (use --font)", file=sys.stderr)
    seen, written, skipped, prot, sheet = set(), 0, 0, 0, []
    for it in items:
        key = it["key"]
        if key in seen:
            print("duplicate key", key, file=sys.stderr); continue
        seen.add(key)
        im = render(it, a.size, fp)
        sheet.append((key, im))
        if is_protected(key):
            prot += 1; continue
        dst = os.path.join(a.out, key + ".png")
        if os.path.exists(dst) and not a.force:
            skipped += 1; continue
        im.save(dst); written += 1
    if a.contact:
        contact_sheet(sheet, a.contact, fp)
    print("items=%d written=%d skipped_existing=%d protected=%d out=%s" % (len(items), written, skipped, prot, a.out))
    return 0

if __name__ == "__main__":
    sys.exit(main())
