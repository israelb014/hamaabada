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
        cyl(f"mhole{y}{z}", 0.004, depth * 1.01, (0, y - .003 * (1 if y > 0 else -1), z - .003 * (1 if z > 0 else -1)), "x", "M_Rubber", root, 12)
    rot = blades("rotor", 7, h * .32, h * .93, depth * .7, (0, 0, 0), "x", "M_FanBlade", root, 34)
    cyl("hubcap", h * .3, 0.001, (-depth * .36, 0, 0), "x", "M_FanHub", rot, 32, 0.0002)
    if rgb:
        tube("rgb_ring", h * .985, h * .955, 0.003, (-depth * .5, 0, 0), "x", "M_RGB", root)
    for n, (y, z) in enumerate(((h - .0075, h - .0075), (-h + .0075, h - .0075), (h - .0075, -h + .0075), (-h + .0075, -h + .0075))):
        screw(f"screw_{n}", (-depth / 2 - 0.0085, y, z), "-x", root, 0.0034, "M_SteelBlack", False, 0.01)
    empty("conn_fan", (depth * .4, -h * .9, -h * .9), root)
    export(name, root)

def case_tower():
    reset()
    root = empty("case_tower")
    D, W, H, t = 0.44, 0.22, 0.47, 0.006
    box("shell_bottom", (D, W, t), (0, 0, t / 2), "M_SteelBlack", root, 0.002)
    box("top", (D, W, t), (0, 0, H - t / 2), "M_SteelBlack", root, 0.002)
    box("topmesh", (D * .7, W * .7, 0.002), (0, 0, H + 0.0005), "M_Mesh", root, 0.0005)
    # back wall with openings: IO shield, rear fan, expansion slots, power supply
    back = box("back", (t, W, H), (D / 2 - t / 2, 0, H / 2), "M_SteelBlack", root, 0.002)
    for i, (sy, sz, ly, lz) in enumerate(((0.126, 0.146, 0.014, 0.201), (0.112, 0.112, -0.015, 0.38), (0.13, 0.078, -0.005, 0.049), (0.04, 0.15, 0.085, 0.372))):
        h = box(f"hole_back{i}", (t * 3, sy, sz), (D / 2 - t / 2, ly, lz), "M_SteelBlack", None, 0)
        m = back.modifiers.new(f"h{i}", "BOOLEAN"); m.object = h; m.operation = "DIFFERENCE"; m.solver = "EXACT"; back.modifiers.move(len(back.modifiers) - 1, 0)
        h.hide_set(True)
    box("fangrill", (0.0015, 0.112, 0.112), (D / 2 - 0.001, -0.015, 0.38), "M_Mesh", root, 0.0003)
    box("ioshield", (0.0012, 0.04, 0.15), (D / 2 - 0.002, 0.085, 0.372), "M_Nickel", root, 0.0003)
    for k in range(4):
        box(f"ioport{k}", (0.002, 0.014, 0.012), (D / 2 - 0.0008, 0.085, 0.425 - k * 0.03), "M_PlasticBlack", root, 0.0005)
    box("screwrail", (0.003, 0.012, 0.15), (D / 2 - 0.0015, 0.083, 0.201), "M_SteelBlack", root, 0.0005)
    # front: steel wall with a removable mesh panel (the front fans are screwed from the front)
    box("front", (t, W, H), (-D / 2 + t / 2, 0, H / 2), "M_SteelBlack", root, 0.002)
    fd = box("door_front", (0.01, W, H - 0.004), (-D / 2 - 0.005, 0, H / 2), "M_PlasticBlack", root, 0.004, 3)
    box("frontmesh", (0.002, W * .8, H * .86), (-0.0052, 0, 0.005), "M_Mesh", fd, 0.0008)
    box("logo", (0.002, 0.06, 0.015), (-0.0058, 0, -H / 2 + 0.04), "M_LblCase", fd, 0, uv="-x")
    box("rgb_strip", (0.0015, 0.004, H * .8), (-0.0056, -W * .43, 0), "M_RGB", fd, 0.0005)
    box("right", (D, t, H), (0, W / 2 - t / 2, H / 2), "M_SteelBlack", root, 0.002)
    box("tray", (D * .96, 0.002, H * .96), (0, 0.087, H / 2), "M_SteelBlack", root, 0.0005)
    for z in (0.18, 0.28, 0.38):
        box(f"grommet{z}", (0.012, 0.003, 0.05), (-0.052, 0.085, z), "M_Rubber", root, 0.002)
    # brass standoffs for the motherboard
    for (x, z) in ((-0.115, 0.1465), (0.115, 0.1465), (-0.115, -0.1465), (0.115, -0.1465), (0.035, 0.1465), (-0.115, 0)):
        cyl(f"standoff{x}{z}", 0.003, 0.006, (0.09 + x, 0.083, 0.2975 + z), "y", "M_Gold", root, 6, 0.0003)
    # shelf over the drive cage (the power supply stays visible behind it)
    box("shroud_top", (0.20, 0.19, 0.003), (-0.115, -0.004, 0.11), "M_SteelBlack", root, 0.001)
    box("shroud_lip", (0.20, 0.003, 0.016), (-0.115, -0.099, 0.103), "M_SteelBlack", root, 0.001)
    box("shroud_logo", (0.06, 0.001, 0.011), (-0.115, -0.1012, 0.103), "M_LblCase", root, 0, uv="-y")
    box("cage_post", (0.004, 0.19, 0.104), (-0.016, -0.004, 0.058), "M_SteelBlack", root, 0.001)
    for z in (0.012, 0.05):
        box(f"cagerail{z}", (0.17, 0.004, 0.004), (-0.13, -0.058, z), "M_SteelGrey", root, 0.0005)
    for (x, y) in ((-0.17, -0.08), (0.17, -0.08), (-0.17, 0.08), (0.17, 0.08)):
        cyl(f"foot{x}{y}", 0.012, 0.008, (x, y, -0.004), "z", "M_Rubber", root, 24)
    cyl("powerbtn", 0.006, 0.004, (-0.06, -0.06, H + 0.001), "z", "M_AluDark", root, 24)
    cyl("rgb_powerled", 0.0065, 0.0015, (-0.06, -0.06, H + 0.0005), "z", "M_RGB", root, 24)
    for k in range(2): box(f"usb{k}", (0.013, 0.006, 0.002), (-0.1 - k * 0.02, -0.06, H + 0.0008), "M_PlasticBlue", root, 0.0005)
    # expansion slot covers: the two the graphics card needs come off (one object, two screws); the rest are fixed
    cov = box("cover_gpu", (0.0012, 0.12, 0.0185), (D / 2 - 0.0012, 0.014, 0.2613), "M_Nickel", root, 0.0004)
    box("cover_b", (0.0012, 0.12, 0.0185), (0, 0, -0.0203), "M_Nickel", cov, 0.0004)
    for k in range(2):
        for j in range(5): box(f"vent{k}{j}", (0.0004, 0.012, 0.01), (0.0006, -0.04 + j * 0.02, -k * 0.0203), "M_Chip", cov, 0)
        screw(f"cscrew_{k}", (0.0018, 0.069, -k * 0.0203), "+x", cov, 0.0032)
    for k in range(2, 7):
        box(f"pcicover{k}", (0.0012, 0.12, 0.0185), (D / 2 - 0.0012, 0.014, 0.2613 - k * 0.0203), "M_Nickel", root, 0.0004)
        cyl(f"pcihead{k}", 0.0032, 0.0016, (D / 2 + 0.0008, 0.083, 0.2613 - k * 0.0203), "x", "M_Nickel", root, 16, 0.0005)
    # tempered glass side panel in a steel frame, four thumb screws
    door = box("door_side", (D - 0.004, 0.004, H - 0.004), (0, -W / 2 - 0.002, H / 2), "M_Glass", root, 0.0015)
    fw = 0.014
    for (sx, sz, lx, lz) in ((D - 0.004, fw, 0, H / 2 - 0.002 - fw / 2), (D - 0.004, fw, 0, -H / 2 + 0.002 + fw / 2), (fw, H - 0.004, D / 2 - 0.002 - fw / 2, 0), (fw, H - 0.004, -D / 2 + 0.002 + fw / 2, 0)):
        box(f"doorframe{lx}{lz}", (sx, 0.0046, sz), (lx, 0, lz), "M_SteelBlack", door, 0.001)
    box("doorhandle", (0.008, 0.008, 0.09), (-D / 2 + 0.012, -0.005, 0), "M_AluDark", door, 0.002)
    for n, (x, z) in enumerate(((D / 2 - 0.02, H / 2 - 0.022), (D / 2 - 0.02, -H / 2 + 0.022), (-D / 2 + 0.02, H / 2 - 0.022), (-D / 2 + 0.02, -H / 2 + 0.022))):
        cyl(f"washer{n}", 0.0085, 0.0012, (x, -0.0026, z), "y", "M_Rubber", door, 20, 0.0003)
        screw(f"screw_{n}", (x, -0.0032, z), "-y", door, 0.0068, "M_Aluminium", True, 0.012)
    # slots (positions match the part origins)
    empty("slot_mb", (0.09, 0.082, 0.2975), root)
    empty("slot_psu", (0.139, -0.005, 0.006), root)
    empty("slot_hdd", (-0.13, -0.006, 0.016), root)
    empty("slot_ssd", (-0.12, -0.035, 0.1115), root)
    empty("slot_fan_f0", (-0.2, -0.005, 0.20), root)
    empty("slot_fan_f1", (-0.2, -0.005, 0.33), root)
    empty("slot_fan_r", (0.2, -0.015, 0.38), root, rot=(0, 0, 180))
    empty("conn_grommet", (-0.052, 0.08, 0.28), root)
    empty("conn_fp_case", (-0.06, 0.08, H - 0.02), root)
    empty("slot_panel_rest", (-0.36, -0.02, 0.0), root)
    export("case_tower", root)

