using UnityEngine;
using UnityEngine.EventSystems;

namespace Hamaabada
{
    /// Mouse and touch input at the bench: orbit, zoom, hover, click and the hold tools.
    public class Interact : MonoBehaviour
    {
        public static Interact I;
        public bool active;
        public Pick hover;
        Vector2 downPos, lastPos; bool down, dragging, overUI; Pick downPick; float downTime;
        float pinchStart; bool pinching;
        Camera cam;
        public bool holdingTool;
        float holdSoundT;

        void Awake() { I = this; cam = Camera.main; }

        static bool PointerOverUI(int id = -1)
        {
            var es = EventSystem.current;
            if (!es) return false;
            return id >= 0 ? es.IsPointerOverGameObject(id) : es.IsPointerOverGameObject();
        }

        public Pick Raycast(Vector2 screen)
        {
            var ray = cam.ScreenPointToRay(screen);
            var hits = Physics.RaycastAll(ray, 5f);
            Pick best = null; float bd = 99;
            foreach (var h in hits)
            {
                var p = h.collider.GetComponentInParent<Pick>();
                if (!p || !p.view) continue;
                float d = h.distance;
                if (p.kind == PickKind.Ghost) d -= .02f;              // ghosts win over what they overlap
                if (p.kind is PickKind.Screw or PickKind.Cable or PickKind.Connector or PickKind.Paste) d -= .01f;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        void Update()
        {
            holdingTool = false;
            if (!active || !cam) { hover = null; return; }
            float sens = App.I.Settings.sensitivity;
            // ---- touch
            if (Input.touchCount > 0)
            {
                hover = null;
                if (Input.touchCount >= 2)
                {
                    var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                    float dist = (a.position - b.position).magnitude;
                    if (!pinching) { pinching = true; pinchStart = dist; down = false; }
                    else { CameraRig.I.Zoom((dist - pinchStart) / Screen.dpi * .35f); pinchStart = dist; }
                    return;
                }
                pinching = false;
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began) Begin(t.position, PointerOverUI(t.fingerId));
                else if (t.phase is TouchPhase.Moved or TouchPhase.Stationary) Move(t.position, sens * 1.6f);
                else if (t.phase is TouchPhase.Ended or TouchPhase.Canceled) End(t.position);
                return;
            }
            pinching = false;
            // ---- mouse
            Vector2 m = Input.mousePosition;
            bool ui = PointerOverUI();
            hover = ui || dragging ? (dragging ? hover : null) : Raycast(m);
            if (!ui) { float w = Input.mouseScrollDelta.y; if (w != 0) CameraRig.I.Zoom(w * .1f); }
            if (Input.GetMouseButtonDown(1) && !ui) { lastPos = m; }
            if (Input.GetMouseButton(1) && !ui) { CameraRig.I.Orbit((m - lastPos) * sens); lastPos = m; }
            if (Input.GetMouseButtonDown(0)) Begin(m, ui);
            else if (Input.GetMouseButton(0)) Move(m, sens);
            else if (Input.GetMouseButtonUp(0)) End(m);
            // keyboard helpers
            if (Input.GetKeyDown(KeyCode.F) && Workshop.I.View) Workshop.I.Flip();
            if (Input.GetKey(KeyCode.A)) CameraRig.I.Orbit(new Vector2(-6, 0)); if (Input.GetKey(KeyCode.D)) CameraRig.I.Orbit(new Vector2(6, 0));
            if (Input.GetKey(KeyCode.W)) CameraRig.I.Zoom(.02f); if (Input.GetKey(KeyCode.S)) CameraRig.I.Zoom(-.02f);
        }

        void Begin(Vector2 p, bool ui)
        {
            overUI = ui; down = !ui; dragging = false; downPos = lastPos = p; downTime = Time.time;
            downPick = ui ? null : Raycast(p);
            if (downPick) hover = downPick;
        }

        bool IsHoldTool => Workshop.I.tool is Tool.Air or Tool.Heat or Tool.Solder;

        void Move(Vector2 p, float sens)
        {
            if (!down) return;
            if (!dragging && (p - downPos).magnitude > Screen.dpi * .08f + 4)
            {
                // a hold tool on a target keeps working while the finger wobbles a little
                if (!(IsHoldTool && downPick && (p - downPos).magnitude < Screen.dpi * .25f)) dragging = true;
            }
            if (dragging) { CameraRig.I.Orbit((p - lastPos) * sens); lastPos = p; return; }
            if (IsHoldTool && downPick && Time.time - downTime > .12f)
            {
                var now = Raycast(p) ?? downPick;
                hover = now;
                holdingTool = Workshop.I.HoldTool(now, Time.deltaTime);
                if (holdingTool && Time.time > holdSoundT) { holdSoundT = Time.time + .35f; Sound.Play(Workshop.I.tool == Tool.Air ? "air" : "heat", .5f); }
            }
        }

        void End(Vector2 p)
        {
            if (!down) return;
            down = false;
            if (dragging) { dragging = false; return; }
            if (IsHoldTool && Time.time - downTime > .2f) return;
            var pk = Raycast(p);
            if (pk) Click(pk);
        }

        public void Click(Pick p)
        {
            var w = Workshop.I;
            if (p.view != w.View)
            {
                // tapping the other bench's device switches to it
                for (int i = 0; i < 2; i++) if (w.views[i] == p.view) { w.FocusBench(i); return; }
            }
            if (p.kind == PickKind.Ghost) { if (w.holding != null) w.Install(p.id, w.holding); return; }
            switch (w.tool)
            {
                case Tool.Paste: case Tool.Cleaner:
                    if (p.kind == PickKind.Paste) w.PasteClick(p.id);
                    else if (p.kind == PickKind.Part && (p.id == "cpu") && w.Dev.D.cat == Cat.Desktop) w.PasteClick("cooler");
                    else App.I.Toast("לחץ על המעבד / השבב (אחרי שמוציאים את הקירור)");
                    return;
                case Tool.Meter: w.Measure(p); return;
                case Tool.Air: case Tool.Heat: case Tool.Solder:
                    App.I.Toast("החזק את הלחיצה על החלק כדי להשתמש בכלי");
                    return;
                case Tool.Thermal: App.I.Toast(w.View.Powered ? "המצלמה התרמית מציגה את החום על הרכיבים" : "הדלק את המכשיר כדי לראות חום"); return;
            }
            switch (p.kind)
            {
                case PickKind.Part: w.ClickPart(p.id); break;
                case PickKind.Door: w.ClickDoor(p.id); break;
                case PickKind.Screw: w.ClickScrew(p.id, p.index); break;
                case PickKind.Cable: w.ClickCable(p.id); break;
                case PickKind.Connector: w.ClickBattery(); break;
                case PickKind.Paste: App.I.Toast("משחה תרמית: נקה עם כלי הניקוי, מרח עם המשחה"); break;
            }
        }

        /// Hover text for the tooltip: "זיכרון 16GB – לחץ להסרה".
        public static string Describe(Pick p)
        {
            var w = Workshop.I; var d = p.view.State;
            switch (p.kind)
            {
                case PickKind.Part:
                {
                    var part = d.Part(p.id); var s = d.D.Slot(p.id);
                    if (part == null) return null;
                    string name = ShortName(part.D);
                    string act = w.tool switch
                    {
                        Tool.Meter => "לחץ למדידה",
                        Tool.Heat => s.fasten == "heat" ? "החזק לחימום" : "",
                        Tool.Solder => s.fasten == "solder" ? "החזק להלחמה" : "",
                        Tool.Paste or Tool.Cleaner => p.id == "cpu" ? "לחץ על המעבד" : "",
                        _ => s.hinge && !d.S(p.id).opened && !d.S(p.id).fastened ? "לחץ לפתיחה" : "לחץ להסרה"
                    };
                    return act == "" ? name : name + " – " + act;
                }
                case PickKind.Ghost: return "לחץ כדי להתקין כאן";
                case PickKind.Door: return d.D.doors.Find(x => x.obj == p.id).label + " – לחץ להסרה";
                case PickKind.Screw: return d.Door(p.id).screwsOut[p.index] ? "בורג – לחץ להברגה" : "בורג – לחץ לשחרור";
                case PickKind.Cable: { var c = d.D.cables.Find(x => x.id == p.id); return c.label + (d.cables.Contains(p.id) ? " – לחץ לניתוק" : " – לחץ לחיבור"); }
                case PickKind.Connector: return d.battConnected ? "מחבר סוללה – לחץ לניתוק" : "מחבר סוללה – לחץ לחיבור";
                case PickKind.Paste: { int ps = d.Paste(p.id); return ps switch { 1 => "משחה תרמית טרייה", 0 => "משטח נקי – מרח משחה", _ => "משחה ישנה ויבשה – נקה אותה" }; }
            }
            return null;
        }

        public static string ShortName(PartDef d)
        {
            return d.type switch
            {
                "ram" => $"זיכרון {d.gb}GB",
                "laptop_ram" => $"זיכרון {d.gb}GB",
                "ssd" or "hdd" or "m2" => $"{(d.type == "hdd" ? "כונן קשיח" : "כונן SSD")} {(d.gb >= 1000 ? d.gb / 1000f + "TB" : d.gb + "GB")}",
                "cpu" => "מעבד " + d.name,
                "gpu" => "כרטיס מסך " + d.name,
                "psu" => $"ספק כוח {d.psu}W",
                "mb" => "לוח אם " + d.name,
                "cooler" => "קירור מעבד",
                "fan" => "מאוורר מארז",
                _ => d.name
            };
        }
    }
}
