#!/usr/bin/env python3
"""Usage: DISPLAY=:N tools/xclick.py <x> <y> ; moves the pointer of that X display to x,y and clicks the left button (XTest).
Used by the update test, where an old released build is driven from outside inside a nested X server (Xephyr)."""
import ctypes, sys, time
x11 = ctypes.CDLL("libX11.so.6"); xtst = ctypes.CDLL("libXtst.so.6")
x11.XOpenDisplay.restype = ctypes.c_void_p
d = ctypes.c_void_p(x11.XOpenDisplay(None))
px, py = int(sys.argv[1]), int(sys.argv[2])
xtst.XTestFakeMotionEvent(d, -1, px - 3, py - 2, 0); x11.XFlush(d); time.sleep(.4)
xtst.XTestFakeMotionEvent(d, -1, px, py, 0); x11.XFlush(d); time.sleep(.4)
xtst.XTestFakeButtonEvent(d, 1, 1, 0); x11.XFlush(d); time.sleep(.2)
xtst.XTestFakeButtonEvent(d, 1, 0, 0); x11.XFlush(d); x11.XSync(d, 0)
print("clicked", px, py)
