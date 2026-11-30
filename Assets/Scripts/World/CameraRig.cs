using UnityEngine;

namespace Hamaabada
{
    /// Menu drift around the lab, or an orbit around the device on the current bench. Smoothly damped, kept inside the room
    /// and above the bench, with pan, zoom and a "look at this part" focus.
    public class CameraRig : MonoBehaviour
    {
        public bool menu = true, frozen;
        public Vector3 target = new(0, .95f, .9f);
        public float yaw = -18, pitch = 22, dist = .85f;
        public float minDist = .14f, maxDist = 1.7f;
        Vector3 curTarget, home; float cYaw, cPitch, cDist, homeDist = .85f, floorY = .76f;
        float menuT;
        public static CameraRig I;
        Camera cam;
        // the room the camera may move in (world space); the back limit is the pegboard behind the benches
        static readonly Vector3 roomMin = new(-3.7f, .2f, -3.8f), roomMax = new(3.7f, 2.7f, 1.12f);

        Light work;

        void Awake()
        {
            I = this; cam = GetComponent<Camera>(); curTarget = target; cYaw = yaw; cPitch = pitch; cDist = dist;
            // a soft work light that travels with the camera, so the inside of a case is never a black hole
            var g = new GameObject("WorkLight"); g.transform.SetParent(transform, false); g.transform.localPosition = new Vector3(.12f, .1f, 0);
            work = g.AddComponent<Light>(); work.type = LightType.Point; work.range = 2.2f; work.intensity = 0; work.shadows = LightShadows.None; work.color = new Color(1f, .98f, .95f);
        }

        /// The default view of a bench.
        float homePitch = 18;
        public void Home(Vector3 centre, float d, float benchY, bool snap, float viewPitch = 18)
        {
            menu = false; home = centre; homeDist = d; floorY = benchY; homePitch = viewPitch;
            target = centre; dist = Mathf.Clamp(d, minDist, maxDist);
            if (snap) { yaw = -14; pitch = homePitch; curTarget = target; cDist = dist; cYaw = yaw; cPitch = pitch; }
        }

        /// Turns to look squarely at a point whose surface faces `normal`.
        public void FocusOn(Vector3 p, Vector3 normal, float d)
        {
            if (menu) return;
            target = Vector3.Lerp(p, home, .25f);
            var n = normal.normalized;
            float py = Mathf.Asin(Mathf.Clamp(n.y, -1, 1)) * Mathf.Rad2Deg;
            if (Mathf.Abs(n.y) < .9f)
            {
                float y = Mathf.Atan2(-n.x, -n.z) * Mathf.Rad2Deg;
                yaw = yaw + Mathf.DeltaAngle(yaw, Mathf.Clamp(y, -135, 135));
                pitch = Mathf.Clamp(py + 16, 6, 60);
            }
            else pitch = n.y > 0 ? 62 : 8;
            dist = Mathf.Clamp(d, minDist, maxDist);
        }

        public void LookAt(Vector3 p) { if (!menu) target = Vector3.Lerp(p, home, .15f); }
        public void ResetView() { target = home; dist = homeDist; yaw = -14; pitch = homePitch; }

        public void Orbit(Vector2 delta)
        {
            yaw = Mathf.Clamp(yaw + delta.x * .25f, -150, 150);
            pitch = Mathf.Clamp(pitch - delta.y * .2f * (App.I.Settings.invertY ? -1 : 1), -4, 80);
        }

        public void Zoom(float amount) { dist = Mathf.Clamp(dist * (1 - amount), minDist, maxDist); }

        public void Pan(Vector2 delta)
        {
            var t = target - (transform.right * delta.x + transform.up * delta.y) * dist * .0016f;
            // stay near the device
            var off = t - home; float max = Mathf.Max(.25f, homeDist * .6f);
            if (off.magnitude > max) off = off.normalized * max;
            target = home + off;
        }

        /// A fixed viewpoint for pictures of the room (the audit's lab tour); null gives the camera back to the player.
        public Vector3? tourPos; public Vector3 tourLook;

