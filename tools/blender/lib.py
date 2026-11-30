"""Small modelling kit for the Blender model scripts: bevelled boxes, cylinders, arrays, UVs, FBX export.
Frame convention for every device: Z up, the side the player works on faces -Y, origin at the bottom centre."""
import bpy, bmesh, math, os
from mathutils import Vector, Matrix, Euler

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))), "Assets/Resources/Models")

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)

def mat(name):
    m = bpy.data.materials.get(name) or bpy.data.materials.new(name)
    return m

def _obj(name, bm, parent=None, loc=(0, 0, 0), rot=(0, 0, 0)):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = loc; ob.rotation_euler = Euler([math.radians(a) for a in rot])
    if parent: ob.parent = parent
    for p in me.polygons: p.use_smooth = True
    return ob

def empty(name, loc=(0, 0, 0), parent=None, rot=(0, 0, 0)):
    ob = bpy.data.objects.new(name, None)
    bpy.context.scene.collection.objects.link(ob)
    ob.location = loc; ob.rotation_euler = Euler([math.radians(a) for a in rot]); ob.empty_display_size = .01
    if parent: ob.parent = parent
    return ob

def uv_cube(bm, scale=0.25, offset=(0, 0)):
    """Box projection in object space; scale = metres per texture tile."""
    uv = bm.loops.layers.uv.verify()
    for f in bm.faces:
        n = f.normal; ax = max(range(3), key=lambda i: abs(n[i]))
        for l in f.loops:
            co = l.vert.co
            if ax == 0: u, v = co.y * (1 if n.x > 0 else -1), co.z
            elif ax == 1: u, v = co.x * (-1 if n.y > 0 else 1), co.z
            else: u, v = co.x, co.y * (1 if n.z > 0 else -1)
            l[uv].uv = (u / scale + offset[0], v / scale + offset[1])

def uv_face(bm, axis="-y", rect=(0, 0, 1, 1)):
    """Maps the bounding box of the faces looking along `axis` to rect (u0,v0,u1,v1); other faces get a thin edge strip of the same image."""
    uv = bm.loops.layers.uv.verify()
    idx = "xyz".index(axis[-1]); sgn = -1 if axis[0] == "-" else 1
    vs = [v.co for v in bm.verts]
    a, b = [i for i in range(3) if i != idx]
    lo = [min(v[i] for v in vs) for i in range(3)]; hi = [max(v[i] for v in vs) for i in range(3)]
    for f in bm.faces:
        for l in f.loops:
            co = l.vert.co
            s = (co[a] - lo[a]) / max(1e-6, hi[a] - lo[a]); t = (co[b] - lo[b]) / max(1e-6, hi[b] - lo[b])
            if idx == 1 and sgn < 0: pass
            elif idx == 1: s = 1 - s
            elif idx == 0 and sgn < 0: s = 1 - s
            elif idx == 2 and sgn < 0: t = 1 - t
            if f.normal[idx] * sgn < .5: s, t = s * .02, t * .02
            l[uv].uv = (rect[0] + s * (rect[2] - rect[0]), rect[1] + t * (rect[3] - rect[1]))

def bevel(ob, width=0.0015, seg=2, angle=40):
    if width <= 0: return ob
    m = ob.modifiers.new("bevel", "BEVEL"); m.width = width; m.segments = seg
    m.limit_method = "ANGLE"; m.angle_limit = math.radians(angle); m.harden_normals = True
    m.miter_outer = "MITER_ARC"
    return ob

def assign(ob, *mats):
    for m in mats: ob.data.materials.append(mat(m) if isinstance(m, str) else m)
    return ob

def box(name, size, loc=(0, 0, 0), m="M_PlasticBlack", parent=None, bv=0.0015, seg=2, rot=(0, 0, 0), uv="cube", uvs=0.25, uvrect=(0, 0, 1, 1)):
    bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
    bmesh.ops.scale(bm, vec=Vector(size), verts=bm.verts)
    bm.normal_update()
    if uv == "cube": uv_cube(bm, uvs)
    else: uv_face(bm, uv, uvrect)
    ob = _obj(name, bm, parent, loc, rot); assign(ob, m)
    bv = min(bv, min(size) * .45)
    return bevel(ob, bv, seg)

