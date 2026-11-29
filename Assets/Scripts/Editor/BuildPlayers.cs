using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hamaabada.EditorTools
{
    public static partial class BuildTools
    {
        public static void BuildLinux() => Build("Builds/linux/hamaabada/Hamaabada.x86_64", BuildTarget.StandaloneLinux64, NamedBuildTarget.Standalone);
        public static void BuildWindows() => Build("Builds/windows/hamaabada/Hamaabada.exe", BuildTarget.StandaloneWindows64, NamedBuildTarget.Standalone);

        /// The keystore password comes only from the environment (tools/build_android.sh reads it from outside the repository).
        public static void BuildAndroid()
        {
            var id = NamedBuildTarget.Android;
            PlayerSettings.Android.bundleVersionCode = AndroidCode;
            PlayerSettings.SetScriptingBackend(id, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
            PlayerSettings.Android.targetSdkVersion = AndroidSdkVersions.AndroidApiLevel34;
            PlayerSettings.Android.startInFullscreen = true;
            PlayerSettings.Android.renderOutsideSafeArea = true;
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false; PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true; PlayerSettings.allowedAutorotateToLandscapeRight = true;
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.Vulkan, GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.SetManagedStrippingLevel(id, ManagedStrippingLevel.Low);
            EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
            EditorUserBuildSettings.buildAppBundle = false;
            string pass = Environment.GetEnvironmentVariable("HAMAABADA_KEYSTORE_PASS");
            string ks = Environment.GetEnvironmentVariable("HAMAABADA_KEYSTORE");
            if (string.IsNullOrEmpty(pass) || string.IsNullOrEmpty(ks)) { Debug.LogError("HAMAABADA_KEYSTORE / HAMAABADA_KEYSTORE_PASS not set"); EditorApplication.Exit(1); return; }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = ks; PlayerSettings.Android.keyaliasName = "hamaabada";
            PlayerSettings.Android.keystorePass = pass; PlayerSettings.Android.keyaliasPass = pass;
            SetIcons();
            Build("Builds/android/hamaabada-android.apk", BuildTarget.Android, id);
            PlayerSettings.Android.keystorePass = ""; PlayerSettings.Android.keyaliasPass = "";
            AssetDatabase.SaveAssets();
        }

        static void Build(string path, BuildTarget target, NamedBuildTarget id)
        {
            PlayerSettings.bundleVersion = Version;
            PlayerSettings.productName = "המעבדה";
            if (target != BuildTarget.Android)
            {
                PlayerSettings.SetScriptingBackend(id, ScriptingImplementation.Mono2x);
                SetIcons();
            }
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { ScenePath }, locationPathName = path, target = target, options = BuildOptions.None });
            Debug.Log("BUILD " + r.summary.result + " size=" + r.summary.totalSize + " errors=" + r.summary.totalErrors);
            if (r.summary.result != BuildResult.Succeeded) EditorApplication.Exit(1);
        }

        static void SetIcons()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Icon/icon.png");
            if (!icon) { Debug.LogWarning("ICON missing - run BuildTools.Icon"); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            PlayerSettings.SetIcons(NamedBuildTarget.Standalone, Enumerable.Repeat(icon, PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any).Length).ToArray(), IconKind.Any);
#if UNITY_ANDROID
            var id = NamedBuildTarget.Android;
            var fg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Icon/icon_fg.png");
            var bg = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Icon/icon_bg.png");
            foreach (var kind in new[] { UnityEditor.Android.AndroidPlatformIconKind.Legacy, UnityEditor.Android.AndroidPlatformIconKind.Round })
            {
                var icons = PlayerSettings.GetPlatformIcons(id, kind);
                foreach (var i in icons) i.SetTexture(icon);
                PlayerSettings.SetPlatformIcons(id, kind, icons);
            }
            var adaptive = PlayerSettings.GetPlatformIcons(id, UnityEditor.Android.AndroidPlatformIconKind.Adaptive);
            foreach (var i in adaptive) i.SetTextures(bg, fg);
            PlayerSettings.SetPlatformIcons(id, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, adaptive);
#endif
        }

#if UNITY_ANDROID
        /// Adds the update installer (provider and permission), locks landscape and lets Unity see the back button.
        class ManifestFix : UnityEditor.Android.IPostGenerateGradleAndroidProject
        {
            public int callbackOrder => 10;
            public void OnPostGenerateGradleAndroidProject(string path)
            {
                string file = Path.Combine(path, "src/main/AndroidManifest.xml");
                string xml = File.ReadAllText(file);
                if (!xml.Contains("REQUEST_INSTALL_PACKAGES"))
                    xml = xml.Replace("<application", "<uses-permission android:name=\"android.permission.REQUEST_INSTALL_PACKAGES\" />\n  <uses-permission android:name=\"android.permission.INTERNET\" />\n  <application");
                if (!xml.Contains("ApkProvider"))
                    xml = xml.Replace("</application>", "    <provider android:name=\"com.ibfix.hamaabada.ApkProvider\" android:authorities=\"com.ibfix.hamaabada.apk\" android:exported=\"false\" android:grantUriPermissions=\"true\" />\n  </application>");
                xml = xml.Replace("android:enableOnBackInvokedCallback=\"true\"", "android:enableOnBackInvokedCallback=\"false\"");
                xml = System.Text.RegularExpressions.Regex.Replace(xml, "android:screenOrientation=\"[a-zA-Z]+\"", "android:screenOrientation=\"sensorLandscape\"");
                File.WriteAllText(file, xml);
                Debug.Log("BUILD manifest patched");
            }
        }
