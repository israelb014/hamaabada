#!/usr/bin/env python3
"""Builds every texture the game uses from the CC0 downloads in _dl/ plus procedural art drawn here.
Run: PYTHONPATH=~/work/_tools/py python3 tools/make_textures.py
Outputs: Assets/Art/Tex/<name>/{albedo,normal,mask}.png|jpg, Assets/Art/Gen/*.png, Assets/Resources/UI/*.png"""
import os, sys, math, random, glob
import numpy as np
from PIL import Image, ImageDraw, ImageFont, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DL = os.path.join(ROOT, "_dl")
TEX = os.path.join(ROOT, "Assets/Art/Tex")
GEN = os.path.join(ROOT, "Assets/Art/Gen")
UI = os.path.join(ROOT, "Assets/Resources/UI")
FONT_B = os.path.join(ROOT, "Assets/Resources/Fonts/Rubik-700.ttf")
FONT_R = os.path.join(ROOT, "Assets/Resources/Fonts/Heebo-400.ttf")
for d in (TEX, GEN, UI): os.makedirs(d, exist_ok=True)
rng = random.Random(7)

def font(size, bold=True): return ImageFont.truetype(FONT_B if bold else FONT_R, size)
def heb(s): return s[::-1]  # PIL draws left-to-right; Hebrew-only strings are reversed by hand

# ---------- downloaded PBR sets ----------
def save_set(name, albedo, normal, metal, rough, ao=None, size=1024):
    d = os.path.join(TEX, name); os.makedirs(d, exist_ok=True)
    a = Image.open(albedo).convert("RGB").resize((size, size), Image.LANCZOS); a.save(os.path.join(d, "albedo.jpg"), quality=90)
    Image.open(normal).convert("RGB").resize((size, size), Image.LANCZOS).save(os.path.join(d, "normal.png"))
    r = np.asarray(Image.open(rough).convert("L").resize((size, size)), np.float32) if isinstance(rough, str) else np.full((size, size), rough * 255, np.float32)
    m = np.asarray(Image.open(metal).convert("L").resize((size, size)), np.float32) if isinstance(metal, str) else np.full((size, size), metal * 255, np.float32)
    o = np.asarray(Image.open(ao).convert("L").resize((size, size)), np.float32) if isinstance(ao, str) else np.full((size, size), 255, np.float32)
    mask = np.dstack([m, o, np.zeros_like(m), 255 - r]).astype(np.uint8)
    Image.fromarray(mask, "RGBA").save(os.path.join(d, "mask.png"))

def ph_set(name, src, size=1024):
    p = os.path.join(DL, "tex", src)
    diff = (glob.glob(p + "/diff_*.jpg") + glob.glob(p + "/*diff*"))[0]
    nor = (glob.glob(p + "/nor_*.jpg") + glob.glob(p + "/*nor*"))[0]
    arm = (glob.glob(p + "/arm_*.jpg") + glob.glob(p + "/*arm*"))[0]
    armi = Image.open(arm).convert("RGB").resize((size, size))
    ao, rough, metal = [armi.getchannel(i) for i in range(3)]
    tmp = os.path.join(DL, "_tmp"); os.makedirs(tmp, exist_ok=True)
    ao.save(tmp + "/ao.png"); rough.save(tmp + "/r.png"); metal.save(tmp + "/m.png")
    save_set(name, diff, nor, tmp + "/m.png", tmp + "/r.png", tmp + "/ao.png", size)

def acg_set(name, src, metal=0.0, size=1024):
    p = glob.glob(os.path.join(DL, "acg", src, "*"))
    f = lambda key: next((x for x in p if key in x), None)
    save_set(name, f("_Color"), f("_NormalGL"), f("_Metalness") or metal, f("_Roughness"), f("_AmbientOcclusion"), size)

def downloaded():
    ph_set("bench_wood", "wood_table_001", 2048)
    ph_set("floor_terrazzo", "terrazzo_tiles", 2048)
    ph_set("wall_plaster", "painted_plaster_wall")
    ph_set("wall_grey", "grey_plaster")
    ph_set("dark_wood", "dark_wood")
    ph_set("laminate", "laminate_floor_02")
    acg_set("brushed", "Metal009")
    acg_set("brushed2", "Metal012")
    acg_set("rubber", "Rubber004")
    acg_set("plastic", "Plastic006")
    acg_set("painted_metal", "PaintedMetal004")
    acg_set("fabric", "Fabric048")

# ---------- helpers ----------
def height_to_normal(h, strength=2.0):
    h = h.astype(np.float32)
    dx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * strength
    dy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * strength
    n = np.dstack([-dx, dy, np.ones_like(h)])
    n /= np.linalg.norm(n, axis=2, keepdims=True)
    return Image.fromarray(((n * .5 + .5) * 255).astype(np.uint8), "RGB")

def write_gen(name, albedo, height=None, metal=0.0, smooth=0.5, strength=2.0, mask=None):
    d = os.path.join(TEX, name); os.makedirs(d, exist_ok=True)
    albedo.convert("RGB").save(os.path.join(d, "albedo.png"))
    if height is not None: height_to_normal(height, strength).save(os.path.join(d, "normal.png"))
    if mask is None:
        w, h_ = albedo.size
        mask = np.dstack([np.full((h_, w), metal * 255), np.full((h_, w), 255), np.zeros((h_, w)), np.full((h_, w), smooth * 255)]).astype(np.uint8)
    Image.fromarray(mask, "RGBA").save(os.path.join(d, "mask.png"))

