using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Hamaabada
{
    /// Measurements taken on the real player for the audits: frame-to-frame flicker, frame rate and screen luminance.
    public static class Probe
    {
        static string[] args;
        /// Command-line arguments, plus the words in <persistentDataPath>/args.txt when that file exists
        /// (the way test flags reach the Android build: adb pushes the file before launching).
        public static string[] Args
        {
            get
            {
                if (args != null) return args;
                var list = new List<string>(Environment.GetCommandLineArgs());
                try { var f = Path.Combine(Application.persistentDataPath, "args.txt"); if (File.Exists(f)) list.AddRange(File.ReadAllText(f).Split(new[] { ' ', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries)); } catch { }
                return args = list.ToArray();
            }
        }
        public static bool Has(string name) => Args.Contains(name);
        public static string Arg(string name, string def = null) { var a = Args; int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : def; }

        public class FlickerResult { public float mean, p99, max, globalMax, lum; public int frames, worstX, worstY; public float fps; }

        const int W = 160, H = 90;

        /// Captures every frame for `seconds` into a 160x90 luminance grid and measures the second difference over time per cell
        /// (|L[t+1] - 2 L[t] + L[t-1]|, 0-255 scale). A steady or smoothly moving picture stays near zero; flicker does not.
        public static IEnumerator Flicker(float seconds, string dir, string name, Action<FlickerResult> done)
        {
            var full = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            var prevFull = new RenderTexture(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
            int saved = 0;
            var small = new RenderTexture(W, H, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
            var mid = new RenderTexture(W * 4, H * 4, 0, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Bilinear };
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            float[] a = null, b = null; var energy = new float[W * H]; var peak = new float[W * H];
            var global = new List<float>(); var worstSeries = new List<float[]>();
            int frames = 0; float t0 = Time.realtimeSinceStartup; float gPrev = 0, gPrev2 = 0, gMax = 0;
            while (Time.realtimeSinceStartup - t0 < seconds)
            {
                yield return new WaitForEndOfFrame();
                ScreenCapture.CaptureScreenshotIntoRenderTexture(full);
                Graphics.Blit(full, mid); Graphics.Blit(mid, small);
                var prev = RenderTexture.active; RenderTexture.active = small; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0, false); RenderTexture.active = prev;
                var px = tex.GetRawTextureData<byte>();
                var c = new float[W * H]; float g = 0;
                for (int i = 0; i < c.Length; i++) { c[i] = px[i * 3] * .2126f + px[i * 3 + 1] * .7152f + px[i * 3 + 2] * .0722f; g += c[i]; }
                g /= c.Length; global.Add(g);
                if (a != null && b != null)
                {
                    for (int i = 0; i < c.Length; i++) { float d = Mathf.Abs(c[i] - 2 * b[i] + a[i]); energy[i] += d; if (d > peak[i]) peak[i] = d; }
                    gMax = Mathf.Max(gMax, Mathf.Abs(g - 2 * gPrev + gPrev2));
                    // a whole-screen jump: keep the frame before it and the frame of it, to see what blinked
                    if (Mathf.Abs(gPrev - gPrev2) > .4f && saved < 2) { Save(prevFull, Path.Combine(dir, $"{name}_jump{saved}_a.png")); Save(full, Path.Combine(dir, $"{name}_jump{saved}_b.png")); saved++; }
                }
                Graphics.Blit(full, prevFull);
                gPrev2 = gPrev; gPrev = g; a = b; b = c; frames++;
            }
            var r = new FlickerResult { frames = frames, fps = frames / seconds, globalMax = gMax, lum = global.Count > 0 ? global.Average() : 0 };
            int n = Mathf.Max(1, frames - 2);
            for (int i = 0; i < energy.Length; i++) energy[i] /= n;
            r.mean = energy.Average();
            var sorted = energy.OrderBy(x => x).ToArray(); r.p99 = sorted[(int)(sorted.Length * .99f)]; r.max = sorted[^1];
            int wi = Array.IndexOf(energy, r.max); r.worstX = wi % W; r.worstY = wi / W;
            // heat map: mean flicker energy per cell, 8 units = full red
            var heat = new Texture2D(W, H, TextureFormat.RGB24, false);
            for (int i = 0; i < energy.Length; i++) { float k = Mathf.Clamp01(energy[i] / 8f); heat.SetPixel(i % W, i / W, new Color(k, Mathf.Clamp01(peak[i] / 40f), .15f)); }
            heat.Apply();
            Directory.CreateDirectory(dir);
            File.WriteAllBytes(Path.Combine(dir, name + "_heat.png"), heat.EncodeToPNG());
            File.WriteAllLines(Path.Combine(dir, name + "_global.csv"), global.Select(x => x.ToString("0.00")));
            UnityEngine.Object.Destroy(full); UnityEngine.Object.Destroy(small); UnityEngine.Object.Destroy(mid); UnityEngine.Object.Destroy(tex); UnityEngine.Object.Destroy(heat);
            done(r);
        }

        static void Save(RenderTexture rt, string file)
        {
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0, false); t.Apply();
            RenderTexture.active = prev; File.WriteAllBytes(file, t.EncodeToPNG()); UnityEngine.Object.Destroy(t);
        }

        /// Debug switches used to find what flickers: -fx nopost,noshadow,nofans,nodemo,norgb,nolights,freeze
        public static void ApplyFx()
        {
            var fx = (Arg("-fx", "") ?? "").Split(',');
            var cam = Camera.main;
            if (fx.Contains("nopost") && cam) cam.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            if (fx.Contains("noshadow")) foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) l.shadows = LightShadows.None;
            if (fx.Contains("nolights")) foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include)) l.enabled = false;
            if (fx.Contains("freeze") && CameraRig.I) CameraRig.I.frozen = true;
            var urp = QualitySettings.renderPipeline as UniversalRenderPipelineAsset;
            if (cam && (fx.Contains("taa") || fx.Contains("smaa") || fx.Contains("fxaa") || fx.Contains("nomsaa")))
            {
                var data = cam.GetUniversalAdditionalCameraData();
                if (urp && !fx.Contains("fxaa")) urp.msaaSampleCount = 1;
                data.antialiasing = fx.Contains("taa") ? AntialiasingMode.TemporalAntiAliasing : fx.Contains("smaa") ? AntialiasingMode.SubpixelMorphologicalAntiAliasing : fx.Contains("fxaa") ? AntialiasingMode.FastApproximateAntialiasing : AntialiasingMode.None;
                data.antialiasingQuality = AntialiasingQuality.High;
            }
            if (fx.Contains("nobloom")) foreach (var v in UnityEngine.Object.FindObjectsByType<UnityEngine.Rendering.Volume>(FindObjectsInactive.Include)) if (v.sharedProfile && v.sharedProfile.TryGet<Bloom>(out var bl)) bl.active = false;
            if (fx.Contains("noprobe")) foreach (var rp in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include)) rp.enabled = false;
            if (fx.Contains("scale") && urp) urp.renderScale = 1.5f;
            foreach (var v in UnityEngine.Object.FindObjectsByType<DeviceView>(FindObjectsInactive.Include))
            {
                if (fx.Contains("nodemo")) v.gameObject.SetActive(false);
                if (fx.Contains("nofans")) v.FreezeFans = true;
                if (fx.Contains("norgb")) v.SetPower(false);
            }
        }
    }
}
