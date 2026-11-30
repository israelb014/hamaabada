#!/usr/bin/env python3
"""Usage: DISPLAY=:N tools/xshot.py out.png ; saves the root window of an X display (via xwd) as a PNG."""
import struct, subprocess, sys
from PIL import Image
d = subprocess.run(["xwd", "-root", "-silent"], capture_output=True).stdout
h = struct.unpack(">25I", d[:100]); hs, w, hgt, bpl, ncol = h[0], h[4], h[5], h[12], h[19]
off = hs + ncol * 12
Image.frombuffer("RGBA", (w, hgt), d[off:off + bpl * hgt], "raw", "BGRA", bpl, 1).convert("RGB").save(sys.argv[1])
