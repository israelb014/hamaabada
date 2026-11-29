using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hamaabada
{
    // ================================================================ sound
    public static class Sound
    {
        static AudioSource sfx, music, hum;
        static readonly Dictionary<string, AudioClip> clips = new();
        static readonly string[] tracks = { "m_lofi1", "m_data", "m_lofi2" };
        static int track;
        public static readonly List<string> played = new();   // for the self test

        public static void Init(GameObject host)
        {
            sfx = host.AddComponent<AudioSource>(); sfx.playOnAwake = false;
            music = host.AddComponent<AudioSource>(); music.playOnAwake = false; music.loop = false;
            hum = host.AddComponent<AudioSource>(); hum.loop = true; hum.playOnAwake = false;
            hum.clip = Clip("amb_fan");
            Apply();
        }

        static AudioClip Clip(string n)
        {
            if (!clips.TryGetValue(n, out var c)) { c = Resources.Load<AudioClip>("Audio/" + n); clips[n] = c; }
            return c;
        }

        public static void Apply()
        {
            if (!music) return;
            music.volume = App.I.Settings.music * .55f;
            hum.volume = App.I.Settings.sfx * .25f;
        }

        public static void Play(string n, float vol = 1)
        {
            var c = Clip(n);
            if (c && sfx) { sfx.PlayOneShot(c, vol * App.I.Settings.sfx); played.Add(n); }
        }

        public static void Hum(bool on) { if (!hum) return; if (on && !hum.isPlaying) hum.Play(); else if (!on && hum.isPlaying) hum.Stop(); }

        public static void Tick()
        {
            if (music && !music.isPlaying && music.volume > 0)
            {
                music.clip = Clip(tracks[track++ % tracks.Length]);
                if (music.clip) { music.Play(); played.Add("music:" + music.clip.name); }
            }
        }
    }

    // ================================================================ tweens
    public class Tween : MonoBehaviour
    {
        static Tween host;
        public static void Run(IEnumerator e) { if (!host) host = new GameObject("Tweens").AddComponent<Tween>(); host.StartCoroutine(e); }

        public static float Back(float t) { const float s = 1.6f; t -= 1; return t * t * ((s + 1) * t + s) + 1; }
        public static float Out(float t) => 1 - (1 - t) * (1 - t) * (1 - t);

        /// Panel open: fade + scale from 92% with a slight overshoot.
        public static void Show(CanvasGroup g, float dur = .22f, Action done = null)
        {
            if (!g) return;
            g.gameObject.SetActive(true);
            Run(Anim(dur, t => { g.alpha = Out(t); g.transform.localScale = Vector3.one * Mathf.LerpUnclamped(.92f, 1, Back(t)); }, done));
        }

        public static void Hide(CanvasGroup g, float dur = .16f, Action done = null)
        {
            if (!g) return;
            Run(Anim(dur, t => { g.alpha = 1 - t; g.transform.localScale = Vector3.one * Mathf.Lerp(1, .95f, t); }, () => { if (g) g.gameObject.SetActive(false); done?.Invoke(); }));
        }

        public static void Slide(RectTransform r, Vector2 from, Vector2 to, float dur = .25f)
        {
            Run(Anim(dur, t => { if (r) r.anchoredPosition = Vector2.LerpUnclamped(from, to, Back(t)); }));
        }

        public static IEnumerator Anim(float dur, Action<float> f, Action done = null)
        {
            for (float t = 0; t < dur; t += Time.unscaledDeltaTime) { f(t / dur); yield return null; }
            f(1); done?.Invoke();
        }
    }

    // ================================================================ quality tiers
    public static class QualityTier
    {
        public static readonly string[] PcNames = { "נמוכה", "בינונית", "גבוהה", "אולטרה" };
        public static readonly string[] MobileNames = { "נמוכה", "בינונית", "גבוהה" };
        public static bool Mobile => Application.isMobilePlatform || Environment.GetCommandLineArgs() is var a && Array.IndexOf(a, "-mobiletiers") >= 0;

        /// First-launch choice from the hardware: RAM, GPU memory and GPU family.
        public static int Detect(int ramMb, int gpuMb, string gpuName, int cores)
        {
            if (!Mobile) return gpuMb >= 6000 ? 3 : gpuMb >= 3000 ? 2 : gpuMb >= 1500 ? 1 : 0;
            string g = (gpuName ?? "").ToLowerInvariant();
            bool weakGpu = g.Contains("mali-g5") || g.Contains("mali-t") || g.Contains("adreno (tm) 5") || g.Contains("adreno (tm) 60") || g.Contains("adreno (tm) 61") || g.Contains("powervr") || g.Contains("mali-g31") || g.Contains("mali-g52");
            bool strongGpu = g.Contains("adreno (tm) 7") || g.Contains("adreno (tm) 8") || g.Contains("mali-g7") || g.Contains("immortalis") || g.Contains("xclipse");
            if (ramMb < 3500 || weakGpu || cores < 6) return 0;
            if (ramMb >= 7000 && strongGpu) return 2;
            return 1;
        }

        public static int Auto() => Detect(SystemInfo.systemMemorySize, SystemInfo.graphicsMemorySize, SystemInfo.graphicsDeviceName, SystemInfo.processorCount);

        public static void Apply(int tier)
        {
            string name = Mobile ? new[] { "Mobile_Low", "Mobile_Medium", "Mobile_High" }[Mathf.Clamp(tier, 0, 2)] : new[] { "PC_Low", "PC_Medium", "PC_High", "PC_Ultra" }[Mathf.Clamp(tier, 0, 3)];
            var asset = Resources.Load<RenderPipelineAsset>("Pipelines/" + name);
            QualitySettings.SetQualityLevel(Mathf.Clamp(Mobile ? tier : tier, 0, 3), true);
            if (asset) { QualitySettings.renderPipeline = asset; GraphicsSettings.defaultRenderPipeline = asset; }
            Application.targetFrameRate = Mobile ? (tier >= 2 ? 60 : 30) : -1;
            QualitySettings.vSyncCount = Mobile ? 0 : 1;
            // the low tier keeps baked light only: realtime lights off except the bench bar (which casts no shadow there)
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.bakingOutput.isBaked && l.bakingOutput.lightmapBakeType == LightmapBakeType.Baked) continue;
                // Low keeps the few key lights (no shadows) so the baked room still has direct light on the bench
                bool keep = !Mobile || tier >= 1 || l.name is "bench_bar" or "bench2_bar" or "bench_key" or "lamp_ceiling_a";
                l.enabled = keep;
                l.shadows = (Mobile && tier == 0) ? LightShadows.None : (Mobile && tier == 1 && l.name != "bench_bar") ? LightShadows.None : LightShadows.Soft;
            }
            var cam = Camera.main;
            if (cam)
            {
                var data = cam.GetUniversalAdditionalCameraData();
                data.renderPostProcessing = !Mobile || tier >= 1;
                data.antialiasing = Mobile && tier == 0 ? AntialiasingMode.None : (!Mobile && tier >= 2 ? AntialiasingMode.None : AntialiasingMode.FastApproximateAntialiasing);
            }
            foreach (var p in UnityEngine.Object.FindObjectsByType<ReflectionProbe>(FindObjectsInactive.Include)) p.enabled = !Mobile || tier >= 1;
            Current = tier;
        }

        public static int Current;
        public static string Name(int t) => Mobile ? MobileNames[Mathf.Clamp(t, 0, 2)] : PcNames[Mathf.Clamp(t, 0, 3)];
        public static int Count => Mobile ? 3 : 4;
    }
}
