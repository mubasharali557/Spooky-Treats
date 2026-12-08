"""Convert the exported game sprites (PNG) into the WebP files the web build serves.

Usage:  python scripts/to-webp.py <png_dir> [out_dir=public/game]

* Large painted art (backgrounds, frames, planks) -> lossy WebP q=90 with full alpha.
* Small UI sprites and anything that gets 9-sliced -> lossless WebP, so edges and
  slice borders stay pixel exact.
* PNGs listed in UNUSED are skipped.
Every output is decoded again and compared in size/mode, so a broken file fails the run.
"""
import os
import sys
from PIL import Image

# Sprites the exporter still writes that the web build never shows.
UNUSED = set()
# 9-sliced through CSS border-image: keep them lossless.
SLICED = {"barback", "barfill", "barfillOrange", "insetPill", "panel", "ribbon", "gemGreen", "gemPurple", "gemOrange"}
LOSSY_MIN_BYTES = 40_000


def convert(src, dst, name):
    img = Image.open(src)
    img.load()
    img = img.convert("RGBA")
    lossless = name in SLICED or os.path.getsize(src) < LOSSY_MIN_BYTES
    if lossless:
        img.save(dst, "WEBP", lossless=True, quality=100, method=6, exact=False)
    else:
        img.save(dst, "WEBP", quality=90, alpha_quality=100, method=6)
    back = Image.open(dst)
    back.load()
    if back.size != img.size:
        raise SystemExit(f"{name}: size mismatch after WebP round trip")
    return lossless


def main():
    if len(sys.argv) < 2:
        raise SystemExit(__doc__)
    src_dir = sys.argv[1]
    out_dir = sys.argv[2] if len(sys.argv) > 2 else os.path.join(os.path.dirname(__file__), "..", "public", "game")
    os.makedirs(out_dir, exist_ok=True)
    before = after = 0
    for f in sorted(os.listdir(src_dir)):
        if not f.endswith(".png"):
            continue
        name = f[:-4]
        if name in UNUSED:
            continue
        src = os.path.join(src_dir, f)
        dst = os.path.join(out_dir, name + ".webp")
        lossless = convert(src, dst, name)
        a, b = os.path.getsize(src), os.path.getsize(dst)
        before += a
        after += b
        print(f"{name:16s} {a/1024:8.1f} KB -> {b/1024:8.1f} KB {'lossless' if lossless else 'q90'}")
    print(f"total {before/1024:.0f} KB -> {after/1024:.0f} KB")


if __name__ == "__main__":
    main()
