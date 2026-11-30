import math
"""Laptop, consoles, controller, phones and the lab props (bench, monitor). Coordinates are absolute in the device frame
(children are parented to the root unless they must move with a door or rotor)."""
import sys, os, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import *

# ---------------- laptop ----------------
def laptop():
    reset()
    root = empty("laptop")
    X, Y, Z = 0.34, 0.235, 0.019
    box("base_walls", (X, Y, 0.003), (0, 0, Z - 0.0015), "M_AluDark", root, 0.003, 3)   # top deck (palm rest)
    for (sx, sy, lx, ly) in ((X, 0.003, 0, -Y / 2 + 0.0015), (X, 0.003, 0, Y / 2 - 0.0015), (0.003, Y, -X / 2 + 0.0015, 0), (0.003, Y, X / 2 - 0.0015, 0)):
        box(f"wall{lx}{ly}", (sx, sy, Z - 0.002), (lx, ly, Z / 2 + 0.001), "M_AluDark", root, 0.0012)
    box("touchpad", (0.11, 0.07, 0.0006), (0, -0.07, Z + 0.0002), "M_PlasticBlack", root, 0.0015)
    box("kbwell", (0.3, 0.11, 0.0008), (0, 0.035, Z - 0.0004), "M_PlasticBlack", root, 0.001)
    board = box("board", (0.2, 0.1, 0.0012), (0.04, 0.045, 0.012), "M_PCB_Laptop", root, 0.0003, 1, uv="-z")
    box("cpu_die", (0.022, 0.018, 0.0012), (0.06, 0.06, 0.0108), "M_Chip", root, 0.0003)
    for k in range(6): box(f"chip{k}", (0.012, 0.012, 0.0008), (-0.03 + k * 0.022, 0.08, 0.011), "M_Chip", root, 0.0002)
    box("ports_l", (0.004, 0.06, 0.008), (-X / 2 + 0.004, 0.02, 0.009), "M_PlasticBlack", root, 0.0005)
    box("speaker_l", (0.04, 0.015, 0.006), (-0.14, -0.09, 0.008), "M_PlasticBlack", root, 0.001)
    box("speaker_r", (0.04, 0.015, 0.006), (0.14, -0.09, 0.008), "M_PlasticBlack", root, 0.001)
    # bottom panel = door with 8 screws facing -Z
    door = box("door_bottom", (X - 0.002, Y - 0.002, 0.0018), (0, 0, 0.0009), "M_AluDark", root, 0.0012)
    box("vent", (0.12, 0.05, 0.0006), (0.06, 0.06, -0.0006), "M_Mesh", door, 0.0003)
    for (x, y, sx) in ((-0.15, -0.1, 0), (0, -0.105, 1), (0.15, -0.1, 2), (-0.16, 0.0, 3), (0.16, 0.0, 4), (-0.15, 0.1, 5), (0, 0.105, 6), (0.15, 0.1, 7)):
        cyl(f"screw_{sx}", 0.0022, 0.0012, (x, y, -0.0012), "z", "M_Nickel", door, 16, 0.0004)
    for (x, y) in ((-0.15, -0.09), (0.15, -0.09), (-0.15, 0.09), (0.15, 0.09)):
        cyl(f"foot{x}{y}", 0.006, 0.002, (x, y, -0.0025), "z", "M_Rubber", door, 16)
    # slots (internal parts face -Z, the panel side)
    empty("slot_battery", (-0.02, -0.06, 0.0035), root)
    empty("slot_ram_0", (-0.075, 0.045, 0.0105), root)
    empty("slot_ram_1", (-0.075, 0.045, 0.0072), root)
    empty("slot_ssd", (0.0, 0.015, 0.0103), root, rot=(90, 0, 0))
    empty("slot_fan", (0.06, 0.06, 0.0102), root)
    empty("slot_keyboard", (0, 0.035, Z), root)
    # lid on a hinge at the back edge; opened 105 degrees in game
    lid = empty("anim_lid", (0, Y / 2 - 0.004, Z), root)
    box("lid_shell", (X, Y - 0.006, 0.006), (0, -(Y - 0.006) / 2, 0.003 + 0.0005), "M_AluDark", lid, 0.002, 3)
    box("lid_logo", (0.05, 0.012, 0.0004), (0, -(Y - 0.006) / 2, 0.0067), "M_LblCase", lid, 0, uv="z")
    box("bezel", (X - 0.004, Y - 0.01, 0.0008), (0, -(Y - 0.006) / 2, 0.0001), "M_PlasticBlack", lid, 0.0008)
    empty("slot_screen", (0, -(Y - 0.006) / 2, 0.0003), lid)
    export("laptop", root)