def cyl(name, r, depth, loc=(0, 0, 0), axis="z", m="M_Aluminium", parent=None, verts=32, bv=0.0008, r2=None, uvs=0.1, cap=True, seg=2):
    bm = bmesh.new()
    bmesh.ops.create_cone(bm, cap_ends=cap, cap_tris=False, segments=verts, radius1=r, radius2=r if r2 is None else r2, depth=depth)
    rot = {"z": (0, 0, 0), "x": (0, 90, 0), "y": (90, 0, 0)}[axis]
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Euler([math.radians(a) for a in rot]).to_matrix())
    bm.normal_update(); uv_cube(bm, uvs)
    ob = _obj(name, bm, parent, loc); assign(ob, m)
    return bevel(ob, min(bv, r * .3, depth * .3), seg, 50)

def tube(name, r_out, r_in, depth, loc=(0, 0, 0), axis="z", m="M_PlasticBlack", parent=None, verts=48):
    bm = bmesh.new()
    for rr, d in ((r_out, depth), (r_in, depth * 1.2)):
        pass
    bmesh.ops.create_circle(bm, cap_ends=False, segments=verts, radius=r_out)
    outer = list(bm.verts)
    bmesh.ops.create_circle(bm, cap_ends=False, segments=verts, radius=r_in)
    inner = [v for v in bm.verts if v not in outer]
    eo = [e for e in bm.edges if e.verts[0] in outer]; ei = [e for e in bm.edges if e.verts[0] in inner]
    bmesh.ops.bridge_loops(bm, edges=eo + ei)
    geom = bmesh.ops.extrude_face_region(bm, geom=list(bm.faces))["geom"]
    bmesh.ops.translate(bm, vec=(0, 0, depth), verts=[g for g in geom if isinstance(g, bmesh.types.BMVert)])
    bmesh.ops.translate(bm, vec=(0, 0, -depth / 2), verts=bm.verts)
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    rot = {"z": (0, 0, 0), "x": (0, 90, 0), "y": (90, 0, 0)}[axis]
    bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Euler([math.radians(a) for a in rot]).to_matrix())
    bm.normal_update(); uv_cube(bm, 0.1)
    ob = _obj(name, bm, parent, loc); assign(ob, m)
    return bevel(ob, min(0.0008, (r_out - r_in) * .3), 2, 50)

def blades(name, count, r_hub, r_tip, depth, loc=(0, 0, 0), axis="x", m="M_FanBlade", parent=None, pitch=32, chord=None):
    """Fan rotor: hub cylinder plus `count` twisted blades, spinning around `axis`."""
    root = cyl(name, r_hub, depth, loc, axis, m, parent, 32, 0.001)
    chord = chord or (2 * math.pi * r_tip / count) * .75
    for k in range(count):
        bm = bmesh.new(); bmesh.ops.create_cube(bm, size=1)
        L = r_tip - r_hub
        bmesh.ops.scale(bm, vec=Vector((0.0012, chord, L)), verts=bm.verts)
        # sweep the tip a little for a curved look
        for v in bm.verts:
            t = (v.co.z + L / 2) / L
            v.co.y += t * t * chord * .35
        bmesh.ops.translate(bm, vec=(0, 0, r_hub + L / 2), verts=bm.verts)
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(pitch), 3, "Z"))
        bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(2 * math.pi * k / count, 3, "X"))
        if axis == "z": bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(-90), 3, "Y"))
        if axis == "y": bmesh.ops.rotate(bm, verts=bm.verts, cent=(0, 0, 0), matrix=Matrix.Rotation(math.radians(90), 3, "Z"))
        bm.normal_update(); uv_cube(bm, .1)
        b = _obj(f"blade{k}", bm, root); assign(b, m)
        bevel(b, 0.0005, 1, 60)
    return root

