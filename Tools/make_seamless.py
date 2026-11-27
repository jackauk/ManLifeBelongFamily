"""Make a ComfyUI background strip repeat cleanly side to side, for Art/bg_far, bg_mid, bg_forest.

Z-Image cannot paint a strip that tiles, so this does it afterwards:
  1. pure magenta (#FF00FF, the sky in the prompts) becomes transparent, with the same tolerance
     the game uses (ArtLibrary.KeyBackground);
  2. the right end of the strip is blended over its left end (alpha-correct), and the overlap
     is cut off, so the last column runs straight on into the first.
The result is a transparent PNG a little narrower than the render.

  python Tools/make_seamless.py <ComfyUI output>/ManLife/forest/bg_far_00001_.png Art/bg_far.png
  python Tools/make_seamless.py in.png out.png --band 0.15     # wider blend (default 0.12 of the width)

Needs Pillow only (ComfyUI's own Python has it).
"""
import argparse
import sys

from PIL import Image

TOLERANCE = int(0.18 * 255)   # as ArtLibrary.KeyBackground


def key_magenta(img):
    px = img.load()
    w, h = img.size
    for y in range(h):
        for x in range(w):
            r, g, b, _ = px[x, y]
            if r > 255 - TOLERANCE and g < TOLERANCE and b > 255 - TOLERANCE:
                px[x, y] = (0, 0, 0, 0)
    return img


def mix(p, q, t):
    """p over q by weight t (0: all p, 1: all q), on premultiplied colours."""
    ap, aq = p[3] / 255, q[3] / 255
    a = ap * (1 - t) + aq * t
    if a <= 0:
        return (0, 0, 0, 0)
    return tuple(round((p[i] * ap * (1 - t) + q[i] * aq * t) / a) for i in range(3)) + (round(a * 255),)


def seamless(img, band):
    w, h = img.size
    b = max(2, int(w * band))
    src = img.load()
    out = img.crop((0, 0, w - b, h))
    dst = out.load()
    for x in range(b):
        t = x / (b - 1)
        for y in range(h):
            dst[x, y] = mix(src[w - b + x, y], src[x, y], t)
    return out


def main():
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("src")
    ap.add_argument("dst")
    ap.add_argument("--band", type=float, default=0.12, help="part of the width blended (default 0.12)")
    a = ap.parse_args()
    img = key_magenta(Image.open(a.src).convert("RGBA"))
    out = seamless(img, a.band)
    out.save(a.dst)
    print(f"{a.src} {img.size[0]}x{img.size[1]} -> {a.dst} {out.size[0]}x{out.size[1]}")


if __name__ == "__main__":
    sys.exit(main())
