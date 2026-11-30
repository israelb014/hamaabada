#!/usr/bin/env python3
"""Downloads every CC0/OFL source asset into _dl/ (git-ignored). Re-running skips what is already there."""
import json, os, sys, urllib.request, zipfile, shutil
ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DL = os.path.join(ROOT, "_dl")
UA = {"User-Agent": "hamaabada-build/1.0"}
LOCAL = os.path.expanduser("~/work/_tools/dl_env")

def get(url, dest):
    if os.path.exists(dest) and os.path.getsize(dest) > 0: return dest
    os.makedirs(os.path.dirname(dest), exist_ok=True)
    print("GET", url, flush=True)
    with urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=120) as r, open(dest + ".part", "wb") as f:
        shutil.copyfileobj(r, f)
    os.replace(dest + ".part", dest); return dest

def jget(url): return json.load(urllib.request.urlopen(urllib.request.Request(url, headers=UA), timeout=60))

def ph_tex(name, res="2k"):
    d = os.path.join(DL, "tex", name)
    if os.path.isdir(os.path.join(LOCAL, "tex", name)) and not os.path.isdir(d):
        shutil.copytree(os.path.join(LOCAL, "tex", name), d); return
    files = jget(f"https://api.polyhaven.com/files/{name}")
    for key, out in (("Diffuse", "diff"), ("nor_gl", "nor"), ("arm", "arm")):
        if key in files: get(files[key][res]["jpg"]["url"], os.path.join(d, f"{out}_{res}.jpg"))

def ph_hdri(name, res="2k"):
    files = jget(f"https://api.polyhaven.com/files/{name}")
    get(files["hdri"][res]["hdr"]["url"], os.path.join(DL, "hdri", name + ".hdr"))

def ph_model(name, res="1k"):
    d = os.path.join(DL, "models", name)
    if os.path.isdir(os.path.join(LOCAL, "models", name)) and not os.path.isdir(d):
        shutil.copytree(os.path.join(LOCAL, "models", name), d); return
    g = jget(f"https://api.polyhaven.com/files/{name}")["gltf"][res]["gltf"]
    get(g["url"], os.path.join(d, name + ".gltf"))
    for rel, inc in g.get("include", {}).items(): get(inc["url"], os.path.join(d, rel))

def acg(name, res="1K"):
    d = os.path.join(DL, "acg", name)
    if os.path.isdir(d): return
    z = get(f"https://ambientcg.com/get?file={name}_{res}-JPG.zip", os.path.join(DL, "acg", name + ".zip"))
    zipfile.ZipFile(z).extractall(d)

def main():
    get("https://github.com/google/fonts/raw/main/ofl/rubik/Rubik%5Bwght%5D.ttf", f"{DL}/fonts/Rubik-VF.ttf")
    get("https://github.com/google/fonts/raw/main/ofl/rubik/OFL.txt", f"{DL}/fonts/OFL-Rubik.txt")
    get("https://github.com/google/fonts/raw/main/ofl/heebo/Heebo%5Bwght%5D.ttf", f"{DL}/fonts/Heebo-VF.ttf")
    get("https://github.com/google/fonts/raw/main/ofl/heebo/OFL.txt", f"{DL}/fonts/OFL-Heebo.txt")
    z = get("https://github.com/pnarimani/RTLTMPro/archive/refs/heads/master.zip", f"{DL}/rtltmpro.zip")
    if not os.path.isdir(f"{DL}/rtltmpro"): zipfile.ZipFile(z).extractall(f"{DL}/rtltmpro")
    for h in ["phone_shop", "small_workshop", "unfinished_office_night"]: ph_hdri(h)
    for t in ["wood_table_001", "terrazzo_tiles", "painted_plaster_wall", "grey_plaster", "concrete_floor_painted", "dark_wood", "laminate_floor_02", "white_plaster_02"]: ph_tex(t)
    for m in ["desk_lamp_arm_01", "screwdriver", "screwdrivers_02", "pliers", "flathead_screwdriver", "metal_toolbox",
              "metal_tool_chest", "tool_cart", "steel_frame_shelves_01", "potted_plant_02", "potted_plant_04", "wall_clock",
              "cardboard_box_01", "office_notepads", "lubricant_spray", "measuring_tape_01", "mounted_fluorescent_lights",
              "drawer_cabinet", "metal_stool_01", "multi_cleaner_bottle", "metal_office_desk", "industrial_wall_lamp",
              "hanging_industrial_lamp", "plastic_crate_01", "standing_picture_frame_01", "wooden_bookshelf_worn",
              # v1.2.0: third bench, stock room, coffee corner, certificate wall, reception room
              "Sofa_01", "modern_arm_chair_01", "CoffeeCart_01", "modern_coffee_table_01", "vintage_electric_kettle",
              "fancy_picture_frame_01", "hanging_picture_frame_01", "hanging_picture_frame_02", "hanging_picture_frame_03",
              "steel_frame_shelves_02", "steel_frame_shelves_03", "wooden_display_shelves_01", "potted_plant_01",
              "metal_trash_can", "plastic_crate_02", "television_02", "modern_ceiling_lamp_01", "boombox", "side_table_01",
              "metal_stool_02", "bench_vice_01", "classic_laptop", "binder_notebook", "clipboard"]:
        try: ph_model(m)
        except Exception as e: print("MODEL FAIL", m, e)
    for a in ["Metal009", "Metal012", "Rubber004", "Plastic006", "Metal046B", "PaintedMetal004", "Fabric048"]:
        try: acg(a)
        except Exception as e: print("ACG FAIL", a, e)
    print("FETCH DONE")

if __name__ == "__main__": main()
