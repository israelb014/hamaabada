using UnityEngine;
using UnityEngine.EventSystems;

namespace Hamaabada
{
    /// Mouse and touch input at the bench: orbit, pan, zoom, hover, click, the hold tools and the part held in the hand.
    public class Interact : MonoBehaviour
    {
        public static Interact I;
        public bool active;
        public Pick hover;
        public Vector3 hoverPoint;
        Vector2 downPos, lastPos; bool down, dragging, overUI; Pick downPick; float downTime, lastClickT; Vector2 lastClickPos;
        float pinchStart; bool pinching; Vector2 pinchMid;
        Camera cam;
        public bool holdingTool;
        float holdSoundT;
        GameObject handModel; PartInst handPart;
        public string cursor = "arrow";

        void Awake() { I = this; cam = Camera.main; }

        static bool PointerOverUI(int id = -1)
        {
            var es = EventSystem.current;
            if (!es) return false;
            return id >= 0 ? es.IsPointerOverGameObject(id) : es.IsPointerOverGameObject();
        }

        static readonly RaycastHit[] hits = new RaycastHit[48];

        public Pick Raycast(Vector2 screen) => Raycast(screen, out _);

        public Pick Raycast(Vector2 screen, out Vector3 point)
        {
            point = default;
            var ray = cam.ScreenPointToRay(screen);
            int n = Physics.RaycastNonAlloc(ray, hits, 6f);
            Pick best = null; float bd = 99;
            bool holding = Workshop.I.holding != null;
            for (int i = 0; i < n; i++)
            {
                var h = hits[i];
                var p = h.collider.GetComponentInParent<Pick>();
                if (!p || !p.view) continue;
                float d = h.distance;
                if (p.kind == PickKind.Ghost) d -= holding ? .25f : .02f;       // ghosts win over what they overlap
                else if (holding && p.view == Workshop.I.View) d += .05f;
                if (p.kind is PickKind.Screw or PickKind.Cable or PickKind.Latch or PickKind.Paste) d -= .012f;   // small things win over the part under them
                if (p.kind == PickKind.Cover) d -= .004f;
                if (d < bd) { bd = d; best = p; point = h.point; }
            }
            return best;
        }

