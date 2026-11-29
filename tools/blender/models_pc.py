"""Desktop PC models. Run: blender -b --python tools/blender/models_pc.py
Every part is modelled in the frame of the device it sits in (see lib.py), so slots carry position only unless noted."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

def fan120(name="fan120", size=0.12, depth=0.025, rgb=True):
    reset()
    root = empty(name)
    h = size / 2
    fr = box("frame", (depth, size, size), (0, 0, 0), "M_PlasticBlack", root, 0.004, 3)
    hole = cyl("hole", h * .96, depth * 3, (0, 0, 0), "x", "M_PlasticBlack", None, 48)
    b = fr.modifiers.new("hole", "BOOLEAN"); b.object = hole; b.operation = "DIFFERENCE"; b.solver = "EXACT"
    fr.modifiers.move(1, 0)
    hole.hide_set(True); hole.hide_render = True
    # struts on the back
    for k in range(4):
        a = math.radians(45 + k * 90)
        box(f"strut{k}", (0.002, 0.003, h * 1.25), (depth * .45, math.cos(a) * h * .6, math.sin(a) * h * .6), "M_PlasticBlack", root, 0.0005, rot=(math.degrees(a) - 90, 0, 0))
    cyl("motor", h * .32, 0.006, (depth * .42, 0, 0), "x", "M_PlasticBlack", root)
    for (y, z) in ((h - .0045, h - .0045), (-h + .0045, h - .0045), (h - .0045, -h + .0045), (-h + .0045, -h + .0045)):
        cyl(f"mhole{y}{z}", 0.0022, depth * 1.01, (0, y, z), "x", "M_Rubber", root, 12)
    rot = blades("rotor", 7, h * .32, h * .93, depth * .7, (0, 0, 0), "x", "M_FanBlade", root, 34)
    cyl("hubcap", h * .3, 0.001, (-depth * .36, 0, 0), "x", "M_FanHub", rot, 32, 0.0002)
    if rgb:
        tube("rgb_ring", h * .985, h * .955, 0.003, (-depth * .5, 0, 0), "x", "M_RGB", root)
    export(name, root)

def case_tower():
    reset()
    root = empty("case_tower")
    D, W, H, t = 0.44, 0.22, 0.47, 0.006
    shell = box("shell_bottom", (D, W, t), (0, 0, t / 2), "M_SteelBlack", root, 0.002)
    box("top", (D, W, t), (0, 0, H - t / 2), "M_SteelBlack", root, 0.002)
    box("topmesh", (D * .7, W * .7, 0.002), (0, 0, H + 0.0005), "M_Mesh", root, 0.0005)
    box("back", (t, W, H), (D / 2 - t / 2, 0, H / 2), "M_SteelBlack", root, 0.002)
    box("front", (t, W, H), (-D / 2 + t / 2, 0, H / 2), "M_SteelBlack", root, 0.002)
    box("frontmesh", (0.003, W * .86, H * .9), (-D / 2 - 0.004, 0, H / 2), "M_Mesh", root, 0.0008)
    box("frontbezel_l", (0.012, 0.014, H), (-D / 2 - 0.003, -W / 2 + 0.007, H / 2), "M_PlasticBlack", root, 0.003)
    box("frontbezel_r", (0.012, 0.014, H), (-D / 2 - 0.003, W / 2 - 0.007, H / 2), "M_PlasticBlack", root, 0.003)
    box("logo", (0.002, 0.06, 0.015), (-D / 2 - 0.0058, 0, 0.04), "M_LblCase", root, 0, uv="-x")
    box("right", (D, t, H), (0, W / 2 - t / 2, H / 2), "M_SteelBlack", root, 0.002)
    box("tray", (D * .96, 0.002, H * .96), (0, 0.087, H / 2), "M_SteelBlack", root, 0.0005)
    for z in (0.18, 0.28, 0.38):
        box(f"grommet{z}", (0.012, 0.003, 0.05), (-0.075, 0.085, z), "M_Rubber", root, 0.002)
    # PSU shroud (front half only, so the PSU stays visible and clickable)
    box("shroud_top", (0.21, 0.19, 0.003), (-0.11, -0.004, 0.11), "M_SteelBlack", root, 0.001)
    box("shroud_side", (0.21, 0.003, 0.104), (-0.11, -0.099, 0.058), "M_SteelBlack", root, 0.001)
    box("shroud_logo", (0.06, 0.001, 0.015), (-0.11, -0.1012, 0.06), "M_LblCase", root, 0, uv="-y")
    # drive rails
    for y in (-0.06, 0.05):
        box(f"rail{y}", (0.16, 0.004, 0.006), (-0.13, y, 0.018), "M_SteelBlack", root, 0.0005)
    # PCIe slot covers + IO hole frame on the back
    for k in range(7):
        box(f"pcicover{k}", (0.002, 0.11, 0.012), (D / 2 + 0.001, -0.01, 0.27 - k * 0.0203), "M_SteelBlack", root, 0.0004)
    box("iohole", (0.002, 0.044, 0.16), (D / 2 + 0.0012, 0.055, 0.37), "M_PlasticBlack", root, 0.0004)
    for (x, y) in ((-0.17, -0.08), (0.17, -0.08), (-0.17, 0.08), (0.17, 0.08)):
        cyl(f"foot{x}{y}", 0.012, 0.008, (x, y, -0.004), "z", "M_Rubber", root, 24)
    cyl("powerbtn", 0.006, 0.004, (-0.06, -0.06, H + 0.001), "z", "M_AluDark", root, 24)
    cyl("rgb_powerled", 0.0065, 0.0015, (-0.06, -0.06, H + 0.0005), "z", "M_RGB", root, 24)
    # glass side door with two thumb screws
    door = box("door_side", (D - 0.004, 0.004, H - 0.004), (0, -W / 2 - 0.002, H / 2), "M_Glass", root, 0.0015)
    for (z, n) in ((0.04, 0), (0.43, 1)):
        s = cyl(f"screw_{n}", 0.005, 0.006, (D / 2 - 0.02, -0.004, z - H / 2), "y", "M_AluDark", door, 24, 0.001)
    # slots (positions match the part origins)
    empty("slot_mb", (0.068, 0.082, 0.2975), root)
    empty("slot_psu", (0.13, -0.005, 0.006), root)
    empty("slot_hdd", (-0.13, -0.005, 0.021), root)
    empty("slot_ssd", (-0.12, -0.035, 0.1115), root)
    empty("slot_fan_f0", (-0.2, -0.005, 0.20), root)
    empty("slot_fan_f1", (-0.2, -0.005, 0.33), root)
    empty("slot_fan_r", (0.2, -0.015, 0.38), root)
    empty("conn_grommet", (-0.075, 0.08, 0.28), root)
    export("case_tower", root)
    # shell is joined separately so the door stays its own object

def motherboard(name="mb_atx", height=0.305, pcb_mat="M_PCB_MB"):
    reset()
    W = 0.244; H = height; top = H / 2
    root = empty(name)
    pcb = box("pcb", (W, 0.0016, H), (0, -0.0008, 0), pcb_mat, root, 0.0004, 1, uv="-y")
    # CPU socket at top-centre-right
    sx, sz = 0.035, top - 0.0775
    box("socket", (0.058, 0.004, 0.062), (sx, -0.0036, sz), "M_PlasticBeige", root, 0.0008)
    box("socketframe_t", (0.064, 0.0025, 0.006), (sx, -0.0055, sz + 0.03), "M_Nickel", root, 0.0006)
    box("socketframe_b", (0.064, 0.0025, 0.006), (sx, -0.0055, sz - 0.03), "M_Nickel", root, 0.0006)
    box("socketframe_l", (0.006, 0.0025, 0.06), (sx - 0.031, -0.0055, sz), "M_Nickel", root, 0.0006)
    box("socketframe_r", (0.006, 0.0025, 0.06), (sx + 0.031, -0.0055, sz), "M_Nickel", root, 0.0006)
    empty("slot_cpu", (sx, -0.0056, sz), root)
    empty("slot_cooler", (sx, -0.0096, sz), root)
    cyl("lever", 0.0012, 0.07, (sx + 0.037, -0.006, sz), "z", "M_Nickel", root, 12)
    for (dx, dz) in ((-0.037, 0.037), (0.037, 0.037), (-0.037, -0.037), (0.037, -0.037)):
        cyl(f"coolerhole{dx}{dz}", 0.0028, 0.002, (sx + dx, -0.0018, sz + dz), "y", "M_Gold", root, 16)
    # VRM heatsinks with fins and the IO cover with an RGB strip
    vrm = box("vrm_top", (0.095, 0.02, 0.024), (sx - 0.005, -0.0116, top - 0.024), "M_AluDark", root, 0.0015)
    for k in range(9):
        box(f"vrmfin{k}", (0.004, 0.004, 0.024), (sx - 0.045 + k * 0.0105, -0.0236, top - 0.024), "M_AluDark", root, 0.0006)
    box("iocover", (0.03, 0.03, 0.16), (W / 2 - 0.018, -0.0166, top - 0.085), "M_AluDark", root, 0.003)
    box("rgb_io", (0.002, 0.002, 0.13), (W / 2 - 0.034, -0.0285, top - 0.085), "M_RGB", root, 0.0005)
    box("iologo", (0.0005, 0.02, 0.1), (W / 2 - 0.0335, -0.018, top - 0.085), "M_LblCase", root, 0, uv="-x")
    for k in range(10):
        cyl(f"cap{k}", 0.0035, 0.009, (sx - 0.045 + k * 0.01, -0.0061, top - 0.045), "y", "M_Capacitor", root, 16)
    for k in range(6):
        box(f"choke{k}", (0.008, 0.006, 0.008), (sx - 0.04 + k * 0.014, -0.0046, top - 0.054), "M_Choke", root, 0.0008)
    # RAM slots
    xs = (-0.031, -0.041, -0.053, -0.063)
    for i, x in enumerate(xs):
        col = "M_PlasticGrey" if i % 2 == 0 else "M_PlasticBlack"
        box(f"dimm{i}", (0.0062, 0.0075, 0.136), (x, -0.0054, sz), col, pcb, 0.0006)
        box(f"latch{i}", (0.0066, 0.009, 0.006), (x, -0.006, sz + 0.07), "M_PlasticGrey", root, 0.0006)
        empty(f"slot_ram_{i}", (x, -0.0092, sz), root)
    # ATX 24-pin and CPU 8-pin
    box("atx24", (0.012, 0.012, 0.052), (-W / 2 + 0.01, -0.0076, sz), "M_PlasticBlack", root, 0.0008)
    empty("conn_atx", (-W / 2 + 0.01, -0.014, sz), root)
    box("eps8", (0.02, 0.01, 0.01), (-0.07, -0.0066, top - 0.008), "M_PlasticBlack", root, 0.0008)
    empty("conn_cpu", (-0.07, -0.012, top - 0.008), root)
    # chipset heatsink
    box("chipset", (0.05, 0.011, 0.05), (-0.06, -0.0071, -top + 0.07 if H > 0.25 else -top + 0.05), "M_AluDark", root, 0.0025)
    box("chipsetlogo", (0.03, 0.0005, 0.012), (-0.06, -0.0128, -top + 0.07 if H > 0.25 else -top + 0.05), "M_LblCase", root, 0, uv="-y")
    # PCIe slots
    pz = top - 0.1825
    box("pcie16", (0.089, 0.0085, 0.0075), (0.07, -0.0058, pz), "M_PlasticBlack", root, 0.0006)
    box("pcie16armor", (0.091, 0.009, 0.0035), (0.07, -0.0062, pz + 0.0035), "M_Nickel", root, 0.0004)
    empty("slot_gpu", (0.07, -0.0100, pz), root)
    if H > 0.25:
        box("pcie16b", (0.089, 0.0085, 0.0075), (0.07, -0.0058, pz - 0.081), "M_PlasticBlack", root, 0.0006)
        box("pcie1", (0.025, 0.0085, 0.0075), (0.102, -0.0058, pz - 0.041), "M_PlasticBlack", root, 0.0006)
    # M.2 slot under the GPU
    mz = pz - 0.032
    box("m2socket", (0.006, 0.005, 0.024), (0.064, -0.0041, mz), "M_PlasticBlack", root, 0.0005)
    cyl("m2standoff", 0.0022, 0.004, (-0.018, -0.0036, mz), "y", "M_Gold", root, 12)
    empty("slot_m2", (0.023, -0.0016, mz), root)
    # SATA ports
    for k in range(4):
        box(f"sata{k}", (0.008, 0.007, 0.006), (-W / 2 + 0.006, -0.0051, -0.01 - k * 0.008), "M_PlasticBlack", root, 0.0005)
    empty("conn_sata", (-W / 2 + 0.006, -0.009, -0.02), root)
    for (x, z) in ((-0.115, top - 0.006), (0.115, top - 0.006), (-0.115, -top + 0.006), (0.115, -top + 0.006), (0.035, top - 0.006), (-0.115, 0)):
        cyl(f"mbscrew{x}{z}", 0.0032, 0.002, (x, -0.0026, z), "y", "M_Nickel", root, 16)
    for k in range(3):
        box(f"fanhdr{k}", (0.008, 0.005, 0.003), (-0.02 + k * 0.05, -0.004, top - 0.004), "M_PlasticWhite", root, 0.0003)
    export(name, root)

def cpu(name, w, h, lbl):
    reset()
    root = empty(name)
    sub = box("substrate", (w, 0.0012, h), (0, -0.0006, 0), "M_PCB_Green", root, 0.0003, 1)
    box("ihs", (w * .78, 0.0028, h * .82), (0, -0.0026, 0), lbl, sub, 0.0008, 2, uv="-y")
    for k in range(6):
        box(f"smd{k}", (0.0012, 0.0006, 0.0025), (-w * .45 + (k % 2) * w * .9, -0.0015, -h * .3 + (k // 2) * h * .3), "M_Choke", root, 0.0001)
    box("triangle", (0.002, 0.0003, 0.002), (-w * .44, -0.0013, h * .42), "M_Gold", root, 0)
    export(name, root)

def cooler_tower():
    reset()
    root = empty("cooler_tower")
    base = box("base", (0.04, 0.006, 0.04), (0, -0.003, 0), "M_Copper", root, 0.0008)
    box("bracket", (0.09, 0.003, 0.012), (0, -0.0075, 0), "M_Nickel", root, 0.0008)
    for (x, z) in ((-0.012, -0.006), (-0.004, 0.006), (0.004, -0.006), (0.012, 0.006)):
        cyl(f"pipe{x}{z}", 0.003, 0.135, (x, -0.075, z), "y", "M_Copper", root, 16, 0.0)
        cyl(f"pipetip{x}{z}", 0.0032, 0.003, (x, -0.1435, z), "y", "M_Nickel", root, 16)
    for k in range(46):
        z = -0.0585 + k * 0.0026
        box(f"fin{k}", (0.05, 0.12, 0.0004), (0, -0.09, z), "M_Aluminium", root, 0)
    box("topcap", (0.054, 0.124, 0.004), (0, -0.09, 0.0615), "M_AluDark", root, 0.0012)
    box("toplogo", (0.04, 0.03, 0.0005), (0, -0.12, 0.0637), "M_LblCase", root, 0, uv="z")
    # fan on the front (-X) face
    fx = -0.0395
    fr = box("fanframe", (0.025, 0.12, 0.12), (fx, -0.09, 0), "M_PlasticBlack", root, 0.004, 3)
    hole = cyl("hole", 0.0575, 0.08, (fx, -0.09, 0), "x", "M_PlasticBlack", None, 48)
    b = fr.modifiers.new("hole", "BOOLEAN"); b.object = hole; b.operation = "DIFFERENCE"; b.solver = "EXACT"; fr.modifiers.move(1, 0)
    hole.hide_set(True)
    rot = blades("rotor", 7, 0.019, 0.055, 0.018, (fx, -0.09, 0), "x", "M_FanBlade", root, 34)
    cyl("hubcap", 0.018, 0.001, (-0.009, 0, 0), "x", "M_FanHub", rot, 32, 0.0002)
    tube("rgb_ring", 0.0592, 0.0572, 0.003, (fx - 0.0125, -0.09, 0), "x", "M_RGB", root)
    export("cooler_tower", root)

def cooler_stock():
    reset()
    root = empty("cooler_stock")
    core = cyl("core", 0.014, 0.03, (0, -0.015, 0), "y", "M_Copper", root, 24)
    for k in range(28):
        a = 360 * k / 28
        box(f"fin{k}", (0.0012, 0.028, 0.03), (math.cos(math.radians(a)) * 0.03, -0.015, math.sin(math.radians(a)) * 0.03), "M_Aluminium", root, 0, rot=(0, -a, 0))
    tube("shroud", 0.048, 0.044, 0.014, (0, -0.037, 0), "y", "M_PlasticBlack", root)
    rot = blades("rotor", 9, 0.016, 0.043, 0.01, (0, -0.037, 0), "y", "M_FanBlade", root, 30)
    cyl("hubcap", 0.0155, 0.001, (0, -0.0055, 0), "y", "M_FanHub", rot, 32, 0.0002)
    tube("rgb_ring", 0.0485, 0.0465, 0.002, (0, -0.0445, 0), "y", "M_RGB2", root)
    export("cooler_stock", root)

def ram(name="ram_ddr"):
    reset()
    root = empty(name)
    pcb = box("pcb", (0.0012, 0.031, 0.1333), (0, -0.0155, 0), "M_PCB_Ram", root, 0.0002, 1, uv="-x")
    box("gold", (0.0013, 0.004, 0.125), (0, -0.002, 0), "M_Gold", root, 0)
    for s in (-1, 1):
        sp = box(f"spreader{s}", (0.0018, 0.036, 0.1335), (s * 0.0018, -0.022, 0), "M_AluDark", root, 0.0006)
        box(f"ridge{s}", (0.0008, 0.004, 0.125), (s * 0.003, -0.036, 0), "M_AluDark", root, 0.0002)
    box("lbl", (0.0003, 0.012, 0.09), (-0.0029, -0.022, 0), "M_LblRam", root, 0, uv="-x")
    box("rgb_bar", (0.004, 0.005, 0.13), (0, -0.0425, 0), "M_RGB", root, 0.0008)
    export(name, root)

def gpu(name, fans):
    reset()
    root = empty(name)
    L, Hh = (0.30, 0.118) if fans == 3 else (0.24, 0.112)
    x0 = 0.055 - L / 2  # body centre (bracket at +0.055)
    pcb = box("pcb", (L - 0.01, Hh - 0.006, 0.0016), (x0 - 0.005, -Hh / 2, 0), "M_PCB_GPU", root, 0.0003, 1, uv="z")
    box("gold", (0.07, 0.008, 0.0017), (0, 0.002, 0), "M_Gold", root, 0)
    box("backplate", (L, Hh, 0.0025), (x0, -Hh / 2, 0.003), "M_AluDark", root, 0.0008)
    box("bplogo", (0.12, 0.03, 0.0004), (x0 - 0.03, -Hh / 2, 0.0045), "M_LblGPU", root, 0, uv="z")
    box("fins", (L - 0.02, Hh - 0.012, 0.026), (x0 - 0.005, -Hh / 2, -0.016), "M_Aluminium", root, 0.0005)
    for k in range(5):
        cyl(f"heatpipe{k}", 0.003, L - 0.04, (x0, -0.02 - k * 0.018, -0.006), "x", "M_Copper", root, 12)
    sh = box("shroud", (L, Hh, 0.012), (x0, -Hh / 2, -0.035), "M_Shroud", root, 0.004, 3)
    r = 0.044 if fans == 3 else 0.046
    step = (L - 0.02) / fans
    cs = [x0 - (L - 0.02) / 2 + step * (i + .5) for i in range(fans)]
    holes = []
    for i, cx in enumerate(cs):
        hole = cyl(f"hole{i}", r, 0.05, (cx, -Hh / 2, -0.035), "z", "M_Shroud", None, 48)
        b = sh.modifiers.new(f"h{i}", "BOOLEAN"); b.object = hole; b.operation = "DIFFERENCE"; b.solver = "EXACT"
        hole.hide_set(True); holes.append(hole)
        sh.modifiers.move(len(sh.modifiers) - 1, 0)
        rot = blades(f"rotor{i}", 11, 0.017, r * .95, 0.009, (cx, -Hh / 2, -0.037), "z", "M_FanBlade", root, 28)
        cyl(f"hubcap{i}", 0.0165, 0.0008, (0, 0, -0.0048), "z", "M_FanHub", rot, 32, 0.0002)
    box("rgb_edge", (L * .6, 0.0015, 0.004), (x0 - L * .1, -Hh - 0.0006, -0.026), "M_RGB", root, 0.0004)
    box("edgelogo", (0.09, 0.0005, 0.016), (x0 + L * .27, -Hh - 0.0004, -0.024), "M_LblGPU", root, 0, uv="-y")
    br = box("bracket", (0.0015, 0.12, 0.042), (0.056, -0.058, -0.017), "M_Nickel", root, 0.0003)
    for k in range(3):
        box(f"dp{k}", (0.003, 0.016, 0.006), (0.0575, -0.03 - k * 0.022, -0.02), "M_PlasticBlack", root, 0.0005)
    box("pwr8", (0.02, 0.006, 0.01), (x0 - L * .25, -Hh - 0.001, 0.006), "M_PlasticBlack", root, 0.0008)
    empty("conn_pcie", (x0 - L * .25, -Hh - 0.004, 0.006), root)
    export(name, root)

def psu(name="psu"):
    reset()
    root = empty(name)
    X, Y, Z = 0.15, 0.14, 0.086
    body = box("body", (X, Y, Z), (0, 0, Z / 2), "M_SteelBlack", root, 0.003, 3)
    box("lbl", (0.1, 0.0005, 0.06), (0, -Y / 2 - 0.0003, Z / 2), "M_LblPSU", root, 0, uv="-y")
    box("topgrill", (0.12, 0.12, 0.0012), (0, 0, Z + 0.0004), "M_Mesh", root, 0.0003)
    box("modpanel", (0.002, 0.11, 0.06), (-X / 2 - 0.001, 0, Z / 2), "M_PlasticBlack", root, 0.0005)
    for k in range(6):
        box(f"socket{k}", (0.003, 0.016, 0.009), (-X / 2 - 0.002, -0.04 + (k % 3) * 0.04, 0.03 + (k // 3) * 0.025), "M_PlasticGrey", root, 0.0005)
    box("acplug", (0.002, 0.03, 0.02), (X / 2 + 0.001, 0.03, 0.03), "M_PlasticBlack", root, 0.0005)
    box("switch", (0.003, 0.012, 0.015), (X / 2 + 0.0015, -0.02, 0.03), "M_PlasticRed", root, 0.0005)
    empty("conn_out", (-X / 2 - 0.005, 0, 0.05), root)
    export(name, root)

def ssd25():
    reset(); root = empty("ssd25")
    b = box("body", (0.1, 0.0698, 0.007), (0, 0, 0.0035), "M_AluDark", root, 0.0012)
    box("lbl", (0.09, 0.06, 0.0004), (0, 0, 0.0072), "M_LblSSD", root, 0, uv="z")
    box("port", (0.003, 0.03, 0.004), (0.0505, 0.01, 0.0035), "M_PlasticBlack", root, 0.0003)
    empty("conn_data", (0.052, 0.01, 0.0035), root)
    export("ssd25", root)

def hdd35():
    reset(); root = empty("hdd35")
    b = box("body", (0.147, 0.1016, 0.026), (0, 0, 0.013), "M_Aluminium", root, 0.001)
    box("lbl", (0.12, 0.085, 0.0004), (-0.008, 0, 0.0262), "M_LblHDD", root, 0, uv="z")
    box("pcb", (0.1, 0.09, 0.002), (0, 0, -0.0005), "M_PCB_Green", root, 0.0003)
    for (x, y) in ((-0.06, -0.04), (0.06, -0.04), (-0.06, 0.04), (0.06, 0.04)):
        cyl(f"s{x}{y}", 0.002, 0.0012, (x, y, 0.0262), "z", "M_Nickel", root, 12)
    empty("conn_data", (0.074, 0.02, 0.01), root)
    export("hdd35", root)

def m2():
    reset(); root = empty("m2")
    p = box("pcb", (0.08, 0.0008, 0.022), (0, -0.0004, 0), "M_PCB_Green", root, 0.0001, 1)
    box("gold", (0.004, 0.00085, 0.02), (0.039, -0.0004, 0), "M_Gold", root, 0)
    box("ctrl", (0.012, 0.0012, 0.012), (0.024, -0.0014, 0), "M_Chip", root, 0.0002)
    box("nand1", (0.016, 0.0012, 0.014), (0.002, -0.0014, 0), "M_Chip", root, 0.0002)
    box("nand2", (0.016, 0.0012, 0.014), (-0.02, -0.0014, 0), "M_Chip", root, 0.0002)
    box("lbl", (0.07, 0.0003, 0.02), (-0.002, -0.0022, 0), "M_LblM2", root, 0, uv="-y")
    export("m2", root)

if __name__ == "__main__":
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    jobs = {
        "fan120": fan120, "case_tower": case_tower,
        "mb_atx": lambda: motherboard("mb_atx", 0.305), "mb_matx": lambda: motherboard("mb_matx", 0.244),
        "cpu_intol": lambda: cpu("cpu_intol", 0.0375, 0.045, "M_LblCPU"), "cpu_amb": lambda: cpu("cpu_amb", 0.04, 0.04, "M_LblCPU"),
        "cooler_tower": cooler_tower, "cooler_stock": cooler_stock, "ram_ddr": ram,
        "gpu_2fan": lambda: gpu("gpu_2fan", 2), "gpu_3fan": lambda: gpu("gpu_3fan", 3),
        "psu": psu, "ssd25": ssd25, "hdd35": hdd35, "m2": m2,
    }
    for k, f in jobs.items():
        if not only or k in only: f()
