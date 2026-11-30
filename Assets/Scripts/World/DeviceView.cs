using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    public enum PickKind { Part, Ghost, Door, Screw, Cable, Latch, Cover, Paste, Device }

    public class Pick : MonoBehaviour
    {
        public PickKind kind; public string id; public int index; public DeviceView view;
        public string sub;      // screws: "door", "slot" or "cover"; ghosts: reason they are refused (null when valid)
    }

    /// The 3D picture of one DeviceState on a bench. Rebuild() mirrors the state; the Play* coroutines animate one change
    /// (the workshop runs the animation and then commits the state and rebuilds).
    public class DeviceView : MonoBehaviour
    {
        public DeviceState State;
        public bool Powered, FreezeFans;
        public float Load;          // 0..1, drives fan speed
        public Transform Root, Body;
        public readonly Dictionary<string, GameObject> parts = new();
        readonly Dictionary<string, GameObject> ghosts = new();
        readonly List<GameObject> extras = new();
        readonly List<(Transform t, string slot)> rotors = new();
        readonly List<Renderer> rgb = new(), screens = new();
        public Bounds LocalBounds;
        float flipT, flipTarget, lidT;
        static Material rim, dustMat;
        MaterialPropertyBlock mpb;
        public PartInst GhostPart;

        public static DeviceView Create(DeviceState s, Transform anchor)
        {
            var g = new GameObject("Device_" + s.uid);
            g.transform.SetParent(anchor, false);
            var v = g.AddComponent<DeviceView>();
            v.State = s;
            Rules.Migrate(s);
            v.Rebuild();
            v.flipT = v.flipTarget = s.flipped ? 1 : 0;
            v.lidT = s.flipped ? 0 : 1;
            v.ApplyFlip();
            return v;
        }

        public static Material Mat(string name) => Resources.Load<Material>("Materials/" + name);
        public static Material Rim { get { if (!rim) rim = new Material(Shader.Find("Hamaabada/Rim")); return rim; } }

        /// The way out of the device for a slot, in the device's own frame (the direction screws leave and parts lift).
        public Vector3 OutDir(SlotDef s) => State.D.cat switch
        {
            Cat.Desktop => s != null && s.type == "ssd" ? Vector3.up : Vector3.back,
            Cat.Laptop => s != null && s.side == Side.Top ? Vector3.up : Vector3.down,
            Cat.Phone => s != null && s.side == Side.Back ? Vector3.down : Vector3.up,
            _ => Vector3.up
        };

        // ------------------------------------------------------------ build
        public void Rebuild()
        {
            mpb ??= new MaterialPropertyBlock();
            if (Root) { Root.gameObject.SetActive(false); Destroy(Root.gameObject); }
            foreach (var e in extras) if (e) Destroy(e);
            parts.Clear(); ghosts.Clear(); extras.Clear(); rotors.Clear(); rgb.Clear(); screens.Clear(); basePos.Clear(); screwAxis.Clear(); screwTs.Clear(); latchTs.Clear(); coverTs.Clear(); connTs.Clear(); doorTs.Clear();
            var D = State.D;
            Root = new GameObject("root").transform; Root.SetParent(transform, false);
            Body = ModelLib.Spawn(D.model, Root).transform;
            Tag(Body.gameObject, PickKind.Device, D.id);
            LocalBounds = BoundsOf(Body, transform);
            foreach (var door in D.doors) BuildDoor(door);
            // parts: parents first
            foreach (var s in D.slots.OrderBy(s => s.parent == null ? 0 : 1)) SpawnPart(s);
            foreach (var s in D.slots) { BuildScrews(s); BuildLatch(s); BuildCover(s); }
            BuildCables();
            BuildPaste();
            CollectFx(Root);
            ApplyDust();
            SetPower(Powered);
            ApplyFlip();
            HideInside();
            if (GhostPart != null) ShowGhosts(GhostPart);
        }

        /// A phone with its screen shut shows nothing of its inside (thin parts and plugs would poke through the glass).
        void HideInside()
        {
            if (State.D.cat != Cat.Phone) return;
            var sc = State.S("screen");
            if (sc.part == null || sc.opened) return;
            foreach (var kv in parts) if (kv.Key != "screen" && kv.Key != "back" && kv.Value) kv.Value.SetActive(false);
            foreach (var e in extras) if (e && (e.name.StartsWith("dyn_plug") || e.name.StartsWith("dyn_cable") || e.name.StartsWith("dyn_paste"))) e.SetActive(false);
            foreach (var t in latchTs.Values) if (t) t.gameObject.SetActive(false);
        }

        // ------------------------------------------------------------ doors
        readonly Dictionary<string, Transform> doorTs = new();

        void BuildDoor(DoorDef door)
        {
            var t = ModelLib.Find(Body, door.obj);
            if (!t) return;
            var ds = State.Door(door.obj);
            doorTs[door.obj] = t; doorHome[door.obj] = t.parent;
            Remember(t);
            Tag(t.gameObject, PickKind.Door, door.obj);
            for (int i = 0; i < door.screws; i++)
            {
                var sc = ModelLib.Find(t, "screw_" + i);
                if (!sc) continue;
                Remember(sc);
                Tag(sc.gameObject, PickKind.Screw, door.obj, i, "door");
                FatCollider(sc.gameObject, State.D.cat == Cat.Desktop ? .016f : .008f);
                screwTs[("door", door.obj, i)] = sc;
                PlaceScrew(sc, ds.screwsOut[i], false);
            }
            if (ds.open) { var (p, r) = RestPose(door, t); t.SetParent(transform, false); t.localPosition = p; t.localRotation = r; }
        }

        readonly Dictionary<string, Transform> doorHome = new();

        /// Where a removed panel waits, in the device frame: laid flat with its outer face up. The PC glass goes on the mat to
        /// the left, the front panel in front of the case, the covers of the other devices beside them.
        (Vector3, Quaternion) RestPose(DoorDef door, Transform t)
        {
            var ob = BoundsOfSelf(t);
            var home = doorHome[door.obj]; var bp = basePos[t];
            Quaternion hr = Quaternion.Inverse(transform.rotation) * home.rotation * bp.rot;
            Vector3 hp = transform.InverseTransformPoint(home.TransformPoint(bp.pos + bp.rot * ob.center));
            // the panel's thin axis, pointing away from the middle of the device, is its outer face
            var e = ob.extents; int thin = e.x <= e.y && e.x <= e.z ? 0 : e.y <= e.z ? 1 : 2;
            Vector3 axis = Vector3.zero; axis[thin] = 1;
            Vector3 dir = hr * axis; if (Vector3.Dot(dir, hp - LocalBounds.center) < 0) dir = -dir;
            Quaternion rot = Quaternion.FromToRotation(dir, Vector3.up) * hr;
            // size of the panel once it lies down
            Vector3 re = Vector3.zero;
            for (int i = 0; i < 3; i++) { Vector3 ax = Vector3.zero; ax[i] = 1; var w = rot * ax; re += new Vector3(Mathf.Abs(w.x), Mathf.Abs(w.y), Mathf.Abs(w.z)) * e[i]; }
            Vector3 centre;
            if (State.D.cat == Cat.Desktop && door.obj == "door_front")
            {
                if (re.z > re.x) { rot = Quaternion.Euler(0, 90, 0) * rot; (re.x, re.z) = (re.z, re.x); }
                centre = new Vector3(LocalBounds.center.x, re.y + .002f, LocalBounds.min.z - re.z - .04f);
            }
            else centre = new Vector3(LocalBounds.min.x - re.x - (State.D.cat == Cat.Desktop ? .06f : .03f), re.y + .002f, LocalBounds.center.z - (State.D.cat == Cat.Desktop ? .03f : 0));
            return (centre - rot * ob.center, rot);
        }

        // ------------------------------------------------------------ parts
        public Transform Anchor(SlotDef s)
        {
            if (s == null || !Body) return null;
            Transform host = s.parent != null && parts.TryGetValue(s.parent, out var p) && p ? p.transform : Body;
            if (!host || (s.parent != null && host == Body)) return null;
            var a = ModelLib.Find(host, s.anchor);
            if (!a) a = FallbackAnchor(s);
            return a;
        }

        /// Slots that the model file does not carry yet get a sensible anchor next to their neighbours.
        Transform FallbackAnchor(SlotDef s)
        {
            Vector3 p = s.id switch
            {
                "wifi" => At("slot_ram_0", new Vector3(.075f, 0, -.07f)),
                "dc" => At("slot_fan", new Vector3(-.2f, .002f, .03f)),
                "psu" when State.D.cat == Cat.Console => At("slot_fan", new Vector3(-.14f, -.028f, .02f)),
                "drive" => At("slot_fan", new Vector3(-.02f, -.026f, .085f)),
                "battery" when State.D.cat == Cat.Controller => new Vector3(0, .0175f, -.022f),
                "shield" => At("slot_battery", new Vector3(0, .003f, .05f)),
                "speaker" => At("slot_port", new Vector3(.024f, 0, .008f)),
                "vib" => At("slot_port", new Vector3(-.026f, 0, .012f)),
                _ => Vector3.zero
            };
            var g = new GameObject(s.anchor); g.transform.SetParent(Body, false); g.transform.localPosition = p;
            return g.transform;
            Vector3 At(string other, Vector3 off) { var o = ModelLib.Find(Body, other); return (o ? Body.InverseTransformPoint(o.position) : Vector3.zero) + off; }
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
            if (def.type is "fan" or "cooler" && !def.rgb) foreach (var r in g.GetComponentsInChildren<Renderer>()) if (r.name.StartsWith("rgb")) r.gameObject.SetActive(false);
            Tag(g, PickKind.Part, s.id);
            if (s.hinge && st.opened) { g.transform.localRotation = Quaternion.Euler(0, 0, -100); g.transform.localPosition = new Vector3(-.04f, .045f, 0); }
            if (s.latch == "clips" && !st.latch) Unseat(g.transform, s);
            if (st.part.broken) Damage(g, def);
            parts[s.id] = g;
        }

        /// A RAM stick whose clips are open sits a little proud of its slot.
        void Unseat(Transform g, SlotDef s)
        {
            if (State.D.cat == Cat.Desktop) g.localPosition += new Vector3(0, 0, -.004f);
            else g.localRotation = Quaternion.Euler(State.D.cat == Cat.Laptop ? 18 : -18, 0, 0) * g.localRotation;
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
                case "psu": case "hdmi_port": case "phone_port": case "console_psu": case "laptop_dc": Overlay(g, "M_Burn", .6f); break;
                case "phone_battery": case "laptop_battery": case "pad_battery": g.transform.localScale = new Vector3(1, 1.6f, 1) + (def.type == "laptop_battery" ? new Vector3(0, -.6f, .6f) : Vector3.zero); break;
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
            if (s.y <= s.x && s.y <= s.z) { q.transform.localRotation = Quaternion.Euler(90, 0, 0); q.transform.localPosition = b.center + Vector3.up * (s.y / 2 + .0004f); q.transform.localScale = new Vector3(s.x, s.z, 1) * size; }
            else if (s.z <= s.x) { q.transform.localRotation = Quaternion.identity; q.transform.localPosition = b.center - Vector3.forward * (s.z / 2 + .0004f); q.transform.localScale = new Vector3(s.x, s.y, 1) * size; }
            else { q.transform.localRotation = Quaternion.Euler(0, 90, 0); q.transform.localPosition = b.center - Vector3.right * (s.x / 2 + .0004f); q.transform.localScale = new Vector3(s.z, s.y, 1) * size; }
            if (State.D.cat == Cat.Phone && g.name.Contains("back")) { q.transform.localRotation = Quaternion.Euler(-90, 0, 0); q.transform.localPosition = b.center - Vector3.up * (s.y / 2 + .0004f); }
            q.GetComponent<Renderer>().sharedMaterial = Mat(mat);
        }

        Pick Tag(GameObject g, PickKind k, string id, int index = 0, string sub = null)
        {
            var p = g.GetComponent<Pick>() ?? g.AddComponent<Pick>();
            p.kind = k; p.id = id; p.index = index; p.view = this; p.sub = sub;
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>(true))
            {
                // child objects that belong to another pick (doors under the body, screws under doors) keep their own collider
                if (mf.gameObject != g && mf.GetComponentInParent<Pick>() != p) continue;
                if (mf.name.StartsWith("dyn_overlay") || !mf.sharedMesh) continue;
                var mc = mf.GetComponent<MeshCollider>() ?? mf.gameObject.AddComponent<MeshCollider>(); mc.sharedMesh = mf.sharedMesh;
            }
            return p;
        }

        /// Small things (screws, clips, plugs) get a generous box so they are easy to hit with a finger.
        void FatCollider(GameObject g, float min)
        {
            foreach (var c in g.GetComponentsInChildren<Collider>()) Destroy(c);
            var b = BoundsOf(g.transform, g.transform);
            if (b.size == Vector3.zero) b = new Bounds(Vector3.zero, Vector3.one * min);
            var bc = g.AddComponent<BoxCollider>(); bc.center = b.center;
            bc.size = new Vector3(Mathf.Max(b.size.x, min), Mathf.Max(b.size.y, min), Mathf.Max(b.size.z, min));
        }

        public static Bounds BoundsOf(Transform t, Transform space)
        {
            var rs = t.GetComponentsInChildren<Renderer>();
            bool any = false; var b = new Bounds();
            foreach (var r in rs)
            {
                if (r.name.StartsWith("dyn_")) continue;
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
        static Bounds BoundsOfSelf(Transform t) => BoundsOf(t, t);

        readonly Dictionary<Transform, (Vector3 pos, Quaternion rot)> basePos = new();
        void Remember(Transform t) { if (!basePos.ContainsKey(t)) basePos[t] = (t.localPosition, t.localRotation); }

        // ------------------------------------------------------------ screws
        public readonly Dictionary<(string sub, string id, int i), Transform> screwTs = new();

        readonly Dictionary<Transform, Vector3> screwAxis = new();

        /// The way out of the hole in the screw's own frame, read from its shape: along the axis whose one end is the thin
        /// shaft and the other the wide head (model files and their import turn local frames in ways that are not worth trusting).
        Vector3 ScrewAxis(Transform sc)
        {
            if (screwAxis.TryGetValue(sc, out var ax)) return ax;
            var pts = new List<Vector3>();
            foreach (var mf in sc.GetComponentsInChildren<MeshFilter>()) { if (!mf.sharedMesh) continue; foreach (var v in mf.sharedMesh.vertices) pts.Add(sc.InverseTransformPoint(mf.transform.TransformPoint(v))); }
            Vector3 best = Vector3.up; float bestRatio = 9;
            if (pts.Count > 0)
            {
                var b = new Bounds(pts[0], Vector3.zero); foreach (var p in pts) b.Encapsulate(p);
                for (int a = 0; a < 3; a++)
                {
                    float lo = b.min[a], hi = b.max[a], len = hi - lo; if (len < 1e-6f) continue;
                    float rLo = 0, rHi = 0;
                    foreach (var p in pts)
                    {
                        var q = p - b.center; q[a] = 0; float r = q.magnitude;
                        if (p[a] < lo + len * .2f) rLo = Mathf.Max(rLo, r); else if (p[a] > hi - len * .2f) rHi = Mathf.Max(rHi, r);
                    }
                    float ratio = Mathf.Min(rLo, rHi) / Mathf.Max(1e-6f, Mathf.Max(rLo, rHi));
                    if (ratio < bestRatio) { bestRatio = ratio; best = Vector3.zero; best[a] = rHi > rLo ? 1 : -1; }
                }
            }
            return screwAxis[sc] = best;
        }

        float ScrewLift(Transform sc)
        {
            var b = BoundsOfSelf(sc); var a = ScrewAxis(sc);
            var s = b.size; float across = Mathf.Max(Mathf.Abs(a.x) > .5f ? 0 : s.x, Mathf.Abs(a.y) > .5f ? 0 : s.y, Mathf.Abs(a.z) > .5f ? 0 : s.z);
            return Mathf.Clamp(across * 1.3f, .004f, .016f);
        }

        void PlaceScrew(Transform sc, bool outNow, bool _)
        {
            var b = basePos[sc];
            float lift = ScrewLift(sc);
            var a = ScrewAxis(sc);
            sc.localPosition = b.pos + (b.rot * a) * (outNow ? lift : 0);
            var perp = Mathf.Abs(a.y) > .5f ? Vector3.right : Vector3.up;
            sc.localRotation = b.rot * (outNow ? Quaternion.AngleAxis(16, perp) : Quaternion.identity);
        }

        void BuildScrews(SlotDef s)
        {
            var st = State.S(s.id);
            if (s.screws == 0 || st.part == null || !parts.TryGetValue(s.id, out var g)) return;
            for (int i = 0; i < s.screws; i++)
            {
                var sc = ModelLib.Find(g.transform, "screw_" + i) ?? ProcScrew(g.transform, s, i, s.screws, "screw_");
                Remember(sc);
                Tag(sc.gameObject, PickKind.Screw, s.id, i, "slot");
                FatCollider(sc.gameObject, .009f);
                screwTs[("slot", s.id, i)] = sc;
                PlaceScrew(sc, !st.screws[i], false);
            }
        }

        /// Screws for parts whose model has none: on the face that looks out of the device, near the corners.
        Transform ProcScrew(Transform part, SlotDef s, int i, int n, string prefix)
        {
            var b = BoundsOf(part, part);
            var outW = transform.TransformDirection(OutDir(s));
            var o = part.InverseTransformDirection(outW).normalized;
            // the two axes that span the face
            Vector3 u = Mathf.Abs(o.y) > .7f ? Vector3.right : Mathf.Abs(o.z) > .7f ? Vector3.right : Vector3.forward;
            Vector3 v = Vector3.Cross(o, u).normalized;
            float eu = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(u.x), Mathf.Abs(u.y), Mathf.Abs(u.z)))), ev = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z)))), eo = Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(o.x), Mathf.Abs(o.y), Mathf.Abs(o.z))));
            float r = Mathf.Clamp(Mathf.Min(eu, ev) * .16f, .0011f, .003f);
            Vector2[] spots = n switch
            {
                1 => new[] { new Vector2(-.86f, 0) },
                2 => new[] { new Vector2(-.86f, -.8f), new Vector2(.86f, .8f) },
                3 => new[] { new Vector2(-.86f, -.8f), new Vector2(.86f, -.8f), new Vector2(0, .86f) },
                5 => new[] { new Vector2(-.86f, -.8f), new Vector2(.86f, -.8f), new Vector2(-.86f, .8f), new Vector2(.86f, .8f), new Vector2(0, 0) },
                _ => new[] { new Vector2(-.86f, -.8f), new Vector2(.86f, -.8f), new Vector2(-.86f, .8f), new Vector2(.86f, .8f) }
            };
            var sp = spots[i % spots.Length];
            var g = new GameObject(prefix + i);
            g.transform.SetParent(part, false);
            g.transform.localPosition = b.center + u * eu * sp.x + v * ev * sp.y + o * (eo + r * .1f);
            g.transform.localRotation = Quaternion.FromToRotation(Vector3.up, o);
            var head = new GameObject("head"); head.transform.SetParent(g.transform, false);
            head.AddComponent<MeshFilter>().sharedMesh = Proc.Screw(); head.AddComponent<MeshRenderer>().sharedMaterials = new[] { Mat("M_Nickel"), Mat("M_Chip") };
            head.transform.localScale = Vector3.one * r;
            return g.transform;
        }

        public IEnumerator PlayScrew(string sub, string id, int i, bool toOut)
        {
            if (!screwTs.TryGetValue((sub, id, i), out var sc) || !sc) yield break;
            var b = basePos[sc]; float lift = ScrewLift(sc);
            Vector3 la = ScrewAxis(sc), axis = b.rot * la;
            Vector3 p0 = sc.localPosition, p1 = b.pos + axis * (toOut ? lift : 0);
            float dur = .32f;
            for (float t = 0; t < 1; t += Time.deltaTime / dur)
            {
                if (!sc) yield break;
                float e = Ease.InOut(t);
                sc.localPosition = Vector3.Lerp(p0, p1, e);
                sc.localRotation = b.rot * Quaternion.AngleAxis((toOut ? -1 : 1) * e * 1080, la);
                yield return null;
            }
            if (sc) PlaceScrew(sc, toOut, false);
        }

        // ------------------------------------------------------------ latches (socket lever, RAM clips, battery tabs)
        public readonly Dictionary<string, Transform> latchTs = new();

        void BuildLatch(SlotDef s)
        {
            if (s.latch == null) return;
            var st = State.S(s.id);
            Transform t = null;
            if (s.latch == "lever" && parts.TryGetValue(s.parent ?? "", out var mb)) t = ModelLib.Find(mb.transform, "anim_lever");
            else if (s.latch == "clips" && s.parent != null && parts.TryGetValue(s.parent, out var host)) t = ModelLib.Find(host.transform, "clip_" + s.id);
            if (!t)
            {
                // no model for it: a small tab by the slot
                if (s.latch == "tabs" && st.part == null) return;
                var a = Anchor(s); if (!a) return;
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(q.GetComponent<Collider>());
                q.name = "dyn_latch_" + s.id; q.transform.SetParent(a, false);
                var pb = parts.TryGetValue(s.id, out var pg) ? BoundsOf(pg.transform, a) : new Bounds(Vector3.zero, new Vector3(.06f, .002f, .03f));
                bool tabs = s.latch == "tabs";
                q.transform.localScale = tabs ? new Vector3(.012f, .0008f, .016f) : new Vector3(.004f, .003f, .008f);
                q.transform.localPosition = tabs ? new Vector3(pb.center.x, pb.max.y + .0004f, pb.min.z + .004f) : new Vector3(pb.max.x + .004f, pb.center.y, pb.center.z);
                q.GetComponent<Renderer>().sharedMaterial = Mat(tabs ? "M_Flex" : "M_Nickel");
                if (tabs && !st.latch) { q.transform.localScale = new Vector3(.012f, .0008f, .03f); q.transform.localPosition += new Vector3(0, .002f, -.012f); }
                t = q.transform;
            }
            Remember(t);
            Tag(t.gameObject, PickKind.Latch, s.id);
            FatCollider(t.gameObject, .012f);
            latchTs[s.id] = t;
            PoseLatch(s, t, st.latch ? 0 : 1);
        }

        void PoseLatch(SlotDef s, Transform t, float open)
        {
            var b = basePos[t];
            if (t.name.StartsWith("dyn_latch")) return;
            if (s.latch == "lever") t.localRotation = b.rot * Quaternion.Euler(-115 * open, 0, 12 * open);
            else if (s.latch == "clips") { t.localRotation = b.rot * Quaternion.Euler(-32 * open, 0, 0); t.localPosition = b.pos + new Vector3(0, .0025f * open, -.002f * open); }
        }

        public IEnumerator PlayLatch(string slot, bool toOpen)
        {
            var s = State.D.Slot(slot);
            if (!latchTs.TryGetValue(slot, out var t) || !t) yield break;
            float a = toOpen ? 0 : 1, b = toOpen ? 1 : 0;
            for (float x = 0; x < 1; x += Time.deltaTime / .28f) { if (!t) yield break; PoseLatch(s, t, Mathf.LerpUnclamped(a, b, Ease.OutBack(x))); yield return null; }
            if (t) PoseLatch(s, t, b);
        }

        // ------------------------------------------------------------ covers (PCIe slot covers, M.2 heatsink)
        public readonly Dictionary<string, Transform> coverTs = new();

        void BuildCover(SlotDef s)
        {
            if (s.cover == null) return;
            var st = State.S(s.id);
            Transform host = s.parent != null && parts.TryGetValue(s.parent, out var hp) ? hp.transform : Body;
            var t = ModelLib.Find(host, "cover_" + s.id);
            if (!t)
            {
                var a = Anchor(s); if (!a) return;
                var q = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(q.GetComponent<Collider>());
                q.name = "cover_" + s.id; q.transform.SetParent(Body, false);
                q.transform.position = a.position + transform.TransformDirection(OutDir(s)) * .004f;
                q.transform.localScale = new Vector3(.095f, .002f, .03f);
                q.GetComponent<Renderer>().sharedMaterial = Mat("M_SteelBlack");
                t = q.transform;
            }
            Remember(t);
            coverTs[s.id] = t;
            Tag(t.gameObject, PickKind.Cover, s.id);
            for (int i = 0; i < s.coverScrews; i++)
            {
                var sc = ModelLib.Find(t, "cscrew_" + i) ?? ProcScrew(t, s, i, s.coverScrews, "cscrew_");
                Remember(sc);
                Tag(sc.gameObject, PickKind.Screw, s.id, i, "cover");
                FatCollider(sc.gameObject, .009f);
                screwTs[("cover", s.id, i)] = sc;
                PlaceScrew(sc, !st.coverScrews[i], false);
            }
            if (!st.coverOn)
            {
                // off: it waits on the mat in front of the device; a faint outline marks where it goes back
                bool wanted = s.coverBack ? (State.Part(s.id) == null || (State.S(s.id).ScrewsOut == 0)) : State.Part(s.id) == null;
                var b = basePos[t];
                var ghost = Instantiate(t.gameObject, t.parent);
                ghost.name = "dyn_coverghost_" + s.id;
                foreach (var c in ghost.GetComponentsInChildren<Pick>()) if (c.kind == PickKind.Screw) Destroy(c.gameObject);
                foreach (var r in ghost.GetComponentsInChildren<Renderer>()) { r.sharedMaterials = Enumerable.Repeat(Rim, r.sharedMaterials.Length).ToArray(); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; }
                ghost.SetActive(wanted);
                extras.Add(ghost);
                var rest = new Vector3(LocalBounds.center.x + .02f * coverTs.Count, .004f, LocalBounds.min.z - .07f);
                t.position = transform.TransformPoint(rest);
                t.rotation = transform.rotation * Quaternion.Euler(State.D.cat == Cat.Desktop ? 90 : 0, 0, 0) * Quaternion.Inverse(Quaternion.identity);
                t.gameObject.SetActive(State.D.cat == Cat.Desktop || true);
                foreach (var c in t.GetComponentsInChildren<Pick>()) if (c.kind == PickKind.Screw) c.gameObject.SetActive(false);
            }
        }

        // ------------------------------------------------------------ cables
        public readonly Dictionary<string, Transform> connTs = new();   // cable id -> the plug the player clicks

        Transform Conn(string slot, string name)
        {
            Transform host = slot == "case" ? Body : parts.TryGetValue(slot, out var g) && g ? g.transform : null;
            if (!host) return null;
            var t = ModelLib.Find(host, name);
            if (t) return t;
            if (slot == "case") return null;
            // no connector in the model: a point on the edge of the part
            var b = BoundsOf(host, host);
            var e = new GameObject(name); e.transform.SetParent(host, false);
            var o = host.InverseTransformDirection(transform.TransformDirection(OutDir(State.D.Slot(slot)))).normalized;
            int h = Mathf.Abs(name.GetHashCode());
            e.transform.localPosition = b.center + Vector3.Scale(b.extents, new Vector3(name.EndsWith("pwr") ? -.6f : .7f, 0, (h % 3 - 1) * .5f)) + o * (Mathf.Abs(Vector3.Dot(b.extents, new Vector3(Mathf.Abs(o.x), Mathf.Abs(o.y), Mathf.Abs(o.z)))) + .0006f);
            return e.transform;
        }

        static readonly Dictionary<string, Vector3> psuOut = new() { { "atx", new Vector3(0, -.012f, -.04f) }, { "cpu8", new Vector3(0, .014f, -.04f) }, { "pcie", new Vector3(0, .014f, 0) }, { "sata_p_ssd", new Vector3(0, -.012f, .04f) }, { "sata_p_hdd", new Vector3(0, .014f, .04f) } };

        void BuildCables()
        {
            var D = State.D;
            foreach (var c in D.cables)
            {
                bool on = State.Cabled(c.id);
                bool possible = (c.from == "case" || State.Part(c.from) != null) && (c.to == "case" || State.Part(c.to) != null);
                if (!possible) continue;
                if (c.id == "pcie" && State.Part("gpu").D.watts <= 75) continue;
                Transform from = Conn(c.from, c.fromConn), to = Conn(c.to, c.toConn);
                // board-side connectors that the model lacks sit a little inboard of the part's own connector
                if (!to && from) to = BoardPoint(c, from);
                if (!from && to) from = BoardPoint(c, to);
                if (!from || !to) continue;
                Vector3 a = transform.InverseTransformPoint(from.position), b = transform.InverseTransformPoint(to.position);
                if (c.from == "psu" && psuOut.TryGetValue(c.id, out var off)) a += off;
                var outA = OutDir(c.from == "case" ? null : D.Slot(c.from)); var outB = OutDir(c.to == "case" ? null : D.Slot(c.to));
                float thick = c.kind == "power" ? (c.id == "atx" ? .006f : .0042f) : c.kind == "fan" ? .0018f : c.kind == "flex" ? .0012f : .0026f;
                Vector3 plugSize = c.id == "atx" ? new Vector3(.013f, .011f, .05f) : c.kind == "power" ? new Vector3(.019f, .009f, .009f) : c.kind == "fan" ? new Vector3(.008f, .005f, .004f) : c.kind == "flex" ? new Vector3(.007f, .0012f, .004f) : new Vector3(.009f, .006f, .005f);
                // the plug at the destination: seated when connected, pulled back and tilted when not
                var plug = GameObject.CreatePrimitive(PrimitiveType.Cube); Destroy(plug.GetComponent<Collider>());
                plug.name = "dyn_plug_" + c.id; plug.transform.SetParent(to, false);
                plug.transform.localScale = plugSize;
                var outLocal = to.InverseTransformDirection(transform.TransformDirection(outB)).normalized;
                if (c.id is "cpu8" or "fan_cpu" or "fan_r") plug.transform.localRotation = Quaternion.identity;
                plug.transform.localPosition = on ? Vector3.zero : outLocal * (D.cat == Cat.Desktop ? .03f : .006f) + to.InverseTransformDirection(transform.TransformDirection(Vector3.down)) * (D.cat == Cat.Desktop ? .012f : 0);
                if (!on) plug.transform.localRotation = Quaternion.Euler(12, 0, 18);
                plug.GetComponent<Renderer>().sharedMaterial = Mat(c.kind == "flex" ? "M_Flex" : c.kind == "fan" ? "M_PlasticWhite" : "M_PlasticBlack");
                var pk = Tag(plug, PickKind.Cable, c.id);
                FatCollider(plug, D.cat == Cat.Desktop ? .02f : .008f);
                connTs[c.id] = plug.transform;
                extras.Add(plug);
                // the wire
                Vector3 pb = transform.InverseTransformPoint(plug.transform.position);
                var pts = new List<Vector3> { a };
                float len = (pb - a).magnitude;
                if (D.cat == Cat.Desktop)
                {
                    var grommet = ModelLib.Find(Body, "conn_grommet");
                    if (c.from == "psu" && c.to == "mb" && grommet)
                    {
                        // behind the motherboard tray and out through a grommet
                        var g = transform.InverseTransformPoint(grommet.position);
                        pts.Add(a + new Vector3(-.03f, -.01f, .04f)); pts.Add(new Vector3(g.x + .01f, (a.y + g.y) / 2, g.z + .015f));
                        pts.Add(c.id == "cpu8" ? new Vector3(pb.x, pb.y + .02f, g.z + .012f) : g + new Vector3(0, 0, .012f));
                        pts.Add(pb + outB * .03f);
                    }
                    else if (len > .09f)
                    {
                        // tidy run: back to the motherboard tray, along it, and forward to the connector
                        float zt = grommet ? transform.InverseTransformPoint(grommet.position).z - .004f : LocalBounds.max.z - .03f;
                        float za = Mathf.Lerp(a.z, zt, .92f), zb = Mathf.Lerp(pb.z, zt, .85f);
                        pts.Add(new Vector3(a.x, a.y, Mathf.Lerp(a.z, za, .6f)) + outA * .01f);
                        pts.Add(new Vector3(Mathf.Lerp(a.x, pb.x, .15f), Mathf.Lerp(a.y, pb.y, .15f), za));
                        pts.Add(new Vector3(Mathf.Lerp(a.x, pb.x, .85f), Mathf.Lerp(a.y, pb.y, .85f), zb));
                        pts.Add(pb + outB * Mathf.Min(.03f, len * .3f));
                    }
                    else { pts.Add(a + (outA + Vector3.down * .3f).normalized * Mathf.Min(.03f, len * .3f)); pts.Add(pb + outB * Mathf.Min(.02f, len * .3f)); }
                }
                else pts.Add((a + pb) / 2 + outB * Mathf.Min(.004f, len * .3f));
                pts.Add(pb);
                var tube = new GameObject("dyn_cable_" + c.id);
                tube.transform.SetParent(Root, false);
                tube.transform.localPosition = Root.InverseTransformPoint(transform.position); tube.transform.localRotation = Quaternion.Inverse(Root.localRotation);
                tube.AddComponent<MeshFilter>().mesh = Tube(Smooth(pts, 10), thick, c.kind == "flex" ? 4 : 8, c.kind == "flex");
                tube.AddComponent<MeshRenderer>().sharedMaterial = Mat(c.kind == "flex" ? "M_Flex" : c.kind == "data" && c.id.StartsWith("sata") ? "M_PlasticRed" : "M_Cable");
                extras.Add(tube);
            }
        }

        Transform BoardPoint(CableDef c, Transform other)
        {
            var e = new GameObject("conn_" + c.id + "_board"); e.transform.SetParent(Body, false);
            var center = transform.TransformPoint(LocalBounds.center);
            var dir = (center - other.position); dir -= Vector3.Project(dir, transform.TransformDirection(OutDir(null)));
            e.transform.position = other.position + dir.normalized * (State.D.cat == Cat.Phone ? .009f : State.D.cat == Cat.Controller ? .012f : .028f);
            return e.transform;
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

        public static Mesh Tube(List<Vector3> path, float r, int sides = 8, bool flat = false)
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
                    var dir = right * Mathf.Cos(a) * (flat ? 3.2f : 1) + up * Mathf.Sin(a) * (flat ? .35f : 1);
                    v.Add(path[i] + dir * r); n.Add(dir.normalized); uv.Add(new Vector2(s / (float)sides, len * 20));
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
                int ps = State.Paste(s.id);
                bool desktop = State.D.cat == Cat.Desktop;
                var q = GameObject.CreatePrimitive(ps == 5 ? PrimitiveType.Sphere : PrimitiveType.Quad);
                q.name = "dyn_paste_" + s.id; q.transform.SetParent(a, false);
                Destroy(q.GetComponent<Collider>());
                var o = a.InverseTransformDirection(transform.TransformDirection(OutDir(s))).normalized;
                if (ps == 5)
                {
                    q.transform.localScale = new Vector3(.007f, .007f, .007f) - new Vector3(Mathf.Abs(o.x), Mathf.Abs(o.y), Mathf.Abs(o.z)) * .004f;
                    q.transform.localPosition = desktop ? new Vector3(0, 0, .0052f) - o * .0012f : o * .0012f;
                    q.GetComponent<Renderer>().sharedMaterial = Mat("M_PasteBlob") ?? Mat("M_SteelWhite");
                }
                else
                {
                    q.transform.localRotation = desktop ? Quaternion.identity : Quaternion.Euler(State.D.cat == Cat.Laptop ? -90 : 90, 0, 0);
                    q.transform.localPosition = desktop ? new Vector3(0, 0, .0052f) : State.D.cat == Cat.Laptop ? new Vector3(0, -.0003f, 0) : new Vector3(0, .0003f, 0);
                    q.transform.localScale = Vector3.one * (desktop ? .03f : .022f);
                    var r = q.GetComponent<Renderer>();
                    r.sharedMaterial = Mat(ps == 2 || ps == 3 ? "M_PasteDry" : "M_PasteFresh");
                    r.enabled = ps != 0;
                }
                var bc = q.AddComponent<BoxCollider>(); bc.size = ps == 5 ? Vector3.one * 5 : new Vector3(1.3f, 1.3f, .2f);
                var pk = q.AddComponent<Pick>(); pk.kind = PickKind.Paste; pk.id = s.id; pk.view = this;
                extras.Add(q);
            }
        }

        // ------------------------------------------------------------ dust
        readonly List<Renderer> dustR = new();
        Material dustInst;
        void ApplyDust()
        {
            dustMat ??= Mat("M_Dust");
            if (!dustInst) dustInst = new Material(dustMat);
            dustR.Clear();
            if (State.dust < .02f) return;
            foreach (var r in Root.GetComponentsInChildren<MeshRenderer>())
            {
                if (r.name.StartsWith("dyn") || r.name.StartsWith("rgb") || r.name.StartsWith("door") || r.GetComponentInParent<Pick>()?.kind is PickKind.Screw or PickKind.Cable) continue;
                var mf = r.GetComponent<MeshFilter>(); if (!mf || !mf.sharedMesh) continue;
                var g = new GameObject("dyn_dust"); g.transform.SetParent(r.transform, false);
                g.AddComponent<MeshFilter>().sharedMesh = mf.sharedMesh;
                var dr = g.AddComponent<MeshRenderer>();
                dr.sharedMaterials = Enumerable.Repeat(dustInst, mf.sharedMesh.subMeshCount).ToArray();
                dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                dustR.Add(dr);
            }
            UpdateDust();
        }

        public void UpdateDust()
        {
            float a = Mathf.Clamp01(State.dust * .42f);
            if (dustInst) dustInst.SetColor("_BaseColor", new Color(.66f, .65f, .63f, a));
            foreach (var r in dustR) if (r) r.enabled = a > .03f;
        }

        // ------------------------------------------------------------ power, fans, RGB, screens
        void CollectFx(Transform t)
        {
            foreach (var tr in t.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name.StartsWith("rotor")) { var pk = tr.GetComponentInParent<Pick>(); rotors.Add((tr, pk && pk.kind == PickKind.Part ? pk.id : null)); }
                var r = tr.GetComponent<Renderer>();
                if (!r) continue;
                if (tr.name.StartsWith("rgb")) rgb.Add(r);
                if (tr.name.StartsWith("dyn_display") || tr.name.StartsWith("dyn_screen")) screens.Add(r);
            }
        }

        public void SetPower(bool on)
        {
            Powered = on;
            foreach (var r in rgb) { if (!r) continue; r.GetPropertyBlock(mpb); mpb.SetColor("_EmissionColor", on ? EmissionOf(r) : Color.black); r.SetPropertyBlock(mpb); }
            foreach (var r in screens)
            {
                if (!r) continue;
                r.GetPropertyBlock(mpb);
                var part = r.GetComponentInParent<Pick>();
                bool dead = part && part.kind == PickKind.Part && State.Part(part.id) != null && ((State.Part(part.id).broken && State.D.cat == Cat.Laptop) || !State.Cabled("lcd"));
                mpb.SetColor("_EmissionColor", on && !dead ? Color.white * .9f : Color.black); r.SetPropertyBlock(mpb);
            }
        }

        static Color EmissionOf(Renderer r) => r.sharedMaterial && r.sharedMaterial.HasProperty("_EmissionColor") ? r.sharedMaterial.GetColor("_EmissionColor") : Color.cyan;

        bool RotorStill(string slot)
        {
            if (slot == null) return false;
            var p = State.Part(slot);
            if (p == null) return false;
            if (p.broken && p.D.type is "fan" or "console_fan" or "laptop_fan" or "psu" or "cooler") return true;
            var s = State.D.Slot(slot);
            // a fan that is not plugged into a header does not spin
            foreach (var c in s.cables) { var cd = State.D.Cable(c); if (cd != null && cd.kind == "fan" && !State.Cabled(c)) return true; }
            return false;
        }

        void Update()
        {
            if (Powered && !FreezeFans)
            {
                float speed = 600 + Load * 1400;
                foreach (var (r, slot) in rotors)
                {
                    if (!r || RotorStill(slot)) continue;
                    r.Rotate(AxisOf(r), speed * Time.deltaTime, Space.Self);
                }
            }
            if (Mathf.Abs(flipT - flipTarget) > .001f || (State.D.cat == Cat.Laptop && Mathf.Abs(lidT - (State.flipped ? 0 : 1)) > .001f))
            {
                flipT = Mathf.MoveTowards(flipT, flipTarget, Time.deltaTime * 1.6f);
                float lidTarget = State.flipped ? 0 : 1;
                if (State.flipped) lidT = Mathf.MoveTowards(lidT, lidTarget, Time.deltaTime * 2.5f);
                else if (flipT < .05f) lidT = Mathf.MoveTowards(lidT, lidTarget, Time.deltaTime * 1.5f);
                ApplyFlip();
            }
        }

        public bool Flipping => Mathf.Abs(flipT - flipTarget) > .001f;

        readonly Dictionary<Transform, Vector3> axes = new();
        Vector3 AxisOf(Transform rotor)
        {
            if (axes.TryGetValue(rotor, out var ax)) return ax;
            // the rotor's thinnest local axis is its spin axis
            var mf = rotor.GetComponent<MeshFilter>() ?? rotor.GetComponentInChildren<MeshFilter>();
            if (!mf) return axes[rotor] = Vector3.forward;
            var s = mf.sharedMesh.bounds.size;
            return axes[rotor] = s.x < s.y && s.x < s.z ? Vector3.right : s.y < s.z ? Vector3.up : Vector3.forward;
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
        /// Shows where the held part can go: green ghosts in valid slots, red ones where it would fit but something is in the way.
        public void ShowGhosts(PartInst p)
        {
            ClearGhosts();
            GhostPart = p;
            if (p == null) return;
            foreach (var s in State.D.slots)
            {
                if (s.type != p.D.type) continue;
                if (State.Part(s.id) != null) continue;
                bool ok = Rules.CanInstall(State, s, p, out var why);
                if (!ok && s.parent != null && State.Part(s.parent) == null) continue;
                var a = Anchor(s); if (!a) continue;
                var g = ModelLib.Spawn(p.D.model, a);
                g.name = "ghost_" + s.id;
                foreach (var r in g.GetComponentsInChildren<Renderer>())
                {
                    r.sharedMaterials = Enumerable.Repeat(Rim, r.sharedMaterials.Length).ToArray();
                    r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    var block = new MaterialPropertyBlock(); block.SetColor("_Color", ok ? new Color(.25f, 1f, .45f, 1) : new Color(1f, .25f, .25f, 1)); block.SetFloat("_Fill", ok ? .28f : .16f);
                    r.SetPropertyBlock(block);
                }
                foreach (var tr in g.GetComponentsInChildren<Transform>()) if (tr.name.StartsWith("screw_")) tr.gameObject.SetActive(false);
                var pk = g.AddComponent<Pick>(); pk.kind = PickKind.Ghost; pk.id = s.id; pk.view = this; pk.sub = ok ? null : why;
                var b = BoundsOf(g.transform, g.transform);
                var bc = g.AddComponent<BoxCollider>(); bc.center = b.center; bc.size = Vector3.Max(b.size, Vector3.one * .012f) + Vector3.one * .008f;
                if (p.D.type == "ram" && !p.D.rgb) { var bar = ModelLib.Find(g.transform, "rgb_bar"); if (bar) bar.gameObject.SetActive(false); }
                ghosts[s.id] = g;
            }
        }

        public int GhostCount => ghosts.Values.Count(g => g && g.GetComponent<Pick>().sub == null);
        public int RefusedGhosts => ghosts.Values.Count(g => g && g.GetComponent<Pick>().sub != null);
        public string FirstRefusal => ghosts.Values.Where(g => g).Select(g => g.GetComponent<Pick>().sub).FirstOrDefault(x => x != null);
        public GameObject Ghost(string slot) => ghosts.TryGetValue(slot, out var g) ? g : null;
        public void ClearGhosts() { foreach (var g in ghosts.Values) if (g) Destroy(g); ghosts.Clear(); GhostPart = null; }

        // ------------------------------------------------------------ highlight
        static readonly MaterialPropertyBlock hl = new();
        public static void DrawHighlight(GameObject g, Color c, float fill = .08f, bool deep = false, float power = 2.5f)
        {
            if (!g) return;
            var m = Rim;
            hl.SetColor("_Color", c); hl.SetFloat("_Fill", fill); hl.SetFloat("_Power", power);
            var own = g.GetComponent<Pick>();
            foreach (var mf in g.GetComponentsInChildren<MeshFilter>())
            {
                if (!mf.sharedMesh || mf.name.StartsWith("dyn_dust") || mf.name.StartsWith("dyn_overlay")) continue;
                var r = mf.GetComponent<Renderer>(); if (!r || !r.enabled || !r.gameObject.activeInHierarchy) continue;
                var p = mf.GetComponentInParent<Pick>();
                if (!deep && p != own && p != null && p.kind != PickKind.Device) continue;
                for (int i = 0; i < mf.sharedMesh.subMeshCount; i++)
                    Graphics.DrawMesh(mf.sharedMesh, mf.transform.localToWorldMatrix, m, 0, null, i, hl);
            }
        }

        /// The object a pick or an assistant step points at.
        public GameObject Target(AStep a)
        {
            if (a == null) return null;
            switch (a.kind)
            {
                case StepKind.DoorScrew: return screwTs.TryGetValue(("door", a.id, a.index), out var ds) && ds ? ds.gameObject : null;
                case StepKind.DoorOpen: case StepKind.DoorClose: return doorTs.TryGetValue(a.id, out var d) && d ? d.gameObject : null;
                case StepKind.Screw: return screwTs.TryGetValue(("slot", a.slot, a.index), out var s) && s ? s.gameObject : null;
                case StepKind.CoverScrew: return screwTs.TryGetValue(("cover", a.slot, a.index), out var cs) && cs ? cs.gameObject : null;
                case StepKind.Cover: return coverTs.TryGetValue(a.slot, out var c) && c ? c.gameObject : null;
                case StepKind.Latch: return latchTs.TryGetValue(a.slot, out var l) && l ? l.gameObject : null;
                case StepKind.Cable: return connTs.TryGetValue(a.id, out var p) && p ? p.gameObject : null;
                case StepKind.Remove: case StepKind.Measure: return parts.TryGetValue(a.slot ?? "", out var g) ? g : null;
                case StepKind.HoldTool: return a.slot != null && parts.TryGetValue(a.slot, out var h) ? h : Body.gameObject;
                case StepKind.Install: { var gh = Ghost(a.slot); if (gh) return gh; var an = Anchor(State.D.Slot(a.slot)); return an ? an.gameObject : null; }
                case StepKind.PasteApply: case StepKind.PasteClean: { var q = extras.FirstOrDefault(e => e && e.name == "dyn_paste_" + a.slot); return q ? q : parts.TryGetValue("cpu", out var cpu) ? cpu : null; }
            }
            return null;
        }

        public Vector3 Center => transform.TransformPoint(Root.localRotation * LocalBounds.center + Root.localPosition);

        /// World position of a target and the direction it faces (for the camera to look at it squarely).
        public (Vector3 pos, Vector3 normal) Facing(GameObject g)
        {
            var r = g.GetComponentInChildren<Renderer>();
            Vector3 p = r ? r.bounds.center : g.transform.position;
            var pick = g.GetComponent<Pick>() ?? g.GetComponentInParent<Pick>();
            Vector3 n = transform.TransformDirection(Vector3.back);
            if (pick && pick.kind == PickKind.Screw && basePos.TryGetValue(g.transform, out var b)) n = g.transform.parent.TransformDirection(b.rot * ScrewAxis(g.transform));
            else
            {
                SlotDef s = pick && pick.kind is PickKind.Part or PickKind.Ghost or PickKind.Latch or PickKind.Cover or PickKind.Paste ? State.D.Slot(pick.id) : null;
                n = Root.TransformDirection(OutDir(s));
                if (pick && pick.kind == PickKind.Cover && pick.id == "gpu") n = Root.TransformDirection(Vector3.left);
            }
            return (p, n.normalized);
        }

        // ------------------------------------------------------------ animations
        /// A part leaving its slot: straight out along the slot's way out, then away and fading in size.
        public IEnumerator PlayRemove(GameObject g, SlotDef s)
        {
            if (!g) yield break;
            var clone = Instantiate(g, g.transform.position, g.transform.rotation);
            clone.transform.localScale = g.transform.lossyScale;
            foreach (var c in clone.GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (var pk in clone.GetComponentsInChildren<Pick>()) Destroy(pk);
            g.SetActive(false);
            Vector3 outW = Root.TransformDirection(OutDir(s));
            Vector3 p0 = clone.transform.position;
            float size = Mathf.Max(BoundsOf(clone.transform, clone.transform).size.magnitude, .02f);
            for (float t = 0; t < 1; t += Time.deltaTime / .28f) { clone.transform.position = p0 + outW * size * .45f * Ease.Out(t); yield return null; }
            Vector3 p1 = clone.transform.position; var cam = Camera.main.transform;
            Vector3 p2 = cam.position + cam.forward * .25f - cam.up * .16f - cam.right * .05f;
            Vector3 s0 = clone.transform.localScale;
            for (float t = 0; t < 1; t += Time.deltaTime / .3f)
            {
                float e = Ease.In(t);
                clone.transform.position = Vector3.Lerp(p1, p2, e);
                clone.transform.localScale = s0 * (1 - e * .85f);
                yield return null;
            }
            Destroy(clone);
        }

        /// A part arriving: comes in above the slot and seats with a small overshoot.
        public IEnumerator PlayInstall(string slot)
        {
            if (!parts.TryGetValue(slot, out var g) || !g) yield break;
            var s = State.D.Slot(slot);
            var t = g.transform; Vector3 end = t.localPosition; var endRot = t.localRotation;
            Vector3 outL = t.parent.InverseTransformDirection(Root.TransformDirection(OutDir(s)));
            float size = Mathf.Max(BoundsOf(t, t).size.magnitude, .02f);
            Quaternion tilt = s.type is "m2" or "laptop_ram" ? Quaternion.Euler(0, 0, 0) : Quaternion.identity;
            for (float x = 0; x < 1; x += Time.deltaTime / .34f)
            {
                if (!t) yield break;
                float e = Ease.OutBack(x);
                t.localPosition = end + outL * size * .5f * (1 - e);
                t.localScale = Vector3.one * Mathf.Lerp(.9f, 1, Ease.Out(x));
                yield return null;
            }
            if (t) { t.localPosition = end; t.localRotation = endRot; t.localScale = Vector3.one; }
        }

        /// The panel sliding off and travelling to its resting place (or coming back on).
        public IEnumerator PlayDoor(string obj, bool toOpen)
        {
            if (!doorTs.TryGetValue(obj, out var t) || !t) yield break;
            var door = State.D.doors.First(x => x.obj == obj);
            var b = basePos[t]; var home = doorHome[obj];
            var (rp, rr) = RestPose(door, t);
            // the closed pose, expressed in the device frame
            Vector3 hp = transform.InverseTransformPoint(home.TransformPoint(b.pos)); Quaternion hr = Quaternion.Inverse(transform.rotation) * home.rotation * b.rot;
            t.SetParent(transform, true);
            Vector3 outDir = State.D.cat == Cat.Desktop ? (obj == "door_front" ? Vector3.right : Vector3.back) : Quaternion.Inverse(transform.rotation) * Root.TransformDirection(OutDir(State.D.slots.FirstOrDefault(s => s.side == door.side)));
            Vector3 slide = State.D.cat == Cat.Desktop && obj != "door_front" ? new Vector3(-.05f, 0, 0) : Vector3.zero;
            Vector3 clear = hp + slide + outDir * (State.D.cat == Cat.Desktop ? .07f : .035f);
            if (toOpen)
            {
                for (float x = 0; x < 1; x += Time.deltaTime / .2f) { if (!t) yield break; t.localPosition = Vector3.Lerp(hp, hp + slide, Ease.InOut(x)); yield return null; }
                for (float x = 0; x < 1; x += Time.deltaTime / .2f) { if (!t) yield break; t.localPosition = Vector3.Lerp(hp + slide, clear, Ease.InOut(x)); yield return null; }
                for (float x = 0; x < 1; x += Time.deltaTime / .45f) { if (!t) yield break; float e = Ease.InOut(x); t.localPosition = Vector3.Lerp(clear, rp, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * .05f; t.localRotation = Quaternion.Slerp(hr, rr, e); yield return null; }
                if (t) { t.localPosition = rp; t.localRotation = rr; }
            }
            else
            {
                for (float x = 0; x < 1; x += Time.deltaTime / .45f) { if (!t) yield break; float e = Ease.InOut(x); t.localPosition = Vector3.Lerp(rp, clear, e) + Vector3.up * Mathf.Sin(e * Mathf.PI) * .05f; t.localRotation = Quaternion.Slerp(rr, hr, e); yield return null; }
                for (float x = 0; x < 1; x += Time.deltaTime / .2f) { if (!t) yield break; t.localPosition = Vector3.Lerp(clear, hp + slide, Ease.InOut(x)); yield return null; }
                for (float x = 0; x < 1; x += Time.deltaTime / .2f) { if (!t) yield break; t.localPosition = Vector3.Lerp(hp + slide, hp, Ease.Out(x)); yield return null; }
                if (t) { t.localPosition = hp; t.localRotation = hr; }
            }
        }

        public IEnumerator PlayCable(string id, bool toOn)
        {
            if (!connTs.TryGetValue(id, out var t) || !t) yield break;
            Vector3 p0 = t.localPosition; var r0 = t.localRotation;
            Vector3 p1 = toOn ? Vector3.zero : p0 + t.parent.InverseTransformDirection(Root.TransformDirection(OutDir(null))) * .012f;
            for (float x = 0; x < 1; x += Time.deltaTime / .2f) { if (!t) yield break; float e = toOn ? Ease.In(x) : Ease.Out(x); t.localPosition = Vector3.Lerp(p0, p1, e); t.localRotation = Quaternion.Slerp(r0, toOn ? Quaternion.identity : r0, e); yield return null; }
        }

        public IEnumerator PlayCover(string slot, bool toOff)
        {
            if (!coverTs.TryGetValue(slot, out var t) || !t) yield break;
            var b = basePos[t];
            Vector3 dir = t.parent.InverseTransformDirection(Facing(t.gameObject).normal) * .035f;
            Vector3 p0 = t.localPosition, p1 = toOff ? b.pos + dir : b.pos; var r0 = t.localRotation;
            for (float x = 0; x < 1; x += Time.deltaTime / .3f) { if (!t) yield break; float e = Ease.InOut(x); t.localPosition = Vector3.Lerp(p0, p1, e); t.localRotation = Quaternion.Slerp(r0, b.rot, e); yield return null; }
        }

        /// Refused action: a quick sideways shake of the thing that was clicked.
        public IEnumerator PlayShake(GameObject g)
        {
            if (!g) yield break;
            var t = g.transform; Vector3 p = t.localPosition;
            Vector3 dir = t.parent ? t.parent.InverseTransformDirection(Camera.main.transform.right) : Vector3.right;
            for (float x = 0; x < 1; x += Time.deltaTime / .25f) { if (!t) yield break; t.localPosition = p + dir * Mathf.Sin(x * Mathf.PI * 5) * .0025f * (1 - x); yield return null; }
            if (t) t.localPosition = p;
        }

        /// Fresh paste spreading under the cooler as it is pressed down.
        public IEnumerator PlayPasteSpread(string slot)
        {
            var q = extras.FirstOrDefault(e => e && e.name == "dyn_paste_" + slot);
            if (!q) yield break;
            Vector3 s0 = q.transform.localScale;
            for (float x = 0; x < 1; x += Time.deltaTime / .3f) { if (!q) yield break; float e = Ease.Out(x); q.transform.localScale = new Vector3(s0.x * (1 + e * 2.6f), s0.y * (1 + e * 2.6f), s0.z * (1 - e * .7f)); yield return null; }
        }

        // ------------------------------------------------------------ particles
        static ParticleSystem dustPs, sparkPs, smokePs;
        static ParticleSystem MakePs(string name, Color c, float size, float life, float speed, float gravity)
        {
            var g = new GameObject(name); var ps = g.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var m = ps.main; m.loop = false; m.playOnAwake = false; m.startLifetime = new ParticleSystem.MinMaxCurve(life * .6f, life); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .4f, speed);
            m.startSize = new ParticleSystem.MinMaxCurve(size * .5f, size); m.startColor = c; m.gravityModifier = gravity; m.simulationSpace = ParticleSystemSimulationSpace.World; m.maxParticles = 400;
            var em = ps.emission; em.enabled = false;
            var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Cone; sh.angle = 35; sh.radius = .01f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var grad = new Gradient(); grad.SetKeys(new[] { new GradientColorKey(c, 0), new GradientColorKey(c, 1) }, new[] { new GradientAlphaKey(c.a, 0), new GradientAlphaKey(0, 1) });
            col.color = grad;
            var sz = ps.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, .6f, 1, 1.8f));
            var r = g.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = Mat("FX_Particle"); r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return ps;
        }

        public static void Puff(Vector3 pos, Vector3 dir, int n = 6)
        {
            if (!dustPs) dustPs = MakePs("DustFx", new Color(.72f, .68f, .6f, .5f), .03f, .9f, .5f, -.03f);
            dustPs.transform.position = pos; dustPs.transform.rotation = Quaternion.LookRotation(dir == Vector3.zero ? Vector3.up : dir);
            dustPs.Emit(n);
        }

        public static void Sparks(Vector3 pos, int n = 14)
        {
            if (!sparkPs) sparkPs = MakePs("SparkFx", new Color(1f, .8f, .3f, 1), .006f, .35f, 1.2f, .6f);
            sparkPs.transform.position = pos; sparkPs.transform.rotation = Quaternion.LookRotation(Vector3.up);
            sparkPs.Emit(n);
        }

        public static void Smoke(Vector3 pos, int n = 2)
        {
            if (!smokePs) smokePs = MakePs("SmokeFx", new Color(.85f, .85f, .85f, .28f), .02f, 1.1f, .12f, -.06f);
            smokePs.transform.position = pos; smokePs.transform.rotation = Quaternion.LookRotation(Vector3.up);
            smokePs.Emit(n);
        }
    }

    public static class Ease
    {
        public static float In(float t) => t * t;
        public static float Out(float t) { t = Mathf.Clamp01(t); return 1 - (1 - t) * (1 - t) * (1 - t); }
        public static float InOut(float t) { t = Mathf.Clamp01(t); return t < .5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2; }
        public static float OutBack(float t) { t = Mathf.Clamp01(t); const float s = 1.6f; t -= 1; return t * t * ((s + 1) * t + s) + 1; }
    }

    /// Small procedural meshes for things the model files do not carry.
    public static class Proc
    {
        static Mesh screw;
        /// A screw head of radius 1 along +Y (cylinder cap with a cross slot as a second submesh) and a shaft under it.
        public static Mesh Screw()
        {
            if (screw) return screw;
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t0 = new List<int>(); var t1 = new List<int>();
            const int N = 14; const float h = .55f;
            void Ring(float y, float r, Vector3 normal, bool useNormal) { for (int i = 0; i <= N; i++) { float a = i / (float)N * Mathf.PI * 2; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); v.Add(d * r + Vector3.up * y); n.Add(useNormal ? normal : d); } }
            Ring(0, 1, default, false); Ring(h, 1, default, false);
            for (int i = 0; i < N; i++) { int a = i, b = i + N + 1; t0.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            int c = v.Count; v.Add(Vector3.up * h); n.Add(Vector3.up); Ring(h, 1, Vector3.up, true);
            for (int i = 0; i < N; i++) t0.AddRange(new[] { c, c + 2 + i, c + 1 + i });
            int s = v.Count; Ring(-3f, .42f, default, false); Ring(0, .42f, default, false);
            for (int i = 0; i < N; i++) { int a = s + i, b = s + i + N + 1; t0.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            void Bar(float w, float l)
            {
                int k = v.Count; float y = h + .02f;
                v.AddRange(new[] { new Vector3(-w, y, -l), new Vector3(w, y, -l), new Vector3(w, y, l), new Vector3(-w, y, l) });
                n.AddRange(new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up });
                t1.AddRange(new[] { k, k + 2, k + 1, k, k + 3, k + 2 });
            }
            Bar(.14f, .66f); Bar(.66f, .14f);
            screw = new Mesh { name = "proc_screw" };
            screw.SetVertices(v); screw.SetNormals(n); screw.subMeshCount = 2; screw.SetTriangles(t0, 0); screw.SetTriangles(t1, 1); screw.RecalculateBounds();
            return screw;
        }
    }
}
