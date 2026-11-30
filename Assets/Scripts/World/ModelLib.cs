using System.Collections.Generic;
using UnityEngine;

namespace Hamaabada
{
    /// Loads the imported models. FBX roots come in turned 90 degrees (Z-up files); Normalize moves that turn into the
    /// children so every spawned root is identity and parts can be parented to slots of other models.
    public static class ModelLib
    {
        static readonly Dictionary<string, GameObject> cache = new();
        public static System.Func<string, GameObject> Loader;   // set by the editor tools; at runtime models come from Resources

        public static GameObject Prefab(string name)
        {
            if (cache.TryGetValue(name, out var g) && g) return g;
            g = Loader != null ? Loader(name) : Resources.Load<GameObject>("Models/" + name);
            if (g == null) Debug.LogError("Model not found: " + name);
            cache[name] = g;
            return g;
        }

        public static GameObject Spawn(string name, Transform parent = null)
        {
            if (name != null && name.StartsWith("proc_")) return ProcModel(name, parent);
            var src = Prefab(name);
            var g = src ? Object.Instantiate(src) : new GameObject(name);
            g.name = name;
            Normalize(g.transform);
            if (parent) { g.transform.SetParent(parent, false); g.transform.localPosition = Vector3.zero; g.transform.localRotation = Quaternion.identity; }
            return g;
        }

        /// Small parts built from primitives (no model file).
        static GameObject ProcModel(string name, Transform parent)
        {
            var g = new GameObject(name);
            if (parent) g.transform.SetParent(parent, false);
            void Box(string n, Vector3 size, Vector3 pos, string mat)
            {
                var b = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.Destroy(b.GetComponent<Collider>());
                b.name = n; b.transform.SetParent(g.transform, false); b.transform.localScale = size; b.transform.localPosition = pos;
                b.GetComponent<Renderer>().sharedMaterial = Resources.Load<Material>("Materials/" + mat);
            }
            switch (name)
            {
                case "proc_phshield":   // stamped steel plate over the connectors
                    Box("plate", new Vector3(.05f, .0005f, .034f), new Vector3(0, .00025f, 0), "M_Nickel");
                    Box("rib", new Vector3(.04f, .0004f, .004f), new Vector3(0, .0007f, .008f), "M_Nickel");
                    Box("rib2", new Vector3(.04f, .0004f, .004f), new Vector3(0, .0007f, -.008f), "M_Nickel");
                    Box("mark", new Vector3(.012f, .0002f, .005f), new Vector3(-.012f, .0006f, 0), "M_Chip");
                    break;
                default: Box("body", new Vector3(.02f, .004f, .02f), new Vector3(0, .002f, 0), "M_PlasticBlack"); break;
            }
            return g;
        }

        public static void Normalize(Transform root)
        {
            var R = root.localRotation;
            if (Quaternion.Angle(R, Quaternion.identity) < .01f) return;
            var mf = root.GetComponent<MeshFilter>();
            if (mf)
            {
                var child = new GameObject(root.name + "_mesh");
                child.transform.SetParent(root, false);
                child.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var src = root.GetComponent<MeshRenderer>();
                var mr = child.AddComponent<MeshRenderer>(); mr.sharedMaterials = src.sharedMaterials;
                Object.DestroyImmediate(src); Object.DestroyImmediate(mf);
            }
            Fix(root, R);
            root.localRotation = Quaternion.identity;
        }

        /// Meshes keep their world turn (their vertices are in the file's frame); empties (slots, hinges) are converted
        /// into the Unity frame, so a slot without rotation in Blender is identity here, and their children follow.
        static void Fix(Transform parent, Quaternion R)
        {
            var inv = Quaternion.Inverse(R);
            foreach (Transform c in parent)
            {
                c.localPosition = R * c.localPosition;
                if (c.GetComponent<MeshFilter>()) c.localRotation = R * c.localRotation;
                else { c.localRotation = R * c.localRotation * inv; Fix(c, R); }
            }
        }

        public static Transform Find(Transform t, string name)
        {
            if (t.name == name) return t;
            foreach (Transform c in t) { var r = Find(c, name); if (r) return r; }
            return null;
        }
    }
}