def laptop_parts():
    reset(); r = empty("laptop_battery")
    box("cells", (0.2, 0.06, 0.007), (0, 0, -0.0035), "M_PlasticBlack", r, 0.0015)
    box("lbl", (0.17, 0.05, 0.0004), (0, 0, -0.0072), "M_LblBatLaptop", r, 0, uv="-z")
    box("plug", (0.012, 0.006, 0.003), (0.0, 0.033, -0.002), "M_PlasticWhite", r, 0.0004)
    export("laptop_battery", r)
    reset(); r = empty("ram_sodimm")
    p = box("pcb", (0.0675, 0.03, 0.001), (0, 0, -0.0005), "M_PCB_Ram", r, 0.0002, 1, uv="-z")
    box("gold", (0.06, 0.003, 0.00105), (0, 0.0145, -0.0005), "M_Gold", r, 0)
    for k in range(4): box(f"chip{k}", (0.01, 0.012, 0.001), (-0.022 + k * 0.0145, -0.002, -0.0015), "M_Chip", r, 0.0002)
    box("lbl", (0.05, 0.008, 0.0003), (0, -0.0115, -0.0011), "M_LblRam", r, 0, uv="-z")
    export("ram_sodimm", r)
    reset(); r = empty("laptop_fan")
    box("plate", (0.03, 0.026, 0.002), (0, 0, -0.001), "M_Copper", r, 0.0005)
    cyl("pipe", 0.0025, 0.13, (-0.065, 0, -0.0028), "x", "M_Copper", r, 12, 0)
    box("pipe_flat", (0.13, 0.008, 0.002), (-0.065, 0, -0.0028), "M_Copper", r, 0.0006)
    box("finblock", (0.008, 0.05, 0.007), (-0.135, -0.005, -0.004), "M_Aluminium", r, 0.0004)
    for k in range(14): box(f"fin{k}", (0.0004, 0.05, 0.007), (-0.139 + k * 0.0006, -0.005, -0.004), "M_Aluminium", r, 0)
    tube("housing", 0.03, 0.028, 0.007, (-0.105, -0.005, -0.0045), "z", "M_PlasticBlack", r, 40)
    box("lidplate", (0.06, 0.06, 0.0006), (-0.105, -0.005, -0.0083), "M_PlasticBlack", r, 0.0004)
    rot = blades("rotor", 23, 0.01, 0.027, 0.006, (-0.105, -0.005, -0.0045), "z", "M_FanBlade", r, 15)
    export("laptop_fan", r)
    reset(); r = empty("laptop_keyboard")
    box("plate", (0.29, 0.1, 0.0016), (0, 0, 0.0008), "M_PlasticBlack", r, 0.0006)
    box("keys", (0.285, 0.095, 0.0012), (0, 0, 0.0021), "M_Keyboard", r, 0.0004, uv="z")
    export("laptop_keyboard", r)
    reset(); r = empty("laptop_screen")
    box("panel", (0.322, 0.205, 0.0026), (0, 0, -0.0013), "M_PlasticBlack", r, 0.0006)
    box("dyn_display", (0.31, 0.19, 0.0004), (0, 0.004, -0.0028), "M_ScreenLaptop", r, 0.0001, uv="-z")
    export("laptop_screen", r)