#endif

        // ---------------------------------------------------------------- icon rendered from a 3D scene
        public static void Icon()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ModelLib.Loader = n => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Models/" + n + ".fbx");
            var pc = ModelLib.Spawn("case_tower");
            ModelLib.Find(pc.transform, "door_side").gameObject.SetActive(false);
            void Put(string m, string slot) => ModelLib.Spawn(m, ModelLib.Find(pc.transform, slot));
            Put("mb_atx", "slot_mb"); Put("cpu_intol", "slot_cpu"); Put("cooler_tower", "slot_cooler");
            Put("ram_ddr", "slot_ram_0"); Put("ram_ddr", "slot_ram_2"); Put("gpu_3fan", "slot_gpu"); Put("psu", "slot_psu");
            Put("fan120", "slot_fan_f0"); Put("fan120", "slot_fan_f1"); Put("fan120", "slot_fan_r");
            pc.transform.rotation = Quaternion.Euler(0, 24, 0);
            var sd = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Models/Decor/screwdriver.fbx");
            var screw = UnityEngine.Object.Instantiate(sd); ModelLib.Normalize(screw.transform);
            screw.transform.position = new Vector3(-.06f, .0f, -.2f); screw.transform.rotation = Quaternion.Euler(0, 60, 82); screw.transform.localScale = Vector3.one * 1.5f;
            // brighter RGB for the icon
            foreach (var r in pc.GetComponentsInChildren<Renderer>())
                if (r.name.StartsWith("rgb")) { var b = new MaterialPropertyBlock(); b.SetColor("_EmissionColor", new Color(0, 5f, 4.3f)); r.SetPropertyBlock(b); }
            var camGo = new GameObject("cam"); var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.fieldOfView = 30;
            var data = camGo.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = true;
            cam.transform.position = new Vector3(-.42f, .55f, -.82f); cam.transform.LookAt(new Vector3(-.02f, .23f, 0));
            void L(Vector3 pos, Color c, float i, float angle) { var g = new GameObject("l"); g.transform.position = pos; g.transform.LookAt(new Vector3(0, .25f, 0)); var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.color = c; l.intensity = i; l.range = 4; l.spotAngle = angle; l.shadows = LightShadows.Soft; }
            L(new Vector3(-.6f, 1f, -.8f), new Color(1, .93f, .85f), 6, 50);
            L(new Vector3(.8f, .6f, .5f), new Color(.2f, 1f, .9f), 8, 60);
            L(new Vector3(-.2f, .35f, -.5f), new Color(.3f, .9f, 1f), 1.5f, 80);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.12f, .16f, .24f);
            var vol = new GameObject("fx").AddComponent<Volume>(); vol.isGlobal = true;
            vol.sharedProfile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/PostFX.asset");
            Directory.CreateDirectory("Assets/Art/Icon");
            var fg = Grab(cam, 1024);
            // background: navy with a teal radial glow
            var bg = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
            for (int y = 0; y < 1024; y++) for (int x = 0; x < 1024; x++)
            {
                float dx = (x - 560) / 520f, dy = (y - 540) / 520f, g = Mathf.Exp(-(dx * dx + dy * dy) * 2.2f);
                bg.SetPixel(x, y, new Color(.05f + .05f * g, .09f + .45f * g, .16f + .4f * g, 1));
            }
            bg.Apply();
            var full = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
            var fp = fg.GetPixels(); var bp = bg.GetPixels();
            for (int i = 0; i < fp.Length; i++) { var a = fp[i].a; full.SetPixel(i % 1024, i / 1024, Color.Lerp(bp[i], new Color(fp[i].r, fp[i].g, fp[i].b, 1), a)); }
            full.Apply();
            File.WriteAllBytes("Assets/Art/Icon/icon.png", full.EncodeToPNG());
            File.WriteAllBytes("Assets/Art/Icon/icon_bg.png", bg.EncodeToPNG());
            // adaptive foreground: the same render shrunk into the safe zone
            var fgSmall = new Texture2D(1024, 1024, TextureFormat.RGBA32, false);
            var clear = new Color[1024 * 1024]; fgSmall.SetPixels(clear);
            for (int y = 0; y < 1024; y++) for (int x = 0; x < 1024; x++)
            {
                float u = (x - 512) / .68f + 512, v = (y - 512) / .68f + 512;
                if (u < 0 || v < 0 || u >= 1024 || v >= 1024) continue;
                fgSmall.SetPixel(x, y, fg.GetPixelBilinear(u / 1024f, v / 1024f));
            }
            fgSmall.Apply();
            File.WriteAllBytes("Assets/Art/Icon/icon_fg.png", fgSmall.EncodeToPNG());
            Directory.CreateDirectory("docs"); File.WriteAllBytes("docs/icon.png", full.EncodeToPNG());
            AssetDatabase.Refresh();
            Debug.Log("SETUP icon rendered");
        }

        static Texture2D Grab(Camera cam, int size)
        {
            var rt = new RenderTexture(size, size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 8 };
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(size, size, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, size, size), 0, 0); t.Apply();
            cam.targetTexture = null; RenderTexture.active = null;
            return t;
        }
    }
}
