using System.Collections.Generic;
using RTLTMPro;
using TMPro;
using UnityEngine;

namespace Hamaabada
{
    /// Switches the lab's upgrade objects on and off and owns the neon sign.
    public class Lab : MonoBehaviour
    {
        readonly Dictionary<string, GameObject> groups = new();

        public void Init()
        {
            var up = GameObject.Find("Lab/Upgrades");
            if (up) foreach (Transform t in up.transform) if (t.name.StartsWith("UPG_")) groups[t.name.Substring(4)] = t.gameObject;
            var anchor = GameObject.Find("Lab/Upgrades/UPG_decor2/NeonAnchor");
            if (anchor)
            {
                var g = new GameObject("neon"); g.transform.SetParent(anchor.transform, false);
                var t = g.AddComponent<TextMeshPro>();
                t.font = UI.Bold; t.fontSize = 3.2f; t.alignment = TextAlignmentOptions.Center; t.text = "הדבעמה";   // plain TMP draws left to right, so the Hebrew word is stored reversed
                t.rectTransform.sizeDelta = new Vector2(3, 1);
                t.ForceMeshUpdate();
                var m = t.fontMaterial;   // an instance of the atlas material that already holds every glyph of the word
                m.SetColor("_FaceColor", new Color(.2f, 1f, .9f) * 2.2f);
                if (m.HasProperty("_GlowColor")) { m.EnableKeyword("GLOW_ON"); m.SetColor("_GlowColor", new Color(.2f, 1, .9f, .6f)); m.SetFloat("_GlowOuter", .4f); m.SetFloat("_GlowPower", .5f); }
            }
        }

        public void Apply()
        {
            var c = App.I.Career;
            foreach (var kv in groups)
            {
                bool on;
                if (c == null) on = kv.Key is "decor1" or "decor2" or "air_can";
                else on = kv.Key switch { "air_can" => true, "heatgun" => c.Has("heatgun"), _ => c.Has(kv.Key) };
                kv.Value.SetActive(on);
            }
            var bar2 = GameObject.Find("Lab/Lights/bench2_bar");
        }
    }
}
