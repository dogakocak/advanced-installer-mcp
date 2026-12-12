"""Builds docs/images/logo.png and logo-dark.png from logo-source.png (black sketch on white, one coloured part: the arrow, cable and plug).
The sketch becomes dark ink (light theme) or light ink (dark theme) on transparency; the coloured part keeps its colours.
Needs Pillow. Run from the repo root: python docs/images/logo-src/make_logos.py docs/images/logo-src/logo-source.png docs/images logo"""
import sys
from collections import deque
from pathlib import Path

from PIL import Image


def is_accent(p):
    """The coloured part: any clearly saturated pixel (the sketch itself is grey)."""
    return max(p) - min(p) > 60 and max(p) > 120


def build(src, out, prefix):
    im = Image.open(src).convert("RGB")
    w, h = im.size
    px = im.load()
    light, dark = Image.new("RGBA", im.size), Image.new("RGBA", im.size)
    lp, dp = light.load(), dark.load()
    ink_dark = (236, 230, 218)
    for y in range(h):
        for x in range(w):
            p = px[x, y]
            if is_accent(p):
                lp[x, y] = dp[x, y] = p + (255,)
                continue
            a = 255 - min(p)
            a = 0 if a < 25 else min(255, int(a * 1.15))
            lp[x, y] = (17, 17, 17, a)
            dp[x, y] = ink_dark + (a,)

    # Regions fully enclosed by the coloured part keep their own colours in the dark logo.
    seen = set()
    for y in range(h):
        for x in range(w):
            if (x, y) in seen or is_accent(px[x, y]) or min(px[x, y]) > 200:
                continue
            comp, queue, closed = [], deque([(x, y)]), True
            seen.add((x, y))
            while queue:
                cx, cy = queue.popleft()
                comp.append((cx, cy))
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if not (0 <= nx < w and 0 <= ny < h):
                        closed = False
                        continue
                    if is_accent(px[nx, ny]) or (nx, ny) in seen:
                        continue
                    seen.add((nx, ny))
                    queue.append((nx, ny))
            if closed and len(comp) < 20000:
                for cx, cy in comp:
                    dp[cx, cy] = (17, 17, 17, 255) if 255 - min(px[cx, cy]) > 60 else px[cx, cy] + (255,)

    l, t, r, b = light.getbbox()
    box = (max(0, l - 20), max(0, t - 20), min(w, r + 20), min(h, b + 20))
    out = Path(out)
    light.crop(box).save(out / f"{prefix}.png", optimize=True)
    dark.crop(box).save(out / f"{prefix}-dark.png", optimize=True)


if __name__ == "__main__":
    build(sys.argv[1], sys.argv[2], sys.argv[3])
