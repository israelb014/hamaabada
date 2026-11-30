using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.TextCore.LowLevel;

namespace Hamaabada.EditorTools
{
    /// Everything that sets the project up and builds it runs from the command line through tools/run.sh.
    public static partial class BuildTools
    {
        public const string Version = "1.1.0";
        public const int AndroidCode = 2;
        public const string ScenePath = "Assets/Scenes/Main.unity";

        // ---------------------------------------------------------------- setup
        public static void Setup()
        {
            foreach (var d in new[] { "Assets/Resources/Materials", "Assets/Scenes", "Assets/Resources/Pipelines", "Assets/Resources/Fonts", "Assets/Settings" })
                Directory.CreateDirectory(d);
            AssetDatabase.Refresh();
            Pipelines();
            Materials();
            Fonts();
            AssetDatabase.SaveAssets();
            AssetDatabase.ImportAsset("Assets/Resources/Models", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
            Players();
            LabBuilder.BuildScene();
            AssetDatabase.SaveAssets();
            Debug.Log("SETUP OK");
        }

        /// Imports the TextMesh Pro essential resources (shaders and settings) that ship inside the ugui package.
        public static void ImportTMP()
        {
            AssetDatabase.DeleteAsset("Assets/Resources/TMP Settings.asset");
            var pkg = Directory.GetFiles("Library/PackageCache", "TMP Essential Resources.unitypackage", SearchOption.AllDirectories)[0];
            AssetDatabase.ImportPackage(pkg, false);
            AssetDatabase.Refresh();
            Debug.Log("SETUP tmp imported " + Directory.Exists("Assets/TextMesh Pro"));
        }

        /// Compiles the scripts and exits (used to check for errors).
        /// Re-imports the room prop textures after their import settings changed.
        public static void ReimportDecor()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Art/Decor" })) AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate);
            // the models pick up their materials by name at import: import them again once the materials exist
            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { "Assets/Models/Decor" })) AssetDatabase.ImportAsset(AssetDatabase.GUIDToAssetPath(g), ImportAssetOptions.ForceUpdate);
            AssetDatabase.SaveAssets(); Debug.Log("REIMPORT done");
        }

        public static void Compile() { Debug.Log("SETUP compiled"); }

        public static void Pipes() { Pipelines(); AssetDatabase.SaveAssets(); Debug.Log("SETUP OK pipelines"); }

        /// Rebuilds only the scene (after the lab layout changes).
        public static void Scene() { LabBuilder.BuildScene(); AssetDatabase.SaveAssets(); Debug.Log("SETUP OK scene"); }
        public static void FontsOnly() { Fonts(); AssetDatabase.SaveAssets(); Debug.Log("SETUP OK fonts"); }
        public static void Mats() { Materials(); AssetDatabase.SaveAssets(); AssetDatabase.ImportAsset("Assets/Resources/Models", ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate); Debug.Log("SETUP OK materials"); }

        // ---------------------------------------------------------------- render pipelines
        static T Prop<T>(SerializedObject so, string name, T value)
        {
            var p = so.FindProperty(name);
            if (p == null) { Debug.LogWarning("PROP MISSING " + name); return value; }
            switch (value)
            {
                case int i: if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = i; else p.intValue = i; break;
                case float f: p.floatValue = f; break;
                case bool b: p.boolValue = b; break;
            }
            return value;
        }

        static ScriptableRendererData MakeRenderer(string path, bool ssao, bool forwardPlus)
        {
            AssetDatabase.DeleteAsset(path);
            var make = typeof(UniversalRenderPipelineAsset).GetMethod("CreateRendererAsset", BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public);
            var data = (ScriptableRendererData)make.Invoke(null, new object[] { path, RendererType.UniversalRenderer, false, "" });
            var so = new SerializedObject(data);
            Prop(so, "m_RenderingMode", forwardPlus ? 2 : 0);  // 0 Forward, 1 Deferred, 2 Forward+
            so.ApplyModifiedPropertiesWithoutUndo();
            if (ssao)
            {
                var t = typeof(UniversalRenderPipelineAsset).Assembly.GetTypes().First(x => x.Name == "ScreenSpaceAmbientOcclusion");
                var f = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
                f.name = "SSAO";
                AssetDatabase.AddObjectToAsset(f, data);
                data.rendererFeatures.Add(f);
                var fs = new SerializedObject(f);
                Prop(fs, "m_Settings.Intensity", .9f); Prop(fs, "m_Settings.Radius", 0.05f); Prop(fs, "m_Settings.DirectLightingStrength", 0.25f);
                Prop(fs, "m_Settings.AOMethod", 1);   // interleaved gradient: a fixed pattern, not noise that changes every frame
                Prop(fs, "m_Settings.Downsample", false);
                fs.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out string _, out long id);
                var dso = new SerializedObject(data);
                var map = dso.FindProperty("m_RendererFeatureMap");
                map.arraySize = 1; map.GetArrayElementAtIndex(0).longValue = id;
                dso.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(data);
            return data;
        }

        static void Pipelines()
        {
            var pcR = MakeRenderer("Assets/Settings/PC_Renderer.asset", true, true);
            var mobR = MakeRenderer("Assets/Settings/Mobile_Renderer.asset", false, false);
            // name, renderer, msaa, scale, hdr, shadows, mainRes, addRes, soft, addShadows, distance, cascades, addLights
            Pipe("PC_Ultra", pcR, 4, 1f, true, true, 4096, 2048, 3, true, 6f, 4, 8);
            Pipe("PC_High", pcR, 4, 1f, true, true, 2048, 2048, 2, true, 5f, 2, 8);
            Pipe("PC_Medium", pcR, 2, 1f, true, true, 2048, 1024, 1, true, 4f, 2, 4);
            Pipe("PC_Low", mobR, 1, .85f, false, true, 1024, 512, 1, false, 3f, 1, 4);
            Pipe("Mobile_High", mobR, 2, 1f, true, true, 1024, 512, 1, false, 3f, 1, 8);
            Pipe("Mobile_Medium", mobR, 1, .85f, false, true, 1024, 256, 0, false, 2.5f, 1, 6);
            Pipe("Mobile_Low", mobR, 1, .7f, false, false, 256, 256, 0, false, 0f, 1, 4);
            var ultra = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>("Assets/Resources/Pipelines/PC_Ultra.asset");
            GraphicsSettings.defaultRenderPipeline = ultra;
            var qs = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]);
            var levels = qs.FindProperty("m_QualitySettings");
            string[] names = { "Low", "Medium", "High", "Ultra" };
            levels.arraySize = 4;
            for (int i = 0; i < 4; i++)
            {
                var l = levels.GetArrayElementAtIndex(i);
                l.FindPropertyRelative("name").stringValue = names[i];
                l.FindPropertyRelative("customRenderPipeline").objectReferenceValue = ultra;
                l.FindPropertyRelative("vSyncCount").intValue = 0;
                l.FindPropertyRelative("anisotropicTextures").intValue = i >= 2 ? 2 : 1;
                l.FindPropertyRelative("lodBias").floatValue = 1 + i * .5f;
                l.FindPropertyRelative("globalTextureMipmapLimit").intValue = i == 0 ? 1 : 0;
            }
            qs.FindProperty("m_CurrentQuality").intValue = 3;
            var per = qs.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < per.arraySize; i++) per.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 3;
            qs.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("SETUP pipelines");
        }

        static void Pipe(string name, ScriptableRendererData r, int msaa, float scale, bool hdr, bool shadows, int mainRes, int addRes, int soft, bool addShadows, float dist, int cascades, int addLights)
        {
            string path = "Assets/Resources/Pipelines/" + name + ".asset";
            AssetDatabase.DeleteAsset(path);
            var a = UniversalRenderPipelineAsset.Create(r);
            AssetDatabase.CreateAsset(a, path);
            var so = new SerializedObject(a);
            Prop(so, "m_MSAA", msaa); Prop(so, "m_RenderScale", scale); Prop(so, "m_SupportsHDR", hdr);
            Prop(so, "m_MainLightShadowsSupported", shadows); Prop(so, "m_MainLightShadowmapResolution", mainRes);
            Prop(so, "m_AdditionalLightShadowsSupported", addShadows && shadows); Prop(so, "m_AdditionalLightsShadowmapResolution", addRes);
            Prop(so, "m_AdditionalLightsRenderingMode", 1); Prop(so, "m_AdditionalLightsPerObjectLimit", addLights);
            Prop(so, "m_SoftShadowsSupported", soft > 0);
            if (soft > 0) Prop(so, "m_SoftShadowQuality", soft);
            Prop(so, "m_ShadowDistance", dist); Prop(so, "m_ShadowCascadeCount", cascades);
            Prop(so, "m_RequireDepthTexture", name.StartsWith("PC") && name != "PC_Low");
            Prop(so, "m_ReflectionProbeBlending", !name.EndsWith("Low")); Prop(so, "m_ReflectionProbeBoxProjection", true);
            Prop(so, "m_SupportsLightLayers", false);
            Prop(so, "m_ColorGradingMode", hdr ? 1 : 0);
            Prop(so, "m_UseSRPBatcher", true);
            Prop(so, "m_ShadowDepthBias", .6f); Prop(so, "m_ShadowNormalBias", .4f);
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(a);
        }

        // ---------------------------------------------------------------- materials
        enum Mode { Opaque, Clip, Fade }
        static Shader lit;

        static Texture2D Tex(string path) => string.IsNullOrEmpty(path) ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(path);

        static Material Mat(string name, Color c, float metal = 0, float smooth = .5f, string set = null, float tile = 1, Color? emit = null, Mode mode = Mode.Opaque, string albedo = null, string normal = null, string mask = null, float bump = 1)
        {
            string path = "Assets/Resources/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(lit); AssetDatabase.CreateAsset(m, path); }
            m.shader = lit;
            m.shaderKeywords = new string[0];
            m.SetColor("_BaseColor", c);
            m.SetFloat("_Metallic", metal); m.SetFloat("_Smoothness", smooth);
            if (set != null)
            {
                string d = "Assets/Art/Tex/" + set + "/";
                albedo ??= File.Exists(d + "albedo.png") ? d + "albedo.png" : d + "albedo.jpg";
                normal ??= File.Exists(d + "normal.png") ? d + "normal.png" : null;
                mask ??= File.Exists(d + "mask.png") ? d + "mask.png" : null;
            }
            var at = Tex(albedo); m.SetTexture("_BaseMap", at);
            var nt = Tex(normal); m.SetTexture("_BumpMap", nt); m.SetFloat("_BumpScale", bump);
            if (nt) m.EnableKeyword("_NORMALMAP");
            var mt = Tex(mask); m.SetTexture("_MetallicGlossMap", mt); m.SetTexture("_OcclusionMap", mt);
            if (mt) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); m.SetFloat("_OcclusionStrength", .8f); }
            m.SetTextureScale("_BaseMap", Vector2.one * tile);
            if (emit.HasValue)
            {
                m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emit.Value);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            }
            else { m.SetColor("_EmissionColor", Color.black); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack; }
            m.SetFloat("_Surface", mode == Mode.Fade ? 1 : 0);
            m.SetFloat("_AlphaClip", mode == Mode.Clip ? 1 : 0);
            m.SetFloat("_Cutoff", .5f);
            if (mode == Mode.Fade)
            {
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.SetFloat("_Blend", 0); m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_SrcBlendAlpha", 1); m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0); m.renderQueue = (int)RenderQueue.Transparent; m.SetOverrideTag("RenderType", "Transparent");
                m.SetShaderPassEnabled("ShadowCaster", false); m.SetShaderPassEnabled("DepthOnly", false);
            }
            else
            {
                m.SetFloat("_SrcBlend", 1); m.SetFloat("_DstBlend", 0); m.SetFloat("_ZWrite", 1); m.SetOverrideTag("RenderType", mode == Mode.Clip ? "TransparentCutout" : "Opaque");
                m.renderQueue = mode == Mode.Clip ? (int)RenderQueue.AlphaTest : -1;
                m.SetShaderPassEnabled("ShadowCaster", true); m.SetShaderPassEnabled("DepthOnly", true);
                if (mode == Mode.Clip) m.EnableKeyword("_ALPHATEST_ON");
            }
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Color C(float r, float g, float b, float a = 1) => new Color(r, g, b, a);
        static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }

        static void Materials()
        {
            lit = Shader.Find("Universal Render Pipeline/Lit");
            Mat("M_SteelBlack", C(.05f, .052f, .058f), .4f, .48f);
            Mat("M_SteelWhite", C(.82f, .83f, .85f), .2f, .55f);
            Mat("M_SteelGrey", C(.30f, .32f, .35f), .8f, .5f, "brushed", 2);
            Mat("M_Glass", C(.35f, .5f, .56f, .13f), 0, .97f, mode: Mode.Fade);
            Mat("M_GlassBlack", C(.01f, .012f, .015f), 0, .95f);
            Mat("M_BackGlass", C(.12f, .2f, .32f), .2f, .92f);
            Mat("M_Mesh", C(.06f, .06f, .065f), .3f, .35f, mode: Mode.Clip, albedo: "Assets/Art/Gen/mesh_hex.png", tile: 8);
            Mat("M_PlasticBlack", C(.035f, .035f, .04f), 0, .45f, "plastic", 2, bump: .25f);
            Mat("M_PlasticWhite", C(.86f, .87f, .89f), 0, .5f, "plastic", 2, bump: .2f);
            Mat("M_PlasticGrey", C(.33f, .34f, .36f), 0, .45f, "plastic", 2, bump: .25f);
            Mat("M_PlasticRed", C(.65f, .06f, .05f), 0, .5f);
            Mat("M_PlasticBeige", C(.78f, .7f, .52f), 0, .4f);
            Mat("M_PlasticYellow", C(.95f, .72f, .08f), 0, .45f);
            Mat("M_PlasticBlue", C(.1f, .3f, .8f), 0, .5f);
            Mat("M_PlasticOrange", C(.95f, .45f, .1f), 0, .5f);
            Mat("M_Rubber", C(.025f, .025f, .028f), 0, .15f, "rubber", 2, bump: .5f);
            Mat("M_Aluminium", C(.86f, .87f, .89f), 1, .62f, "brushed", 2);
            Mat("M_AluDark", C(.13f, .135f, .145f), 1, .55f, "brushed", 2);
            Mat("M_Copper", C(.95f, .58f, .38f), 1, .75f);
            Mat("M_Nickel", C(.8f, .8f, .82f), 1, .85f);
            Mat("M_Gold", C(1f, .78f, .36f), 1, .82f);
            Mat("M_Solder", C(.75f, .76f, .78f), 1, .65f);
            Mat("M_Chip", C(.03f, .03f, .035f), 0, .4f);
            Mat("M_Capacitor", C(.7f, .7f, .74f), 1, .55f);
            Mat("M_Choke", C(.17f, .17f, .18f), 0, .3f);
            Mat("M_FanBlade", C(.045f, .045f, .05f), 0, .55f);
            Mat("M_FanHub", Color.white, 0, .5f, "fan_hub");
            Mat("M_RGB", C(.02f, .02f, .02f), 0, .6f, emit: C(0, 2.6f, 2.2f));
            Mat("M_RGB2", C(.02f, .02f, .02f), 0, .6f, emit: C(2.8f, 1.1f, .25f));
            Mat("M_LightPanel", C(.95f, .95f, .95f), 0, .3f, emit: C(1.6f, 1.56f, 1.5f));
            Mat("M_PCB_MB", C(.62f, .64f, .68f), 0, 1, "pcb_mb");
            Mat("M_PCB_MB2", C(.62f, .64f, .68f), 0, 1, "pcb_mb2");
            Mat("M_PCB_MB3", C(.62f, .64f, .68f), 0, 1, "pcb_mb3");
            Mat("M_PCB_GPU", C(.62f, .64f, .68f), 0, 1, "pcb_gpu");
            Mat("M_PCB_Green", Color.white, 0, 1, "pcb_green");
            Mat("M_PCB_Laptop", C(.62f, .64f, .68f), 0, 1, "pcb_laptop");
            Mat("M_PCB_Console", C(.62f, .64f, .68f), 0, 1, "pcb_console");
            Mat("M_PCB_Phone", C(.62f, .64f, .68f), 0, 1, "pcb_phone");
            Mat("M_PCB_Ram", Color.white, 0, 1, "pcb_ram");
            Mat("M_Shroud", C(.05f, .05f, .055f), .2f, .5f, "plastic", 2, bump: .2f);
            Mat("L_ShroudRed", C(.45f, .04f, .04f), .3f, .55f, "plastic", 2, bump: .2f);
            Mat("L_ShroudWhite", C(.85f, .86f, .88f), .1f, .5f, "plastic", 2, bump: .2f);
            Mat("L_ShroudSilver", C(.6f, .62f, .65f), 1f, .55f, "brushed", 2);
            Mat("M_Keyboard", Color.white, 0, .4f, "keyboard");
            Mat("M_ScreenLaptop", C(.02f, .02f, .02f), 0, .9f, emit: Color.white * 1.2f, albedo: "Assets/Art/Gen/wallpaper.png");
            Mat("M_ScreenPhone", C(.02f, .02f, .02f), 0, .9f, emit: Color.white * 1.2f, albedo: "Assets/Art/Gen/phone_home.png");
            Mat("M_MonitorScreen", C(.02f, .02f, .02f), 0, .9f, emit: Color.white * 1.3f, albedo: "Assets/Art/Gen/wallpaper.png");
            Mat("L_ScreenOff", C(.01f, .01f, .012f), 0, .92f);
            Mat("M_LcdScreen", C(.5f, .6f, .45f), 0, .6f, emit: C(.25f, .3f, .2f));
            Mat("M_Flex", C(.8f, .45f, .08f), 0, .65f);
            Mat("M_BenchWood", Color.white, 0, .6f, "bench_wood", 1);
            Mat("M_Pegboard", Color.white, 0, .4f, "pegboard", 4);
            Mat("M_EsdMat", C(.5f, .7f, .74f), 0, .15f, "rubber", 3, bump: .4f);
            Mat("M_AirCan", C(.15f, .35f, .8f), .3f, .6f);
            Mat("M_Floor", Color.white, 0, .55f, "floor_terrazzo", 3);
            Mat("M_Wall", C(.9f, .9f, .87f), 0, .25f, "wall_plaster", 2, bump: .5f);
            Mat("M_WallDark", C(.42f, .66f, .68f), 0, .25f, "wall_grey", 2, bump: .5f);
            Mat("M_Ceiling", C(.95f, .95f, .95f), 0, .15f, "white_plaster_02".Length > 0 ? "wall_plaster" : null, 2);
            Mat("M_DarkWood", Color.white, 0, .55f, "dark_wood", 2);
            Mat("M_Window", Color.black, 0, .3f, emit: Color.white * 1.5f, albedo: File.Exists("Assets/Art/Gen/window_day.png") ? "Assets/Art/Gen/window_day.png" : "Assets/Art/Gen/window_night.png");
            Mat("M_PasteBlob", C(.82f, .83f, .85f), .2f, .6f);
            foreach (var n in new[] { "poster_prices", "poster_gpu", "poster_safety", "box_gpu", "box_cpu", "box_ram", "box_ssd", "box_amb", "box_psu", "cert_tech", "cert_phone", "cert_best", "sign_store", "sign_reception", "sign_authorized", "photo_branch" })
                Mat("M_" + n, Color.white, 0, n.StartsWith("box") ? .35f : .15f, albedo: "Assets/Art/Gen/" + n + ".png");
            Mat("M_Rug", C(.3f, .36f, .42f), 0, .05f, "fabric", 1.5f, bump: .25f);
            Mat("M_LedTeal", C(.1f, .9f, .8f), 0, .3f, emit: C(.4f, 2.6f, 2.3f));
            Mat("M_LedPink", C(.95f, .25f, .6f), 0, .3f, emit: C(2.6f, .5f, 1.6f));
            Mat("M_Whiteboard", C(.96f, .96f, .97f), 0, .7f);
            Mat("M_Neon", Color.white, 0, .2f, emit: C(.5f, 1.5f, 1.35f), mode: Mode.Fade, albedo: "Assets/Art/Gen/neon.png").SetTexture("_EmissionMap", Tex("Assets/Art/Gen/neon.png"));
            {   // soft additive-free particle for dust puffs, solder smoke and sparks
                string pp = "Assets/Resources/Materials/FX_Particle.mat";
                var pm = AssetDatabase.LoadAssetAtPath<Material>(pp);
                var psh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
                if (pm == null) { pm = new Material(psh); AssetDatabase.CreateAsset(pm, pp); }
                pm.shader = psh; pm.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Resources/UI/glow.png")); pm.SetColor("_BaseColor", Color.white);
                pm.SetFloat("_Surface", 1); pm.SetFloat("_Blend", 0); pm.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha); pm.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha); pm.SetFloat("_ZWrite", 0);
                pm.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); pm.renderQueue = 3000; pm.SetOverrideTag("RenderType", "Transparent");
                EditorUtility.SetDirty(pm);
            }
            Mat("M_Dust", C(.74f, .72f, .68f, 1f), 0, .05f, mode: Mode.Fade, albedo: "Assets/Art/Gen/dust.png", tile: 5);
            Mat("M_PasteFresh", Color.white, .3f, .7f, mode: Mode.Fade, albedo: "Assets/Art/Gen/paste_fresh.png");
            Mat("M_PasteDry", Color.white, 0, .2f, mode: Mode.Fade, albedo: "Assets/Art/Gen/paste_dry.png");
            Mat("M_Crack", Color.white, 0, .9f, mode: Mode.Fade, albedo: "Assets/Art/Gen/crack.png");
            Mat("M_Burn", Color.white, 0, .2f, mode: Mode.Fade, albedo: "Assets/Art/Gen/burn.png");
            Mat("M_Cable", C(.03f, .03f, .035f), 0, .35f, "fabric", 6, bump: .6f);
            Mat("M_CableRGB", C(.03f, .03f, .035f), 0, .35f, emit: C(0, .4f, .35f));
            // label slots and every label texture as an "L_" skin
            foreach (var dir in Directory.GetDirectories("Assets/Art/Tex", "lbl_*"))
            {
                string n = Path.GetFileName(dir);
                bool ihs = n.StartsWith("lbl_cpu");
                Mat("L_" + n, Color.white, 0, .5f, n);
            }
            CopyMat("M_LblCPU", "L_lbl_cpu_intol"); CopyMat("M_LblSSD", "L_lbl_ssd_sumsang"); CopyMat("M_LblHDD", "L_lbl_hdd");
            CopyMat("M_LblPSU", "L_lbl_psu"); CopyMat("M_LblRam", "L_lbl_ram_corsiar"); CopyMat("M_LblM2", "L_lbl_m2");
            CopyMat("M_LblGPU", "L_lbl_gpu_nvidra"); CopyMat("M_LblCase", "L_lbl_case"); CopyMat("M_LblBatLaptop", "L_lbl_bat_laptop");
            CopyMat("M_LblBatPhone", "L_lbl_bat_phone"); CopyMat("M_LblPlayBox", "L_lbl_playbox"); CopyMat("M_LblXStation", "L_lbl_xstation");
            CopyMat("M_LblPhone", "L_lbl_galaxi");
            // decor (Poly Haven) materials from decor.json
            var json = File.ReadAllText("Assets/Art/Decor/decor.json");
            foreach (var entry in MiniJson.ParseObject(json))
            {
                var e = (Dictionary<string, object>)entry.Value;
                string Get(string k) => e.TryGetValue(k, out var v) ? v as string : null;
                bool alpha = e.TryGetValue("alpha", out var av) && av is bool ab && ab;
                var dm = Mat(entry.Key, Color.white, 0, 1, albedo: Get("albedo"), normal: Get("normal"), mask: Get("mask"), mode: alpha ? Mode.Clip : Mode.Opaque);
                // glossy paper and enamel glint and flash under the bench light: keep the decor matte
                if (entry.Key.Contains("notepads") || entry.Key.Contains("picture_frame")) { dm.SetFloat("_Smoothness", .25f); dm.SetFloat("_SpecularHighlights", 0); dm.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
            }
            // fix normal map import for decor textures named *_normal.jpg (importer handles "normal" in name)
            Debug.Log("SETUP materials");
        }

        static void CopyMat(string name, string from)
        {
            var src = AssetDatabase.LoadAssetAtPath<Material>("Assets/Resources/Materials/" + from + ".mat");
            string path = "Assets/Resources/Materials/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(src); AssetDatabase.CreateAsset(m, path); }
            else m.CopyPropertiesFromMaterial(src);
            m.shaderKeywords = src.shaderKeywords;
            EditorUtility.SetDirty(m);
        }

        // ---------------------------------------------------------------- fonts
        public const string Chars = " !\"#$%&'()*+,-./0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^_`abcdefghijklmnopqrstuvwxyz{|}~₪–—•×÷°±…«»״׳€ ";

        static void Fonts()
        {
            string heb = ""; for (char c = 'א'; c <= 'ת'; c++) heb += c;
            heb += "־׳״";
            foreach (var f in new[] { "DejaVuSans", "Rubik-400", "Rubik-500", "Rubik-700", "Rubik-800", "Heebo-400", "Heebo-700" })
            {
                string path = "Assets/Resources/Fonts/" + f + " SDF.asset";
                AssetDatabase.DeleteAsset(path);
                var font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Resources/Fonts/" + f + ".ttf");
                var fa = TMP_FontAsset.CreateFontAsset(font, 72, 8, GlyphRenderMode.SDFAA, 2048, 2048, AtlasPopulationMode.Dynamic, true);
                fa.name = f + " SDF";
                AssetDatabase.CreateAsset(fa, path);
                fa.atlasTextures[0].name = f + " Atlas"; AssetDatabase.AddObjectToAsset(fa.atlasTextures[0], fa);
                fa.material.name = f + " Material"; AssetDatabase.AddObjectToAsset(fa.material, fa);
                fa.TryAddCharacters(heb + Chars + (f == "DejaVuSans" ? "·ΩµΩ→←↑↓✓★∞≥≤≈™®©½¼" : "·"), out string missing);
                if (!string.IsNullOrEmpty(missing)) Debug.LogWarning("FONT " + f + " missing: " + missing);
                // glyphs the Hebrew fonts lack (Ω, arrows, ∞) come from DejaVu Sans
                if (f != "DejaVuSans") fa.fallbackFontAssetTable = new List<TMP_FontAsset> { AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/DejaVuSans SDF.asset") };
                EditorUtility.SetDirty(fa);
            }
            AssetDatabase.SaveAssets();
            // TMP settings with Rubik as the default and Heebo as fallback
            var settings = TMP_Settings.instance;
            var so = new SerializedObject(settings);
            so.FindProperty("m_defaultFontAsset").objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/Rubik-500 SDF.asset");
            var fb = so.FindProperty("m_fallbackFontAssets");
            fb.arraySize = 2; fb.GetArrayElementAtIndex(0).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/Heebo-400 SDF.asset");
            fb.GetArrayElementAtIndex(1).objectReferenceValue = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Resources/Fonts/DejaVuSans SDF.asset");
            var p = so.FindProperty("m_defaultFontAssetPath"); if (p != null) p.stringValue = "Fonts/";
            so.ApplyModifiedPropertiesWithoutUndo();
            Debug.Log("SETUP fonts");
        }

        // ---------------------------------------------------------------- player settings
        static void Players()
        {
            PlayerSettings.productName = "המעבדה";
            PlayerSettings.companyName = "ibfix";
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Android, "com.ibfix.hamaabada");
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.ibfix.hamaabada");
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultScreenWidth = 1920; PlayerSettings.defaultScreenHeight = 1080;
            PlayerSettings.resizableWindow = true; PlayerSettings.runInBackground = false;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.gpuSkinning = true;
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            Prop(so, "activeInputHandler", 2);
            so.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetApiCompatibilityLevel(UnityEditor.Build.NamedBuildTarget.Standalone, ApiCompatibilityLevel.NET_Standard);
            PlayerSettings.SplashScreen.show = false;
            Debug.Log("SETUP player");
        }
    }

    /// Tiny JSON reader for the editor (objects, arrays, strings, numbers, bools).
    public static class MiniJson
    {
        public static Dictionary<string, object> ParseObject(string s) { int i = 0; return (Dictionary<string, object>)Value(s, ref i); }
        static void Ws(string s, ref int i) { while (i < s.Length && char.IsWhiteSpace(s[i])) i++; }
        static object Value(string s, ref int i)
        {
            Ws(s, ref i);
            char c = s[i];
            if (c == '{')
            {
                var d = new Dictionary<string, object>(); i++;
                while (true) { Ws(s, ref i); if (s[i] == '}') { i++; return d; } var k = (string)Value(s, ref i); Ws(s, ref i); i++; d[k] = Value(s, ref i); Ws(s, ref i); if (s[i] == ',') i++; }
            }
            if (c == '[')
            {
                var l = new List<object>(); i++;
                while (true) { Ws(s, ref i); if (s[i] == ']') { i++; return l; } l.Add(Value(s, ref i)); Ws(s, ref i); if (s[i] == ',') i++; }
            }
            if (c == '"')
            {
                var sb = new System.Text.StringBuilder(); i++;
                while (s[i] != '"') { if (s[i] == '\\') { i++; sb.Append(s[i] == 'n' ? '\n' : s[i]); } else sb.Append(s[i]); i++; }
                i++; return sb.ToString();
            }
            if (s.Substring(i).StartsWith("true")) { i += 4; return true; }
            if (s.Substring(i).StartsWith("false")) { i += 5; return false; }
            if (s.Substring(i).StartsWith("null")) { i += 4; return null; }
            int st = i; while (i < s.Length && "+-.0123456789eE".IndexOf(s[i]) >= 0) i++;
            return double.Parse(s.Substring(st, i - st), System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