# ---------- PCB ----------
def pcb(name, w, h, base, silk=(235, 235, 235), seed=1, title="", sub="", chips=12, gold=True):
    r = random.Random(seed)
    S = 1
    img = Image.new("RGB", (w, h), base)
    hgt = Image.new("L", (w, h), 40)
    msk_m = Image.new("L", (w, h), 0)
    msk_s = Image.new("L", (w, h), 120)
    d, dh, dm, ds = ImageDraw.Draw(img), ImageDraw.Draw(hgt), ImageDraw.Draw(msk_m), ImageDraw.Draw(msk_s)
    trace = tuple(min(255, int(c * 1.35 + 8)) for c in base)
    # traces: orthogonal and 45-degree runs
    for _ in range(int(w * h / 700)):
        x, y = r.randrange(w), r.randrange(h)
        width = r.choice([1, 1, 2, 2, 3])
        pts = [(x, y)]
        for _ in range(r.randint(2, 5)):
            dirn = r.choice([(1, 0), (0, 1), (-1, 0), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)])
            L = r.randint(10, 90)
            x, y = x + dirn[0] * L, y + dirn[1] * L
            pts.append((x, y))
        d.line(pts, fill=trace, width=width); dh.line(pts, fill=55, width=width)
        ds.line(pts, fill=170, width=width)
        ex, ey = pts[-1]
        d.ellipse([ex - 2, ey - 2, ex + 2, ey + 2], fill=(200, 170, 90) if gold else (190, 190, 190))
        dh.ellipse([ex - 2, ey - 2, ex + 2, ey + 2], fill=60)
        dm.ellipse([ex - 2, ey - 2, ex + 2, ey + 2], fill=255)
    # vias
    for _ in range(int(w * h / 3000)):
        x, y = r.randrange(w), r.randrange(h)
        d.ellipse([x - 2, y - 2, x + 2, y + 2], fill=(150, 150, 140)); d.point((x, y), fill=(20, 20, 20))
        dm.ellipse([x - 2, y - 2, x + 2, y + 2], fill=200)
    # small SMD components
    for _ in range(int(w * h / 2600)):
        x, y = r.randrange(w), r.randrange(h)
        horiz = r.random() < .5
        cw, ch = (6, 3) if horiz else (3, 6)
        col = r.choice([(40, 30, 25), (150, 120, 80), (30, 30, 30), (120, 110, 100)])
        d.rectangle([x, y, x + cw, y + ch], fill=col); dh.rectangle([x, y, x + cw, y + ch], fill=110)
        e = (200, 200, 200)
        if horiz: d.rectangle([x, y, x + 1, y + ch], fill=e); d.rectangle([x + cw - 1, y, x + cw, y + ch], fill=e)
        else: d.rectangle([x, y, x + cw, y + 1], fill=e); d.rectangle([x, y + ch - 1, x + cw, y + ch], fill=e)
    # chip footprints (silk outlines) - real chips are geometry; these add density
    for _ in range(chips):
        cw, ch = r.randint(20, 60), r.randint(20, 60)
        x, y = r.randrange(0, w - cw), r.randrange(0, h - ch)
        d.rectangle([x, y, x + cw, y + ch], outline=silk, width=1)
        d.rectangle([x + 3, y + 3, x + cw - 3, y + ch - 3], fill=(22, 22, 24)); dh.rectangle([x + 3, y + 3, x + cw - 3, y + ch - 3], fill=150)
        ds.rectangle([x + 3, y + 3, x + cw - 3, y + ch - 3], fill=150)
        for k in range(4, cw - 4, 4):
            d.line([(x + k, y), (x + k, y + 3)], fill=(200, 200, 200)); d.line([(x + k, y + ch - 3), (x + k, y + ch)], fill=(200, 200, 200))
    # silkscreen reference designators
    f = font(max(9, w // 120), False)
    for _ in range(int(w * h / 9000)):
        x, y = r.randrange(w - 30), r.randrange(h - 12)
        d.text((x, y), r.choice("RCULQJDF") + str(r.randint(1, 299)), fill=silk, font=f)
    if title:
        d.text((w * .06, h * .78), title, fill=silk, font=font(max(14, w // 22)))
    if sub:
        d.text((w * .06, h * .78 + w // 18), sub, fill=silk, font=font(max(10, w // 50), False))
    # mounting holes
    for (x, y) in ((14, 14), (w - 14, 14), (14, h - 14), (w - 14, h - 14)):
        d.ellipse([x - 9, y - 9, x + 9, y + 9], fill=(190, 170, 110)); d.ellipse([x - 5, y - 5, x + 5, y + 5], fill=(10, 10, 10))
        dm.ellipse([x - 9, y - 9, x + 9, y + 9], fill=255)
    hgt = hgt.filter(ImageFilter.GaussianBlur(.8))
    mask = np.dstack([np.asarray(msk_m), np.full((h, w), 255), np.zeros((h, w)), np.asarray(msk_s)]).astype(np.uint8)
    write_gen(name, img, np.asarray(hgt, np.float32) / 255 * 6, mask=mask, strength=3)

def pcbs():
    pcb("pcb_mb", 1536, 1920, (24, 26, 30), seed=3, title="PROBOARD X770", sub="ATX  |  DDR5  |  PCIe 5.0", chips=26)
    pcb("pcb_mb2", 1536, 1536, (26, 34, 60), seed=4, title="MIKRO B650M", sub="mATX  |  DDR5", chips=20)
    pcb("pcb_mb3", 1536, 1920, (24, 26, 30), seed=13, title="TITAN Z590", sub="ATX  |  DDR4  |  PCIe 4.0", chips=24)
    pcb("pcb_gpu", 2048, 1024, (18, 20, 22), seed=5, chips=30)
    pcb("pcb_green", 1024, 1024, (18, 82, 46), seed=6, chips=16)
    pcb("pcb_laptop", 1536, 1024, (16, 40, 28), seed=7, title="LB-1420", chips=22)
    pcb("pcb_console", 1536, 1536, (22, 38, 70), seed=8, title="PB5-MAIN REV.C", chips=26)
    pcb("pcb_phone", 512, 1024, (24, 24, 26), seed=9, chips=10)
    pcb("pcb_ram", 1024, 256, (20, 70, 40), seed=10, chips=0)

# ---------- labels ----------
def label(name, w, h, bg, lines, metal=0.0, smooth=0.4, border=None, stripe=None):
    img = Image.new("RGB", (w, h), bg); d = ImageDraw.Draw(img)
    if stripe: d.rectangle([0, int(h * .78), w, h], fill=stripe)
    if border: d.rectangle([6, 6, w - 7, h - 7], outline=border, width=4)
    for (txt, x, y, size, col, bold) in lines:
        d.text((x * w, y * h), txt, fill=col, font=font(int(size * h), bold))
    write_gen(name, img, metal=metal, smooth=smooth)

def labels():
    W, G, T, O = (240, 240, 240), (150, 150, 155), (40, 200, 190), (255, 150, 60)
    ihs = (170, 172, 176)
    label("lbl_cpu_intol", 512, 512, ihs, [("intol", .1, .1, .18, (60, 60, 70), True), ("KORE i7-14700", .1, .38, .09, (70, 70, 80), True), ("3.40GHz  SRN3X", .1, .52, .07, (80, 80, 90), False), ("X4219A07  MALAY", .1, .64, .06, (90, 90, 95), False)], metal=1, smooth=.75)
    label("lbl_cpu_amb", 512, 512, ihs, [("AMB", .1, .1, .2, (60, 60, 70), True), ("RAIZEN 7 7800", .1, .4, .09, (70, 70, 80), True), ("100-000000910", .1, .54, .07, (80, 80, 90), False), ("DIFFUSED IN TAIWAN", .1, .66, .055, (90, 90, 95), False)], metal=1, smooth=.75)
    label("lbl_ssd_sumsang", 1024, 700, (26, 26, 30), [("SUMSANG", .08, .12, .12, W, True), ("SSD 870 EVA", .08, .3, .1, (210, 210, 210), True), ("1TB", .08, .48, .16, T, True), ("SATA III 6Gb/s", .08, .72, .06, G, False)], stripe=(40, 40, 46))
    label("lbl_ssd_westorn", 1024, 700, (30, 60, 140), [("Westorn Digit", .08, .12, .1, W, True), ("BLUE SA510", .08, .32, .1, W, True), ("500GB", .08, .5, .14, W, True)])
    label("lbl_hdd", 1024, 700, (225, 225, 225), [("Westorn Digit", .07, .08, .09, (20, 40, 110), True), ("WD BLACK  2TB", .07, .25, .09, (30, 30, 30), True), ("7200 RPM  SATA", .07, .42, .07, (60, 60, 60), False), ("DCM: HBNNNT2AB", .07, .6, .055, (90, 90, 90), False), ("|||| ||| |||| || ||||| |||", .07, .75, .08, (20, 20, 20), True)], border=(160, 160, 160))
    label("lbl_psu", 1024, 600, (28, 28, 32), [("SEASONIX", .07, .1, .13, W, True), ("FOCUS GX-750", .07, .33, .1, (220, 220, 220), True), ("750W  80+ GOLD", .07, .52, .09, O, True), ("AC INPUT 100-240V ~ 10A", .07, .72, .055, G, False)], stripe=(60, 60, 66))
    label("lbl_psu2", 1024, 600, (230, 230, 232), [("Corsiar", .07, .1, .13, (30, 30, 30), True), ("RM550e", .07, .33, .1, (40, 40, 40), True), ("550W  80+ BRONZE", .07, .52, .09, (200, 60, 30), True)], stripe=(200, 200, 205))
    label("lbl_ram_corsiar", 1024, 256, (24, 24, 26), [("CORSIAR", .05, .15, .38, W, True), ("VENJEANCE  DDR5", .45, .2, .28, (200, 200, 200), True), ("16GB 6000MHz", .45, .55, .25, O, False)])
    label("lbl_ram_kingstown", 1024, 256, (40, 40, 44), [("KINGSTOWN", .05, .15, .36, W, True), ("FURIE BEAST", .5, .2, .28, (220, 60, 60), True), ("DDR4 3200", .5, .55, .25, (200, 200, 200), False)])
    label("lbl_m2", 1024, 256, (22, 22, 24), [("SUMSANG 990 PRO", .05, .18, .3, W, True), ("NVMe M.2 2TB", .05, .58, .26, T, False)])
    label("lbl_bat_laptop", 1024, 512, (20, 20, 22), [("Li-ion BATTERY PACK", .06, .12, .1, W, True), ("11.4V  56Wh  4900mAh", .06, .32, .09, (200, 200, 200), False), ("!  DO NOT PUNCTURE", .06, .55, .08, O, True), ("MODEL LB-56A", .06, .74, .07, G, False)])
    label("lbl_bat_phone", 512, 1024, (30, 30, 34), [("Li-ion", .1, .1, .07, W, True), ("3.88V", .1, .2, .06, (200, 200, 200), False), ("4500mAh", .1, .28, .06, (200, 200, 200), False), ("17.4Wh", .1, .36, .06, T, True)])
    label("lbl_gpu_nvidra", 1024, 256, (14, 14, 16), [("NVIDRA", .06, .15, .5, (230, 230, 230), True), ("RTZ 4070", .58, .25, .4, (120, 220, 110), True)])
    label("lbl_gpu_radian", 1024, 256, (14, 14, 16), [("AMB RADIAN", .05, .2, .42, (240, 70, 60), True), ("RX 7800", .65, .25, .4, W, True)])
    label("lbl_playbox", 1024, 256, (235, 236, 240), [("PlayBox 5", .08, .15, .55, (30, 40, 70), True)])
    label("lbl_xstation", 1024, 256, (20, 22, 24), [("XSTATION", .08, .18, .5, (130, 220, 120), True)])
    label("lbl_case", 512, 128, (20, 20, 22), [("FANTEX", .1, .15, .65, (200, 200, 205), True)])
    label("lbl_galaxi", 512, 128, (20, 20, 22), [("GALAXI", .12, .12, .7, (200, 200, 205), True)])
    label("lbl_aphone", 512, 128, (230, 230, 232), [("aPhone", .12, .1, .72, (60, 60, 64), True)])

# ---------- other procedural surfaces ----------
def noise(w, h, scale, seed):
    r = np.random.RandomState(seed)
    out = np.zeros((h, w), np.float32); amp = 1
    for o in range(5):
        s = max(1, int(scale / 2 ** o))
        n = r.rand(h // s + 2, w // s + 2).astype(np.float32)
        n = np.asarray(Image.fromarray((n * 255).astype(np.uint8)).resize((w + s * 2, h + s * 2), Image.BICUBIC), np.float32)[:h, :w] / 255
        out += n * amp; amp *= .5
    return (out - out.min()) / (out.max() - out.min())

def misc():
    # perforated hex mesh (alpha cut) for case fronts and tops
    S = 512; img = Image.new("RGBA", (S, S), (20, 20, 22, 255)); d = ImageDraw.Draw(img)
    step = 32
    for j in range(-1, S // step + 2):
        for i in range(-1, S // step + 2):
            cx = i * step + (step / 2 if j % 2 else 0); cy = j * step * .87
            pts = [(cx + 12 * math.cos(math.pi / 3 * k + math.pi / 6), cy + 12 * math.sin(math.pi / 3 * k + math.pi / 6)) for k in range(6)]
            d.polygon(pts, fill=(0, 0, 0, 0))
    img.save(os.path.join(GEN, "mesh_hex.png"))
    # dust: soft grey fuzz with alpha
    S = 1024; n = noise(S, S, 24, 11); n2 = noise(S, S, 3, 12)
    a = np.clip(.35 + (n - .5) * .5 + (n2 - .5) * .9, 0, 1)
    rgb = np.dstack([np.full((S, S), 150), np.full((S, S), 140), np.full((S, S), 125)])
    Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA").save(os.path.join(GEN, "dust.png"))
    # screen crack overlay (alpha)
    S = 1024; img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    r = random.Random(3); cx, cy = S * .62, S * .35
    for k in range(22):
        ang = r.uniform(0, math.tau); x, y = cx, cy
        for s in range(r.randint(4, 14)):
            ang += r.uniform(-.5, .5); L = r.uniform(20, 90)
            nx, ny = x + math.cos(ang) * L, y + math.sin(ang) * L
            d.line([(x, y), (nx, ny)], fill=(235, 240, 245, 230), width=r.choice([1, 2, 2, 3])); x, y = nx, ny
            if r.random() < .25:
                a2 = ang + r.choice([-1, 1]) * r.uniform(.6, 1.4); bx, by = x, y
                for _ in range(r.randint(2, 5)):
                    a2 += r.uniform(-.4, .4); L2 = r.uniform(15, 50)
                    ex, ey = bx + math.cos(a2) * L2, by + math.sin(a2) * L2
                    d.line([(bx, by), (ex, ey)], fill=(230, 235, 240, 200), width=1); bx, by = ex, ey
    for k in range(6):
        rad = 25 + k * 22
        d.arc([cx - rad, cy - rad, cx + rad, cy + rad], r.uniform(0, 360), r.uniform(0, 360) + 140, fill=(230, 235, 240, 160), width=1)
    img.save(os.path.join(GEN, "crack.png"))
    # thermal paste fresh / dried
    S = 256; n = noise(S, S, 16, 21)
    yy, xx = np.mgrid[0:S, 0:S]; rr = np.hypot(xx - S / 2, yy - S / 2) / (S / 2)
    a = np.clip((1 - rr) * 3 + n - .8, 0, 1)
    fresh = np.dstack([np.full((S, S), 175) + n * 30, np.full((S, S), 178) + n * 30, np.full((S, S), 182) + n * 30, a * 255])
    Image.fromarray(fresh.astype(np.uint8), "RGBA").save(os.path.join(GEN, "paste_fresh.png"))
    dry = np.dstack([np.full((S, S), 120) + n * 60, np.full((S, S), 118) + n * 55, np.full((S, S), 110) + n * 50, np.clip(a * (n > .35), 0, 1) * 255])
    Image.fromarray(dry.astype(np.uint8), "RGBA").save(os.path.join(GEN, "paste_dry.png"))
    # burn mark decal
    S = 256; n = noise(S, S, 20, 31); rr = np.hypot(xx - S / 2, yy - S / 2) / (S / 2)
    a = np.clip((1 - rr) * 1.6 * (n * .8 + .4) - .2, 0, 1)
    Image.fromarray(np.dstack([np.full((S, S), 25), np.full((S, S), 18), np.full((S, S), 12), a * 230]).astype(np.uint8), "RGBA").save(os.path.join(GEN, "burn.png"))
    # laptop keyboard keycaps
    W, H = 1024, 384; img = Image.new("RGB", (W, H), (14, 14, 16)); d = ImageDraw.Draw(img); f = font(18)
    rows = ["`1234567890-=", "QWERTYUIOP[]\\", "ASDFGHJKL;'", "ZXCVBNM,./"]
    hebrows = ["", "/'קראטוןםפ", "שדגכעיחלךף", "זסבהנמצתץ"]
    ky = 14
    for ri, row in enumerate(rows):
        kx = 14 + ri * 18
        for ci, ch in enumerate(row):
            d.rounded_rectangle([kx, ky, kx + 62, ky + 64], 7, fill=(30, 30, 33))
            d.text((kx + 8, ky + 6), ch, fill=(225, 225, 225), font=f)
            if ri < len(hebrows) and ci < len(hebrows[ri]): d.text((kx + 38, ky + 36), hebrows[ri][ci], fill=(150, 200, 230), font=font(16, False))
            kx += 70
        ky += 72
    d.rounded_rectangle([250, ky, 750, ky + 64], 7, fill=(30, 30, 33))
    write_gen("keyboard", img, smooth=.35)
    # laptop / monitor wallpaper (teal glow on navy)
    W, H = 1024, 640; yy2, xx2 = np.mgrid[0:H, 0:W]
    g = np.exp(-(((xx2 - W * .7) / (W * .35)) ** 2 + ((yy2 - H * .3) / (H * .45)) ** 2))
    o = np.exp(-(((xx2 - W * .2) / (W * .3)) ** 2 + ((yy2 - H * .85) / (H * .35)) ** 2))
    wall = np.dstack([14 + 20 * g + 120 * o, 22 + 150 * g + 60 * o, 40 + 140 * g + 10 * o])
    Image.fromarray(np.clip(wall, 0, 255).astype(np.uint8)).save(os.path.join(GEN, "wallpaper.png"))
    # phone home screen
    W, H = 512, 1024; yy3, xx3 = np.mgrid[0:H, 0:W]
    g = np.exp(-(((xx3 - W * .5) / (W * .6)) ** 2 + ((yy3 - H * .3) / (H * .4)) ** 2))
    img = Image.fromarray(np.clip(np.dstack([20 + 40 * g, 30 + 120 * g, 60 + 150 * g]), 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
    d.text((150, 120), "10:42", fill=(255, 255, 255), font=font(80))
    cols = [(40, 200, 190), (255, 150, 60), (90, 140, 255), (240, 80, 110), (120, 220, 120), (250, 210, 70)]
    for k in range(16):
        x = 50 + (k % 4) * 110; y = 420 + (k // 4) * 120
        d.rounded_rectangle([x, y, x + 76, y + 76], 20, fill=cols[k % len(cols)])
    img.save(os.path.join(GEN, "phone_home.png"))
    # gaming pad grip texture / generic micro-noise normal
    S = 512; n = noise(S, S, 3, 41)
    write_gen("grip", Image.new("RGB", (S, S), (40, 40, 44)), n * 4, smooth=.3, strength=3)
    # fan blade hub sticker
    S = 256; img = Image.new("RGB", (S, S), (24, 24, 26)); d = ImageDraw.Draw(img)
    d.ellipse([8, 8, S - 8, S - 8], fill=(36, 36, 40)); d.text((S * .22, S * .38), "FANTEX", fill=(200, 200, 200), font=font(36))
    write_gen("fan_hub", img, smooth=.5)

# ---------- UI sprites and line icons ----------
def ui_sprites():
    def rr(name, size, rad, fill=(255, 255, 255, 255), border=0):
        S = 4; img = Image.new("RGBA", (size * S, size * S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
        if border: d.rounded_rectangle([0, 0, size * S - 1, size * S - 1], rad * S, outline=fill, width=border * S)
        else: d.rounded_rectangle([0, 0, size * S - 1, size * S - 1], rad * S, fill=fill)
        img.resize((size, size), Image.LANCZOS).save(os.path.join(UI, name + ".png"))
    rr("round16", 64, 16); rr("round32", 128, 32); rr("round16_line", 64, 16, border=2); rr("pill", 128, 64)
    S = 512; yy, xx = np.mgrid[0:S, 0:S]; r = np.hypot(xx - S / 2 + .5, yy - S / 2 + .5) / (S / 2)
    Image.fromarray(np.dstack([np.full((S, S), 255)] * 3 + [np.clip((1 - r) ** 2, 0, 1) * 255]).astype(np.uint8), "RGBA").save(os.path.join(UI, "glow.png"))
    a = np.clip((1 - r) * S / 2, 0, 1)
    Image.fromarray(np.dstack([np.full((S, S), 255)] * 3 + [a * 255]).astype(np.uint8), "RGBA").save(os.path.join(UI, "circle.png"))
    ring = np.clip((1 - r) * S / 2, 0, 1) * np.clip((r - .84) * S / 2, 0, 1)
    Image.fromarray(np.dstack([np.full((S, S), 255)] * 3 + [ring * 255]).astype(np.uint8), "RGBA").save(os.path.join(UI, "ring.png"))
    # soft shadow for cards (9-slice)
    S = 128; img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rounded_rectangle([24, 24, S - 24, S - 24], 18, fill=(0, 0, 0, 200)); img.filter(ImageFilter.GaussianBlur(10)).save(os.path.join(UI, "shadow.png"))

def icons():
    os.makedirs(os.path.join(UI, "icons"), exist_ok=True)
    S = 512; LW = 30
    def new(): img = Image.new("RGBA", (S, S), (0, 0, 0, 0)); return img, ImageDraw.Draw(img)
    def out(img, name): img.resize((128, 128), Image.LANCZOS).save(os.path.join(UI, "icons", name + ".png"))
    W = (255, 255, 255, 255)
    def L(d, pts, w=LW): d.line(pts, fill=W, width=w, joint="curve"); [d.ellipse([x - w / 2, y - w / 2, x + w / 2, y + w / 2], fill=W) for x, y in (pts[0], pts[-1])]
    def C(d, cx, cy, r, w=LW, fill=False): d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=None if fill else W, fill=W if fill else None, width=w)
    def R(d, box, rad=30, w=LW, fill=False): d.rounded_rectangle(box, rad, outline=None if fill else W, fill=W if fill else None, width=w)
    def A(d, cx, cy, r, a0, a1, w=LW): d.arc([cx - r, cy - r, cx + r, cy + r], a0, a1, fill=W, width=w)

    def wrench(d, ang=45, cx=256, cy=256, size=1.0):
        ca, sa = math.cos(math.radians(ang)), math.sin(math.radians(ang))
        p = lambda x, y: (cx + (x * ca - y * sa) * size, cy + (x * sa + y * ca) * size)
        L(d, [p(-120, 0), p(110, 0)], int(46 * size))
        A(d, *p(-150, 0), int(70 * size), ang + 40, ang + 320, int(36 * size))
    img, d = new(); wrench(d); out(img, "wrench")
    img, d = new(); wrench(d, 45); L(d, [(150, 150), (360, 360)], 34); L(d, [(380, 380), (420, 420)], 54); out(img, "tools")
    img, d = new(); R(d, [96, 170, 416, 420], 30); L(d, [(96, 250), (416, 250)]); L(d, [(256, 170), (256, 250)]); L(d, [(140, 170), (200, 100), (312, 100), (372, 170)]); out(img, "box")
    img, d = new(); R(d, [160, 60, 352, 452], 40); L(d, [(230, 400), (282, 400)]); L(d, [(230, 104), (282, 104)], 20); out(img, "phone")
    img, d = new(); L(d, [(60, 110), (130, 110), (180, 330), (400, 330), (440, 170), (150, 170)]); C(d, 200, 400, 28, fill=True); C(d, 380, 400, 28, fill=True); out(img, "cart")
    img, d = new(); L(d, [(256, 420), (256, 110)]); L(d, [(150, 210), (256, 100), (362, 210)]); L(d, [(120, 440), (392, 440)]); out(img, "upgrade")
    img, d = new(); [L(d, [(110, y), (402, y)]) for y in (150, 256, 362)]; out(img, "menu")
    img, d = new(); L(d, [(140, 140), (372, 372)]); L(d, [(372, 140), (140, 372)]); out(img, "close")
    img, d = new(); L(d, [(320, 120), (180, 256), (320, 392)]); out(img, "back")
    img, d = new(); L(d, [(190, 120), (330, 256), (190, 392)]); out(img, "next")
    img, d = new(); L(d, [(110, 270), (215, 370), (405, 150)]); out(img, "check")
    img, d = new(); pts = [(256 + 190 * math.cos(math.radians(-90 + k * 36)) * (1 if k % 2 == 0 else .45), 256 + 190 * math.sin(math.radians(-90 + k * 36)) * (1 if k % 2 == 0 else .45)) for k in range(10)]; d.polygon(pts, fill=W); out(img, "star")
    img, d = new(); d.polygon(pts, outline=W, width=24); out(img, "star_line")
    img, d = new(); A(d, 256, 276, 150, -60, 240); L(d, [(256, 90), (256, 260)]); out(img, "power")
    img, d = new(); C(d, 256, 380, 70); L(d, [(256, 310), (256, 110)], 60); L(d, [(256, 330), (256, 140)], 22); out(img, "thermo")
    img, d = new(); C(d, 256, 256, 180); C(d, 256, 256, 30, fill=True)
    for k in range(5):
        a = math.radians(k * 72); d.chord([256 - 150, 256 - 150, 256 + 150, 256 + 150], k * 72 + 10, k * 72 + 50, fill=W)
    out(img, "fan")
    img, d = new(); R(d, [140, 140, 372, 372], 24); [L(d, [(x, 80), (x, 130)], 22) or L(d, [(x, 382), (x, 432)], 22) or L(d, [(80, x), (130, x)], 22) or L(d, [(382, x), (432, x)], 22) for x in (190, 256, 322)]; out(img, "chip")
    img, d = new(); R(d, [70, 100, 442, 340], 26); L(d, [(256, 340), (256, 410)]); L(d, [(170, 420), (342, 420)]); out(img, "monitor")
    img, d = new(); R(d, [200, 150, 300, 440], 30); L(d, [(250, 150), (250, 90), (330, 90)]); L(d, [(340, 70), (440, 40)], 20); L(d, [(340, 90), (450, 100)], 20); L(d, [(340, 110), (430, 150)], 20); out(img, "air")
    img, d = new(); R(d, [120, 200, 340, 300], 30); L(d, [(340, 250), (440, 250)], 24); L(d, [(70, 250), (120, 250)]); C(d, 450, 250, 12, fill=True); out(img, "paste")
    img, d = new(); R(d, [100, 140, 330, 260], 40); L(d, [(170, 260), (150, 420)], 50); L(d, [(330, 200), (430, 200)], 40); [A(d, 460, 200, rr, -40, 40, 16) for rr in (40, 70)]; out(img, "heat")
    img, d = new(); R(d, [140, 60, 372, 452], 40); R(d, [180, 100, 332, 200], 16); C(d, 256, 320, 60); L(d, [(256, 320), (290, 290)], 18); out(img, "meter")
    img, d = new(); R(d, [80, 150, 432, 400], 40); C(d, 256, 275, 80); C(d, 256, 275, 30, fill=True); L(d, [(180, 150), (210, 100), (302, 100), (332, 150)]); out(img, "camera")
    img, d = new(); R(d, [90, 150, 422, 360], 20); R(d, [140, 200, 280, 300], 12, fill=True); L(d, [(90, 400), (422, 400)]); [L(d, [(x, 360), (x, 400)], 16) for x in range(130, 400, 40)]; out(img, "post")
    img, d = new(); L(d, [(100, 420), (300, 220)], 44); L(d, [(300, 220), (420, 100)], 16); L(d, [(60, 460), (100, 420)], 60); out(img, "solder")
    img, d = new(); L(d, [(190, 420), (150, 280), (160, 200)]); L(d, [(200, 270), (200, 110)]); L(d, [(260, 250), (260, 90)]); L(d, [(320, 260), (320, 110)]); L(d, [(380, 280), (380, 160)]); L(d, [(380, 280), (350, 420)]); L(d, [(190, 420), (350, 420)]); out(img, "hand")
    img, d = new(); A(d, 256, 256, 170, 200, 340); A(d, 256, 256, 170, 20, 160); L(d, [(420, 200), (420, 270), (350, 270)]); L(d, [(92, 312), (92, 242), (162, 242)]); out(img, "flip")
    img, d = new(); C(d, 256, 256, 180); L(d, [(256, 160), (256, 260), (330, 320)]); out(img, "clock")
    img, d = new(); R(d, [90, 110, 422, 360], 50); L(d, [(170, 360), (140, 440), (250, 360)]); out(img, "chat")
    img, d = new(); L(d, [(120, 150), (392, 150)]); R(d, [160, 150, 352, 430], 20); L(d, [(220, 100), (292, 100)]); out(img, "trash")
    img, d = new(); C(d, 256, 256, 180); C(d, 256, 256, 70); [L(d, [(256 + 180 * math.cos(math.radians(a)), 256 + 180 * math.sin(math.radians(a))), (256 + 230 * math.cos(math.radians(a)), 256 + 230 * math.sin(math.radians(a)))], 46) for a in range(0, 360, 45)]; out(img, "settings")
    img, d = new(); C(d, 256, 256, 180); L(d, [(256, 230), (256, 360)]); C(d, 256, 160, 20, fill=True); out(img, "info")
    img, d = new(); d.polygon([(170, 110), (410, 256), (170, 402)], fill=W); out(img, "play")
    img, d = new(); C(d, 256, 256, 180); d.text((175, 120), "₪", fill=W, font=font(250)); out(img, "coin")
    img, d = new(); R(d, [80, 180, 340, 380], 20); L(d, [(340, 240), (410, 240), (450, 300), (450, 380), (340, 380)]); C(d, 160, 400, 30, fill=True); C(d, 380, 400, 30, fill=True); out(img, "truck")
    img, d = new(); C(d, 230, 230, 130); L(d, [(325, 325), (430, 430)], 44); out(img, "search")
    img, d = new(); R(d, [110, 210, 402, 440], 30); A(d, 256, 210, 90, 180, 360); out(img, "lock")
    img, d = new(); L(d, [(256, 90), (256, 330)]); L(d, [(160, 240), (256, 336), (352, 240)]); L(d, [(110, 420), (402, 420)]); out(img, "download")
    img, d = new(); L(d, [(100, 400), (200, 280), (290, 340), (410, 160)]); L(d, [(330, 160), (410, 160), (410, 240)]); out(img, "chart")
    img, d = new(); L(d, [(90, 256), (422, 256)]); L(d, [(256, 90), (256, 422)]); out(img, "plus")
    img, d = new(); L(d, [(90, 256), (422, 256)]); out(img, "minus")
    img, d = new(); R(d, [90, 90, 422, 422], 40); L(d, [(170, 256), (342, 256)]); L(d, [(256, 170), (256, 342)]); out(img, "add_box")
    img, d = new(); R(d, [96, 230, 416, 420], 20); L(d, [(96, 230), (256, 120), (416, 230)]); L(d, [(220, 420), (220, 320), (292, 320), (292, 420)]); out(img, "home")
    img, d = new(); C(d, 256, 256, 70); A(d, 256, 256, 150, -50, 50); A(d, 256, 256, 150, 130, 230); A(d, 256, 256, 210, -50, 50); A(d, 256, 256, 210, 130, 230); out(img, "virus")
    img, d = new(); L(d, [(140, 380), (140, 250)], 50); L(d, [(256, 380), (256, 170)], 50); L(d, [(372, 380), (372, 110)], 50); out(img, "bench")
    img, d = new(); R(d, [80, 160, 400, 352], 30); R(d, [400, 220, 440, 292], 10, fill=True); R(d, [120, 200, 260, 312], 12, fill=True); out(img, "battery")
    img, d = new(); C(d, 256, 256, 170); L(d, [(256, 180), (256, 330)]); L(d, [(190, 260), (256, 330), (322, 260)]); out(img, "save")
    img, d = new(); L(d, [(100, 256), (400, 256)]); L(d, [(300, 150), (410, 256), (300, 362)]); out(img, "exit")
    img, d = new(); C(d, 210, 210, 130); L(d, [(300, 300), (420, 420)], 50); out(img, "zoom")
    img, d = new(); L(d, [(160, 120), (160, 400)]); L(d, [(352, 120), (352, 400)]); L(d, [(160, 200), (352, 200)]); L(d, [(160, 320), (352, 320)]); out(img, "shelf")


def extra():
    # pegboard: grey painted board with a hole grid (holes dark), height for normal map
    S = 1024; img = Image.new("RGB", (S, S), (70, 74, 80)); h = Image.new("L", (S, S), 200)
    d, dh = ImageDraw.Draw(img), ImageDraw.Draw(h)
    for y in range(32, S, 64):
        for x in range(32, S, 64):
            d.ellipse([x - 9, y - 9, x + 9, y + 9], fill=(12, 12, 14)); dh.ellipse([x - 9, y - 9, x + 9, y + 9], fill=20)
    write_gen("pegboard", img, np.asarray(h.filter(ImageFilter.GaussianBlur(2)), np.float32) / 255 * 4, smooth=.35)
    # night window: dark sky with blurred city lights
    W, H = 1024, 512; r = random.Random(5)
    yy, xx = np.mgrid[0:H, 0:W]
    sky = np.dstack([8 + 20 * (yy / H), 14 + 30 * (yy / H), 30 + 40 * (yy / H)]).astype(np.float32)
    img = Image.fromarray(np.clip(sky, 0, 255).astype(np.uint8)); d = ImageDraw.Draw(img)
    for _ in range(40):
        bx = r.randrange(0, W); bw = r.randint(40, 120); bh = r.randint(80, 300)
        d.rectangle([bx, H - bh, bx + bw, H], fill=(10, 12, 20))
        for _ in range(int(bw * bh / 600)):
            wx, wy = r.randrange(bx + 4, bx + bw - 4), r.randrange(H - bh + 4, H - 4)
            if r.random() < .4: d.rectangle([wx, wy, wx + 4, wy + 6], fill=r.choice([(255, 200, 120), (255, 230, 170), (180, 220, 255)]))
    img = img.filter(ImageFilter.GaussianBlur(2.5))
    img.save(os.path.join(GEN, "window_night.png"))



def polish():
    """Art added in 1.1.0: daytime window view, the horizontal fade behind the menu and the mouse cursors."""
    W, H = 1024, 768; img = Image.new("RGB", (W, H)); px = img.load()
    for y in range(H):
        t = y / H
        for x in range(W): px[x, y] = (int(150 + 70 * t), int(195 + 45 * t), int(240 + 10 * t))
    d = ImageDraw.Draw(img); r = random.Random(11)
    for _ in range(9):   # soft clouds
        cx, cy = r.randrange(W), r.randrange(40, 260); 
        for k in range(6): d.ellipse([cx + k * 34 - 60, cy + r.randrange(-14, 14), cx + k * 34 + 60, cy + 46], fill=(250, 251, 253))
    img = img.filter(ImageFilter.GaussianBlur(9)); d = ImageDraw.Draw(img)
    x = -20
    while x < W:   # low Ramla skyline: stone and plaster buildings, water tanks, a minaret and a tower
        w = r.randrange(70, 170); h = r.randrange(150, 330); col = r.choice([(214, 204, 186), (226, 219, 205), (198, 190, 176), (232, 226, 214)])
        d.rectangle([x, H - h, x + w, H], fill=col)
        for wy in range(H - h + 18, H - 20, 34):
            for wx in range(x + 12, x + w - 16, 28): d.rectangle([wx, wy, wx + 12, wy + 16], fill=(120, 150, 170) if r.random() < .8 else (70, 90, 110))
        if r.random() < .5: d.rectangle([x + w // 2 - 9, H - h - 16, x + w // 2 + 9, H - h], fill=(240, 240, 240))
        x += w + r.randrange(-6, 14)
    d.rectangle([700, H - 470, 722, H - 300], fill=(222, 214, 198)); d.polygon([(694, H - 470), (728, H - 470), (711, H - 520)], fill=(150, 170, 160))
    for _ in range(5):
        tx = r.randrange(W); d.ellipse([tx - 46, H - 150, tx + 46, H - 40], fill=(92, 132, 84)); d.rectangle([tx - 4, H - 60, tx + 4, H], fill=(90, 70, 50))
    img.filter(ImageFilter.GaussianBlur(1.6)).save(os.path.join(GEN, "window_day.png"))
    S4 = 4; im8 = Image.new("RGBA", (32 * S4, 32 * S4), (0, 0, 0, 0)); ImageDraw.Draw(im8).rounded_rectangle([0, 0, 32 * S4 - 1, 32 * S4 - 1], 9 * S4, fill=(255, 255, 255, 255))
    im8.resize((32, 32), Image.LANCZOS).save(os.path.join(UI, "round8.png"))
    nw, nh = 1024, 320; neon = Image.new("RGBA", (nw, nh), (0, 0, 0, 0)); nd = ImageDraw.Draw(neon)
    nf = font(210); word = heb("המעבדה"); bb = nd.textbbox((0, 0), word, font=nf)
    nd.text(((nw - (bb[2] - bb[0])) / 2 - bb[0], (nh - (bb[3] - bb[1])) / 2 - bb[1]), word, font=nf, fill=(90, 255, 235, 255))
    glow = neon.filter(ImageFilter.GaussianBlur(14)); glow = Image.alpha_composite(glow, glow)
    core = Image.new("RGBA", (nw, nh), (0, 0, 0, 0)); cdr = ImageDraw.Draw(core); cdr.text(((nw - (bb[2] - bb[0])) / 2 - bb[0], (nh - (bb[3] - bb[1])) / 2 - bb[1]), word, font=nf, fill=(225, 255, 250, 255))
    Image.alpha_composite(glow, core).save(os.path.join(GEN, "neon.png"))
    # horizontal fade (opaque on the right, clear on the left)
    S = 256; a = np.tile(np.linspace(0, 1, S) ** 1.4, (4, 1))
    Image.fromarray(np.dstack([np.full((4, S), 255)] * 3 + [a * 255]).astype(np.uint8), "RGBA").save(os.path.join(UI, "fade_h.png"))
    # cursors: the white line icons with a dark outline so they read on any background
    cd = os.path.join(UI, "cursors"); os.makedirs(cd, exist_ok=True)
    for name, icon in (("hand", "hand"), ("screw", "wrench"), ("plug", "power"), ("tool", "tools"), ("grab", "box"), ("place", "check"), ("no", "close")):
        src = Image.open(os.path.join(UI, "icons", icon + ".png")).convert("RGBA").resize((30, 30), Image.LANCZOS)
        al = src.getchannel("A")
        out = Image.new("RGBA", (36, 36), (0, 0, 0, 0))
        edge = Image.new("L", (36, 36), 0); edge.paste(al, (3, 3)); edge = edge.filter(ImageFilter.MaxFilter(5))
        dark = Image.new("RGBA", (36, 36), (10, 20, 34, 255)); out.paste(dark, (0, 0), edge)
        tint = {"place": (90, 235, 140), "no": (255, 100, 105)}.get(name, (255, 255, 255))
        col = Image.new("RGBA", (30, 30), tint + (255,)); out.paste(col, (3, 3), al)
        out.resize((32, 32), Image.LANCZOS).save(os.path.join(cd, name + ".png"))

def lived_in():
    """Posters, a price board and product boxes that make the lab look used. Parody brands only."""
    def poster(name, size, bg, draw):
        img = Image.new("RGB", size, bg); d = ImageDraw.Draw(img); draw(d, size); img.save(os.path.join(GEN, name + ".png"))
    def prices(d, sz):
        w, h = sz
        d.rectangle([0, 0, w, 150], fill=(22, 133, 124)); d.text((w - 40, 30), heb("מחירון המעבדה"), font=font(84), fill=(255, 255, 255), anchor="ra")
        rows = [("ניקוי אבק ומשחה תרמית", "180"), ("התקנת מערכת הפעלה", "100"), ("הסרת וירוסים", "120"), ("החלפת מסך לטלפון", "220"), ("החלפת סוללה", "160"), ("תיקון שקע טעינה", "150"), ("אבחון תקלה", "חינם")]
        y = 190
        for name, pr in rows:
            d.text((w - 50, y), heb(name), font=font(50, False), fill=(24, 33, 47), anchor="ra")
            d.text((50, y), ("₪" + pr) if pr.isdigit() else heb(pr), font=font(54), fill=(22, 133, 124))
            d.line([(50, y + 76), (w - 50, y + 76)], fill=(210, 206, 198), width=3); y += 96
        d.text((w / 2, h - 70), heb("המחירים לעבודה בלבד, בלי חלקים"), font=font(34, False), fill=(94, 107, 124), anchor="ma")
    poster("poster_prices", (900, 1000), (243, 241, 236), prices)
    def gpu(d, sz):
        w, h = sz
        for i in range(h): d.line([(0, i), (w, i)], fill=(12 + i // 40, 18 + i // 30, 30 + i // 14))
        d.text((w / 2, 60), "NVIDRA", font=font(120), fill=(120, 220, 110), anchor="ma")
        d.text((w / 2, 200), "GeFarce RTZ 4090", font=font(64), fill=(235, 235, 235), anchor="ma")
        d.rounded_rectangle([110, 330, w - 110, 620], 30, fill=(40, 44, 52), outline=(90, 96, 108), width=6)
        for k in range(3): d.ellipse([150 + k * 210, 370, 150 + k * 210 + 190, 560], fill=(18, 20, 24), outline=(120, 220, 110), width=8)
        d.text((w / 2, 680), heb("עכשיו במלאי"), font=font(70), fill=(255, 159, 69), anchor="ma")
    poster("poster_gpu", (900, 800), (12, 18, 30), gpu)
    def safety(d, sz):
        w, h = sz
        d.rectangle([0, 0, w, h], outline=(255, 159, 69), width=22)
        d.text((w / 2, 60), heb("לפני שנוגעים"), font=font(96), fill=(24, 33, 47), anchor="ma")
        for i, t in enumerate(["מכבים ומנתקים מהחשמל", "מנתקים את הסוללה", "ברגים למגש, לא לכיס", "משחה: טיפה, לא יותר"]):
            d.ellipse([w - 130, 230 + i * 120, w - 70, 290 + i * 120], fill=(22, 133, 124)); d.text((w - 100, 240 + i * 120), str(i + 1), font=font(40), fill=(255, 255, 255), anchor="ma")
            d.text((w - 160, 232 + i * 120), heb(t), font=font(52, False), fill=(24, 33, 47), anchor="ra")
    poster("poster_safety", (900, 760), (250, 248, 240), safety)
    def cert(title, sub, seal):
        def draw(d, sz):
            w, h = sz
            d.rectangle([12, 12, w - 12, h - 12], outline=(176, 141, 60), width=10); d.rectangle([34, 34, w - 34, h - 34], outline=(176, 141, 60), width=3)
            d.text((w / 2, 70), heb("תעודת הסמכה"), font=font(64), fill=(24, 33, 47), anchor="ma")
            d.text((w / 2, 180), heb(title), font=font(48), fill=(22, 133, 124), anchor="ma")
            d.text((w / 2, 262), heb(sub), font=font(32, False), fill=(94, 107, 124), anchor="ma")
            d.line([(140, 370), (w - 140, 370)], fill=(200, 196, 186), width=3)
            d.ellipse([w / 2 - 50, 392, w / 2 + 50, 492], fill=seal, outline=(120, 40, 34), width=4)
            d.ellipse([w / 2 - 30, 412, w / 2 + 30, 472], outline=(255, 235, 200), width=4)
        return draw
    poster("cert_tech", (700, 520), (250, 247, 238), cert("טכנאי מחשבים מוסמך", "הוענקה למעבדה ברמלה", (196, 60, 50)))
    poster("cert_phone", (700, 520), (250, 247, 238), cert("מעבדת סלולר מורשית", "תיקון מסכים, סוללות ושקעים", (40, 110, 190)))
    poster("cert_best", (700, 520), (250, 247, 238), cert("המעבדה המומלצת בשפלה", "לפי דירוג הלקוחות", (220, 160, 40)))
    def sign(text, bg, fg):
        def draw(d, sz):
            w, h = sz
            d.rounded_rectangle([8, 8, w - 8, h - 8], 26, outline=fg, width=8)
            d.text((w / 2, h / 2), heb(text), font=font(int(h * .5)), fill=fg, anchor="mm")
        return draw
    poster("sign_store", (600, 220), (40, 44, 52), sign("מחסן", (40, 44, 52), (235, 235, 235)))
    def authorized(d, sz):
        w, h = sz
        d.rounded_rectangle([8, 8, w - 8, h - 8], 24, outline=(176, 141, 60), width=10)
        d.text((w / 2, 40), heb("מעבדה מורשית"), font=font(104), fill=(24, 33, 47), anchor="ma")
        d.text((w / 2, 190), "NVIDRA  ·  AMB  ·  intol  ·  SUMSANG", font=font(44), fill=(22, 133, 124), anchor="ma")
        d.text((w / 2, 280), heb("תיקונים באחריות היצרן"), font=font(46, False), fill=(94, 107, 124), anchor="ma")
    poster("sign_authorized", (900, 420), (250, 247, 238), authorized)
    def branch(d, sz):
        w, h = sz
        for i in range(h): d.line([(0, i), (w, i)], fill=(150 + i // 8, 190 + i // 10, 225))
        d.rectangle([0, h - 110, w, h], fill=(120, 120, 124))
        d.rectangle([90, 120, w - 90, h - 110], fill=(232, 226, 214)); d.rectangle([90, 120, w - 90, 190], fill=(22, 133, 124))
        d.text((w / 2, 126), heb("המעבדה · לוד"), font=font(50), fill=(255, 255, 255), anchor="ma")
        d.rectangle([140, 230, 330, h - 110], fill=(60, 80, 100)); d.rectangle([370, 230, w - 140, 390], fill=(170, 210, 230), outline=(60, 60, 64), width=6)
    poster("photo_branch", (640, 480), (150, 190, 225), branch)
    poster("sign_reception", (1500, 500), (22, 133, 124), sign("קבלת לקוחות", (22, 133, 124), (255, 255, 255)))
    boxes = [("box_gpu", (16, 20, 26), "NVIDRA", "RTZ 4070", (120, 220, 110)), ("box_cpu", (20, 70, 160), "intol", "KORE i5", (255, 255, 255)), ("box_ram", (30, 30, 34), "CORSIAR", "DDR5 32GB", (255, 190, 60)),
             ("box_ssd", (235, 235, 238), "SUMSANG", "990 PRO 1TB", (30, 30, 34)), ("box_amb", (200, 50, 40), "AMB", "RAIZEN 7", (255, 255, 255)), ("box_psu", (250, 200, 40), "SEASONIX", "750W GOLD", (30, 30, 34))]
    for name, bg, a, b, fg in boxes:
        img = Image.new("RGB", (512, 512), bg); d = ImageDraw.Draw(img)
        d.rectangle([0, 380, 512, 512], fill=tuple(max(0, c - 22) for c in bg))
        d.text((256, 120), a, font=font(84), fill=fg, anchor="ma"); d.text((256, 250), b, font=font(52, False), fill=fg, anchor="ma")
        d.rectangle([40, 420, 200, 470], fill=fg); d.text((300, 420), "||| || ||| |", font=font(40), fill=fg)
        img.save(os.path.join(GEN, name + ".png"))

def decor():
    """Poly Haven ARM maps (AO, roughness, metal) -> Unity mask maps (metal, AO, -, smoothness); downsized to 1024."""
    import json
    jp = os.path.join(ROOT, "Assets/Art/Decor/decor.json"); idx = json.load(open(jp))
    for m, e in idx.items():
        for key in ("albedo", "normal"):
            if key in e:
                p = os.path.join(ROOT, e[key]); im = Image.open(p)
                if max(im.size) > 1024: im.convert("RGB").resize((1024, 1024), Image.LANCZOS).save(p, quality=90) if p.endswith(".jpg") else im.resize((1024, 1024), Image.LANCZOS).save(p)
        if "arm" in e:
            p = os.path.join(ROOT, e["arm"]); a = Image.open(p).convert("RGB").resize((1024, 1024))
            ao, ro, me = [np.asarray(a.getchannel(i)) for i in range(3)]
            out = os.path.join(os.path.dirname(p), os.path.basename(os.path.splitext(p)[0]).replace("_arm", "_mask") + ".png")
            Image.fromarray(np.dstack([me, ao, np.zeros_like(me), 255 - ro]).astype(np.uint8), "RGBA").save(out)
            os.remove(p); e["mask"] = os.path.relpath(out, ROOT); del e["arm"]
    json.dump(idx, open(jp, "w"), indent=1)

if __name__ == "__main__":
    which = sys.argv[1:] or ["downloaded", "pcbs", "labels", "misc", "ui_sprites", "icons", "extra", "polish", "lived_in"]
    for w in which: globals()[w](); print("done", w, flush=True)
