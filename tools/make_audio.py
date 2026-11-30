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

# ---------------------------------------------------------------- 1.1.0: one sound per action, synthesized here
def tone(f, sec, a=.003, r=.05, shape=1.0): x = t(sec); return np.sin(2 * np.pi * f * x) * env(len(x), a, min(r, sec * .8)) * shape
def noise(sec, k=1): return lowpass(rng.standard_normal(int(sec * SR)), k)
def decay(x, rate): return x * np.exp(-np.linspace(0, rate, len(x)))
def mix(*parts):
    n = max(len(p) for p in parts); out = np.zeros(n)
    for p in parts: out[:len(p)] += p
    return out
def at(x, sec): return np.concatenate([np.zeros(int(sec * SR)), x])
def sweep(f0, f1, sec): x = t(sec); f = np.linspace(f0, f1, len(x)); return np.sin(2 * np.pi * np.cumsum(f) / SR)
def ratchet(n, gap, pitch, sec=.012):
    x = np.zeros(int((n * gap + .05) * SR))
    for i in range(n):
        p = int((.01 + i * gap) * SR); m = int(sec * SR)
        x[p:p + m] += decay(rng.standard_normal(m), 6) + np.sin(2 * np.pi * (pitch + i * 40) * np.arange(m) / SR) * np.exp(-np.linspace(0, 8, m)) * .5
    return x
save("screw", ratchet(8, .045, 2400))                      # tightening: clicks rise
save("unscrew", ratchet(8, .045, 2700)[::-1].copy())       # loosening: the same ratchet, falling
save("tick", decay(tone(3200, .03, .001, .02) + noise(.03) * .3, 5))
save("panel_off", mix(decay(noise(.28, 20), 3) * np.linspace(.2, 1, int(.28 * SR)), at(decay(tone(140, .18) + noise(.18, 6) * .5, 5), .26)))
save("panel_on", mix(decay(noise(.24, 20), 2), at(decay(tone(110, .2) + noise(.2, 4) * .7, 6), .2), at(decay(tone(1900, .04), 5) * .4, .21)))
save("lever", mix(decay(tone(1500, .05) + noise(.05, 2), 5), at(decay(tone(700, .09) + noise(.09, 3) * .6, 5), .07)))
save("peel", decay(noise(.5, 5) * (1 + np.sin(2 * np.pi * 28 * t(.5))) * np.linspace(.3, 1, int(.5 * SR)), 2))
save("clip", mix(decay(noise(.03) + tone(2600, .03), 6), at(decay(noise(.03) + tone(2100, .03), 6), .055)))
save("plug", mix(decay(noise(.05, 3), 5) * .7, at(decay(tone(900, .06) + noise(.06, 2), 6), .05)))
save("unplug", mix(decay(tone(1100, .05) + noise(.05, 2), 6), at(decay(noise(.08, 6), 4) * .5, .04)))
save("slide_out", decay(noise(.22, 10) * np.linspace(1, .3, int(.22 * SR)), 2))
save("slide_in", mix(decay(noise(.18, 10) * np.linspace(.3, 1, int(.18 * SR)), 1), at(decay(tone(1700, .04) + noise(.04), 6), .17)))
save("ram_click", mix(decay(noise(.1, 8), 3) * .5, at(decay(noise(.03) + tone(2400, .03), 6), .1), at(decay(noise(.03) + tone(2250, .03), 6), .15)))
save("cpu_seat", mix(decay(tone(1300, .05) * .6 + noise(.05, 4), 6), at(decay(tone(420, .08), 5) * .5, .03)))
save("slot_in", mix(decay(noise(.12, 6), 2), at(decay(tone(600, .09) + noise(.09, 3), 6), .11), at(decay(tone(2000, .03), 5) * .5, .14)))
save("remove_heavy", mix(decay(noise(.2, 12), 3), at(decay(tone(95, .25) + noise(.25, 10) * .5, 5), .05)))
save("install_heavy", mix(decay(tone(85, .3) + noise(.3, 8) * .7, 6), at(decay(tone(1400, .04) * .4 + noise(.04, 2) * .4, 6), .02)))
save("pick", decay(tone(660, .07) + tone(990, .07) * .5, 4))
save("flip", decay(noise(.35, 30) * np.sin(np.pi * np.linspace(0, 1, int(.35 * SR))) ** 2, 1))
save("meter", np.concatenate([tone(1760, .07), np.zeros(SR // 40), tone(2349, .11)]))
save("found", np.concatenate([tone(784, .09), tone(988, .09), tone(1319, .2, r=.15)]))
save("done", mix(decay(tone(1568, .5), 5), decay(tone(2093, .5), 6) * .5))
save("power_off", sweep(420, 90, .35) * env(int(.35 * SR), .005, .25))
save("click_dead", decay(tone(180, .08) + noise(.08, 6) * .8, 6))
save("undo", sweep(900, 420, .16) * env(int(.16 * SR), .005, .1))
save("tool", mix(decay(tone(1200, .04), 5), at(decay(tone(1800, .05), 5) * .6, .04)))
save("hover", decay(tone(2400, .02, .001, .015), 4) * .5)
sz = t(.45); save("solder", (lowpass(rng.standard_normal(len(sz)), 2) * (rng.random(len(sz)) < .25) + lowpass(rng.standard_normal(len(sz)), 30) * .5) * env(len(sz), .03, .15))
save("morning", np.concatenate([tone(523, .14), tone(659, .14), tone(784, .14), tone(1047, .4, r=.3)]))
save("achievement", np.concatenate([tone(659, .1), tone(880, .1), tone(1319, .12), mix(tone(1760, .5, r=.4), tone(2217, .5, r=.4) * .5)]))
save("wipe2", decay(noise(.3, 12) * (1 + .6 * np.sin(2 * np.pi * 9 * t(.3))), 2))
# room tone: air conditioning rumble, a faint mains hum and slow breathing of the level; 10 s, seamless
L = t(10.0)
room = lowpass(rng.standard_normal(len(L)), 60) * .9 + lowpass(rng.standard_normal(len(L)), 400) * 1.6 + np.sin(2 * np.pi * 50 * L) * .02 + np.sin(2 * np.pi * 100 * L) * .012
room *= 1 + .12 * np.sin(2 * np.pi * L / 10) + .06 * np.sin(2 * np.pi * L / 3.33)
k = SR; fade = np.linspace(0, 1, k); room[:k] = room[:k] * fade + room[-k:] * (1 - fade); room = room[:-k]
save("amb_lab", room)
print("audio 1.1 ok", len(os.listdir(OUT)))
