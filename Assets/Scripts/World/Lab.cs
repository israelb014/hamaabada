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
        }

        public void Apply()
        {
            var c = App.I.Career;
            foreach (var kv in groups)
            {
                bool on;
                if (c == null) on = kv.Key is "decor1" or "decor2" or "air_can" or "nobench3" or "nobiglab";
                else on = kv.Key switch { "air_can" => true, "nobench3" => !c.Has("bench3"), "nobiglab" => !c.Has("biglab"), _ => c.Has(kv.Key) };
                kv.Value.SetActive(on);
            }
            var bar2 = GameObject.Find("Lab/Lights/bench2_bar");
        }
    }
}
