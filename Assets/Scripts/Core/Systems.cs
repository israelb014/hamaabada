using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Hamaabada
{
    // ================================================================ sound
    /// Effects (with small pitch variation so repeats do not sound mechanical), a music playlist that pauses between
    /// tracks and never plays the same one twice in a row, the lab's room tone and the hum of a running device.
    public static class Sound
    {
        static AudioSource sfx, music, hum, room;
        static AudioSource[] voices; static int voice;
        static readonly Dictionary<string, AudioClip> clips = new();
        static readonly string[] tracks = { "m_lofi1", "m_data", "m_lofi2" };
        static int track = -1; static float gap = 2, fade;
        public static readonly List<string> played = new();   // for the self test
        public static readonly HashSet<string> missing = new();
        static bool inLab;
        // sounds that have no file of their own yet fall back to a close relative
        static readonly Dictionary<string, string> alias = new()
        {
            { "unscrew", "screw" }, { "tick", "click" }, { "panel_off", "panel" }, { "panel_on", "panel" }, { "lever", "click" }, { "peel", "wipe" }, { "clip", "click" },
            { "unplug", "click" }, { "plug", "click" }, { "slide_out", "remove" }, { "remove_heavy", "remove" }, { "ram_click", "install" }, { "cpu_seat", "install" }, { "slot_in", "install" },
            { "slide_in", "install" }, { "install_heavy", "install" }, { "pick", "select" }, { "flip", "panel" }, { "meter", "beep" }, { "found", "notify" }, { "done", "coin" },
            { "power_off", "click" }, { "click_dead", "click" }, { "undo", "close" }, { "tool", "select" }, { "hover", null }, { "solder", "heat" }, { "morning", "notify" }, { "achievement", "levelup" },
        };

        public static void Init(GameObject host)
        {
            sfx = host.AddComponent<AudioSource>(); sfx.playOnAwake = false;
            voices = new AudioSource[4];
            for (int i = 0; i < voices.Length; i++) { voices[i] = host.AddComponent<AudioSource>(); voices[i].playOnAwake = false; }
            music = host.AddComponent<AudioSource>(); music.playOnAwake = false; music.loop = false;
            hum = host.AddComponent<AudioSource>(); hum.loop = true; hum.playOnAwake = false; hum.clip = Clip("amb_fan");
            room = host.AddComponent<AudioSource>(); room.loop = true; room.playOnAwake = false; room.clip = Clip("amb_lab");
            track = UnityEngine.Random.Range(0, tracks.Length);
            Apply();
        }

        static AudioClip Clip(string n)
        {
            if (n == null) return null;
            if (!clips.TryGetValue(n, out var c))
            {
                c = Resources.Load<AudioClip>("Audio/" + n);
                if (!c && alias.TryGetValue(n, out var a)) { if (a != null) c = Clip(a); }
                else if (!c) missing.Add(n);
                clips[n] = c;
            }
            return c;
        }

        public static void Apply()
        {
            if (!music) return;
            music.volume = App.I.Settings.music * .5f;
            hum.volume = App.I.Settings.ambience * .22f;
            room.volume = App.I.Settings.ambience * .3f;
        }

        public static void Play(string n, float vol = 1)
        {
            var c = Clip(n);
            if (!c || !sfx) return;
            played.Add(n);
            // short mechanical sounds get a little pitch variation through a pooled voice
            if (n is "screw" or "unscrew" or "click" or "clip" or "plug" or "unplug" or "install" or "remove" or "ram_click" or "tick")
            {
                var v = voices[voice++ % voices.Length];
                v.pitch = UnityEngine.Random.Range(.93f, 1.08f); v.PlayOneShot(c, vol * App.I.Settings.sfx);
            }
            else sfx.PlayOneShot(c, vol * App.I.Settings.sfx);
        }

        public static void Hum(bool on) { if (!hum || !hum.clip) return; if (on && !hum.isPlaying) hum.Play(); else if (!on && hum.isPlaying) hum.Stop(); }

        /// Room tone plays at the bench; the main menu has music only.
        public static void Scene(bool lab) { inLab = lab; if (!room || !room.clip) return; if (lab && !room.isPlaying) room.Play(); else if (!lab && room.isPlaying) room.Stop(); }

        public static void Tick()
        {
            if (!music) return;
            if (music.isPlaying)
            {
                // fade in at the start and out at the end of each track
                float t = music.time, len = music.clip ? music.clip.length : 1;
                float k = Mathf.Clamp01(Mathf.Min(t / 3f, (len - t) / 4f));
                music.volume = App.I.Settings.music * .5f * k;
                return;
            }
            if (App.I.Settings.music <= 0) return;
            gap -= Time.unscaledDeltaTime;
            if (gap > 0) return;
            int next = (track + 1 + UnityEngine.Random.Range(0, tracks.Length - 1)) % tracks.Length;
            track = next;
            music.clip = Clip(tracks[track]);
            if (music.clip) { music.Play(); played.Add("music:" + music.clip.name); }
            gap = UnityEngine.Random.Range(12f, 30f);   // quiet between tracks, with only the room tone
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
            Run(Anim(dur, t => { if (!g) return; g.alpha = Out(t); g.transform.localScale = Vector3.one * Mathf.LerpUnclamped(.94f, 1, Back(t)); }, done));
        }

        public static void Hide(CanvasGroup g, float dur = .16f, Action done = null)
        {
            if (!g) return;
            Run(Anim(dur, t => { if (!g) return; g.alpha = 1 - t; g.transform.localScale = Vector3.one * Mathf.Lerp(1, .96f, t); }, () => { if (g) g.gameObject.SetActive(false); done?.Invoke(); }));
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
        public static bool Mobile => Application.isMobilePlatform || Probe.Has("-mobiletiers");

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
                bool keep = !Mobile || tier >= 1 || l.name is "bench_bar" or "bench2_bar" or "bench_key" or "lamp_ceiling_a" or "bench_front" or "WorkLight";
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
            // phones run fewer lights per object and (on Low) no tone mapping: lift the ambient light so the bench reads as bright as on PC
            float boost = Mobile ? (tier == 0 ? 1.9f : 1.5f) : 1f;
            foreach (var l in UnityEngine.Object.FindObjectsByType<Light>(FindObjectsInactive.Include))
            {
                if (l.name == "WorkLight") continue;
                if (!baseLight.TryGetValue(l, out var b)) baseLight[l] = b = l.intensity;
                l.intensity = b * boost;
            }
            Current = tier;
        }

        public static int Current; static readonly Dictionary<Light, float> baseLight = new();
        public static string Name(int t) => Mobile ? MobileNames[Mathf.Clamp(t, 0, 2)] : PcNames[Mathf.Clamp(t, 0, 3)];
        public static int Count => Mobile ? 3 : 4;
    }
}
