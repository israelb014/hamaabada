using UnityEditor;
using UnityEngine;
namespace Hamaabada.EditorTools
{
    public static class Dump
    {
        public static void Models()
        {
            foreach (var n in new[] { "case_tower", "mb_atx", "gpu_3fan", "cpu_intol" })
            {
                var g = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/Models/" + n + ".fbx");
                foreach (var t in g.GetComponentsInChildren<Transform>(true))
                {
                    var r = t.GetComponent<Renderer>();
                    Debug.Log($"DUMP {n} {t.name} parent={(t.parent ? t.parent.name : "-")} pos={t.localPosition.ToString("F3")} rot={t.localEulerAngles.ToString("F0")} scale={t.localScale.ToString("F2")} bounds={(r ? r.bounds.center.ToString("F3") + " " + r.bounds.size.ToString("F3") : "")}");
                }
            }
        }
    }
}