def array(fn, n, step, *a, **k):
    out = []
    for i in range(n):
        loc = Vector(k.pop("loc", (0, 0, 0))) if i == 0 else None
        out.append(fn(*a, **k))
    return out

AXIS_ROT = {"+z": (0, 0, 0), "-z": (180, 0, 0), "-y": (90, 0, 0), "+y": (-90, 0, 0), "+x": (0, 90, 0), "-x": (0, -90, 0)}

def screw(name, loc, axis="-y", parent=None, r=0.0026, m="M_Nickel", thumb=False, length=0.006):
    """A screw as an empty whose local +Z is the way out of the hole (the game unscrews along it), with the head, a cross slot and the shaft under it."""
    e = empty(name, loc, parent, AXIS_ROT[axis if len(axis) == 2 else "+" + axis])
    if thumb:
        head = cyl("head", r, r * .9, (0, 0, r * .45), "z", m, e, 14, 0.0004)
        cyl("headcap", r * .72, r * .25, (0, 0, r * 1.0), "z", m, e, 20, 0.0003)
        for k in range(14):
            a = 2 * math.pi * k / 14
            box(f"knurl{k}", (r * .16, r * .16, r * .8), (math.cos(a) * r, math.sin(a) * r, r * .45), m, e, 0.0002)
    else:
        head = cyl("head", r, r * .55, (0, 0, r * .275), "z", m, e, 20, r * .22)
    box("cross_a", (r * 1.25, r * .24, r * .12), (0, 0, r * (1.13 if thumb else .56)), "M_Chip", e, 0)
    box("cross_b", (r * .24, r * 1.25, r * .12), (0, 0, r * (1.13 if thumb else .56)), "M_Chip", e, 0)
    cyl("shaft", r * .45, length, (0, 0, -length / 2), "z", m, e, 10, 0)
    return e

KEEP = ("rotor", "slot_", "rgb", "screw_", "cscrew_", "conn_", "door", "cam", "anim", "port", "stick", "led", "dyn", "clip_", "cover_", "lever")
def is_special(o): return any(o.name.startswith(p) for p in KEEP)

def _bake(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(o.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    o.modifiers.clear(); o.data = me

def _collect(g):
    out = []
    for c in g.children:
        if is_special(c): continue
        if c.type == "MESH": out.append(c)
        out += _collect(c)
    return out

def consolidate(root):
    """Joins every plain mesh into its nearest special ancestor (or one body per root) to keep draw calls low."""
    meshes = [o for o in [root] + list(root.children_recursive) if o.type == "MESH"]
    for o in meshes: _bake(o)
    groups = [root] + [o for o in root.children_recursive if is_special(o)]
    for g in groups:
        members = _collect(g)
        if g.type == "MESH": target = g
        elif members: target = members[0]
        else: continue
        others = [m for m in members if m is not target]
        if not others: continue
        for m in [target] + others:
            for c in list(m.children):
                if c in others: continue
                if m is target and not is_special(c): continue
                mw = c.matrix_world.copy(); c.parent = target if is_special(c) else g; c.matrix_world = mw
        for m in others:
            for c in list(m.children):
                mw = c.matrix_world.copy(); c.parent = target; c.matrix_world = mw
        if target is not g:
            mw = target.matrix_world.copy(); target.parent = g; target.matrix_world = mw
        with bpy.context.temp_override(active_object=target, selected_editable_objects=[target] + others, selected_objects=[target] + others):
            bpy.ops.object.join()

def export(fname, root, join=True):
    if join: consolidate(root)
    for o in list(bpy.data.objects):
        if o.name.startswith("hole"): bpy.data.objects.remove(o)
    for o in bpy.context.scene.objects: o.select_set(False)
    root.select_set(True)
    for c in root.children_recursive: c.select_set(True)
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, fname + ".fbx"), use_selection=True, apply_unit_scale=True, apply_scale_options="FBX_SCALE_UNITS",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=False, use_mesh_modifiers=True, mesh_smooth_type="FACE",
                             add_leaf_bones=False, object_types={"MESH", "EMPTY"}, use_custom_props=False, path_mode="STRIP")
    print("EXPORTED", fname, flush=True)
