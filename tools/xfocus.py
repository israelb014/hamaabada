#!/usr/bin/env python3
"""Usage: DISPLAY=:N tools/xfocus.py ; gives keyboard focus to the first top-level window of a bare X display
(a nested server without a window manager), so a Unity player there does not stay paused as "in background"."""
import ctypes, re, subprocess
out = subprocess.run(["xwininfo", "-root", "-children"], capture_output=True, text=True).stdout
wid = int(re.search(r"^\s+(0x[0-9a-f]+) ", out, re.M).group(1), 16)
x = ctypes.CDLL("libX11.so.6"); x.XOpenDisplay.restype = ctypes.c_void_p
d = ctypes.c_void_p(x.XOpenDisplay(None))
x.XSetInputFocus(d, ctypes.c_ulong(wid), 1, 0); x.XFlush(d); x.XSync(d, 0)
print("focused", hex(wid))