        void Update()
        {
            holdingTool = false;
            if (!active || !cam) { hover = null; HandPreview(false, default); SetCursor("arrow"); return; }
            float sens = App.I.Settings.sensitivity;
            // ---- touch
            if (Input.touchCount > 0)
            {
                if (Input.touchCount >= 2)
                {
                    var a = Input.GetTouch(0); var b = Input.GetTouch(1);
                    float dist = (a.position - b.position).magnitude; Vector2 mid = (a.position + b.position) / 2;
                    if (!pinching) { pinching = true; pinchStart = dist; pinchMid = mid; down = false; }
                    else { CameraRig.I.Zoom((dist - pinchStart) / Screen.dpi * .35f); CameraRig.I.Pan((mid - pinchMid) * (160f / Mathf.Max(Screen.dpi, 100))); pinchStart = dist; pinchMid = mid; }
                    hover = null; return;
                }
                pinching = false;
                var t = Input.GetTouch(0);
                if (t.phase == TouchPhase.Began) Begin(t.position, PointerOverUI(t.fingerId));
                else if (t.phase is TouchPhase.Moved or TouchPhase.Stationary) Move(t.position, sens * 1.6f);
                else if (t.phase is TouchPhase.Ended or TouchPhase.Canceled) { End(t.position); hover = null; }
                HandPreview(false, default);
                return;
            }
            pinching = false;
            // ---- mouse
            Vector2 m = Input.mousePosition;
            bool ui = PointerOverUI();
            if (!dragging) { hover = ui ? null : Raycast(m, out hoverPoint); if (hover) Workshop.I.Inspect(hover); }
            if (!ui) { float w = Input.mouseScrollDelta.y; if (w != 0) CameraRig.I.Zoom(w * .1f); }
            if ((Input.GetMouseButtonDown(1) || Input.GetMouseButtonDown(2)) && !ui) lastPos = m;
            if (Input.GetMouseButton(1) && !ui) { CameraRig.I.Orbit((m - lastPos) * sens); lastPos = m; }
            else if (Input.GetMouseButton(2) && !ui) { CameraRig.I.Pan(m - lastPos); lastPos = m; }
            if (Input.GetMouseButtonDown(0)) Begin(m, ui);
            else if (Input.GetMouseButton(0)) Move(m, sens);
            else if (Input.GetMouseButtonUp(0)) End(m);
            // keyboard helpers
            var w_ = Workshop.I;
            if (Input.GetKeyDown(KeyCode.F) && w_.View) w_.Flip();
            if (Input.GetKeyDown(KeyCode.Space)) App.I.Hud.FocusStep(true);
            if (Input.GetKeyDown(KeyCode.R)) CameraRig.I.ResetView();
            if (Input.GetKeyDown(KeyCode.Z) && (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))) w_.Undo();
            if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) CameraRig.I.Orbit(new Vector2(-900 * Time.unscaledDeltaTime, 0));
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) CameraRig.I.Orbit(new Vector2(900 * Time.unscaledDeltaTime, 0));
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) CameraRig.I.Zoom(1.2f * Time.unscaledDeltaTime);
            if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) CameraRig.I.Zoom(-1.2f * Time.unscaledDeltaTime);
            if (Input.GetKey(KeyCode.Q)) CameraRig.I.Orbit(new Vector2(0, 600 * Time.unscaledDeltaTime));
            if (Input.GetKey(KeyCode.E)) CameraRig.I.Orbit(new Vector2(0, -600 * Time.unscaledDeltaTime));
            for (int i = 0; i < 8; i++) if (Input.GetKeyDown(KeyCode.Alpha1 + i)) App.I.Hud.SelectTool(i);
            HandPreview(!ui && w_.holding != null, m);
            SetCursor(ui ? "arrow" : dragging ? "grab" : CursorFor(hover));
        }

        string CursorFor(Pick p)
        {
            var w = Workshop.I;
            if (w.holding != null) return p && p.kind == PickKind.Ghost ? (p.sub == null ? "place" : "no") : "grab";
            if (!p) return "arrow";
            if (w.tool != Tool.Hand) return "tool";
            return p.kind switch { PickKind.Screw => "screw", PickKind.Cable => "plug", PickKind.Device => "arrow", _ => "hand" };
        }

        void SetCursor(string kind)
        {
            if (cursor == kind) return;
            cursor = kind;
            if (Application.isMobilePlatform) return;
            var tex = kind == "arrow" ? null : Resources.Load<Texture2D>("UI/cursors/" + kind);
            Cursor.SetCursor(tex, tex ? new Vector2(kind is "screw" or "tool" ? 6 : 16, kind is "screw" or "tool" ? 6 : 10) : Vector2.zero, CursorMode.Auto);
        }

        /// The part in the hand follows the pointer in front of the device until it is over a slot ghost.
        void HandPreview(bool show, Vector2 screen)
        {
            var w = Workshop.I;
            if (handModel && (handPart != w.holding || !show)) { Destroy(handModel); handModel = null; handPart = null; }
            if (!show || w.holding == null || !w.View) return;
            if (hover && hover.kind == PickKind.Ghost) { if (handModel) handModel.SetActive(false); return; }
            if (!handModel)
            {
                handPart = w.holding;
                handModel = ModelLib.Spawn(handPart.D.model);
                DeviceView.ApplySkin(handModel, handPart.D);
                foreach (var c in handModel.GetComponentsInChildren<Collider>()) Destroy(c);
                foreach (var r in handModel.GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            handModel.SetActive(true);
            var ray = cam.ScreenPointToRay(screen);
            float depth = Vector3.Dot(w.View.Center - cam.transform.position, cam.transform.forward) * .72f;
            var p = ray.GetPoint(depth / Mathf.Max(.2f, Vector3.Dot(ray.direction, cam.transform.forward)));
            handModel.transform.position = Vector3.Lerp(handModel.transform.position, p, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 22));
            handModel.transform.rotation = w.View.transform.rotation * Quaternion.Euler(0, Mathf.Sin(Time.unscaledTime * 1.5f) * 6, 0);
            float size = DeviceView.BoundsOf(handModel.transform, handModel.transform).size.magnitude;
            handModel.transform.localScale = Vector3.one * Mathf.Min(1, .16f / Mathf.Max(size, .01f)) * .9f;
        }

        void Begin(Vector2 p, bool ui)
        {
            overUI = ui; down = !ui; dragging = false; downPos = lastPos = p; downTime = Time.time;
            downPick = ui ? null : Raycast(p, out hoverPoint);
            if (downPick) hover = downPick;
        }

        bool IsHoldTool => Workshop.I.tool is Tool.Air or Tool.Heat or Tool.Solder;

        void Move(Vector2 p, float sens)
        {
            if (!down) return;
            if (!dragging && (p - downPos).magnitude > Screen.dpi * .08f + 4)
            {
                // a hold tool on a target keeps working while the finger wobbles a little
                if (!(IsHoldTool && downPick && (p - downPos).magnitude < Screen.dpi * .3f)) dragging = true;
            }
            if (dragging) { CameraRig.I.Orbit((p - lastPos) * sens); lastPos = p; return; }
            if (IsHoldTool && downPick && Time.time - downTime > .12f)
            {
                var now = Raycast(p, out var pt) ?? downPick;
                hover = now; hoverPoint = pt;
                holdingTool = Workshop.I.HoldTool(now, Time.deltaTime, pt);
                if (holdingTool && Time.time > holdSoundT) { holdSoundT = Time.time + .32f; Sound.Play(Workshop.I.tool == Tool.Air ? "air" : Workshop.I.tool == Tool.Heat ? "heat" : "solder", .5f); }
            }
        }

        void End(Vector2 p)
        {
            if (!down) return;
            down = false;
            if (dragging) { dragging = false; return; }
            if (IsHoldTool && Time.time - downTime > .25f) return;
            var pk = Raycast(p, out var pt);
            bool dbl = Time.unscaledTime - lastClickT < .3f && (p - lastClickPos).magnitude < 20;
            lastClickT = Time.unscaledTime; lastClickPos = p;
            if (dbl && pk && pk.kind is PickKind.Part or PickKind.Device && Workshop.I.holding == null) { CameraRig.I.LookAt(pt); CameraRig.I.Zoom(.25f); return; }
            if (pk) Click(pk);
            else if (Workshop.I.holding != null) App.I.Toast("לחץ על מקום מסומן בירוק, או Esc כדי להחזיר את החלק למלאי", 2f);
        }

        public void Click(Pick p)
        {
            var w = Workshop.I;
            if (w.Busy) return;
            if (p.view != w.View)
            {
                // tapping another bench's device switches to it
                for (int i = 0; i < Workshop.Benches; i++) if (w.views[i] == p.view) { w.FocusBench(i); return; }
            }
            if (p.kind == PickKind.Ghost)
            {
                if (w.holding == null) return;
                if (p.sub != null) { App.I.Toast(p.sub, 3f); Sound.Play("deny"); StartCoroutine(w.View.PlayShake(p.gameObject)); return; }
                w.Install(p.id, w.holding); return;
            }
            if (w.holding != null) { App.I.Toast("יש חלק ביד: לחץ על מקום מסומן בירוק, או Esc כדי להחזיר אותו למלאי", 2.4f); return; }
            switch (w.tool)
            {
                case Tool.Paste: case Tool.Cleaner:
                    if (p.kind == PickKind.Paste) w.PasteClick(p.id);
                    else if (p.kind == PickKind.Part && p.id == "cpu" && w.Dev.D.cat == Cat.Desktop) w.PasteClick("cooler");
                    else App.I.Toast("לחץ על המעבד או על השבב (אחרי שמוציאים את הקירור)");
                    return;
                case Tool.Meter: w.Measure(p); return;
                case Tool.Scope: w.Scope(p); return;
                case Tool.Air: case Tool.Heat: case Tool.Solder:
                    App.I.Toast("החזק את הלחיצה על החלק כדי להשתמש בכלי");
                    return;
                case Tool.Thermal: App.I.Toast(w.View.Powered ? "המצלמה התרמית מציגה את החום על הרכיבים" : "הדלק את המכשיר כדי לראות חום"); return;
            }
            switch (p.kind)
            {
                case PickKind.Part:
                {
                    var s = w.Dev.D.Slot(p.id); var st = w.Dev.S(p.id);
                    if (s.latch == "clips" && !st.latch && false) w.Reseat(p.id); else w.ClickPart(p.id);
                    break;
                }
                case PickKind.Door: w.ClickDoor(p.id); break;
                case PickKind.Screw: w.ClickScrew(p); break;
                case PickKind.Cable: w.ClickCable(p.id); break;
                case PickKind.Latch: w.ClickLatch(p.id); break;
                case PickKind.Cover: w.ClickCover(p.id); break;
                case PickKind.Paste: App.I.Toast("משחה תרמית: מנקים עם כלי הניקוי ומורחים עם המשחה"); break;
            }
        }

        /// Hover text for the tooltip: what it is and what a click does.
        public static string Describe(Pick p)
        {
            var w = Workshop.I; var d = p.view.State;
            switch (p.kind)
            {
                case PickKind.Part:
                {
                    var part = d.Part(p.id); var s = d.D.Slot(p.id);
                    if (part == null) return null;
                    var st = d.S(p.id);
                    string name = ShortName(part.D);
                    string act = w.tool switch
                    {
                        Tool.Meter => "לחץ למדידה",
                        Tool.Scope => "לחץ לבדיקה במיקרוסקופ",
                        Tool.Heat => s.fasten == "heat" && st.fastened ? "החזק לחימום" : "",
                        Tool.Solder => s.fasten == "solder" ? (st.fastened ? "החזק לשחרור ההלחמה" : "החזק להלחמה") : "",
                        Tool.Paste or Tool.Cleaner => p.id == "cpu" ? "לחץ על המעבד" : "",
                        Tool.Air => "החזק לניקוי",
                        Tool.Thermal => "",
                        _ => s.hinge && !st.opened && !st.fastened ? "לחץ לפתיחה" : s.hinge && st.opened && d.Cabled("lcd") ? "לחץ לסגירה" : Rules.CanRemove(d, s, out var why) ? "לחץ להוצאה" : why
                    };
                    return act == "" ? name : name + " · " + act;
                }
                case PickKind.Ghost: return p.sub ?? "לחץ כדי להתקין כאן";
                case PickKind.Door: { var dd = d.D.doors.Find(x => x.obj == p.id); var ds = d.Door(p.id); return dd.label + (ds.open ? " · לחץ להחזרה למקום" : ds.screwsOut.Length > 0 && System.Array.Exists(ds.screwsOut, x => !x) ? " · מוברג" : " · לחץ להסרה"); }
                case PickKind.Screw:
                {
                    bool isOut = p.sub == "door" ? d.Door(p.id).screwsOut[p.index] : p.sub == "cover" ? !d.S(p.id).coverScrews[p.index] : !d.S(p.id).screws[p.index];
                    string of = p.sub == "door" ? d.D.doors.Find(x => x.obj == p.id).label : p.sub == "cover" ? d.D.Slot(p.id).cover : d.D.Slot(p.id).label;
                    return (isOut ? "בורג משוחרר · לחץ להברגה" : "בורג · לחץ לשחרור") + " (" + of + ")";
                }
                case PickKind.Cable: { var c = d.D.Cable(p.id); return c.label + (d.Cabled(p.id) ? " · לחץ לניתוק" : " · מנותק · לחץ לחיבור"); }
                case PickKind.Latch: { var s = d.D.Slot(p.id); bool closed = d.S(p.id).latch; return s.latchLabel + (closed ? " · לחץ לפתיחה" : s.latch == "tabs" ? " · נמשכו" : " · לחץ לסגירה"); }
                case PickKind.Cover: { var s = d.D.Slot(p.id); return s.cover + (d.S(p.id).coverOn ? " · לחץ להסרה" : " · לחץ להחזרה למקום"); }
                case PickKind.Paste: { int ps = d.Paste(p.id); return ps switch { 1 or 5 => "משחה תרמית טרייה", 0 => "משטח נקי · מרח משחה", _ => "משחה ישנה ויבשה · נקה אותה" }; }
            }
            return null;
        }

        public static string ShortName(PartDef d)
        {
            return d.type switch
            {
                "ram" => $"זיכרון {d.gb}GB {d.ramType}",
                "laptop_ram" => $"זיכרון {d.gb}GB",
                "ssd" or "hdd" or "m2" => $"{(d.type == "hdd" ? "כונן קשיח" : d.type == "m2" ? "כונן M.2" : "כונן SSD")} {(d.gb >= 1000 ? (d.gb / 1000f).ToString("0.#") + "TB" : d.gb + "GB")}",
                "cpu" => "מעבד " + d.name.Replace("Intol Kore ", "").Replace("AMB Raizen", "Raizen"),
                "gpu" => "כרטיס מסך " + d.name.Replace("Nvidra GeFarce ", "").Replace("AMB Radian ", "").Replace("Intol ", ""),
                "psu" => $"ספק כוח {d.psu}W",
                "mb" => "לוח אם " + d.name,
                "cooler" => "קירור מעבד",
                "fan" => d.rgb ? "מאוורר מארז RGB" : "מאוורר מארז",
                _ => d.name
            };
        }
    }
}
