#!/usr/bin/env python3
"""Average screen luminance of screenshots. Usage: tools/lum.py <png or dir>... ; prints mean relative luminance (0-255, sRGB-encoded Rec.709)
and the share of very dark (<40) and blown-out (>245) pixels. Comfortable target for this game: mean 95-150, dark share < 30%."""
import sys, os, glob
import numpy as np
from PIL import Image
def stat(p):
    a = np.asarray(Image.open(p).convert("RGB"), np.float32)
    y = a[..., 0] * .2126 + a[..., 1] * .7152 + a[..., 2] * .0722
    return y.mean(), (y < 40).mean() * 100, (y > 245).mean() * 100
files = []
for x in sys.argv[1:]: files += sorted(glob.glob(os.path.join(x, "*.png"))) if os.path.isdir(x) else [x]
bad = 0
for f in files:
    m, d, b = stat(f); ok = 95 <= m <= 150 and d < 30
    bad += not ok
    print(f"{'OK ' if ok else 'BAD'} {m:6.1f} mean  {d:5.1f}% dark  {b:5.1f}% blown  {os.path.relpath(f)}")
print(f"LUM {len(files) - bad}/{len(files)} in range")