def motherboard(name="mb_atx", height=0.305, pcb_mat="M_PCB_MB"):
    reset()
    W = 0.244; H = height; top = H / 2
    root = empty(name)
    pcb = box("pcb", (W, 0.0016, H), (0, -0.0008, 0), pcb_mat, root, 0.0004, 1, uv="-y")
    # CPU socket at top-centre-right
    sx, sz = 0.035, top - 0.0775
    box("socket", (0.058, 0.004, 0.062), (sx, -0.0036, sz), "M_PlasticBeige", root, 0.0008)
    box("socketpins", (0.04, 0.0006, 0.044), (sx, -0.0056, sz), "M_Gold", root, 0)
    box("socketmark", (0.004, 0.0005, 0.004), (sx - 0.024, -0.0058, sz + 0.026), "M_Gold", root, 0)
    box("socketframe_t", (0.064, 0.0025, 0.006), (sx, -0.0055, sz + 0.03), "M_Nickel", root, 0.0006)
    box("socketframe_b", (0.064, 0.0025, 0.006), (sx, -0.0055, sz - 0.03), "M_Nickel", root, 0.0006)
    box("socketframe_l", (0.006, 0.0025, 0.06), (sx - 0.031, -0.0055, sz), "M_Nickel", root, 0.0006)
    box("socketframe_r", (0.006, 0.0025, 0.06), (sx + 0.031, -0.0055, sz), "M_Nickel", root, 0.0006)
    empty("slot_cpu", (sx, -0.0056, sz), root)
    empty("slot_cooler", (sx, -0.0096, sz), root)
    # retention lever: pivots at its lower end, swings out toward the player when opened
    lev = empty("anim_lever", (sx + 0.037, -0.006, sz - 0.034), root)
    cyl("lever_rod", 0.0013, 0.07, (0, 0, 0.035), "z", "M_Nickel", lev, 12)
    box("lever_tip", (0.008, 0.0026, 0.0026), (-0.003, 0, 0.069), "M_Nickel", lev, 0.0008)
    box("leverhook", (0.004, 0.003, 0.004), (sx + 0.037, -0.005, sz + 0.036), "M_Nickel", root, 0.0006)
    # VRM heatsinks with fins and the IO cover with an RGB strip
    box("vrm_top", (0.095, 0.02, 0.024), (sx - 0.005, -0.0116, top - 0.024), "M_AluDark", root, 0.0015)
    for k in range(9):
        box(f"vrmfin{k}", (0.004, 0.004, 0.024), (sx - 0.045 + k * 0.0105, -0.0236, top - 0.024), "M_AluDark", root, 0.0006)
    box("iocover", (0.03, 0.03, 0.16), (W / 2 - 0.018, -0.0166, top - 0.085), "M_AluDark", root, 0.003)
    box("rgb_io", (0.002, 0.002, 0.13), (W / 2 - 0.034, -0.0285, top - 0.085), "M_RGB", root, 0.0005)
    box("iologo", (0.0005, 0.02, 0.1), (W / 2 - 0.0335, -0.018, top - 0.085), "M_LblCase", root, 0, uv="-x")
    for k in range(10):
        cyl(f"cap{k}", 0.0035, 0.009, (sx - 0.045 + k * 0.01, -0.0061, top - 0.045), "y", "M_Capacitor", root, 16)
    for k in range(6):
        box(f"choke{k}", (0.008, 0.006, 0.008), (sx - 0.04 + k * 0.014, -0.0046, top - 0.054), "M_Choke", root, 0.0008)
    # RAM slots with a locking clip at each end (the upper one is the one that moves)
    xs = (-0.031, -0.041, -0.053, -0.063)
    for i, x in enumerate(xs):
        col = "M_PlasticGrey" if i % 2 == 0 else "M_PlasticBlack"
        box(f"dimm{i}", (0.0062, 0.0075, 0.136), (x, -0.0054, sz), col, pcb, 0.0006)
        box(f"dimmlock{i}", (0.0066, 0.009, 0.006), (x, -0.006, sz - 0.07), "M_PlasticGrey", root, 0.0006)
        box(f"clip_ram_{i}", (0.0066, 0.011, 0.007), (x, -0.007, sz + 0.0705), "M_PlasticWhite", root, 0.0008)
        empty(f"slot_ram_{i}", (x, -0.0092, sz), root)
    # ATX 24-pin and CPU 8-pin
    box("atx24", (0.012, 0.012, 0.052), (-W / 2 + 0.01, -0.0076, sz), "M_PlasticBlack", root, 0.0008)
    for k in range(12): box(f"atxpin{k}", (0.008, 0.0004, 0.0028), (-W / 2 + 0.01, -0.0138, sz - 0.0235 + k * 0.0043), "M_Gold", root, 0)
    empty("conn_atx", (-W / 2 + 0.01, -0.014, sz), root)
    box("eps8", (0.02, 0.01, 0.01), (-0.07, -0.0066, top - 0.008), "M_PlasticBlack", root, 0.0008)
    empty("conn_cpu", (-0.07, -0.012, top - 0.008), root)
    # chipset heatsink
    cz = -top + 0.07 if H > 0.25 else -top + 0.05
    box("chipset", (0.05, 0.011, 0.05), (-0.06, -0.0071, cz), "M_AluDark", root, 0.0025)
    box("chipsetlogo", (0.03, 0.0005, 0.012), (-0.06, -0.0128, cz), "M_LblCase", root, 0, uv="-y")
    cyl("cmos", 0.01, 0.003, (0.0, -0.0032, cz - 0.004), "y", "M_Nickel", root, 24, 0.0006)
    # PCIe slots
    pz = top - 0.1825
    box("pcie16", (0.089, 0.0085, 0.0075), (0.07, -0.0058, pz), "M_PlasticBlack", root, 0.0006)
    box("pcie16armor", (0.091, 0.009, 0.0035), (0.07, -0.0062, pz + 0.0035), "M_Nickel", root, 0.0004)
    box("pcielatch", (0.006, 0.01, 0.009), (0.022, -0.0066, pz), "M_PlasticWhite", root, 0.001)
    empty("slot_gpu", (0.07, -0.0100, pz), root)
    if H > 0.25:
        box("pcie16b", (0.089, 0.0085, 0.0075), (0.07, -0.0058, pz - 0.081), "M_PlasticBlack", root, 0.0006)
        box("pcie1", (0.025, 0.0085, 0.0075), (0.102, -0.0058, pz - 0.041), "M_PlasticBlack", root, 0.0006)
    # M.2 slot under the GPU with its own heatsink cover
    mz = pz - 0.032
    box("m2socket", (0.006, 0.005, 0.024), (0.064, -0.0041, mz), "M_PlasticBlack", root, 0.0005)
    cyl("m2standoff", 0.0022, 0.004, (-0.018, -0.0036, mz), "y", "M_Gold", root, 12)
    empty("slot_m2", (0.023, -0.0016, mz), root)
    cov = box("cover_m2", (0.1, 0.004, 0.026), (0.022, -0.0072, mz), "M_AluDark", root, 0.0012)
    for k in range(5): box(f"m2fin{k}", (0.09, 0.0012, 0.002), (0, -0.0024, -0.01 + k * 0.005), "M_AluDark", cov, 0.0004)
    box("m2logo", (0.03, 0.0004, 0.008), (0.02, -0.0032, 0), "M_LblCase", cov, 0, uv="-y")
    screw("cscrew_0", (-0.044, -0.0022, 0), "-y", cov, 0.0022, "M_Nickel", False, 0.004)
    # SATA ports, front panel header, fan headers
    for k in range(4):
        box(f"sata{k}", (0.008, 0.007, 0.006), (-W / 2 + 0.006, -0.0051, -0.01 - k * 0.008), "M_PlasticBlack", root, 0.0005)
    empty("conn_sata", (-W / 2 + 0.006, -0.009, -0.01), root)
    empty("conn_sata1", (-W / 2 + 0.006, -0.009, -0.018), root)
    box("fpheader", (0.022, 0.006, 0.005), (-0.09, -0.0046, -top + 0.006), "M_PlasticBlack", root, 0.0004)
    for k in range(9): cyl(f"fppin{k}", 0.0003, 0.004, (-0.099 + k * 0.00225, -0.008, -top + 0.006), "y", "M_Gold", root, 6, 0)
    empty("conn_fp", (-0.09, -0.009, -top + 0.006), root)
    hdrs = (("conn_fan_cpu", sx - 0.03, top - 0.004), ("conn_fan1", -0.1, -0.06), ("conn_fan2", -0.1, 0.03), ("conn_fan3", 0.09, top - 0.004))
    for n, x, z in hdrs:
        box("hdr_" + n, (0.008, 0.006, 0.004), (x, -0.0046, z), "M_PlasticWhite", root, 0.0003)
        for k in range(4): cyl(f"hp{n}{k}", 0.0003, 0.004, (x - 0.003 + k * 0.002, -0.008, z), "y", "M_Gold", root, 6, 0)
        empty(n, (x, -0.009, z), root)
    # mounting screws (they come out when the board is removed)
    for n, (x, z) in enumerate(((-0.115, top - 0.006), (0.115, top - 0.006), (-0.115, -top + 0.006), (0.115, -top + 0.006), (0.035, top - 0.006), (-0.115, 0))):
        cyl(f"mbhole{n}", 0.0036, 0.0004, (x, -0.0018, z), "y", "M_Solder", root, 16, 0)
        screw(f"screw_{n}", (x, -0.002, z), "-y", root, 0.003, "M_Nickel", False, 0.006)
    export(name, root)