# ---------------- consoles ----------------
def console_internals(root, X, Y, z0, pcb="M_PCB_Console"):
    """Shared board layout; components face +Z."""
    box("tray", (X - 0.012, Y - 0.012, 0.002), (0, 0, z0), "M_SteelBlack", root, 0.0006)
    box("board", (0.2, 0.17, 0.0014), (-0.03, 0, z0 + 0.004), pcb, root, 0.0003, 1, uv="z")
    box("apu", (0.04, 0.04, 0.0015), (-0.03, 0.01, z0 + 0.0055), "M_Chip", root, 0.0003)
    for k in range(8): box(f"gddr{k}", (0.014, 0.012, 0.0012), (-0.07 + (k % 4) * 0.027, -0.04 + (k // 4) * 0.1, z0 + 0.0053), "M_Chip", root, 0.0002)
    box("psu", (0.09, 0.15, 0.04), (0.11, 0, z0 + 0.021), "M_SteelBlack", root, 0.002)
    box("psulbl", (0.06, 0.08, 0.0004), (0.11, 0, z0 + 0.0412), "M_LblPSU", root, 0, uv="z")
    box("ports_back", (0.006, 0.12, 0.012), (-0.135 + 0.0, Y / 2 - 0.01, z0 + 0.01), "M_PlasticBlack", root, 0.0006) if False else None
    for k in range(4): cyl(f"cap{k}", 0.004, 0.01, (0.03 + k * 0.012, -0.07, z0 + 0.009), "z", "M_Capacitor", root, 14)
    empty("slot_fan", (-0.03, -0.02, z0 + 0.03), root)
    empty("slot_heatsink", (-0.03, 0.01, z0 + 0.0063), root)
    empty("slot_hdmi", (-0.12, 0.07, z0 + 0.0048), root)
    empty("slot_ssd", (0.02, 0.06, z0 + 0.0048), root, rot=(-90, 0, 0))

def console(name, X, Y, Z, style):
    reset()
    root = empty(name)
    if style == "pb5":
        base = box("shell_base", (X, Y, 0.012), (0, 0, 0.006), "M_PlasticBlack", root, 0.004, 3)
        for k in range(3): box(f"ring{k}", (X - 0.02 - k * 0.01, 0.002, 0.004), (0, -Y / 2 + 0.002, 0.004 + k * 0.0), "M_PlasticBlack", root, 0.001) if k == 0 else None
        box("wall_f", (X, 0.004, Z * .45), (0, -Y / 2 + 0.002, Z * .225), "M_PlasticBlack", root, 0.0015)
        box("wall_b", (X, 0.004, Z * .45), (0, Y / 2 - 0.002, Z * .225), "M_PlasticBlack", root, 0.0015)
        box("wall_l", (0.004, Y, Z * .45), (-X / 2 + 0.002, 0, Z * .225), "M_PlasticBlack", root, 0.0015)
        box("wall_r", (0.004, Y, Z * .45), (X / 2 - 0.002, 0, Z * .225), "M_PlasticBlack", root, 0.0015)
        box("lightbar", (X * .7, 0.002, 0.003), (0, -Y / 2 - 0.0004, Z * .3), "M_RGB", root, 0.0005) if False else None
        box("rgb_bar", (X * .7, 0.0015, 0.003), (0, -Y / 2 - 0.0008, Z * .3), "M_RGB", root, 0.0005)
        door = box("door_top", (X, Y, Z * .55), (0, 0, Z * .725), "M_PlasticWhite", root, 0.012, 4)
        box("toplbl", (0.12, 0.03, 0.0005), (0.08, -0.07, Z * .275 + 0.0004), "M_LblPlayBox", door, 0, uv="z")
        box("vent", (X * .8, 0.02, 0.0006), (0, Y * .38, Z * .275 + 0.0003), "M_Mesh", door, 0.0002)
        box("btn", (0.016, 0.004, 0.003), (-X * .4, -Y / 2 - 0.0008 , -Z * .05), "M_AluDark", door, 0.0006)
        sc = [(-X / 2 + 0.02, -Y / 2 + 0.02), (X / 2 - 0.02, -Y / 2 + 0.02), (-X / 2 + 0.02, Y / 2 - 0.02), (X / 2 - 0.02, Y / 2 - 0.02)]
        for i, (x, y) in enumerate(sc): cyl(f"screw_{i}", 0.0028, 0.0015, (x, y, Z * .275 + 0.0005), "z", "M_Nickel", door, 16, 0.0004)
        console_internals(root, X, Y, 0.013)
    else:
        box("shell_base", (X, Y, 0.014), (0, 0, 0.007), "M_PlasticBlack", root, 0.006, 3)
        for (sx, sy, lx, ly) in ((X, 0.004, 0, -Y / 2 + 0.002), (X, 0.004, 0, Y / 2 - 0.002), (0.004, Y, -X / 2 + 0.002, 0), (0.004, Y, X / 2 - 0.002, 0)):
            box(f"wall{lx}{ly}", (sx, sy, Z * .5), (lx, ly, Z * .25), "M_PlasticBlack", root, 0.002)
        for k in range(5):
            box(f"groove{k}", (X * .9, 0.0015, 0.002), (0, -Y / 2 - 0.0006, 0.012 + k * 0.008), "M_AluDark", root, 0.0004)
        box("rgb_led", (0.012, 0.0012, 0.004), (X * .38, -Y / 2 - 0.0008, Z * .4), "M_RGB2", root, 0.0004)
        door = box("door_top", (X, Y, Z * .5), (0, 0, Z * .75), "M_PlasticBlack", root, 0.01, 4)
        for k in range(9):
            box(f"slat{k}", (X * .86, 0.006, 0.002), (0, -Y * .38 + k * Y * .095, Z * .25 + 0.0005), "M_AluDark", door, 0.0008)
        box("toplbl", (0.12, 0.03, 0.0005), (0, -Y * .44, Z * .25 + 0.0008), "M_LblXStation", door, 0, uv="z")
        sc = [(-X / 2 + 0.018, -Y / 2 + 0.018), (X / 2 - 0.018, -Y / 2 + 0.018), (-X / 2 + 0.018, Y / 2 - 0.018), (X / 2 - 0.018, Y / 2 - 0.018)]
        for i, (x, y) in enumerate(sc): cyl(f"screw_{i}", 0.0028, 0.0015, (x, y, Z * .25 + 0.0006), "z", "M_Nickel", door, 16, 0.0004)
        console_internals(root, X, Y, 0.015)
    export(name, root)

def console_parts():
    reset(); r = empty("console_fan")
    tube("housing", 0.062, 0.058, 0.03, (0, 0, 0), "z", "M_PlasticBlack", r, 48)
    box("cover", (0.13, 0.13, 0.0015), (0, 0, 0.0155), "M_PlasticBlack", r, 0.003)
    hole = cyl("hole_c", 0.045, 0.02, (0, 0, 0.0155), "z", "M_PlasticBlack", None, 40)
    c = [o for o in r.children if o.name == "cover"][0]
    m = c.modifiers.new("h", "BOOLEAN"); m.object = hole; m.operation = "DIFFERENCE"; m.solver = "EXACT"; c.modifiers.move(1, 0); hole.hide_set(True)
    rot = blades("rotor", 31, 0.025, 0.056, 0.026, (0, 0, -0.001), "z", "M_FanBlade", r, 12)
    cyl("hub", 0.024, 0.002, (0, 0, 0.0135), "z", "M_FanHub", rot, 32, 0.0003)
    export("console_fan", r)
    reset(); r = empty("console_heatsink")
    box("plate", (0.045, 0.045, 0.003), (0, 0, 0.0015), "M_Copper", r, 0.0006)
    for k in range(24): box(f"fin{k}", (0.0006, 0.09, 0.016), (-0.04 + k * 0.0035, 0, 0.011), "M_Aluminium", r, 0)
    box("cap", (0.088, 0.092, 0.002), (0, 0, 0.0195), "M_AluDark", r, 0.0006)
    for k in range(3): cyl(f"pipe{k}", 0.0028, 0.1, (0, -0.012 + k * 0.012, 0.0045), "x", "M_Copper", r, 12, 0)
    export("console_heatsink", r)
    reset(); r = empty("port_hdmi")
    box("shell", (0.016, 0.012, 0.006), (0, 0, 0.003), "M_Nickel", r, 0.0008)
    box("hole", (0.0005, 0.010, 0.0035), (-0.008, 0, 0.003), "M_PlasticBlack", r, 0)
    box("tongue", (0.0004, 0.008, 0.001), (-0.0082, 0, 0.003), "M_PlasticBlack", r, 0)
    for k in range(4): box(f"pin{k}", (0.0015, 0.0008, 0.0008), (0.009, -0.004 + k * 0.0027, 0.0004), "M_Solder", r, 0.0001)
    export("port_hdmi", r)

def gamepad():
    reset(); root = empty("gamepad")
    body = box("body_low", (0.14, 0.07, 0.016), (0, 0, 0.008), "M_PlasticBlack", root, 0.012, 4)
    for s in (-1, 1):
        cyl(f"grip{s}", 0.025, 0.03, (s * 0.055, -0.04, 0.01), "z", "M_PlasticBlack", root, 32, 0.008)
    box("board", (0.1, 0.05, 0.001), (0, 0.005, 0.0165), "M_PCB_Green", root, 0.0003, uv="z")
    door = box("door_top", (0.145, 0.074, 0.014), (0, 0, 0.024), "M_PlasticWhite", root, 0.012, 4)
    for s in (-1, 1):
        cyl(f"gripc{s}", 0.026, 0.014, (s * 0.055, -0.04, 0), "z", "M_PlasticWhite", door, 32, 0.006)
    for s in (-1, 1):
        cyl(f"stickhole{s}", 0.013, 0.0008, (s * 0.03, -0.012, 0.0072), "z", "M_PlasticBlack", door, 32, 0.0002)
    for k, (x, y) in enumerate(((0.05, 0.012), (0.06, 0.0), (0.04, 0.0), (0.05, -0.012))):
        cyl(f"btn{k}", 0.004, 0.003, (x, y + 0.012, 0.008), "z", ["M_RGB", "M_PlasticRed", "M_PlasticGrey", "M_PlasticBlack"][k] if k else "M_PlasticGrey", door, 20, 0.0008)
    box("dpad1", (0.018, 0.006, 0.003), (-0.05, 0.012, 0.008), "M_PlasticGrey", door, 0.0008)
    box("dpad2", (0.006, 0.018, 0.003), (-0.05, 0.012, 0.008), "M_PlasticGrey", door, 0.0008)
    sc = [(-0.06, 0.026), (0.06, 0.026), (-0.055, -0.05), (0.055, -0.05)]
    for i, (x, y) in enumerate(sc): cyl(f"screw_{i}", 0.0018, 0.001, (x, y, 0.0072), "z", "M_Nickel", door, 14, 0.0003)
    empty("slot_stick_l", (-0.03, -0.012, 0.017), root)
    empty("slot_stick_r", (0.03, -0.012, 0.017), root)
    export("gamepad", root)
    reset(); r = empty("stick_module")
    box("base", (0.018, 0.018, 0.009), (0, 0, 0.0045), "M_PlasticBlack", r, 0.001)
    box("pot1", (0.004, 0.012, 0.007), (0.011, 0, 0.0035), "M_PlasticGrey", r, 0.0005)
    box("pot2", (0.012, 0.004, 0.007), (0, -0.011, 0.0035), "M_PlasticGrey", r, 0.0005)
    cyl("shaft", 0.003, 0.012, (0, 0, 0.014), "z", "M_PlasticGrey", r, 16)
    cyl("cap", 0.0105, 0.004, (0, 0, 0.021), "z", "M_Rubber", r, 32, 0.0015)
    export("stick_module", r)

# ---------------- phones ----------------
def phone(name, frame_mat, corner):
    reset(); root = empty(name)
    X, Y, Z = 0.074, 0.154, 0.0085
    fr = box("frame", (X, Y, Z), (0, 0, Z / 2), frame_mat, root, corner, 6)
    inner = box("hole_in", (X - 0.003, Y - 0.003, Z), (0, 0, Z / 2 + 0.0012), frame_mat, None, 0.004, 4)
    m = fr.modifiers.new("h", "BOOLEAN"); m.object = inner; m.operation = "DIFFERENCE"; m.solver = "EXACT"; fr.modifiers.move(1, 0)
    inner.name = "hole_inner"; inner.hide_set(True)
    box("midplate", (X - 0.004, Y - 0.004, 0.0006), (0, 0, 0.0016), "M_AluDark", root, 0.001)
    box("board", (0.06, 0.05, 0.0008), (0, 0.045, 0.0025), "M_PCB_Phone", root, 0.0002, uv="z")
    for k in range(4): box(f"shield{k}", (0.012, 0.01, 0.0012), (-0.02 + k * 0.013, 0.05, 0.0035), "M_Nickel", root, 0.0002)
    box("buttons", (0.0012, 0.03, 0.0025), (X / 2 + 0.0004, 0.03, Z / 2), frame_mat, root, 0.0005)
    conn = box("dyn_battconn", (0.008, 0.005, 0.0012), (0.018, 0.018, 0.0036), "M_PlasticBlack", root, 0.0003)
    box("dyn_battconn_flex", (0.006, 0.012, 0.0004), (0, -0.009, -0.0005), "M_Flex", conn, 0)
    empty("slot_battery", (0, -0.015, 0.0019), root)
    empty("slot_port", (0, -Y / 2 + 0.008, 0.0019), root)
    empty("slot_camera", (-0.022, Y / 2 - 0.02, 0.0019), root)
    empty("slot_screen", (0, 0, Z), root)
    empty("slot_back", (0, 0, 0.0), root)
    empty("slot_shield", (0.004, 0.036, 0.0046), root)
    empty("conn_lcd_board", (0.02, 0.046, 0.0036), root)
    empty("conn_cam_board", (-0.014, 0.05, 0.0036), root)
    empty("conn_port_board", (0, 0.016, 0.0034), root)
    export(name, root)

def phone_parts():
    for name, lbl in (("phone_screen", "M_ScreenPhone"),):
        reset(); r = empty(name)
        box("glass", (0.073, 0.153, 0.0012), (0, 0, -0.0006), "M_GlassBlack", r, 0.004, 4)
        box("dyn_display", (0.068, 0.146, 0.0003), (0, 0, -0.00005), lbl, r, 0.0001, uv="z")
        box("flex", (0.012, 0.03, 0.0004), (0.02, 0.03, -0.0016), "M_Flex", r, 0)
        export(name, r)
    reset(); r = empty("phone_battery")
    box("cell", (0.06, 0.075, 0.0045), (0, 0, 0.00225), "M_PlasticBlack", r, 0.001)
    box("lbl", (0.055, 0.07, 0.0003), (0, 0, 0.0046), "M_LblBatPhone", r, 0, uv="z")
    box("flex", (0.006, 0.012, 0.0004), (0.018, 0.04, 0.0042), "M_Flex", r, 0)
    export("phone_battery", r)
    reset(); r = empty("phone_port")
    box("flex", (0.05, 0.012, 0.0004), (0, 0.003, 0.0002), "M_Flex", r, 0)
    box("usbc", (0.009, 0.0035, 0.0032), (0, -0.004, 0.0018), "M_Nickel", r, 0.0012)
    box("mic", (0.004, 0.003, 0.0012), (0.015, 0.002, 0.0008), "M_Chip", r, 0.0002)
    export("phone_port", r)
    reset(); r = empty("phone_camera")
    box("body", (0.022, 0.022, 0.005), (0, 0, 0.0025), "M_AluDark", r, 0.001)
    for (x, y) in ((-0.005, 0.005), (0.005, 0.005), (-0.005, -0.005)):
        cyl(f"lens{x}{y}", 0.0038, 0.0012, (x, y, 0.0055), "z", "M_GlassBlack", r, 24, 0.0003)
    box("flex", (0.006, 0.02, 0.0004), (0.008, -0.015, 0.0006), "M_Flex", r, 0)
    export("phone_camera", r)
    reset(); r = empty("phone_back")
    box("glass", (0.073, 0.153, 0.0009), (0, 0, -0.00045), "M_BackGlass", r, 0.004, 4)
    box("bump", (0.026, 0.026, 0.0015), (-0.022, 0.057, -0.0016), "M_GlassBlack", r, 0.004, 3)
    box("logo", (0.03, 0.008, 0.0002), (0, -0.01, -0.00095), "M_LblPhone", r, 0, uv="-z")
    export("phone_back", r)

# ---------------- lab props ----------------
def bench():
    reset(); root = empty("bench")
    X, Y, H = 1.9, 0.8, 0.76
    box("top", (X, Y, 0.04), (0, 0, H - 0.02), "M_BenchWood", root, 0.004, 3, uvs=1.2)
    box("edge", (X, 0.012, 0.04), (0, -Y / 2 - 0.004, H - 0.02), "M_AluDark", root, 0.002)
    for x in (-X / 2 + 0.04, X / 2 - 0.04):
        for y in (-Y / 2 + 0.05, Y / 2 - 0.05):
            box(f"leg{x}{y}", (0.05, 0.05, H - 0.04), (x, y, (H - 0.04) / 2), "M_SteelGrey", root, 0.003)
    box("rail", (X - 0.1, 0.04, 0.03), (0, Y / 2 - 0.05, 0.12), "M_SteelGrey", root, 0.002)
    dr = box("drawers", (0.5, Y - 0.1, 0.5), (X / 2 - 0.3, 0, H - 0.29), "M_SteelGrey", root, 0.004)
    for k in range(4):
        box(f"drawer{k}", (0.48, 0.01, 0.11), (X / 2 - 0.3, -Y / 2 + 0.045, H - 0.1 - k * 0.12), "M_SteelGrey", root, 0.003)
        box(f"handle{k}", (0.16, 0.012, 0.012), (X / 2 - 0.3, -Y / 2 + 0.035, H - 0.08 - k * 0.12), "M_AluDark", root, 0.004)
    # pegboard + shelf + light bar
    box("pegboard", (X, 0.012, 0.9), (0, Y / 2 - 0.006, H + 0.45), "M_Pegboard", root, 0.003, uvs=0.6)
    box("shelf", (X, 0.26, 0.025), (0, Y / 2 - 0.13, H + 0.92), "M_BenchWood", root, 0.003, uvs=1.2)
    for x in (-X / 2 + 0.1, 0, X / 2 - 0.1):
        box(f"bracket{x}", (0.02, 0.24, 0.04), (x, Y / 2 - 0.13, H + 0.89), "M_SteelGrey", root, 0.003)
    box("lightbar", (X * .7, 0.04, 0.02), (0, Y / 2 - 0.2, H + 0.895), "M_AluDark", root, 0.004)
    box("rgb_light", (X * .68, 0.03, 0.002), (0, Y / 2 - 0.2, H + 0.884), "M_LightPanel", root, 0.0005)
    # ESD mat
    box("mat", (0.9, 0.55, 0.003), (-0.2, -0.05, H + 0.0015), "M_EsdMat", root, 0.002, uvs=0.5)
    empty("slot_device", (-0.2, -0.03, H + 0.003), root)
    export("bench", root)

def monitor():
    reset(); root = empty("monitor")
    box("base", (0.24, 0.18, 0.012), (0, 0, 0.006), "M_AluDark", root, 0.004)
    box("neck", (0.05, 0.02, 0.32), (0, 0.05, 0.16), "M_AluDark", root, 0.004)
    box("body", (0.56, 0.035, 0.33), (0, 0.025, 0.33), "M_PlasticBlack", root, 0.006, 3)
    box("bezel", (0.555, 0.002, 0.325), (0, 0.0065, 0.33), "M_PlasticBlack", root, 0.002)
    box("dyn_screen", (0.54, 0.001, 0.305), (0, 0.0052, 0.34), "M_MonitorScreen", root, 0.0, uv="-y")
    box("logo", (0.05, 0.001, 0.008), (0, 0.0053, 0.172), "M_LblCase", root, 0, uv="-y")
    cyl("rgb_led", 0.002, 0.001, (0.25, 0.0052, 0.172), "y", "M_RGB", root, 12)
    export("monitor", root)
    reset(); root = empty("keyboard_mouse")
    box("kb", (0.44, 0.14, 0.022), (0, 0, 0.011), "M_PlasticBlack", root, 0.006, 3)
    box("keys", (0.42, 0.12, 0.004), (0, 0, 0.0235), "M_Keyboard", root, 0.001, uv="z")
    box("mouse", (0.065, 0.11, 0.035), (0.33, 0.0, 0.0175), "M_PlasticBlack", root, 0.022, 5)
    export("keyboard_mouse", root)
    reset(); root = empty("bench_psu")   # bench power supply / tester box
    box("body", (0.22, 0.24, 0.12), (0, 0, 0.06), "M_SteelGrey", root, 0.006)
    box("front", (0.2, 0.002, 0.1), (0, -0.121, 0.06), "M_PlasticBlack", root, 0.002)
    box("rgb_disp", (0.08, 0.002, 0.03), (-0.04, -0.1225, 0.08), "M_RGB2", root, 0.001)
    for k in range(3): cyl(f"knob{k}", 0.009, 0.012, (0.04 + k * 0.03, -0.128, 0.08), "y", "M_AluDark", root, 20, 0.002)
    for k in range(3): cyl(f"jack{k}", 0.004, 0.008, (-0.06 + k * 0.03, -0.125, 0.035), "y", ["M_PlasticRed", "M_PlasticBlack", "M_PlasticBlack"][k], root, 16)
    export("bench_psu", root)

def tools_props():
    reset(); root = empty("tool_airduster")
    cyl("can", 0.03, 0.18, (0, 0, 0.09), "z", "M_AirCan", root, 32, 0.004)
    cyl("top", 0.022, 0.03, (0, 0, 0.195), "z", "M_PlasticBlack", root, 24, 0.004)
    cyl("nozzle", 0.003, 0.09, (0.045, 0, 0.2), "x", "M_PlasticRed", root, 12, 0)
    export("tool_airduster", root)
    reset(); root = empty("tool_compressor")
    cyl("tank", 0.12, 0.42, (0, 0, 0.2), "x", "M_PlasticRed", root, 32, 0.05, seg=5)
    for x in (-0.13, 0.13): cyl(f"band{x}", 0.1215, 0.012, (x, 0, 0.2), "x", "M_SteelGrey", root, 32, 0.001)
    box("motor", (0.17, 0.13, 0.11), (-0.03, 0, 0.375), "M_SteelGrey", root, 0.012, 3)
    for k in range(6): box(f"fin{k}", (0.006, 0.14, 0.09), (-0.095 + k * 0.026, 0, 0.375), "M_AluDark", root, 0.001)
    cyl("head", 0.035, 0.07, (0.11, 0, 0.36), "z", "M_AluDark", root, 20, 0.004)
    for x in (-0.15, 0.15): box(f"foot{x}", (0.04, 0.22, 0.02), (x, 0, 0.07), "M_SteelGrey", root, 0.004)
    for x in (-0.15, 0.15):
        for y in (-0.09, 0.09): cyl(f"rubber{x}{y}", 0.018, 0.05, (x, y, 0.03), "z", "M_PlasticBlack", root, 16, 0.004)
    cyl("gauge", 0.03, 0.018, (0.1, -0.075, 0.33), "y", "M_Nickel", root, 24, 0.002)
    cyl("gauge_face", 0.025, 0.002, (0.1, -0.0845, 0.33), "y", "M_LblCase", root, 24, 0)
    box("gauge_needle", (0.002, 0.001, 0.018), (0.1, -0.086, 0.337), "M_PlasticRed", root, 0)
    cyl("valve", 0.008, 0.03, (0.19, -0.03, 0.3), "x", "M_Nickel", root, 12, 0.001)
    tube("handle", 0.012, 0.009, 0.3, (0, 0, 0.46), "x", "M_PlasticBlack", root, 16)
    for x in (-0.14, 0.14): cyl(f"handle_leg{x}", 0.008, 0.05, (x, 0, 0.44), "z", "M_PlasticBlack", root, 10, 0)
    for k in range(5): tube(f"hose{k}", 0.05 + k * 0.004, 0.036 + k * 0.004, 0.014, (0.26, 0.03, 0.02 + k * 0.014), "z", "M_PlasticBlack", root, 24)
    export("tool_compressor", root)
    reset(); root = empty("tool_thermalcam")
    box("body", (0.064, 0.05, 0.1), (0, 0, 0.125), "M_PlasticYellow", root, 0.012, 4)
    box("bumper_t", (0.068, 0.054, 0.012), (0, 0, 0.172), "M_PlasticBlack", root, 0.005, 3)
    box("bumper_b", (0.068, 0.054, 0.012), (0, 0, 0.08), "M_PlasticBlack", root, 0.005, 3)
    box("grip", (0.04, 0.04, 0.09), (0, 0.004, 0.04), "M_PlasticBlack", root, 0.012, 4)
    box("trigger", (0.012, 0.01, 0.025), (0, -0.02, 0.06), "M_PlasticRed", root, 0.003)
    cyl("lens_ring", 0.022, 0.014, (0, -0.03, 0.135), "y", "M_PlasticBlack", root, 28, 0.002)
    cyl("lens", 0.016, 0.006, (0, -0.037, 0.135), "y", "M_GlassBlack", root, 24)
    box("lcd", (0.05, 0.002, 0.04), (0, 0.026, 0.135), "M_LcdScreen", root, 0.002, uv="y")
    export("tool_thermalcam", root)
    reset(); root = empty("tool_multimeter")   # stands on its tilt foot, face toward the player
    tilt = (-18, 0, 0)
    mm = empty("mm", (0, 0, 0.004), root, tilt)
    box("holster", (0.088, 0.04, 0.165), (0, 0, 0.083), "M_PlasticYellow", mm, 0.012, 4)
    box("face", (0.074, 0.006, 0.15), (0, -0.019, 0.083), "M_PlasticBlack", mm, 0.004, 3)
    box("lcd_frame", (0.064, 0.003, 0.042), (0, -0.0225, 0.128), "M_SteelGrey", mm, 0.002)
    box("lcd", (0.056, 0.002, 0.034), (0, -0.0245, 0.128), "M_LcdScreen", mm, 0.001, uv="-y")
    cyl("dial_ring", 0.026, 0.004, (0, -0.023, 0.07), "y", "M_SteelGrey", mm, 32, 0.001)
    cyl("dial", 0.02, 0.01, (0, -0.027, 0.07), "y", "M_PlasticBlack", mm, 28, 0.002)
    box("dial_grip", (0.008, 0.006, 0.036), (0, -0.033, 0.07), "M_PlasticBlack", mm, 0.002)
    box("dial_mark", (0.002, 0.001, 0.012), (0, -0.0362, 0.081), "M_PlasticRed", mm, 0)
    for k in range(4): box(f"btn{k}", (0.011, 0.003, 0.007), (-0.0255 + k * 0.017, -0.023, 0.1), ["M_PlasticYellow", "M_SteelGrey", "M_SteelGrey", "M_PlasticBlue"][k], mm, 0.001)
    for k, m in enumerate(["M_PlasticRed", "M_PlasticBlack", "M_PlasticRed"]):
        tube(f"jack{k}", 0.006, 0.0035, 0.004, (-0.022 + k * 0.022, -0.023, 0.026), "y", m, mm, 20)
    box("foot", (0.05, 0.05, 0.004), (0, 0.035, 0.03), "M_PlasticBlack", root, 0.001, rot=(50, 0, 0))
    for sx, m in ((-1, "M_PlasticRed"), (1, "M_PlasticBlack")):   # the two probes lie beside it
        cyl(f"probe{sx}", 0.005, 0.1, (sx * 0.075, -0.02 + sx * 0.008, 0.006), "y", m, root, 14, 0.002)
        cyl(f"probe_tip{sx}", 0.0012, 0.03, (sx * 0.075, -0.085 + sx * 0.008, 0.006), "y", "M_Nickel", root, 8, 0)
        cyl(f"probe_guard{sx}", 0.007, 0.004, (sx * 0.075, -0.068 + sx * 0.008, 0.006), "y", m, root, 14, 0.001)
    export("tool_multimeter", root)
    reset(); root = empty("tool_postcard")
    box("pcb", (0.09, 0.004, 0.06), (0, 0, 0.03), "M_PCB_Green", root, 0.0005)
    box("bracket", (0.002, 0.006, 0.06), (0.046, 0, 0.03), "M_Nickel", root, 0.0005)
    box("rgb_seg", (0.03, 0.006, 0.015), (-0.01, -0.002, 0.04), "M_RGB2", root, 0.001)
    export("tool_postcard", root)
    reset(); root = empty("tool_solder")
    box("station", (0.13, 0.15, 0.095), (0, 0, 0.05), "M_PlasticBlue", root, 0.01, 4)
    box("front", (0.118, 0.004, 0.08), (0, -0.076, 0.05), "M_PlasticBlack", root, 0.003)
    box("rgb_disp", (0.05, 0.002, 0.024), (-0.025, -0.079, 0.068), "M_RGB2", root, 0.001)
    cyl("knob", 0.014, 0.014, (0.032, -0.083, 0.064), "y", "M_AluDark", root, 24, 0.002)
    box("knob_mark", (0.002, 0.001, 0.01), (0.032, -0.0905, 0.07), "M_PlasticRed", root, 0)
    box("switch", (0.014, 0.004, 0.01), (-0.04, -0.079, 0.03), "M_PlasticRed", root, 0.001)
    tube("socket", 0.008, 0.005, 0.005, (0.03, -0.079, 0.03), "y", "M_Nickel", root, 20)
    for x in (-0.05, 0.05):
        for y in (-0.06, 0.06): cyl(f"foot{x}{y}", 0.008, 0.005, (x, y, 0.0025), "z", "M_PlasticBlack", root, 12, 0.001)
    for k in range(5): box(f"vent{k}", (0.07, 0.003, 0.002), (0, -0.04 + k * 0.02, 0.098), "M_PlasticBlack", root, 0)
    # iron stand: base, sponge tray and a spring holder
    box("stand", (0.07, 0.11, 0.012), (0.13, 0, 0.006), "M_SteelGrey", root, 0.003)
    box("sponge", (0.05, 0.035, 0.008), (0.13, -0.03, 0.016), "M_PlasticYellow", root, 0.003)
    for k in range(7): tube(f"spring{k}", 0.012, 0.0105, 0.003, (0.13, 0.03, 0.03 + k * 0.011), "z", "M_Nickel", root, 16)
    cyl("iron_grip", 0.008, 0.1, (0.13, 0.03, 0.155), "z", "M_PlasticBlue", root, 16, 0.003)
    cyl("iron_collar", 0.0095, 0.012, (0.13, 0.03, 0.103), "z", "M_PlasticBlack", root, 16, 0.002)
    cyl("iron_barrel", 0.004, 0.07, (0.13, 0.03, 0.065), "z", "M_Nickel", root, 12, 0)
    export("tool_solder", root)
    reset(); root = empty("tool_heatgun")
    cyl("barrel", 0.025, 0.16, (0.08, 0, 0.17), "x", "M_PlasticOrange", root, 24, 0.004)
    cyl("nozzle", 0.015, 0.05, (0.18, 0, 0.17), "x", "M_Nickel", root, 20)
    box("handle", (0.04, 0.035, 0.13), (0.02, 0, 0.08), "M_PlasticBlack", root, 0.008)
    export("tool_heatgun", root)
    reset(); root = empty("shelf_unit")   # simple storage rack used when the shelf upgrade is bought
    for x in (-0.45, 0.45):
        for y in (-0.18, 0.18): box(f"post{x}{y}", (0.03, 0.03, 1.8), (x, y, 0.9), "M_SteelGrey", root, 0.003)
    for z in (0.15, 0.6, 1.05, 1.5): box(f"board{z}", (0.95, 0.4, 0.02), (0, 0, z), "M_SteelGrey", root, 0.004)
    export("shelf_unit", root)

if __name__ == "__main__":
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    jobs = {"laptop": laptop, "laptop_parts": laptop_parts,
            "console_pb5": lambda: console("console_pb5", 0.34, 0.25, 0.085, "pb5"),
            "console_xs": lambda: console("console_xs", 0.29, 0.29, 0.11, "xs"),
            "console_parts": console_parts, "gamepad": gamepad,
            "phone_galaxi": lambda: phone("phone_galaxi", "M_AluDark", 0.006), "phone_aphone": lambda: phone("phone_aphone", "M_Aluminium", 0.009),
            "phone_parts": phone_parts, "bench": bench, "monitor": monitor, "tools": tools_props}
    for k, f in jobs.items():
        if not only or k in only: f()
