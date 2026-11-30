#!/usr/bin/env python3
"""Usage: tools/xclick.py <window title> <x fraction> <y fraction>
Clicks inside the first window whose title contains the text, at a position given as a fraction of the window size.
Used by the update test, where an old released build has to be driven from outside (it has no test hooks for the update dialog)."""
import ctypes, subprocess, sys, time
title, fx, fy = sys.argv[1], float(sys.argv[2]), float(sys.argv[3])
for line in subprocess.run(["wmctrl", "-lG"], capture_output=True, text=True).stdout.splitlines():
    p = line.split(None, 7)
    if len(p) == 8 and title in p[7]:
        x, y, w, h = map(int, p[2:6]); break
else:
    sys.exit("window not found: " + title)
x11 = ctypes.CDLL("libX11.so.6"); xtst = ctypes.CDLL("libXtst.so.6")
x11.XOpenDisplay.restype = ctypes.c_void_p
d = ctypes.c_void_p(x11.XOpenDisplay(None))
px, py = int(x + w * fx), int(y + h * fy)
xtst.XTestFakeMotionEvent(d, -1, px, py, 0); x11.XFlush(d); time.sleep(.3)
xtst.XTestFakeButtonEvent(d, 1, 1, 0); x11.XFlush(d); time.sleep(.1)
xtst.XTestFakeButtonEvent(d, 1, 0, 0); x11.XFlush(d)
print(f"clicked {px},{py} in window {w}x{h} at {x},{y}")