def cpu(name, w, h, lbl):
    reset()
    root = empty(name)
    sub = box("substrate", (w, 0.0012, h), (0, -0.0006, 0), "M_PCB_Green", root, 0.0003, 1)
    box("ihs", (w * .78, 0.0028, h * .82), (0, -0.0026, 0), lbl, sub, 0.0008, 2, uv="-y")
    for k in range(6):
        box(f"smd{k}", (0.0012, 0.0006, 0.0025), (-w * .45 + (k % 2) * w * .9, -0.0015, -h * .3 + (k // 2) * h * .3), "M_Choke", root, 0.0001)
    box("triangle", (0.004, 0.0004, 0.004), (-w * .42, -0.0014, h * .42), "M_Gold", root, 0)
    export(name, root)

def cooler_tower():
    reset()
    root = empty("cooler_tower")
    base = box("base", (0.04, 0.006, 0.04), (0, -0.003, 0), "M_Copper", root, 0.0008)
    for z in (-0.034, 0.034):
        box(f"bracket{z}", (0.104, 0.003, 0.01), (-0.009, -0.0075, z), "M_Nickel", root, 0.0008)
    box("bracket_c", (0.012, 0.003, 0.078), (0.03, -0.0075, 0), "M_Nickel", root, 0.0008)
    for n, (x, z) in enumerate(((-0.058, 0.034), (0.04, 0.034), (-0.058, -0.034), (0.04, -0.034))):
        cyl(f"spring{n}", 0.0026, 0.006, (x, -0.012, z), "y", "M_Solder", root, 10, 0)
        screw(f"screw_{n}", (x, -0.015, z), "-y", root, 0.0034, "M_Nickel", False, 0.012)
    empty("conn_fan", (-0.04, -0.03, 0.066), root)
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
    for a in (45, 135, 225, 315):
        box(f"arm{a}", (0.07, 0.003, 0.007), (math.cos(math.radians(a)) * 0.032, -0.006, math.sin(math.radians(a)) * 0.032), "M_PlasticBlack", root, 0.0008, rot=(0, -a, 0))
    for n, a in enumerate((45, 135, 225, 315)):
        screw(f"screw_{n}", (math.cos(math.radians(a)) * 0.058, -0.0085, math.sin(math.radians(a)) * 0.058), "-y", root, 0.0034, "M_Nickel", False, 0.01)
    empty("conn_fan", (0.03, -0.03, 0.04), root)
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
    box("brackettab", (0.0015, 0.014, 0.042), (0.056, 0.009, -0.017), "M_Nickel", root, 0.0003)
    for n, z in enumerate((-0.0062, -0.0265)):
        screw(f"screw_{n}", (0.0585, 0.011, z), "+x", root, 0.0032, "M_Nickel", False, 0.005)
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
    box("backgrill", (0.0012, 0.1, 0.06), (X / 2 + 0.0004, -0.012, 0.05), "M_Mesh", root, 0.0003)
    for n, (y, z) in enumerate(((-0.062, 0.078), (0.062, 0.078), (-0.062, 0.008), (0.062, 0.008))):
        screw(f"screw_{n}", (X / 2 + 0.0068, y, z), "+x", root, 0.0034, "M_SteelBlack", False, 0.008)
    empty("conn_out", (-X / 2 - 0.005, 0, 0.05), root)
    export(name, root)

def ssd25():
    reset(); root = empty("ssd25")
    b = box("body", (0.1, 0.0698, 0.007), (0, 0, 0.0035), "M_AluDark", root, 0.0012)
    box("lbl", (0.09, 0.06, 0.0004), (0, 0, 0.0072), "M_LblSSD", root, 0, uv="z")
    box("port", (0.003, 0.03, 0.004), (0.0505, 0.01, 0.0035), "M_PlasticBlack", root, 0.0003)
    box("port_pwr", (0.003, 0.02, 0.004), (0.0505, -0.018, 0.0035), "M_PlasticBlack", root, 0.0003)
    for n, (x, y) in enumerate(((-0.04, -0.039), (0.04, 0.039))):
        box(f"ear{n}", (0.014, 0.012, 0.0015), (x, y, 0.00075), "M_SteelBlack", root, 0.0004)
        screw(f"screw_{n}", (x, y * 1.03, 0.0016), "+z", root, 0.0028, "M_Nickel", False, 0.004)
    empty("conn_data", (0.052, 0.01, 0.0035), root)
    empty("conn_pwr", (0.052, -0.018, 0.0035), root)
    export("ssd25", root)

def hdd35():
    reset(); root = empty("hdd35")
    b = box("body", (0.147, 0.1016, 0.026), (0, 0, 0.013), "M_Aluminium", root, 0.001)
    box("lbl", (0.12, 0.085, 0.0004), (-0.008, 0, 0.0262), "M_LblHDD", root, 0, uv="z")
    box("pcb", (0.1, 0.09, 0.002), (0, 0, -0.0005), "M_PCB_Green", root, 0.0003)
    for (x, y) in ((-0.06, -0.04), (0.06, -0.04), (-0.06, 0.04), (0.06, 0.04)):
        cyl(f"s{x}{y}", 0.002, 0.0012, (x, y, 0.0262), "z", "M_Nickel", root, 12)
    box("port", (0.003, 0.05, 0.006), (0.074, 0.0, 0.008), "M_PlasticBlack", root, 0.0003)
    for n, x in enumerate((-0.045, 0.045)):
        screw(f"screw_{n}", (x, -0.0512, 0.011), "-y", root, 0.003, "M_Nickel", False, 0.005)
    empty("conn_data", (0.076, 0.016, 0.008), root)
    empty("conn_pwr", (0.076, -0.014, 0.008), root)
    export("hdd35", root)

def m2():
    reset(); root = empty("m2")
    p = box("pcb", (0.08, 0.0008, 0.022), (0, -0.0004, 0), "M_PCB_Green", root, 0.0001, 1)
    box("gold", (0.004, 0.00085, 0.02), (0.039, -0.0004, 0), "M_Gold", root, 0)
    box("ctrl", (0.012, 0.0012, 0.012), (0.024, -0.0014, 0), "M_Chip", root, 0.0002)
    box("nand1", (0.016, 0.0012, 0.014), (0.002, -0.0014, 0), "M_Chip", root, 0.0002)
    box("nand2", (0.016, 0.0012, 0.014), (-0.02, -0.0014, 0), "M_Chip", root, 0.0002)
    box("lbl", (0.07, 0.0003, 0.02), (-0.002, -0.0022, 0), "M_LblM2", root, 0, uv="-y")
    screw("screw_0", (-0.0405, -0.0012, 0), "-y", root, 0.0024, "M_Nickel", False, 0.004)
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
