using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    public enum PickKind { Part, Ghost, Door, Screw, Cable, Connector, Paste, Device }

    public class Pick : MonoBehaviour
    {
        public PickKind kind; public string id; public int index; public DeviceView view;
    }

    /// The 3D picture of one DeviceState on a bench. Rebuild() mirrors the state; Update animates power effects.
    public class DeviceView : MonoBehaviour
    {
        public DeviceState State;
        public bool Powered;
        public float Load;          // 0..1, drives fan speed
        public bool Thermal;
        public Transform Root, Body;
        public readonly Dictionary<string, GameObject> parts = new();
        readonly Dictionary<string, GameObject> ghosts = new();
        readonly List<GameObject> extras = new();
        readonly List<Transform> rotors = new();
        readonly List<Renderer> rgb = new(), screens = new();
        public Bounds LocalBounds;
        float flipT, flipTarget, lidT;
        static Material rim, dustMat;
        MaterialPropertyBlock mpb;

        public static DeviceView Create(DeviceState s, Transform anchor)
        {
            var g = new GameObject("Device_" + s.uid);
            g.transform.SetParent(anchor, false);
            var v = g.AddComponent<DeviceView>();
            v.State = s;
            v.Rebuild();
            v.flipT = v.flipTarget = s.flipped ? 1 : 0;
            v.lidT = s.flipped ? 0 : 1;
            v.ApplyFlip();
            return v;
        }

        public static Material Mat(string name) => Resources.Load<Material>("Materials/" + name);
        public static Material Rim { get { if (!rim) { rim = new Material(Shader.Find("Hamaabada/Rim")); } return rim; } }

        // ------------------------------------------------------------ build
        public void Rebuild()
        {
            mpb ??= new MaterialPropertyBlock();
            if (Root) Destroy(Root.gameObject);
            parts.Clear(); ghosts.Clear(); extras.Clear(); rotors.Clear(); rgb.Clear(); screens.Clear();
            var D = State.D;
            Root = new GameObject("root").transform; Root.SetParent(transform, false);
            Body = ModelLib.Spawn(D.model, Root).transform;
            Tag(Body.gameObject, PickKind.Device, D.id);
            foreach (var door in D.doors)
            {
                var t = ModelLib.Find(Body, door.obj);
                if (!t) continue;
                var ds = State.Door(door.obj);
                Tag(t.gameObject, PickKind.Door, door.obj);
                t.gameObject.SetActive(!ds.open);
                for (int i = 0; i < door.screws; i++)
                {
                    var sc = ModelLib.Find(t, "screw_" + i);
                    if (!sc) continue;
                    Tag(sc.gameObject, PickKind.Screw, door.obj, i);
                    sc.localPosition = ScrewBase(sc, door, i) + ScrewLift(door) * (ds.screwsOut[i] ? 1 : 0);
                }
            }
            LocalBounds = BoundsOf(Body, transform);
            // parts: parents first
            foreach (var s in D.slots.OrderBy(s => s.parent == null ? 0 : 1)) SpawnPart(s);
            // phone battery connector
            var conn = ModelLib.Find(Body, "dyn_battconn");
            if (conn) { Tag(conn.gameObject, PickKind.Connector, "batt"); conn.localPosition = ConnBase(conn) + (State.battConnected ? Vector3.zero : new Vector3(0, .004f, -.002f)); }
            BuildCables();
            BuildPaste();
            CollectFx(Root);
            ApplyDust();
            SetPower(Powered);
        }

        /// Moves the screws to match the state without rebuilding the device.
        public void UpdateScrews()
        {
            foreach (var door in State.D.doors)
            {
                var t = ModelLib.Find(Body, door.obj); if (!t) continue;
                var ds = State.Door(door.obj);
                for (int i = 0; i < door.screws; i++)
                {
                    var sc = ModelLib.Find(t, "screw_" + i); if (!sc) continue;
                    StartCoroutine(ScrewAnim(sc, ScrewBase(sc, door, i) + ScrewLift(door) * (ds.screwsOut[i] ? 1 : 0)));
                }
            }
        }

        IEnumerator ScrewAnim(Transform sc, Vector3 to)
        {
            Vector3 from = sc.localPosition;
            if ((from - to).sqrMagnitude < 1e-10f) yield break;
            var q0 = sc.localRotation;
            for (float t = 0; t < 1 && sc; t += Time.deltaTime * 4)
            {
                sc.localPosition = Vector3.Lerp(from, to, t);
                sc.localRotation = q0 * Quaternion.Euler(0, t * 720, 0);
                yield return null;
            }
            if (sc) { sc.localPosition = to; sc.localRotation = q0; }
        }

        readonly Dictionary<Transform, Vector3> basePos = new();
        Vector3 ScrewBase(Transform t, DoorDef d, int i) { if (!basePos.ContainsKey(t)) basePos[t] = t.localPosition; return basePos[t]; }
        Vector3 ConnBase(Transform t) { if (!basePos.ContainsKey(t)) basePos[t] = t.localPosition; return basePos[t]; }
        Vector3 ScrewLift(DoorDef d) => State.D.cat == Cat.Desktop ? new Vector3(0, 0, -.006f) : new Vector3(0, .004f, 0);

        public Transform Anchor(SlotDef s)
        {
            Transform host = s.parent != null && parts.TryGetValue(s.parent, out var p) && p ? p.transform : Body;
            return ModelLib.Find(host, s.anchor);
        }

        void SpawnPart(SlotDef s)
        {
            var st = State.S(s.id);
            if (st.part == null) return;
            var a = Anchor(s);
            if (!a) return;
            var def = st.part.D;
            var g = ModelLib.Spawn(def.model, a);
            g.name = "part_" + s.id;
            ApplySkin(g, def);
            if (def.type == "ram" && !def.rgb) { var bar = ModelLib.Find(g.transform, "rgb_bar"); if (bar) bar.gameObject.SetActive(false); }
            Tag(g, PickKind.Part, s.id);
            if (s.hinge && st.opened) g.transform.localRotation = Quaternion.Euler(0, 0, -100) * Quaternion.identity;
            if (s.hinge && st.opened) g.transform.localPosition = new Vector3(-.04f, .045f, 0);
            if (st.part.broken) Damage(g, def);
            parts[s.id] = g;
        }

        public static void ApplySkin(GameObject g, PartDef def)
        {
            if (def.skin.Count == 0) return;
            foreach (var r in g.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials; bool ch = false;
                for (int i = 0; i < mats.Length; i++)
                    if (mats[i] && def.skin.TryGetValue(mats[i].name, out var to)) { var m = Mat(to); if (m) { mats[i] = m; ch = true; } }
                if (ch) r.sharedMaterials = mats;
            }
        }

        void Damage(GameObject g, PartDef def)
        {
            switch (def.type)
            {
                case "phone_screen": case "phone_back": case "laptop_screen": Overlay(g, "M_Crack"); break;
                case "psu": case "hdmi_port": case "phone_port": Overlay(g, "M_Burn", .6f); break;
                case "phone_battery": case "laptop_battery": g.transform.localScale = new Vector3(1, 1.6f, 1) + (def.type == "laptop_battery" ? new Vector3(0, -.6f, .6f) : Vector3.zero); break;
            }
        }

        /// A flat decal quad over the largest face of the part.
        void Overlay(GameObject g, string mat, float size = 1)
        {
            var b = BoundsOf(g.transform, g.transform);
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "dyn_overlay"; q.transform.SetParent(g.transform, false);
            var s = b.size;
            // face the thinnest axis
            if (s.y <= s.x && s.y <= s.z) { q.transform.localRotation = Quaternion.Euler(90, 0, 0); q.transform.localPosition = b.center + Vector3.up * (s.y / 2 + .0004f); q.transform.localScale = new Vector3(s.x, s.z, 1) * size; }
            else if (s.z <= s.x) { q.transform.localRotation = Quaternion.identity; q.transform.localPosition = b.center - Vector3.forward * (s.z / 2 + .0004f); q.transform.localScale = new Vector3(s.x, s.y, 1) * size; }
            else { q.transform.localRotation = Quaternion.Euler(0, 90, 0); q.transform.localPosition = b.center - Vector3.right * (s.x / 2 + .0004f); q.transform.localScale = new Vector3(s.z, s.y, 1) * size; }
            if (State.D.cat == Cat.Phone && g.name.Contains("back")) { q.transform.localRotation = Quaternion.Euler(-90, 0, 0); q.transform.localPosition = b.center - Vector3.up * (s.y / 2 + .0004f); }
            q.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        }

        void Tag(GameObject g, PickKind k, string id, int index = 0)
        {
            var p = g.GetComponent<Pick>() ?? g.AddComponent<Pick>();
            p.kind = k; p.id = id; p.index = index; p.view = this;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.GetComponent<Collider>()) continue;
                // child objects that belong to another pick (doors under the body, screws under doors) get their own tag later
                if (mf.gameObject != g && mf.GetComponentInParent<Pick>() != p) continue;
                if (mf.name.StartsWith("dyn_overlay")) continue;
                var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
            }
        }

        public static Bounds BoundsOf(Transform t, Transform space)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            bool any = false; var b = new Bounds();
            foreach (var r in rs)
            {
                if (r.name.StartsWith("dyn_overlay")) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var mb = mf.sharedMesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var c = mb.center + Vector3.Scale(mb.extents, new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                    var w = space.InverseTransformPoint(r.transform.TransformPoint(c));
                    if (!any) { b = new Bounds(w, Vector3.zero); any = true; } else b.Encapsulate(w);
                }
            }
            return b;
        }

        // ------------------------------------------------------------ cables (desktop)
        void BuildCables()
        {
            var D = State.D;
            foreach (var c in D.cables)
            {
                Transform from = EndPoint(c.from, c.fromConn), to = EndPoint(c.to, c.toConn);
                if (!from || !to) continue;
                bool on = State.cables.Contains(c.id);
                // the plug at the device end is what the player clicks
                var plug = GameObject.CreatePrimitive(PrimitiveType.Cube);
                plug.name = "dyn_plug_" + c.id; plug.transform.SetParent(to, false);
                float w = c.id == "atx" ? .012f : c.id == "sata" ? .006f : .009f;
                plug.transform.localScale = new Vector3(c.id == "atx" ? .014f : .01f, .008f, c.id == "atx" ? .05f : w);
                plug.transform.localPosition = on ? new Vector3(0, 0, 0) : new Vector3(0, -.035f, -.02f);
                if (c.id == "pcie" || c.id == "sata") plug.transform.localScale = new Vector3(.018f, .01f, .009f);
                plug.GetComponent<Renderer>().sharedMaterial = Mat("M_PlasticBlack");
                Destroy(plug.GetComponent<BoxCollider>());
                var bc = plug.AddComponent<BoxCollider>(); bc.size = Vector3.one * 1.8f;
                var pk = plug.AddComponent<Pick>(); pk.kind = PickKind.Cable; pk.id = c.id; pk.view = this;
                extras.Add(plug);
                // the sleeve from the PSU to the plug
                var grommet = ModelLib.Find(Body, "conn_grommet");
                var pts = new List<Vector3>();
                Vector3 a = transform.InverseTransformPoint(from.position), b = transform.InverseTransformPoint(plug.transform.position);
                pts.Add(a);
                if (c.from == "psu" && grommet && c.to == "mb") { var g = transform.InverseTransformPoint(grommet.position); pts.Add(new Vector3(a.x, a.y + .04f, g.z + .01f)); pts.Add(g + new Vector3(0, 0, .015f)); pts.Add(g); }
                else pts.Add((a + b) / 2 + Vector3.down * .03f);
                pts.Add(b + (on ? Vector3.zero : new Vector3(0, -.01f, 0)));
                var tube = new GameObject("dyn_cable_" + c.id);
                tube.transform.SetParent(transform, false);
                tube.AddComponent<MeshFilter>().sharedMesh = Tube(Smooth(pts, 10), c.id == "atx" ? .0065f : .004f);
                tube.AddComponent<MeshRenderer>().sharedMaterial = Mat("M_Cable");
                extras.Add(tube);
            }
        }

        Transform EndPoint(string slot, string conn)
        {
            if (slot == "storage") { var s = parts.ContainsKey("ssd") ? parts["ssd"] : parts.ContainsKey("hdd") ? parts["hdd"] : null; return s ? ModelLib.Find(s.transform, conn) : null; }
            return parts.TryGetValue(slot, out var g) && g ? ModelLib.Find(g.transform, conn) : null;
        }

        static List<Vector3> Smooth(List<Vector3> p, int per)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < p.Count - 1; i++)
            {
                Vector3 p0 = p[Mathf.Max(i - 1, 0)], p1 = p[i], p2 = p[i + 1], p3 = p[Mathf.Min(i + 2, p.Count - 1)];
                for (int k = 0; k < per; k++)
                {
                    float t = k / (float)per, t2 = t * t, t3 = t2 * t;
                    o.Add(.5f * (2 * p1 + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (-p0 + 3 * p1 - 3 * p2 + p3) * t3));
                }
            }
            o.Add(p[p.Count - 1]); return o;
        }

        public static Mesh Tube(List<Vector3> path, float r, int sides = 8)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var tri = new List<int>();
            Vector3 prevUp = Vector3.up; float len = 0;
            for (int i = 0; i < path.Count; i++)
            {
                var fwd = (i < path.Count - 1 ? path[i + 1] - path[i] : path[i] - path[i - 1]).normalized;
                if (fwd == Vector3.zero) fwd = Vector3.forward;
                var right = Vector3.Cross(prevUp, fwd).normalized; if (right == Vector3.zero) right = Vector3.right;
                var up = Vector3.Cross(fwd, right); prevUp = up;
                if (i > 0) len += (path[i] - path[i - 1]).magnitude;
                for (int s = 0; s <= sides; s++)
                {
                    float a = s / (float)sides * Mathf.PI * 2;
                    var dir = right * Mathf.Cos(a) + up * Mathf.Sin(a);
                    v.Add(path[i] + dir * r); n.Add(dir); uv.Add(new Vector2(s / (float)sides, len * 20));
                }
                if (i > 0)
                    for (int s = 0; s < sides; s++)
                    {
                        int a0 = (i - 1) * (sides + 1) + s, b0 = i * (sides + 1) + s;
                        tri.AddRange(new[] { a0, b0, a0 + 1, a0 + 1, b0, b0 + 1 });
                    }
            }
            var m = new Mesh(); m.SetVertices(v); m.SetNormals(n); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
            return m;
        }

        // ------------------------------------------------------------ paste spot
        void BuildPaste()
        {
            foreach (var s in State.D.slots.Where(x => x.paste))
            {
                if (State.Part(s.id) != null) continue;
                if (State.D.cat == Cat.Desktop && State.Part("cpu") == null) continue;
                var a = Anchor(s); if (!a) continue;
                var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
                q.name = "dyn_paste_" + s.id; q.transform.SetParent(a, false);
                Destroy(q.GetComponent<Collider>());
                int ps = State.Paste(s.id);
                bool desktop = State.D.cat == Cat.Desktop;
                q.transform.localRotation = desktop ? Quaternion.identity : Quaternion.Euler(State.D.cat == Cat.Laptop ? -90 : 90, 0, 0);
                q.transform.localPosition = desktop ? new Vector3(0, 0, .0052f) : new Vector3(0, State.D.cat == Cat.Laptop ? -.0002f : .0004f, 0);
                if (!desktop) q.transform.localPosition = State.D.cat == Cat.Laptop ? new Vector3(0, -.0003f, 0) : new Vector3(0, .0003f, 0);
                q.transform.localScale = Vector3.one * (desktop ? .03f : .022f);
                var r = q.GetComponent<Renderer>();
                r.sharedMaterial = Mat(ps == 1 ? "M_PasteFresh" : ps == 0 ? "M_PasteFresh" : "M_PasteDry");
                r.enabled = ps != 0;
                var bc = q.AddComponent<BoxCollider>(); bc.size = new Vector3(1.3f, 1.3f, .2f);
                var pk = q.AddComponent<Pick>(); pk.kind = PickKind.Paste; pk.id = s.id; pk.view = this;
                extras.Add(q);
            }
        }

        // ------------------------------------------------------------ dust
        readonly List<Renderer> dustR = new();
        void ApplyDust()
        {
            dustMat ??= Mat("M_Dust");
            dustR.Clear();
            if (State.dust < .02f) return;
            foreach (var r in Root.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name.StartsWith("dyn") || r.name.StartsWith("rgb") || r.name.StartsWith("door")) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var g = new GameObject("dyn_dust"); g.transform.SetParent(r.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var dr = g.AddComponent<MeshRenderer>();
                dr.sharedMaterials = Enumerable.Repeat(dustMat, mf.sharedMesh.subMeshCount).ToArray();
                dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dustR.Add(dr);
            }
            UpdateDust();
        }

        public void UpdateDust()
        {
            float a = Mathf.Clamp01(State.dust * .8f);
            foreach (var r in dustR)
            {
                if (!r) continue;
                r.enabled = a > .03f;
                r.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", new Color(.6f, .58f, .55f, a)); r.SetPropertyBlock(mpb);
            }
        }

        // ------------------------------------------------------------ power, fans, RGB, screens
        void CollectFx(Transform t)
        {
            foreach (var tr in t.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.StartsWith("rotor")) rotors.Add(tr);
                var r = tr.GetComponent<Renderer>();
                if (!r) continue;
                if (tr.name.StartsWith("rgb")) rgb.Add(r);
                if (tr.name.StartsWith("dyn_display") || tr.name.StartsWith("dyn_screen")) screens.Add(r);
            }
        }

        public void SetPower(bool on)
        {
            Powered = on;
            foreach (var r in rgb) { r.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", on ? EmissionOf(r) : Color.black); r.SetPropertyBlock(mpb); }
            foreach (var r in screens)
            {
                r.GetPropertyBlock(mpb);
                var part = r.GetComponentInParent<Pick>();
                bool broken = part && part.kind == PickKind.Part && State.Part(part.id) != null && State.Part(part.id).broken && State.D.cat == Cat.Laptop;
                mpb.SetColor("_EmissionColor", on && !broken ? Color.white * 1.1f : Color.black); r.SetPropertyBlock(mpb);
            }
        }

        static Color EmissionOf(Renderer r) => r.sharedMaterial && r.sharedMaterial.HasProperty("_EmissionColor") ? r.sharedMaterial.GetColor("_EmissionColor") : Color.cyan;

        bool RotorBroken(Transform rotor)
        {
            var pick = rotor.GetComponentInParent<Pick>();
            if (pick == null || pick.kind != PickKind.Part) return false;
            var p = State.Part(pick.id);
            return p != null && p.broken && (p.D.type == "fan" || p.D.type == "console_fan" || p.D.type == "laptop_fan" || (p.D.type == "psu"));
        }

        void Update()
        {
            if (Powered)
            {
                float speed = 600 + Load * 1400;
                foreach (var r in rotors)
                {
                    if (!r || RotorBroken(r)) continue;
                    var axis = r.parent.InverseTransformDirection(AxisOf(r));
                    r.Rotate(AxisOf(r), speed * Time.deltaTime, Space.Self);
                }
            }
            if (Mathf.Abs(flipT - flipTarget) > .001f || State.D.cat == Cat.Laptop)
            {
                flipT = Mathf.MoveTowards(flipT, flipTarget, Time.deltaTime * 1.6f);
                float lidTarget = State.flipped ? 0 : 1;
                if (State.flipped) lidT = Mathf.MoveTowards(lidT, lidTarget, Time.deltaTime * 2.5f);
                else if (flipT < .05f) lidT = Mathf.MoveTowards(lidT, lidTarget, Time.deltaTime * 1.5f);
                ApplyFlip();
            }
        }

        Vector3 AxisOf(Transform rotor)
        {
            // the rotor's thinnest local axis is its spin axis
            var mf = rotor.GetComponent<MeshFilter>();
            if (!mf) return Vector3.forward;
            var s = mf.sharedMesh.bounds.size;
            return s.x < s.y && s.x < s.z ? Vector3.right : s.y < s.z ? Vector3.up : Vector3.forward;
        }

        public void Flip(bool flipped)
        {
            State.flipped = flipped;
            flipTarget = flipped ? 1 : 0;
        }

        void ApplyFlip()
        {
            if (!Root) return;
            float t = Mathf.SmoothStep(0, 1, flipT);
            float h = LocalBounds.size.y;
            float lift = Mathf.Sin(t * Mathf.PI) * .12f + t * h;
            Root.localRotation = Quaternion.Euler(0, 0, 180 * t);
            Root.localPosition = new Vector3(0, lift, 0);
            var lid = ModelLib.Find(Body, "anim_lid");
            if (lid) lid.localRotation = Quaternion.Euler(-105 * Mathf.SmoothStep(0, 1, lidT), 0, 0);
        }

        // ------------------------------------------------------------ ghosts (install targets)
        public void ShowGhosts(PartInst p)
        {
            ClearGhosts();
            if (p == null) return;
            foreach (var s in State.D.slots)
            {
                if (!Rules.CanInstall(State, s, p, out _)) continue;
                var a = Anchor(s); if (!a) continue;
                var g = ModelLib.Spawn(p.D.model, a);
                g.name = "ghost_" + s.id;
                foreach (var r in g.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials = Enumerable.Repeat(Rim, r.sharedMaterials.Length).ToArray();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                }
                var pk = g.AddComponent<Pick>(); pk.kind = PickKind.Ghost; pk.id = s.id; pk.view = this;
                foreach (var mf in g.GetComponentsInChildren<MeshFilter>()) { var mc = mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh; }
                if (p.D.type == "ram" && !p.D.rgb) { var bar = ModelLib.Find(g.transform, "rgb_bar"); if (bar) bar.gameObject.SetActive(false); }
                ghosts[s.id] = g;
            }
        }

        public int GhostCount => ghosts.Count;
        public void ClearGhosts() { foreach (var g in ghosts.Values) if (g) Destroy(g); ghosts.Clear(); }

        // ------------------------------------------------------------ highlight
        public static void DrawHighlight(GameObject g, Color c, float fill = .08f)
        {
            if (!g) return;
            var m = Rim;
            var block = new MaterialPropertyBlock(); block.SetColor("_Color", c); block.SetFloat("_Fill", fill);
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh || mf.name.StartsWith("dyn_dust") || mf.name.StartsWith("dyn_overlay")) continue;
                var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (mf.GetComponentInParent<Pick>()?.gameObject != g && mf.GetComponentInParent<Pick>()?.kind == PickKind.Part && g.GetComponent<Pick>()?.kind == PickKind.Part) continue;
                for (int i = 0; i < mf.sharedMesh.subMeshCount; i++)
                    Graphics.DrawMesh(mf.sharedMesh, mf.transform.localToWorldMatrix, m, 0, null, i, block);
            }
        }

        public Vector3 Center => transform.TransformPoint(Root.localRotation * LocalBounds.center + Root.localPosition);

        // ------------------------------------------------------------ small animations
        public IEnumerator FlyOut(GameObject g, Vector3 dir)
        {
            if (!g) yield break;
            g.transform.SetParent(transform, true);
            foreach (var c in g.GetComponentsInChildren<Collider>()) c.enabled = false;
            Vector3 p0 = g.transform.position;
            for (float t = 0; t < 1; t += Time.deltaTime * 2.6f)
            {
                float e = t * t;
                g.transform.position = p0 + dir * (.04f + e * .25f) + Vector3.up * e * .12f;
                g.transform.localScale = Vector3.one * (1 - e * .6f);
                yield return null;
            }
            Destroy(g);
        }
    }
}
