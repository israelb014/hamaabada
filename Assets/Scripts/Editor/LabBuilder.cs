using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hamaabada.EditorTools
{
    /// Builds the lab scene: room, benches, props, lights, probes, post-processing and the App object.
    /// Objects that upgrades switch on live under "UPG_<id>" roots; runtime code finds stations and anchors by name.
    public static class LabBuilder
    {
        const StaticEditorFlags Static = StaticEditorFlags.ContributeGI | StaticEditorFlags.ReflectionProbeStatic | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic | StaticEditorFlags.OccludeeStatic;
        static Transform env;

        static Material M(string n) => AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/" + n + ".mat");

        static GameObject Place(string model, Vector3 pos, float rotY = 0, float scale = 1, Transform parent = null, bool isStatic = true, Vector3? rot = null)
        {
            string path = File.Exists("Assets/Resources/Models/" + model + ".fbx") ? "Assets/Resources/Models/" + model + ".fbx" : "Assets/Models/Decor/" + model + ".fbx";
            var src = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src == null) { Debug.LogError("MODEL MISSING " + model); return new GameObject(model); }
            var g = (GameObject)PrefabUtility.InstantiatePrefab(src);
            PrefabUtility.UnpackPrefabInstance(g, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            ModelLib.Normalize(g.transform);
            g.transform.SetParent(parent ? parent : env, false);
            g.transform.localPosition = pos; g.transform.localRotation = Quaternion.Euler(rot ?? new Vector3(0, rotY, 0)); g.transform.localScale = Vector3.one * scale;
            foreach (var t in g.GetComponentsInChildren<Transform>(true))
            {
                if (isStatic && !t.name.StartsWith("rgb") && !t.name.StartsWith("dyn")) GameObjectUtility.SetStaticEditorFlags(t.gameObject, Static);
                var r = t.GetComponent<MeshRenderer>();
                if (r) { r.shadowCastingMode = ShadowCastingMode.On; r.receiveGI = isStatic ? ReceiveGI.Lightmaps : ReceiveGI.LightProbes; }
            }
            return g;
        }

        static GameObject Cube(string name, Vector3 pos, Vector3 size, string mat, Transform parent = null, Vector2? tile = null)
        {
            var g = GameObject.CreatePrimitive(PrimitiveType.Cube);
            g.name = name; g.transform.SetParent(parent ? parent : env, false);
            g.transform.localPosition = pos; g.transform.localScale = size;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = M(mat);
            Object.DestroyImmediate(g.GetComponent<Collider>());
            GameObjectUtility.SetStaticEditorFlags(g, Static);
            // world-scaled UVs: give the cube its own mesh with UVs in metres
            var mf = g.GetComponent<MeshFilter>();
            var mesh = Object.Instantiate(mf.sharedMesh); mesh.name = name + "_mesh";
            var v = mesh.vertices; var n = mesh.normals; var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var p = Vector3.Scale(v[i], size); var a = n[i];
                uv[i] = Mathf.Abs(a.x) > .5f ? new Vector2(p.z, p.y) : Mathf.Abs(a.y) > .5f ? new Vector2(p.x, p.z) : new Vector2(p.x, p.y);
            }
            mesh.uv = uv; Unwrapping.GenerateSecondaryUVSet(mesh);
            Directory.CreateDirectory("Assets/Scenes/Meshes");
            AssetDatabase.CreateAsset(mesh, "Assets/Scenes/Meshes/" + name + ".asset");
            mf.sharedMesh = mesh;
            return g;
        }

        /// A flat picture on the back wall (the quad faces the room).
        static void Poster(string tex, Vector3 pos, float w, float h, float rotY = 0, Transform parent = null)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(q.GetComponent<Collider>());
            q.name = tex; q.transform.SetParent(parent ? parent : env, false); q.transform.localPosition = pos; q.transform.localScale = new Vector3(w, h, 1);
            q.transform.localRotation = Quaternion.Euler(0, rotY, 0);
            q.GetComponent<MeshRenderer>().sharedMaterial = M("M_" + tex);
            q.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            // the frame sits clearly behind the picture: two faces in one plane fight for the depth buffer and flicker
            var f = Cube(tex + "_frame", pos + Quaternion.Euler(0, rotY, 0) * new Vector3(0, 0, .006f), new Vector3(w + .04f, h + .04f, .006f), "M_AluDark", parent);
            f.transform.localRotation = Quaternion.Euler(0, rotY, 0);
        }

        /// A cube that is not part of the bake: things that appear or disappear with upgrades.
        static GameObject Dyn(string name, Vector3 pos, Vector3 size, string mat, Transform parent)
        {
            var g = Cube(name, pos, size, mat, parent); GameObjectUtility.SetStaticEditorFlags(g, 0); return g;
        }

        /// Product boxes show their label once per face instead of the metre-scaled wall mapping.
        static void Retile(GameObject g, Vector3 size)
        {
            var mf = g.GetComponent<MeshFilter>(); var mesh = mf.sharedMesh;
            var v = mesh.vertices; var n = mesh.normals; var uv = new Vector2[v.Length];
            for (int i = 0; i < v.Length; i++) { var a = n[i]; var p = v[i]; uv[i] = Mathf.Abs(a.x) > .5f ? new Vector2(p.z + .5f, p.y + .5f) : Mathf.Abs(a.y) > .5f ? new Vector2(p.x + .5f, p.z + .5f) : new Vector2(a.z < 0 ? p.x + .5f : .5f - p.x, p.y + .5f); }
            mesh.uv = uv; EditorUtility.SetDirty(mesh);
        }

        static Light AddLight(string name, LightType type, Vector3 pos, Vector3 euler, Color c, float intensity, float range, float angle = 60, LightmapBakeType bake = LightmapBakeType.Mixed, LightShadows shadows = LightShadows.Soft, Transform parent = null)
        {
            var g = new GameObject(name); g.transform.SetParent(parent ? parent : env, false);
            g.transform.localPosition = pos; g.transform.localEulerAngles = euler;
            var l = g.AddComponent<Light>();
            l.type = type; l.color = c; l.intensity = intensity; l.range = range; l.spotAngle = angle; l.innerSpotAngle = angle * .55f;
            l.lightmapBakeType = bake; l.shadows = shadows; l.shadowStrength = .9f; l.shadowBias = .02f; l.shadowNormalBias = .2f;
            var ad = g.AddComponent<UniversalAdditionalLightData>();
            ad.softShadowQuality = SoftShadowQuality.UsePipelineSettings;
            return l;
        }

        static Transform Group(string name, Transform parent = null)
        {
            var g = new GameObject(name); g.transform.SetParent(parent ? parent : env, false); return g.transform;
        }

        public static void BuildScene()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            if (Directory.Exists("Assets/Scenes/Meshes")) AssetDatabase.DeleteAsset("Assets/Scenes/Meshes");
            env = new GameObject("Lab").transform;

            // ---- room 8 x 6.5 x 3 m; the main bench sits against the back wall (z = 1.33)
            Cube("floor", new Vector3(0, -.05f, -1.4f), new Vector3(8, .1f, 5.5f), "M_Floor");
            Cube("ceiling", new Vector3(0, 3.05f, -1.4f), new Vector3(8, .1f, 5.5f), "M_Ceiling");
            Cube("wall_back", new Vector3(0, 1.5f, 1.4f), new Vector3(8, 3, .1f), "M_Wall");
            Cube("wall_front", new Vector3(0, 1.5f, -4.2f), new Vector3(8, 3, .1f), "M_Wall");
            // left wall with a doorway (z -4.15 .. -2.75, 2.15 m high) to the reception room that the "bigger lab" upgrade opens
            Cube("wall_left_a", new Vector3(-4.05f, 1.5f, -.7f), new Vector3(.1f, 3, 4.1f), "M_Wall");
            Cube("wall_left_top", new Vector3(-4.05f, 2.575f, -3.45f), new Vector3(.1f, .85f, 1.4f), "M_Wall");
            Cube("door_frame_t", new Vector3(-4.0f, 2.17f, -3.45f), new Vector3(.16f, .05f, 1.46f), "M_AluDark");
            Cube("door_frame_a", new Vector3(-4.0f, 1.075f, -2.74f), new Vector3(.16f, 2.15f, .05f), "M_AluDark");
            Cube("door_frame_b", new Vector3(-4.0f, 1.075f, -4.13f), new Vector3(.16f, 2.15f, .05f), "M_AluDark");
            // right wall with a window opening (z -2.2 .. -0.2, y 0.9 .. 2.4)
            Cube("wall_right_a", new Vector3(4.05f, 1.5f, -3.2f), new Vector3(.1f, 3, 2f), "M_Wall");
            Cube("wall_right_b", new Vector3(4.05f, 1.5f, .6f), new Vector3(.1f, 3, 1.6f), "M_Wall");
            Cube("wall_right_c", new Vector3(4.05f, .45f, -1.2f), new Vector3(.1f, .9f, 2f), "M_Wall");
            Cube("wall_right_d", new Vector3(4.05f, 2.7f, -1.2f), new Vector3(.1f, .6f, 2f), "M_Wall");
            Cube("window_view", new Vector3(4.2f, 1.65f, -1.2f), new Vector3(.02f, 1.5f, 2f), "M_Window");
            Cube("window_frame_t", new Vector3(4.0f, 2.42f, -1.2f), new Vector3(.08f, .04f, 2.04f), "M_AluDark");
            Cube("window_frame_b", new Vector3(4.0f, .88f, -1.2f), new Vector3(.12f, .04f, 2.04f), "M_AluDark");
            Cube("window_frame_m", new Vector3(4.0f, 1.65f, -1.2f), new Vector3(.06f, 1.5f, .04f), "M_AluDark");
            Cube("skirting", new Vector3(0, .05f, 1.34f), new Vector3(8, .1f, .02f), "M_DarkWood");
            Cube("wainscot", new Vector3(0, .6f, 1.345f), new Vector3(8, 1.2f, .01f), "M_WallDark");

            // ---- main bench and its props. The left half of the mat stays clear: removed panels and covers are laid there.
            var b1 = Group("Bench1"); b1.localPosition = new Vector3(0, 0, .9f);
            Place("bench", Vector3.zero, 0, 1, b1);
            Place("monitor", new Vector3(.66f, .76f, .2f), -14, 1, b1);
            Place("keyboard_mouse", new Vector3(.62f, .76f, -.14f), -6, 1, b1);
            Place("bench_psu", new Vector3(-.12f, 1.69f, .27f), 0, 1, b1);
            Place("desk_lamp_arm_01", new Vector3(-.9f, .76f, .3f), 150, 1, b1);
            Place("screwdrivers_02", new Vector3(.34f, .763f, .31f), 80, 1, b1);
            Place("measuring_tape_01", new Vector3(.9f, .763f, .3f), 30, 1, b1);
            Place("multi_cleaner_bottle", new Vector3(-.55f, 1.69f, .27f), 0, 1, b1);
            Place("lubricant_spray", new Vector3(-.4f, 1.69f, .27f), 40, 1, b1);
            Place("cardboard_box_01", new Vector3(.55f, 1.69f, .27f), 10, .6f, b1);
            Place("pliers", new Vector3(-.2f, 1.25f, .38f), 0, 1, b1, true, new Vector3(-90, 0, 90));
            Place("screwdriver", new Vector3(-.05f, 1.25f, .38f), 0, 1, b1, true, new Vector3(-90, 0, 90));
            Place("flathead_screwdriver", new Vector3(.05f, 1.25f, .38f), 0, 1, b1, true, new Vector3(-90, 0, 90));
            Place("metal_stool_01", new Vector3(-.75f, 0, -.85f), 20, 1, b1);
            var slot1 = new GameObject("DeviceAnchor"); slot1.transform.SetParent(b1, false); slot1.transform.localPosition = new Vector3(-.02f, .765f, -.03f);
            var mon1 = new GameObject("MonitorAnchor"); mon1.transform.SetParent(b1, false); mon1.transform.localPosition = new Vector3(.66f, 1.1f, .2f);

            // ---- room props
            Place("tool_cart", new Vector3(1.35f, 0, .8f), -90);
            Place("wall_clock", new Vector3(-.3f, 2.4f, 1.34f), 0, 1, null, true, new Vector3(-90, 0, 0));
                                    Place("plastic_crate_01", new Vector3(-1.0f, 0, 1.0f), 15);
            Place("industrial_wall_lamp", new Vector3(-4.0f, 2.0f, -1.0f), 90);

            // ---- things that make the lab look used: posters, a price board, boxes of stock, a rug
            Poster("poster_prices", new Vector3(-2.35f, 2.32f, 1.336f), .9f, 1.0f);
            Poster("poster_safety", new Vector3(-1.45f, 2.3f, 1.336f), .62f, .52f);
            Poster("poster_gpu", new Vector3(3.2f, 1.9f, 1.336f), .9f, .8f);
            Cube("rug", new Vector3(0, .008f, -.6f), new Vector3(2.6f, .016f, 1.5f), "M_Rug");
            Cube("whiteboard", new Vector3(-3.99f, 1.6f, -1.6f), new Vector3(.012f, 1.0f, 1.5f), "M_Whiteboard");
            Cube("whiteboard_frame", new Vector3(-4.0f, 1.6f, -1.6f), new Vector3(.012f, 1.06f, 1.56f), "M_AluDark");
            (string m, Vector3 p, Vector3 s, float r)[] boxes =
            {
                ("box_gpu", new Vector3(1.32f, .93f, .78f), new Vector3(.34f, .2f, .12f), 8), ("box_psu", new Vector3(1.36f, .9f, .98f), new Vector3(.2f, .14f, .26f), -12),
                ("box_cpu", new Vector3(1.3f, .52f, .7f), new Vector3(.12f, .12f, .12f), 20), ("box_amb", new Vector3(1.42f, .52f, .86f), new Vector3(.12f, .12f, .12f), -6),
                ("box_ram", new Vector3(1.3f, .5f, 1.0f), new Vector3(.2f, .08f, .1f), 30), ("box_ssd", new Vector3(.86f, 1.74f, 1.17f), new Vector3(.14f, .1f, .1f), 15),
            };
            int bi = 0;
            foreach (var (m, p, sz, r) in boxes) { var bx = Cube("stockbox" + bi++, p, sz, "M_" + m); bx.transform.localRotation = Quaternion.Euler(0, r, 0); Retile(bx, sz); }

            // ---- upgrade groups (switched on by Lab.cs)
            var u = Group("Upgrades");
            var g2 = Group("UPG_bench2", u); g2.localPosition = new Vector3(2.35f, 0, .9f);
            Place("bench", Vector3.zero, 0, 1, g2);
            Place("monitor", new Vector3(.62f, .76f, .2f), -14, 1, g2);
            Place("desk_lamp_arm_01", new Vector3(-.88f, .76f, .1f), 150, 1, g2);
            var slot2 = new GameObject("DeviceAnchor"); slot2.transform.SetParent(g2, false); slot2.transform.localPosition = new Vector3(-.02f, .765f, -.03f);
            var mon2 = new GameObject("MonitorAnchor"); mon2.transform.SetParent(g2, false); mon2.transform.localPosition = new Vector3(.62f, 1.1f, .2f);
            Place("tool_compressor", new Vector3(-1.05f, 0, 1.0f), 25, 1, Group("UPG_air", u));
            var air = Place("tool_airduster", new Vector3(-.5f, .763f, 1.2f), 0, 1, Group("UPG_air_can", u));
            Place("tool_thermalcam", new Vector3(.15f, 1.69f, 1.17f), 200, 1, Group("UPG_thermal", u));
            Place("tool_multimeter", new Vector3(-.33f, .763f, 1.2f), -12, 1, Group("UPG_meter", u));
            Place("tool_postcard", new Vector3(.2f, .763f, 1.22f), 30, 1, Group("UPG_post", u));
            Place("tool_solder", new Vector3(-.7f, .763f, 1.18f), 14, 1, Group("UPG_solder", u));
            Place("tool_heatgun", new Vector3(.9f, .763f, 1.12f), 160, 1, Group("UPG_heatgun", u));
            var sh = Group("UPG_shelves", u);
            Place("steel_frame_shelves_01", new Vector3(-3.72f, 0, -.6f), 90, .1f, sh);   // the source model is ten times life size
            Place("shelf_unit", new Vector3(-3.6f, 0, -2.0f), 90, 1, sh);
            for (int i = 0; i < 4; i++) Place("cardboard_box_01", new Vector3(-3.6f, .17f + (i % 2) * .45f, -2.3f + (i / 2) * .5f), i * 17, .7f, sh);
            var d1 = Group("UPG_decor1", u);
            Place("potted_plant_04", new Vector3(2.0f, .76f, 1.12f), 0, 1, d1);
            Place("standing_picture_frame_01", new Vector3(-.75f, 1.69f, 1.17f), 190, 1, d1);
            Place("wooden_bookshelf_worn", new Vector3(3.72f, 0, -3.3f), 270, 1, d1);   // by the right wall near the door: beside bench 2 it stood between the camera and the device
            var d2 = Group("UPG_decor2", u);
            var neon = GameObject.CreatePrimitive(PrimitiveType.Quad); Object.DestroyImmediate(neon.GetComponent<Collider>());
            neon.name = "NeonSign"; neon.transform.SetParent(d2, false); neon.transform.localPosition = new Vector3(1.2f, 2.3f, 1.334f); neon.transform.localScale = new Vector3(1.5f, .47f, 1);
            neon.GetComponent<MeshRenderer>().sharedMaterial = M("M_Neon"); neon.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            AddLight("neon_glow", LightType.Point, new Vector3(1.2f, 2.2f, 1.1f), Vector3.zero, new Color(.2f, 1f, .9f), .5f, 2.2f, 0, LightmapBakeType.Realtime, LightShadows.None, d2);

            // ---- v1.2.0 upgrades
            // what stands on the left of the main bench until the third bench takes the place
            var nb3 = Group("UPG_nobench3", u);
            Place("metal_tool_chest", new Vector3(-1.55f, 0, 1.05f), 0, 1, nb3, false);
            Place("potted_plant_02", new Vector3(-2.2f, 0, 1.0f), 0, 1, nb3, false);
            Place("drawer_cabinet", new Vector3(-3.4f, 0, 1.08f), 0, 1, nb3, false);
            var g3 = Group("UPG_bench3", u); g3.localPosition = new Vector3(-2.35f, 0, .9f);
            Place("bench", Vector3.zero, 0, 1, g3, false);
            Place("monitor", new Vector3(.62f, .76f, .2f), -14, 1, g3, false);
            Place("desk_lamp_arm_01", new Vector3(-.88f, .76f, .1f), 150, 1, g3, false);
            Place("bench_vice_01", new Vector3(-.82f, .86f, -.22f), 200, 1, g3, false);
            var slot3 = new GameObject("DeviceAnchor"); slot3.transform.SetParent(g3, false); slot3.transform.localPosition = new Vector3(-.02f, .765f, -.03f);
            var mon3 = new GameObject("MonitorAnchor"); mon3.transform.SetParent(g3, false); mon3.transform.localPosition = new Vector3(.62f, 1.1f, .2f);
            AddLight("bench3_bar", LightType.Spot, new Vector3(-2.35f, 1.62f, .82f), new Vector3(80, 0, 0), new Color(1f, .97f, .92f), 5.5f, 4f, 120, LightmapBakeType.Realtime, LightShadows.Soft, g3);
            AddLight("bench3_key", LightType.Spot, new Vector3(-2.8f, 2.3f, -.5f), new Vector3(52, 22, 0), new Color(1f, .96f, .9f), 9f, 6f, 60, LightmapBakeType.Realtime, LightShadows.None, g3);

            // the parts store room: tall racks with boxed stock along the front wall
            var stock = Group("UPG_stock", u);
            // a row of narrow racks
            for (int i = 0; i < 4; i++) Place("steel_frame_shelves_02", new Vector3(-2.55f + i * .66f, 0, -3.85f), 0, 1, stock, false);
            Place("steel_frame_shelves_02", new Vector3(.25f, 0, -3.85f), 0, 1, stock, false);
            Place("plastic_crate_02", new Vector3(-3.2f, 0, -3.7f), 12, 1, stock, false);
            Place("plastic_crate_02", new Vector3(-3.2f, .25f, -3.7f), -8, 1, stock, false);
            Place("cardboard_box_01", new Vector3(.75f, 0, -3.8f), 20, .9f, stock, false);
            Place("cardboard_box_01", new Vector3(.72f, .42f, -3.82f), -15, .7f, stock, false);
            int sb = 0;
            foreach (var (m, bp, bs, br) in new (string, Vector3, Vector3, float)[]
            {
                ("box_gpu", new Vector3(-2.3f, .1f, -3.42f), new Vector3(.34f, .2f, .12f), 4), ("box_gpu", new Vector3(-2.28f, .3f, -3.42f), new Vector3(.34f, .2f, .12f), -6),
                ("box_psu", new Vector3(-1.6f, .07f, -3.4f), new Vector3(.2f, .14f, .26f), 10), ("box_amb", new Vector3(-1.15f, .06f, -3.42f), new Vector3(.12f, .12f, .12f), 0),
                ("box_cpu", new Vector3(-.98f, .06f, -3.44f), new Vector3(.12f, .12f, .12f), 25), ("box_ram", new Vector3(-1.6f, .18f, -3.4f), new Vector3(.2f, .08f, .1f), 0),
            }) { var bx = Dyn("storebox" + sb++, bp, bs, "M_" + m, stock); bx.transform.localRotation = Quaternion.Euler(0, br, 0); Retile(bx, bs); }

            // the coffee corner for waiting customers
            var d3 = Group("UPG_decor3", u);
            Place("Sofa_01", new Vector3(2.0f, 0, -3.72f), 0, 1, d3, false);
            Place("modern_coffee_table_01", new Vector3(2.0f, 0, -2.85f), 90, 1, d3, false);
            Place("side_table_01", new Vector3(3.15f, 0, -3.8f), 0, 1, d3, false);
            Place("vintage_electric_kettle", new Vector3(3.15f, .55f, -3.8f), 30, 1, d3, false);
            Place("potted_plant_01", new Vector3(.95f, 0, -3.8f), 0, 1, d3, false);
            Place("binder_notebook", new Vector3(2.0f, .39f, -2.85f), 25, 1, d3, false);

            // certificates and framed pictures
            var d4 = Group("UPG_decor4", u);
            Poster("cert_tech", new Vector3(-3.99f, 2.15f, .75f), .62f, .46f, 270, d4);
            Poster("cert_phone", new Vector3(-3.99f, 2.15f, .05f), .62f, .46f, 270, d4);
            Poster("cert_best", new Vector3(-3.99f, 1.6f, .4f), .62f, .46f, 270, d4);
            Place("hanging_picture_frame_02", new Vector3(3.99f, 1.9f, .75f), 270, 1, d4, false);
            Place("hanging_picture_frame_03", new Vector3(3.99f, 1.95f, .15f), 270, 1, d4, false);

            // coloured LED strips and a lit display shelf
            var d5 = Group("UPG_decor5", u);
            Dyn("led_back", new Vector3(0, 2.93f, 1.33f), new Vector3(7.9f, .025f, .025f), "M_LedTeal", d5).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Dyn("led_right", new Vector3(3.98f, 2.93f, .6f), new Vector3(.025f, .025f, 1.5f), "M_LedPink", d5).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Dyn("led_left", new Vector3(-3.98f, 2.93f, -.7f), new Vector3(.025f, .025f, 4.0f), "M_LedPink", d5).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            Dyn("led_skirt", new Vector3(0, .12f, 1.325f), new Vector3(7.9f, .02f, .02f), "M_LedTeal", d5).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            AddLight("led_glow_a", LightType.Point, new Vector3(-1.5f, 2.7f, 1.0f), Vector3.zero, new Color(.2f, 1f, .9f), .7f, 3.2f, 0, LightmapBakeType.Realtime, LightShadows.None, d5);
            AddLight("led_glow_b", LightType.Point, new Vector3(3.5f, 2.7f, .4f), Vector3.zero, new Color(1f, .3f, .7f), .7f, 3f, 0, LightmapBakeType.Realtime, LightShadows.None, d5);
            Place("wooden_display_shelves_01", new Vector3(3.78f, 0, -2.75f), 0, 1, d5, false);

            // the manufacturers' authorisation plaque by the window, and a photo of the second branch
            var au = Group("UPG_authorized", u);
            Poster("sign_authorized", new Vector3(3.2f, 2.62f, 1.336f), .9f, .42f, 0, au);
            var brn = Group("UPG_branch", u);
            Poster("photo_branch", new Vector3(-3.99f, 2.25f, 1.08f), .5f, .38f, 270, brn);

            // the reception room behind the door in the left wall; until it is bought the door is shut
            var nbl = Group("UPG_nobiglab", u);
            Dyn("door_closed", new Vector3(-4.03f, 1.075f, -3.45f), new Vector3(.05f, 2.15f, 1.38f), "M_DarkWood", nbl);
            Dyn("door_handle", new Vector3(-3.99f, 1.05f, -2.95f), new Vector3(.03f, .12f, .03f), "M_AluDark", nbl);
            Poster("sign_store", new Vector3(-3.995f, 1.65f, -3.45f), .6f, .22f, 270, nbl);
            var rc = Group("UPG_biglab", u);
            Cube("rc_floor", new Vector3(-5.9f, -.05f, -2.4f), new Vector3(3.6f, .1f, 3.6f), "M_Floor", rc);
            Cube("rc_ceiling", new Vector3(-5.9f, 3.05f, -2.4f), new Vector3(3.6f, .1f, 3.6f), "M_Ceiling", rc);
            Cube("rc_wall_back", new Vector3(-5.9f, 1.5f, -.6f), new Vector3(3.6f, 3, .1f), "M_Wall", rc);
            Cube("rc_wall_front", new Vector3(-5.9f, 1.5f, -4.2f), new Vector3(3.6f, 3, .1f), "M_Wall", rc);
            Cube("rc_wall_left", new Vector3(-7.7f, 1.5f, -2.4f), new Vector3(.1f, 3, 3.7f), "M_Wall", rc);
            Cube("rc_ledpanel", new Vector3(-5.9f, 2.99f, -2.4f), new Vector3(1.2f, .03f, .6f), "M_LightPanel", rc);
            AddLight("rc_panel", LightType.Spot, new Vector3(-5.9f, 2.92f, -2.4f), new Vector3(90, 0, 0), new Color(1f, .98f, .95f), 16f, 7f, 150, LightmapBakeType.Baked, LightShadows.Soft, rc);
            // the reception counter
            Cube("rc_counter", new Vector3(-6.1f, .5f, -2.4f), new Vector3(.6f, 1.0f, 1.8f), "M_AluDark", rc);
            Cube("rc_counter_top", new Vector3(-6.08f, 1.02f, -2.4f), new Vector3(.72f, .04f, 1.92f), "M_DarkWood", rc);
            Place("classic_laptop", new Vector3(-6.1f, 1.04f, -2.2f), 100, .6f, rc);
            Place("clipboard", new Vector3(-6.0f, 1.04f, -2.9f), 60, 1, rc);
            Place("steel_frame_shelves_02", new Vector3(-7.35f, 0, -1.2f), 90, 1, rc);
            Place("steel_frame_shelves_02", new Vector3(-7.35f, 0, -3.6f), 90, 1, rc);
            Place("modern_arm_chair_01", new Vector3(-4.9f, 0, -1.25f), 200, 1, rc);
            Place("potted_plant_01", new Vector3(-4.5f, 0, -3.8f), 0, 1, rc);
            Place("metal_trash_can", new Vector3(-7.3f, 0, -2.4f), 0, .6f, rc);
            Poster("sign_reception", new Vector3(-7.64f, 2.2f, -2.4f), 1.5f, .5f, 270, rc);
            Poster("poster_gpu", new Vector3(-5.9f, 1.8f, -.66f), .9f, .8f, 0, rc);

            // ---- lights: a bright daytime lab. Daylight through the window and four ceiling LED panels are baked;
            // the lights that shape the device on the bench stay realtime (two with shadows).
            var L = Group("Lights");
            int pi = 0;
            foreach (var pp in new[] { new Vector3(-.2f, 2.97f, .2f), new Vector3(2.3f, 2.97f, .2f), new Vector3(-.2f, 2.97f, -2.2f), new Vector3(2.3f, 2.97f, -2.2f), new Vector3(-2.6f, 2.97f, -1f) })
            {
                Cube("ledpanel" + pi, pp + new Vector3(0, .02f, 0), new Vector3(1.2f, .03f, .6f), "M_LightPanel");
                AddLight("panel" + pi, LightType.Spot, pp + new Vector3(0, -.05f, 0), new Vector3(90, 0, 0), new Color(1f, .98f, .95f), 16f, 7f, 150, LightmapBakeType.Baked, LightShadows.Soft, L);
                pi++;
            }
            AddLight("sun", LightType.Spot, new Vector3(6.5f, 3.6f, -1.2f), new Vector3(32, -90, 0), new Color(1f, .93f, .8f), 60f, 14f, 46, LightmapBakeType.Baked, LightShadows.Soft, L);
            AddLight("sky_fill", LightType.Point, new Vector3(1.5f, 2.3f, -1.6f), Vector3.zero, new Color(.8f, .88f, 1f), 5f, 9f, 0, LightmapBakeType.Baked, LightShadows.None, L);
            AddLight("bench_bar", LightType.Spot, new Vector3(0, 1.62f, .82f), new Vector3(80, 0, 0), new Color(1f, .97f, .92f), 5.5f, 4f, 120, LightmapBakeType.Mixed, LightShadows.Soft, L);
            AddLight("bench_key", LightType.Spot, new Vector3(-.5f, 2.3f, -.5f), new Vector3(52, 22, 0), new Color(1f, .96f, .9f), 11f, 6f, 60, LightmapBakeType.Mixed, LightShadows.Soft, L);
            AddLight("lamp_ceiling_a", LightType.Spot, new Vector3(.3f, 2.6f, -.2f), new Vector3(75, -12, 0), new Color(.95f, .97f, 1f), 7f, 6f, 110, LightmapBakeType.Mixed, LightShadows.None, L);
            AddLight("bench_front", LightType.Point, new Vector3(0, 1.25f, -.25f), Vector3.zero, new Color(1f, .98f, .95f), .9f, 2.4f, 0, LightmapBakeType.Realtime, LightShadows.None, L);
            AddLight("desk_lamp", LightType.Spot, new Vector3(-.8f, 1.2f, 1.1f), new Vector3(70, 40, 0), new Color(1f, .8f, .55f), 1.6f, 2.2f, 70, LightmapBakeType.Baked, LightShadows.Soft, L);
            AddLight("bench2_bar", LightType.Spot, new Vector3(2.35f, 1.62f, .82f), new Vector3(80, 0, 0), new Color(1f, .97f, .92f), 5.5f, 4f, 120, LightmapBakeType.Realtime, LightShadows.Soft, g2);
            AddLight("bench2_key", LightType.Spot, new Vector3(1.9f, 2.3f, -.5f), new Vector3(52, 22, 0), new Color(1f, .96f, .9f), 9f, 6f, 60, LightmapBakeType.Realtime, LightShadows.None, g2);

            // ---- probes
            var rp = new GameObject("ReflectionProbe_bench1").AddComponent<ReflectionProbe>();
            rp.transform.SetParent(env, false); rp.transform.localPosition = new Vector3(0, 1.2f, .5f);
            rp.size = new Vector3(3.5f, 2.6f, 2.2f); rp.boxProjection = true; rp.mode = ReflectionProbeMode.Baked; rp.resolution = 256; rp.intensity = 1f;
            var rp2 = new GameObject("ReflectionProbe_room").AddComponent<ReflectionProbe>();
            rp2.transform.SetParent(env, false); rp2.transform.localPosition = new Vector3(0, 1.5f, -1.4f);
            rp2.size = new Vector3(8, 3, 5.5f); rp2.boxProjection = true; rp2.mode = ReflectionProbeMode.Baked; rp2.resolution = 128; rp2.importance = 0;
            var lp = new GameObject("LightProbes").AddComponent<LightProbeGroup>(); lp.transform.SetParent(env, false);
            var pts = new List<Vector3>();
            for (float x = -1.6f; x <= 3.6f; x += .4f) for (float y = .5f; y <= 2.1f; y += .3f) for (float z = -1.2f; z <= 1.3f; z += .35f) pts.Add(new Vector3(x, y, z));
            // the rest of the room, coarser: the third bench, the store racks and the coffee corner are lit by probes
            for (float x = -3.8f; x <= 3.8f; x += .76f) for (float y = .3f; y <= 2.4f; y += .7f) for (float z = -3.9f; z <= 1.3f; z += .65f) if (!(x >= -1.6f && x <= 3.6f && z >= -1.2f)) pts.Add(new Vector3(x, y, z));
            for (float x = -7.3f; x <= -4.4f; x += .95f) for (float y = .4f; y <= 2.2f; y += .9f) for (float z = -3.8f; z <= -1f; z += .9f) pts.Add(new Vector3(x, y, z));
            lp.probePositions = pts.ToArray();

            // ---- environment: HDRI sky for ambient light and reflections
            var sky = new Material(Shader.Find("Skybox/Panoramic"));
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture>("Assets/Art/HDRI/phone_shop.hdr"));
            sky.SetFloat("_Exposure", 1.1f);
            AssetDatabase.CreateAsset(sky, "Assets/Resources/Materials/Sky.mat");
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Skybox; RenderSettings.ambientIntensity = 1.0f;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox; RenderSettings.reflectionIntensity = .8f;
            RenderSettings.fog = false;

            // ---- post-processing
            var vol = new GameObject("PostFX").AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 1;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetDatabase.CreateAsset(prof, "Assets/Settings/PostFX.asset");
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            // a high threshold and a clamp keep small glints from flashing as the camera moves
            var bl = prof.Add<Bloom>(true); bl.threshold.Override(1.25f); bl.intensity.Override(.18f); bl.scatter.Override(.6f); bl.clamp.Override(4f); bl.highQualityFiltering.Override(true);
            var ca = prof.Add<ColorAdjustments>(true); ca.postExposure.Override(0f); ca.contrast.Override(6f); ca.saturation.Override(6f);
            var vg = prof.Add<Vignette>(true); vg.intensity.Override(.12f); vg.smoothness.Override(.5f);
            foreach (var c in prof.components) AssetDatabase.AddObjectToAsset(c, prof);
            vol.sharedProfile = prof;
            EditorUtility.SetDirty(prof);

            // ---- camera and app
            var cam = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = cam.AddComponent<Camera>(); camera.nearClipPlane = .02f; camera.farClipPlane = 40; camera.fieldOfView = 50;
            cam.transform.position = new Vector3(-1.2f, 1.55f, -1.5f); cam.transform.LookAt(new Vector3(0, .9f, .9f));
            var cd = cam.AddComponent<UniversalAdditionalCameraData>(); cd.renderPostProcessing = true; cd.antialiasing = AntialiasingMode.None;
            cam.AddComponent<AudioListener>();
            new GameObject("App").AddComponent<App>();

            // ---- lighting settings for the bake
            var ls = new LightingSettings { name = "LabLighting" };
            ls.bakedGI = true; ls.realtimeGI = false; ls.mixedBakeMode = MixedLightingMode.IndirectOnly;
            ls.lightmapper = LightingSettings.Lightmapper.ProgressiveGPU;
            ls.lightmapResolution = 14; ls.lightmapPadding = 2; ls.lightmapMaxSize = 1024;
            ls.directSampleCount = 32; ls.indirectSampleCount = 384; ls.environmentSampleCount = 128; ls.maxBounces = 3;
            ls.filteringMode = LightingSettings.FilterMode.Auto; ls.lightmapCompression = LightmapCompression.NormalQuality;
            ls.directionalityMode = LightmapsMode.NonDirectional; ls.ao = true; ls.aoMaxDistance = .4f;
            AssetDatabase.CreateAsset(ls, "Assets/Settings/LabLighting.lighting");
            Lightmapping.lightingSettings = ls;

            EditorSceneManager.SaveScene(scene, BuildTools.ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(BuildTools.ScenePath, true) };
            Debug.Log("SETUP scene built");
        }

        /// Bakes lightmaps, light probes and reflection probes for the lab scene.
        public static void Bake()
        {
            EditorSceneManager.OpenScene(BuildTools.ScenePath);
            Lightmapping.lightingSettings = AssetDatabase.LoadAssetAtPath<LightingSettings>("Assets/Settings/LabLighting.lighting");
            bool ok = Lightmapping.Bake();
            EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene());
            Debug.Log("BAKE " + (ok ? "OK" : "FAILED"));
            if (!ok) EditorApplication.Exit(1);
        }
    }
}