        readonly System.Collections.Generic.List<Bounds> blockers = new();
        /// Collects the room props the camera must not enter (called when the lab changes).
        public void ScanProps()
        {
            blockers.Clear();
            var lab = GameObject.Find("Lab"); if (!lab) return;
            foreach (var r in lab.GetComponentsInChildren<MeshRenderer>(false))
            {
                var b = r.bounds; var sz = b.size;
                float big = Mathf.Max(sz.x, sz.y, sz.z), small = Mathf.Min(sz.x, sz.y, sz.z);
                if (Probe.Has("-camdebug") && big > .5f) Debug.Log($"CAMPROP {r.name} parent {r.transform.parent?.name} size {sz} centre {b.center}");
                if (big > 1.3f || small < .08f || big < .15f) continue;     // walls, floors, benches and shelving stay out; so do pens and cables
                if (r.name.StartsWith("stockbox") || r.name.StartsWith("ledpanel") || r.GetComponentInParent<DeviceView>()) continue;
                b.Expand(.06f); blockers.Add(b);
            }
        }
        bool Inside(Vector3 p)
        {
            foreach (var b in blockers) if (b.Contains(p) && !b.Contains(curTarget)) return true;
            return false;
        }

        public bool Sees(Vector3 p, Vector3 normal)
        {
            var v = cam.WorldToViewportPoint(p);
            if (v.z < 0 || v.x < .12f || v.x > .88f || v.y < .16f || v.y > .84f) return false;
            return Vector3.Dot(normal, (transform.position - p).normalized) > .25f && (transform.position - p).magnitude < dist * 1.8f + .2f;
        }

        void LateUpdate()
        {
            float k = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 8);
            work.intensity = Mathf.Lerp(work.intensity, menu ? 0 : Mathf.Lerp(.9f, .35f, Mathf.InverseLerp(.2f, 1.2f, cDist)) * (QualityTier.Mobile ? 1.8f : 1f), k);
            if (menu)
            {
                if (frozen) return;
                menuT += Time.unscaledDeltaTime * .045f;
                var p = new Vector3(-1.05f + Mathf.Sin(menuT) * .22f, 1.5f + Mathf.Sin(menuT * .7f) * .04f, -1.5f + Mathf.Cos(menuT) * .08f);
                transform.position = Vector3.Lerp(transform.position, p, k * .3f);
                var look = Quaternion.LookRotation(new Vector3(.3f, .98f, .9f) - transform.position);
                transform.rotation = Quaternion.Slerp(transform.rotation, look, k * .3f);
                cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 50, k);
                return;
            }
            if (tourPos.HasValue) { transform.position = tourPos.Value; transform.rotation = Quaternion.LookRotation(tourLook - tourPos.Value); cam.fieldOfView = 55; cam.nearClipPlane = .05f; return; }
            curTarget = Vector3.Lerp(curTarget, target, k);
            cYaw = Mathf.LerpAngle(cYaw, yaw, k); cPitch = Mathf.Lerp(cPitch, pitch, k); cDist = Mathf.Lerp(cDist, dist, k);
            var rot = Quaternion.Euler(cPitch, cYaw, 0);
            var dir = rot * Vector3.back;
            // shorten the arm where it would leave the room or dip under the bench top
            float d = cDist;
            float lo = floorY + .04f;
            if (dir.y < 0 && curTarget.y + dir.y * d < lo) d = Mathf.Min(d, Mathf.Max(.05f, (lo - curTarget.y) / dir.y));
            if (dir.z > 0 && curTarget.z + dir.z * d > roomMax.z) d = Mathf.Min(d, Mathf.Max(.05f, (roomMax.z - curTarget.z) / dir.z));
            if (dir.x > 0 && curTarget.x + dir.x * d > roomMax.x) d = Mathf.Min(d, (roomMax.x - curTarget.x) / dir.x);
            if (dir.x < 0 && curTarget.x + dir.x * d < roomMin.x) d = Mathf.Min(d, (roomMin.x - curTarget.x) / dir.x);
            if (dir.y > 0 && curTarget.y + dir.y * d > roomMax.y) d = Mathf.Min(d, (roomMax.y - curTarget.y) / dir.y);
            var pos = curTarget + dir * d;
            // do not end up inside a lamp, a monitor or a plant: come closer until the camera is clear of them
            for (int i = 0; i < 14 && d > .22f && Inside(pos); i++) { d *= .88f; pos = curTarget + dir * d; }
            transform.position = pos;
            transform.rotation = Quaternion.LookRotation(curTarget - pos);
            cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, 42, k);
            cam.nearClipPlane = Mathf.Clamp(d * .08f, .01f, .05f);
        }
    }
}
