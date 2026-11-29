"""Converts the Poly Haven glTF props in _dl/models to FBX for Unity, with one texture folder per prop.
blender -b --python tools/blender/convert_decor.py -- name1 name2 ...
Writes Assets/Models/Decor/<name>.fbx, Assets/Art/Decor/<name>/<mat>_{albedo,normal,arm}.jpg and decor.json (material -> textures)."""
import bpy, sys, os, json, shutil
ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
names = sys.argv[sys.argv.index("--") + 1:]
index = {}
jpath = os.path.join(ROOT, "Assets/Art/Decor/decor.json")
if os.path.exists(jpath): index = json.load(open(jpath))
for name in names:
    bpy.ops.wm.read_factory_settings(use_empty=True)
    src = os.path.join(ROOT, "_dl/models", name, name + ".gltf")
    if not os.path.exists(src): print("MISSING", name); continue
    bpy.ops.import_scene.gltf(filepath=src)
    outdir = os.path.join(ROOT, "Assets/Art/Decor", name); os.makedirs(outdir, exist_ok=True)
    for i, m in enumerate(bpy.data.materials):
        if not m.use_nodes: continue
        new = f"D_{name}_{i}"
        entry = {}
        bsdf = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
        def img_from(sock):
            stack = [sock]
            while stack:
                s = stack.pop()
                for l in s.links:
                    n = l.from_node
                    if n.type == "TEX_IMAGE" and n.image: return n.image
                    stack += [x for x in n.inputs if x.is_linked]
            return None
        if bsdf:
            for key, sock in (("albedo", "Base Color"), ("normal", "Normal"), ("arm", "Roughness")):
                img = img_from(bsdf.inputs[sock])
                if img and img.filepath:
                    p = bpy.path.abspath(img.filepath)
                    ext = os.path.splitext(p)[1]
                    dst = os.path.join(outdir, f"{i}_{key}{ext}")
                    shutil.copy(p, dst); entry[key] = os.path.relpath(dst, ROOT)
            entry["alpha"] = bsdf.inputs["Alpha"].is_linked
        m.name = new
        index[new] = entry
    for o in bpy.data.objects: o.select_set(o.type in ("MESH", "EMPTY"))
    os.makedirs(os.path.join(ROOT, "Assets/Models/Decor"), exist_ok=True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(ROOT, "Assets/Models/Decor", name + ".fbx"), use_selection=True, apply_unit_scale=True,
                             apply_scale_options="FBX_SCALE_UNITS", axis_forward="-Z", axis_up="Y", use_mesh_modifiers=True, path_mode="STRIP",
                             object_types={"MESH", "EMPTY"}, add_leaf_bones=False)
    print("DECOR", name, flush=True)
json.dump(index, open(jpath, "w"), indent=1)
