#!/usr/bin/env python3
"""Copies CC0 Kenney effects and the CC0 music into Assets/Resources/Audio and synthesizes the lab sounds (beeps, air, heat, screwdriver, sparks, fan hum)."""
import os, shutil, wave, numpy as np
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Assets/Resources/Audio"); os.makedirs(OUT, exist_ok=True)
K = os.path.expanduser("~/work/kfitsa-gdola-unity/_kenney")
M = os.path.join(ROOT, "_dl/music_candidates")
copy = {"click": "interface-sounds/Audio/click_002.ogg", "deny": "interface-sounds/Audio/error_004.ogg", "remove": "impact-sounds/Audio/impactPlate_light_002.ogg",
        "install": "impact-sounds/Audio/impactPlate_light_000.ogg", "panel": "impact-sounds/Audio/impactMetal_light_001.ogg", "coin": "interface-sounds/Audio/confirmation_002.ogg",
        "levelup": "interface-sounds/Audio/maximize_006.ogg", "notify": "interface-sounds/Audio/pluck_002.ogg", "open": "interface-sounds/Audio/open_002.ogg",
        "close": "interface-sounds/Audio/close_002.ogg", "select": "interface-sounds/Audio/select_002.ogg", "wipe": "interface-sounds/Audio/scratch_002.ogg"}
for n, p in copy.items(): shutil.copy(os.path.join(K, p), os.path.join(OUT, n + ".ogg"))
for n, p in {"m_lofi1": "chilllofir-loop.ogg", "m_lofi2": "lofihiphop.ogg", "m_data": "data_packet.ogg"}.items(): shutil.copy(os.path.join(M, p), os.path.join(OUT, n + ".ogg"))
SR = 44100
def save(name, x):
    x = np.clip(x / max(1e-6, np.abs(x).max()) * .85, -1, 1)
    with wave.open(os.path.join(OUT, name + ".wav"), "w") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype(np.int16).tobytes())
def env(n, a=.005, r=.05):
    e = np.ones(n); ai = int(a * SR); ri = int(r * SR)
    e[:ai] = np.linspace(0, 1, ai); e[-ri:] = np.linspace(1, 0, ri); return e
def t(sec): return np.arange(int(sec * SR)) / SR
def lowpass(x, k): return np.convolve(x, np.ones(k) / k, "same")
rng = np.random.default_rng(3)
tt = t(.13); save("beep", np.sin(2 * np.pi * 1000 * tt) * env(len(tt)))
b = t(.5); save("beep3", np.concatenate([np.sin(2 * np.pi * 900 * b) * env(len(b)), np.zeros(SR // 6)] * 3))
# boot: short POST beep then a fan spin-up
s = t(1.6); f = np.cumsum(60 + 140 * np.minimum(s / 1.2, 1)) / SR
spin = (lowpass(rng.standard_normal(len(s)), 9) * .5 + np.sin(2 * np.pi * f * 7) * .15) * np.minimum(s / .8, 1)
bp = np.zeros(len(s)); bp[:len(tt)] = np.sin(2 * np.pi * 1000 * tt) * env(len(tt)) * 1.5
save("boot", spin * env(len(s), .01, .3) + bp)
a = t(.45); save("air", lowpass(rng.standard_normal(len(a)), 3) * env(len(a), .02, .15))
h = t(.45); save("heat", lowpass(rng.standard_normal(len(h)), 14) * env(len(h), .05, .15))
# screwdriver: quick ratchet clicks with a little body
sc = t(.4); x = np.zeros(len(sc))
for i in range(8):
    p = int((.02 + i * .045) * SR); n = int(.012 * SR)
    x[p:p + n] += rng.standard_normal(n) * np.exp(-np.linspace(0, 6, n)) + np.sin(2 * np.pi * 2400 * np.arange(n) / SR) * np.exp(-np.linspace(0, 8, n)) * .5
save("screw", x)
z = t(.5); zz = rng.standard_normal(len(z)) * (rng.random(len(z)) < .08) * 3 + lowpass(rng.standard_normal(len(z)), 4)
save("zap", zz * np.exp(-z * 5))
pa = t(.35); save("paste", lowpass(rng.standard_normal(len(pa)), 40) * env(len(pa), .05, .1))
# fan hum loop (seamless: whole number of cycles)
L = t(2.0); hum = lowpass(rng.standard_normal(len(L)), 25) * .6 + np.sin(2 * np.pi * 120 * L) * .08 + np.sin(2 * np.pi * 240 * L) * .04
hum[:2000] *= np.linspace(0, 1, 2000) ** .5; hum[-2000:] *= np.linspace(1, 0, 2000) ** .5
save("amb_fan", hum)
print("audio ok", len(os.listdir(OUT)))
