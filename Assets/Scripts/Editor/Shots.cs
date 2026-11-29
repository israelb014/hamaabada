using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Hamaabada.EditorTools
{
    /// Editor-side renders of the scene for checking the look without a player build.
    public static class Shots
    {
        public static void Lab()
        {
            EditorSceneManager.OpenScene(BuildTools.ScenePath);
            Directory.CreateDirectory("_work/shots");
            var cam = Camera.main;
            Render(cam, new Vector3(-1.2f, 1.55f, -1.5f), new Vector3(0, .9f, .9f), "_work/shots/lab_overview.png");
            Render(cam, new Vector3(-.2f, 1.25f, .25f), new Vector3(-.2f, .85f, .9f), "_work/shots/lab_bench.png");
            // a sample PC on the bench
            var anchor = GameObject.Find("Lab/Bench1/DeviceAnchor").transform;
            ModelLib.Loader = n => AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Models/" + n + ".fbx");
            var pc = ModelLib.Spawn("case_tower", anchor);
            void Put(string model, string slot, Transform parent)
            {
                var s = FindDeep(parent, slot);
                ModelLib.Spawn(model, s);
            }
            var door = FindDeep(pc.transform, "door_side"); if (door) door.gameObject.SetActive(false);
            Put("mb_atx", "slot_mb", pc.transform);
            Put("cpu_intol", "slot_cpu", pc.transform); Put("cooler_tower", "slot_cooler", pc.transform);
            Put("ram_ddr", "slot_ram_0", pc.transform); Put("ram_ddr", "slot_ram_2", pc.transform);
            Put("gpu_3fan", "slot_gpu", pc.transform); Put("psu", "slot_psu", pc.transform); Put("ssd25", "slot_ssd", pc.transform);
            Put("fan120", "slot_fan_f0", pc.transform); Put("fan120", "slot_fan_f1", pc.transform); Put("fan120", "slot_fan_r", pc.transform);
            foreach (var t in pc.GetComponentsInChildren<Transform>(true))
                if (t.name.StartsWith("slot_") ||  t.parent && t.parent.name.StartsWith("slot_"))
                {
                    var rr = t.GetComponentsInChildren<Renderer>();
                    var b = rr.Length > 0 ? rr[0].bounds : new Bounds();
                    foreach (var r0 in rr) b.Encapsulate(r0.bounds);
                    Debug.Log($"COMP {t.name} parent={t.parent.name} world={t.position.ToString("F3")} rot={t.eulerAngles.ToString("F0")} active={t.gameObject.activeInHierarchy} renderers={rr.Length} bounds={b.center.ToString("F3")} {b.size.ToString("F3")}");
                }
            var c = anchor.position + Vector3.up * .25f;
            Render(cam, c + new Vector3(-.35f, .25f, -.75f), c, "_work/shots/pc_front.png");
            Render(cam, c + new Vector3(.45f, .2f, -.6f), c, "_work/shots/pc_side.png");
            Render(cam, c + new Vector3(-.1f, .05f, -.42f), c + new Vector3(0, .05f, 0), "_work/shots/pc_close.png");
            Debug.Log("SETUP shots done");
        }

        public static Transform FindDeep(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = FindDeep(c, name); if (r) return r; }
            return null;
        }

        public static void Render(Camera cam, Vector3 pos, Vector3 target, string file, int w = 1600, int h = 900)
        {
            cam.transform.position = pos; cam.transform.LookAt(target);
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            cam.targetTexture = rt; cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(file, tex.EncodeToPNG());
            cam.targetTexture = null; RenderTexture.active = null; Object.DestroyImmediate(rt);
        }
    }
}
