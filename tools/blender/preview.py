"""Renders quick Cycles previews of exported FBX models, optionally assembled at their slots.
blender -b --python tools/blender/preview.py -- out.png case_tower:mb_atx@slot_mb:cpu_intol@slot_cpu ...
Each argument after the output is 'model' or 'model@slot' (slot searched in all models already placed)."""
import bpy, sys, os, math
from mathutils import Vector, Matrix
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
COL = {"Steel": (.03, .03, .035, .6, .4), "Glass": (.6, .7, .75, 0, .05), "Mesh": (.02, .02, .02, .3, .6), "PlasticBlack": (.02, .02, .022, 0, .5),
       "PlasticWhite": (.8, .8, .8, 0, .4), "PlasticGrey": (.3, .3, .32, 0, .5), "Rubber": (.01, .01, .01, 0, .9), "Aluminium": (.8, .8, .82, 1, .3),
       "AluDark": (.12, .12, .13, 1, .35), "Copper": (.9, .5, .3, 1, .25), "Nickel": (.85, .85, .85, 1, .15), "PCB": (.05, .06, .07, 0, .4),
       "Gold": (1, .75, .3, 1, .2), "FanBlade": (.03, .03, .03, 0, .4), "RGB": (0, 1, .9, 0, .5), "Lbl": (.3, .3, .3, 0, .5), "Chip": (.02, .02, .02, 0, .3),
       "Capacitor": (.6, .6, .6, 1, .3), "Choke": (.2, .2, .2, 0, .5), "Shroud": (.05, .05, .055, 0, .45), "Beige": (.7, .6, .45, 0, .5), "Red": (.6, .05, .05, 0, .5)}

def matfor(name):
    for k, v in COL.items():
        if k in name: return v
    return (.5, .5, .5, 0, .5)

def setup_mats():
    for m in bpy.data.materials:
        m.use_nodes = True
        b = m.node_tree.nodes.get("Principled BSDF") or m.node_tree.nodes.new("ShaderNodeBsdfPrincipled")
        c = matfor(m.name)
        b.inputs["Base Color"].default_value = (*c[:3], 1); b.inputs["Metallic"].default_value = c[3]; b.inputs["Roughness"].default_value = c[4]
        if "RGB" in m.name:
            b.inputs["Emission Color"].default_value = (0, 1, .9, 1); b.inputs["Emission Strength"].default_value = 4
        if "Glass" in m.name:
            b.inputs["Alpha"].default_value = .25
        out = m.node_tree.nodes.get("Material Output") or m.node_tree.nodes.new("ShaderNodeOutputMaterial")
        m.node_tree.links.new(b.outputs[0], out.inputs[0])

def imp(name):
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ROOT, "Assets/Resources/Models", name + ".fbx"), axis_forward="-Z", axis_up="Y")
    new = [o for o in bpy.data.objects if o not in before]
    roots = [o for o in new if o.parent is None]
    return roots[0], new

def main():
    args = sys.argv[sys.argv.index("--") + 1:]
    out, specs = args[0], args[1:]
    bpy.ops.wm.read_factory_settings(use_empty=True)
    placed = []
    hide_doors = "nodoor" in specs
    specs = [s for s in specs if s != "nodoor"]
    for s in specs:
        name, _, slot = s.partition("@")
        root, objs = imp(name)
        if slot:
            target = next((o for o in reversed(placed) if o.name.split(".")[0] == slot), None)
            if target is None: print("NO SLOT", slot); continue
            bpy.context.view_layer.update()
            root.matrix_world = Matrix.Translation(target.matrix_world.translation) @ root.matrix_world
        placed += objs
    for o in list(bpy.data.objects):
        if hide_doors and o.name.startswith("door"): o.hide_render = True
    setup_mats()
    bpy.context.view_layer.update()
    pts = [o.matrix_world @ Vector(c) for o in bpy.data.objects if o.type == "MESH" and not o.hide_render for c in o.bound_box]
    lo = Vector([min(p[i] for p in pts) for i in range(3)]); hi = Vector([max(p[i] for p in pts) for i in range(3)])
    ctr = (lo + hi) / 2; size = (hi - lo).length
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); bpy.context.scene.collection.objects.link(cam)
    cam.data.lens = 50
    d = Vector((-.55, -1, .45)).normalized() * size * 1.6
    cam.location = ctr + d
    cam.rotation_euler = (ctr - cam.location).to_track_quat("-Z", "Y").to_euler()
    bpy.context.scene.camera = cam
    for loc, e in (((2, -3, 4), 800), ((-3, -2, 2), 300), ((0, 3, 3), 300)):
        L = bpy.data.objects.new("l", bpy.data.lights.new("l", "AREA")); L.data.energy = e * size * size; L.data.size = 2
        L.location = ctr + Vector(loc) * size; L.rotation_euler = (ctr - L.location).to_track_quat("-Z", "Y").to_euler()
        bpy.context.scene.collection.objects.link(L)
    w = bpy.data.worlds.new("w"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.05, .07, .1, 1)
    bpy.context.scene.world = w
    sc = bpy.context.scene; sc.render.engine = "CYCLES"; sc.cycles.samples = 24; sc.cycles.device = "CPU"
    sc.render.resolution_x, sc.render.resolution_y = 900, 700; sc.render.filepath = out
    bpy.ops.render.render(write_still=True)

main()
