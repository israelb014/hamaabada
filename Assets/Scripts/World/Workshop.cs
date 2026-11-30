using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    public enum Tool { Hand, Air, Paste, Cleaner, Heat, Solder, Meter, Thermal, Scope }

    /// Owns the device views on the benches and performs every hands-on action (screws, panels, latches, covers, cables,
    /// remove, install, paste, cleaning, heating, soldering, measuring, power). Each action plays its animation, then
    /// commits the state. UI, input and the playtest bot all call into it.
    public class Workshop : MonoBehaviour
    {
        public static Workshop I;
        public const int Benches = 3;
        public DeviceView[] views = new DeviceView[Benches];
        public Transform[] anchors = new Transform[Benches];
        public int bench;
        public Tool tool = Tool.Hand;
        public PartInst holding;           // part taken from the inventory, waiting for a slot
        public BootResult lastBoot;
        public bool poweredOnce;
        public float stressT = -1;          // >= 0 while a stress test runs
        public bool Busy { get; private set; }
        public event Action Changed;
        public event Action<string> Did;    // action names, for achievements, statistics and the tests
        Career C => App.I.Career;

        void Awake() { I = this; }

        public DeviceView View => views[bench];
        public DeviceState Dev => View ? View.State : null;
        public Job JobNow => C?.JobOf(Dev);

        public void Init()
        {
            anchors[0] = GameObject.Find("Lab/Bench1/DeviceAnchor")?.transform;
            anchors[1] = GameObject.Find("Lab/Upgrades/UPG_bench2/DeviceAnchor")?.transform;
            // inactive groups are not found by name: look through the upgrades root
            var up = GameObject.Find("Lab/Upgrades");
            if (up) { anchors[1] = up.transform.Find("UPG_bench2/DeviceAnchor"); anchors[2] = up.transform.Find("UPG_bench3/DeviceAnchor"); }
        }

        /// Matches the views to the save's benches.
        public void Sync()
        {
            for (int i = 0; i < Benches; i++)
            {
                var uid = C?.S.bench[i];
                var d = string.IsNullOrEmpty(uid) ? null : C.Device(uid);
                if (views[i] && (d == null || views[i].State != d)) { Destroy(views[i].gameObject); views[i] = null; }
                if (d != null && !views[i] && anchors[i]) views[i] = DeviceView.Create(d, anchors[i]);
            }
            undo.Clear();
            Changed?.Invoke();
        }

        public void Clear() { for (int i = 0; i < Benches; i++) if (views[i]) { Destroy(views[i].gameObject); views[i] = null; } undo.Clear(); StopAllCoroutines(); Busy = false; }

        public void FocusBench(int i, bool snap = false)
        {
            bench = i;
            var v = views[i];
            var c = v ? v.Center : (anchors[i] ? anchors[i].position + Vector3.up * .2f : Vector3.up);
            float d = v ? v.State.D.camDist : .8f;
            // flat devices are looked at from above, the tower from the side
            CameraRig.I.Home(c, d, anchors[i] ? anchors[i].position.y : .76f, snap, v && v.State.D.cat != Cat.Desktop ? 42 : 16);
            poweredOnce = false; lastBoot = null; holding = null;
            Changed?.Invoke();
        }

        public void Refocus() { if (View) CameraRig.I.Home(View.Center, View.State.D.camDist, anchors[bench].position.y, false, View.State.D.cat != Cat.Desktop ? 42 : 16); }

        void Rebuild() { if (View) { View.GhostPart = holding; View.Rebuild(); } Changed?.Invoke(); }
        void Note(string what) { Did?.Invoke(what); }

        bool CheckPowerOff()
        {
            if (View && View.Powered) { Refuse("קודם מכבים את המכשיר"); return false; }
            return true;
        }

        void Refuse(string why, GameObject shake = null)
        {
            App.I.Toast(why); Sound.Play("deny"); Haptics.Light();
            if (shake && View) StartCoroutine(View.PlayShake(shake));
        }

        /// Runs an action animation; clicks are ignored until it ends.
        void Run(IEnumerator anim, Action commit)
        {
            StartCoroutine(RunCo(anim, commit));
        }
        IEnumerator RunCo(IEnumerator anim, Action commit)
        {
            Busy = true;
            if (anim != null && !Fast) yield return anim;
            commit?.Invoke();
            Busy = false;
            Changed?.Invoke(); C?.Notify();
        }

        /// The playtest bot can skip animations to cover more ground per minute.
        public bool Fast;

        // ------------------------------------------------------------ undo
        class Snap { public string device, inventory; public int paste, money; public string label; public int benchIdx; }
        readonly List<Snap> undo = new();
        [Serializable] class InvWrap { public List<PartInst> items; }

        void Push(string label)
        {
            if (Dev == null) return;
            undo.Add(new Snap { device = JsonUtility.ToJson(Dev), inventory = JsonUtility.ToJson(new InvWrap { items = C.S.inventory }), paste = C.S.pasteUses, money = C.S.money, label = label, benchIdx = bench });
            if (undo.Count > 40) undo.RemoveAt(0);
        }

        public bool CanUndo => undo.Count > 0 && undo[^1].benchIdx == bench && !Busy && View && !View.Powered;
        public string UndoLabel => undo.Count > 0 ? undo[^1].label : null;

        public void Undo()
        {
            if (!CanUndo) { if (undo.Count == 0) App.I.Toast("אין מה לבטל"); return; }
            var s = undo[^1]; undo.RemoveAt(undo.Count - 1);
            var old = Dev;
            var restored = JsonUtility.FromJson<DeviceState>(s.device);
            // copy the restored state into the live object so every reference (save, job) stays valid
            old.slots = restored.slots; old.doors = restored.doors; old.cables = restored.cables; old.paste = restored.paste; old.dust = restored.dust;
            old.os = restored.os; old.virus = restored.virus; old.flipped = restored.flipped; old.bios = restored.bios; old.drivers = restored.drivers; old.cloned = restored.cloned;
            Rules.Migrate(old);
            C.S.inventory = JsonUtility.FromJson<InvWrap>(s.inventory).items; C.S.pasteUses = s.paste;
            holding = null;
            View.Flip(old.flipped);
            Sound.Play("undo"); App.I.Toast("בוטל: " + s.label, 1.6f);
            Rebuild(); C.Notify(); Note("undo");
        }

        void Forget() => undo.Clear();

        // ------------------------------------------------------------ screws
        public void ClickScrew(Pick p)
        {
            if (Busy || !CheckPowerOff()) return;
            bool power = C.Has("driver");   // the electric screwdriver does all the screws of a part in one go
            switch (p.sub)
            {
                case "door":
                {
                    var ds = Dev.Door(p.id); var dd = Dev.D.doors.First(x => x.obj == p.id);
                    if (ds.open) return;
                    if (dd.side != Side.Any && Rules.Facing(Dev) != dd.side) { Refuse("צריך להפוך את המכשיר"); return; }
                    bool toOut = !ds.screwsOut[p.index];
                    Push(toOut ? "שחרור בורג" : "הברגה");
                    var list = power ? Enumerable.Range(0, ds.screwsOut.Length).Where(i => ds.screwsOut[i] != toOut).OrderBy(i => i == p.index ? -1 : i).ToList() : new List<int> { p.index };
                    Run(Screws("door", p.id, list, toOut), () =>
                    {
                        foreach (var i in list) ds.screwsOut[i] = toOut;
                        if (ds.screwsOut.All(x => x)) App.I.Toast(Dev.D.cat == Cat.Desktop ? "כל הברגים שוחררו. לחץ על הפנל כדי להחליק אותו החוצה" : "כל הברגים שוחררו. לחץ על המכסה כדי להסיר אותו");
                        Note(toOut ? "unscrew" : "screw");
                    });
                    return;
                }
                case "cover":
                {
                    var s = Dev.D.Slot(p.id); var st = Dev.S(p.id);
                    if (!st.coverOn) return;
                    if (!Rules.Accessible(Dev, s, out var why)) { Refuse(why, p.gameObject); return; }
                    bool toOut = st.coverScrews[p.index];
                    Push(toOut ? "שחרור בורג" : "הברגה");
                    var list = power ? Enumerable.Range(0, st.coverScrews.Length).Where(i => st.coverScrews[i] == toOut).OrderBy(i => i == p.index ? -1 : i).ToList() : new List<int> { p.index };
                    Run(Screws("cover", p.id, list, toOut), () => { foreach (var i in list) st.coverScrews[i] = !toOut; Note(toOut ? "unscrew" : "screw"); });
                    return;
                }
                default:
                {
                    var s = Dev.D.Slot(p.id); var st = Dev.S(p.id);
                    if (!Rules.CanScrew(Dev, s, out var why)) { Refuse(why, p.gameObject); return; }
                    bool toOut = st.screws[p.index];
                    if (!toOut && s.latch == "lever" && !st.latch) { Refuse("קודם סוגרים את ידית התושבת", p.gameObject); return; }
                    Push(toOut ? "שחרור בורג" : "הברגה");
                    var list = power ? Enumerable.Range(0, st.screws.Length).Where(i => st.screws[i] == toOut).OrderBy(i => i == p.index ? -1 : i).ToList() : new List<int> { p.index };
                    Run(Screws("slot", p.id, list, toOut), () =>
                    {
                        foreach (var i in list) st.screws[i] = !toOut;
                        if (toOut && st.ScrewsIn == 0) App.I.Toast($"ה{s.label} משוחרר", 1.6f);
                        if (!toOut && st.ScrewsOut == 0) { Sound.Play("tick"); }
                        Note(toOut ? "unscrew" : "screw");
                    });
                    return;
                }
            }
        }

        IEnumerator Screws(string sub, string id, List<int> list, bool toOut)
        {
            foreach (var i in list)
            {
                Sound.Play(toOut ? "unscrew" : "screw"); Haptics.Light();
                yield return View.PlayScrew(sub, id, i, toOut);
                C.S.AddStat("screws");
            }
        }

        // ------------------------------------------------------------ panels
        public void ClickDoor(string door)
        {
            if (Busy || !CheckPowerOff()) return;
            var dd = Dev.D.doors.First(x => x.obj == door);
            var ds = Dev.Door(door);
            var g = View.Target(new AStep { kind = StepKind.DoorOpen, id = door });
            if (!ds.open)
            {
                if (!Rules.CanOpenDoor(Dev, dd, out var why)) { Refuse(why, g); return; }
                Push("הסרת " + dd.label);
                Sound.Play("panel_off"); Haptics.Medium();
                Run(View.PlayDoor(door, true), () => { ds.open = true; Rebuild(); Note("door_open"); });
            }
            else
            {
                if (dd.side != Side.Any && Rules.Facing(Dev) != dd.side) { Refuse("הפוך את המכשיר כדי לסגור את ה" + dd.label, g); return; }
                Push("החזרת " + dd.label);
                Sound.Play("panel_on"); Haptics.Medium();
                Run(View.PlayDoor(door, false), () => { ds.open = false; Rebuild(); App.I.Toast("ה" + dd.label + " במקום. עכשיו להבריג את הברגים", 2f); Note("door_close"); });
            }
        }

        // ------------------------------------------------------------ latches and covers
        public void ClickLatch(string slot)
        {
            if (Busy || !CheckPowerOff()) return;
            var s = Dev.D.Slot(slot); var st = Dev.S(slot);
            var g = View.latchTs.TryGetValue(slot, out var t) && t ? t.gameObject : null;
            if (!Rules.CanLatch(Dev, s, out var why)) { Refuse(why, g); return; }
            bool toOpen = st.latch;
            if (s.latch == "lever" && !toOpen && st.part == null) { /* closing an empty socket is fine */ }
            Push(toOpen ? "פתיחת " + s.latchLabel : "סגירת " + s.latchLabel);
            Sound.Play(s.latch == "lever" ? "lever" : s.latch == "tabs" ? "peel" : "clip"); Haptics.Light();
            Run(View.PlayLatch(slot, toOpen), () =>
            {
                st.latch = !toOpen;
                Rebuild();
                if (s.latch == "clips" && toOpen && st.part != null) App.I.Toast("התפסים פתוחים: המקל קפץ החוצה. לחץ עליו כדי להוציא", 2.2f);
                if (s.latch == "tabs") App.I.Toast("פסי הדבק נמשכו. אפשר להרים את הסוללה", 2.2f);
                Note("latch");
            });
        }

        public void ClickCover(string slot)
        {
            if (Busy || !CheckPowerOff()) return;
            var s = Dev.D.Slot(slot); var st = Dev.S(slot);
            var g = View.coverTs.TryGetValue(slot, out var t) && t ? t.gameObject : null;
            bool remove = st.coverOn;
            if (!Rules.CanCover(Dev, s, remove, out var why)) { Refuse(why, g); return; }
            Push(remove ? "הסרת " + s.cover : "החזרת " + s.cover);
            Sound.Play(remove ? "remove" : "install"); Haptics.Light();
            Run(remove ? View.PlayCover(slot, true) : null, () =>
            {
                st.coverOn = !remove;
                Rebuild();
                if (!remove) App.I.Toast("עכשיו להבריג את " + s.cover, 2f);
                Note("cover");
            });
        }

        // ------------------------------------------------------------ cables
        public void ClickCable(string id)
        {
            if (Busy) return;
            var c = Dev.D.Cable(id);
            var g = View.connTs.TryGetValue(id, out var t) && t ? t.gameObject : null;
            if (!CheckPowerOff()) return;
            if (Dev.Cabled(id))
            {
                var end = Dev.D.Slot(c.to == "case" ? c.from : c.to);
                if (!Rules.Accessible(Dev, end, out var why0)) { Refuse(why0, g); return; }
                if (Dev.D.cat == Cat.Phone && id is "batt" or "lcd" or "camflex" && Dev.Part("shield") != null) { Refuse("לוחית המגן מכסה את המחבר: מוציאים אותה קודם", g); return; }
                if (Dev.D.cat == Cat.Phone && id != "batt" && Dev.Cabled("batt") && Dev.Part("battery") != null)
                {
                    // pulling a live flex cable: the part behind it burns
                    var slot = c.from == "case" ? c.to : c.from; var part = Dev.Part(slot);
                    Push("ניתוק כבל");
                    Dev.cables.Remove(id); part.broken = true;
                    ShortCircuit("קצר חשמלי! ניתקת כבל כשהסוללה מחוברת והרכיב נשרף. תמיד לנתק קודם את מחבר הסוללה.", g);
                    Rebuild(); return;
                }
                Push("ניתוק " + c.label);
                Sound.Play("unplug"); Haptics.Light();
                Run(View.PlayCable(id, false), () => { Dev.cables.Remove(id); if (id == "batt") { Dev.battConnected = false; App.I.Toast("מחבר הסוללה נותק. עכשיו בטוח לעבוד", 2f); } Rebuild(); Note("unplug"); });
            }
            else
            {
                if (!Rules.CanConnect(Dev, c, out var why)) { Refuse(why, g); return; }
                Push("חיבור " + c.label);
                Sound.Play("plug"); Haptics.Light();
                Run(View.PlayCable(id, true), () => { Dev.cables.Add(id); if (id == "batt") Dev.battConnected = true; Rebuild(); Note("plug"); });
            }
        }

        void ShortCircuit(string msg, GameObject at)
        {
            Sound.Play("zap"); Haptics.Heavy(); App.I.Toast(msg, 5);
            if (at) DeviceView.Sparks(at.transform.position);
            if (!C.Free) { C.S.money = Mathf.Max(0, C.S.money - 150); C.S.todayExpense += 150; App.I.Toast("קנס: ₪150 על החלק שנשרף", 4); }
            C.S.AddStat("shorts");
            Forget(); Note("short");
        }

        // ------------------------------------------------------------ parts
        public void ClickPart(string slot)
        {
            if (Busy) return;
            var s = Dev.D.Slot(slot); var st = Dev.S(slot);
            var g = View.parts.TryGetValue(slot, out var go) ? go : null;
            if (!CheckPowerOff()) return;
            if (s.hinge)
            {
                // hinged screen: click opens it once the glue is soft, and closes (and re-glues) it again
                if (!st.opened && !st.fastened) { Push("פתיחת " + s.label); st.opened = true; Sound.Play("panel_off"); Rebuild(); Note("hinge_open"); return; }
                if (st.opened && Dev.Cabled("lcd"))
                {
                    var open = Rules.NotClosedInside(Dev);
                    if (open != null) { Refuse("לפני שסוגרים את המסך: " + open, g); return; }
                    Push("סגירת " + s.label); st.opened = false; st.fastened = true; Sound.Play("panel_on"); Haptics.Medium(); Rebuild(); App.I.Toast("המסך נסגר והודבק", 1.6f); Note("hinge_close"); return;
                }
            }
            if (s.latch == "clips" && st.latch && st.part != null && false) { }
            if (!Rules.CanRemove(Dev, s, out var why))
            {
                // unseated RAM: a click on the stick pushes it back in and the clips snap
                if (s.latch == "clips" && false) { }
                Refuse(why, g); PointAtBlocker(s); return;
            }
            Push("הוצאת " + s.label);
            bool live = Rules.Live(Dev, s);
            Sound.Play(s.type is "ram" or "laptop_ram" or "m2" ? "slide_out" : s.type is "gpu" or "mb" or "psu" ? "remove_heavy" : "remove"); Haptics.Medium();
            Run(View.PlayRemove(g, s), () =>
            {
                var p = Rules.Remove(Dev, s, out var shortMsg);
                C.Stow(p, Dev);
                if (shortMsg != null) ShortCircuit(shortMsg, g);
                Rebuild(); C.S.AddStat("removed"); Note("remove");
            });
        }

        /// After a refused removal the thing in the way glows for a moment.
        void PointAtBlocker(SlotDef s)
        {
            var a = Assistant.RemoveSteps(Dev, s);
            var g = View.Target(a);
            if (g) App.I.Hud.Flash(g);
        }

        public void Reseat(string slot)
        {
            if (Busy || !CheckPowerOff()) return;
            var s = Dev.D.Slot(slot); var st = Dev.S(slot);
            if (st.part == null || s.latch != "clips" || st.latch) return;
            Push("נעילת " + s.label);
            Sound.Play("clip"); Haptics.Light();
            st.latch = true; Rebuild(); Note("latch");
        }

        public void Install(string slot, PartInst p)
        {
            if (Busy || !CheckPowerOff()) return;
            var s = Dev.D.Slot(slot);
            if (!Rules.CanInstall(Dev, s, p, out var why)) { Refuse(why, View.Ghost(slot)); return; }
            Push("התקנת " + s.label);
            C.S.inventory.Remove(p);
            p.job = null;
            bool pasteDot = s.paste && Dev.Paste(s.id) == 5;
            IEnumerator Go()
            {
                if (pasteDot) StartCoroutine(View.PlayPasteSpread(s.id));
                Rules.Install(Dev, s, p);
                if (pasteDot) Dev.SetPaste(s.id, 1);
                holding = null; View.GhostPart = null;
                View.Rebuild();
                Sound.Play(s.type switch { "ram" or "laptop_ram" => "ram_click", "cpu" => "cpu_seat", "gpu" => "slot_in", "m2" => "slide_in", "mb" or "psu" => "install_heavy", _ => "install" }); Haptics.Medium();
                yield return View.PlayInstall(slot);
            }
            Run(Go(), () =>
            {
                if (holding == p) { Rules.Install(Dev, s, p); holding = null; View.GhostPart = null; Rebuild(); }
                string next = s.latch == "lever" ? "עכשיו לסגור את ידית התושבת" : s.screws > 0 ? $"במקום. עכשיו להבריג {s.screws} ברגים" : s.fasten == "solder" ? "עכשיו צריך להלחים את השקע (מלחם, החזק על השקע)" : s.cables.Length > 0 ? "במקום. לא לשכוח לחבר את הכבל" : null;
                if (next != null) App.I.Toast(next, 2f);
                C.S.AddStat("installed"); Note("install");
            });
        }

        /// Takes a part in hand: valid slots glow green, refused ones red.
        public void Hold(PartInst p)
        {
            holding = p;
            if (View) View.ShowGhosts(p);
            if (p != null && View && View.GhostCount == 0)
            {
                string reason = View.FirstRefusal;
                if (reason == null && !Dev.D.slots.Any(s => s.type == p.D.type)) reason = "אין לחלק הזה מקום במכשיר הזה";
                else if (reason == null) reason = Dev.D.slots.Where(s => s.type == p.D.type).All(s => Dev.Part(s.id) != null) ? "המקום תפוס: קודם מוציאים את החלק שבו" : "אי אפשר להתקין כרגע";
                App.I.Toast(reason, 3f); Sound.Play("deny");
            }
            else if (p != null) Sound.Play("pick");
            Changed?.Invoke();
        }

        public void Flip()
        {
            if (!View || !Dev.D.flips || Busy) return;
            if (!CheckPowerOff()) return;
            if (Dev.D.cat == Cat.Phone && Dev.S("screen").opened) { Refuse("סגור קודם את המסך הפתוח"); return; }
            View.Flip(!Dev.flipped); Sound.Play("flip"); Haptics.Medium();
            Forget(); Note("flip");
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ tools
        public void PasteClick(string slot)
        {
            if (Busy) return;
            var s = Dev.D.Slot(slot);
            if (Dev.Part(slot) != null) { Refuse("קודם מוציאים את ה" + s.label); return; }
            int ps = Dev.Paste(slot);
            if (tool == Tool.Cleaner)
            {
                if (ps == 0) { App.I.Toast("כבר נקי"); return; }
                Push("ניקוי משחה");
                Dev.SetPaste(slot, 0); Sound.Play("wipe"); Haptics.Light(); App.I.Toast("המשחה הישנה נוקתה", 1.6f); Note("paste_clean");
            }
            else if (tool == Tool.Paste)
            {
                if (!C.Free && C.S.pasteUses <= 0) { Refuse("נגמרה המשחה התרמית. קנה בחנות (קירור)"); return; }
                if (ps is 1 or 5) { App.I.Toast("כבר יש משחה טרייה"); return; }
                Push("מריחת משחה");
                if (!C.Free) C.S.pasteUses--;
                Dev.SetPaste(slot, ps == 0 ? 5 : 3); Sound.Play("paste"); Haptics.Light();
                App.I.Toast(ps == 0 ? "טיפת משחה במרכז. היא תתפזר כשהקירור יילחץ עליה" : "מרחת משחה על משחה ישנה! צריך לנקות קודם", 2.4f); Note("paste_apply");
            }
            Rebuild();
        }

        public void Measure(Pick p)
        {
            if (!C.Has("meter")) { Refuse("צריך מולטימטר (שדרוגים)"); return; }
            if (p.kind == PickKind.Cable)
            {
                var c = Dev.D.Cable(p.id);
                App.I.Toast(Dev.Cabled(p.id) ? $"{c.label}: רציפות תקינה" : $"{c.label}: מנותק!", 3); Sound.Play("meter");
                if (!Dev.Cabled(p.id)) See("cable:" + p.id);
                return;
            }
            if (p.kind != PickKind.Part)
            {
                // the USB tester reads the charging current of a closed phone or controller
                if (Dev.D.cat is Cat.Phone or Cat.Controller && C.Has("usbtest")) { UsbTest(); return; }
                App.I.Toast(Dev.D.cat is Cat.Phone or Cat.Controller ? "בודק USB (בשדרוגים) מודד את הטעינה בלי לפתוח. בלעדיו: פתח את המכשיר וכוון את המולטימטר לרכיב" : "כוון את המולטימטר לרכיב: ספק, סוללה, מאוורר או שקע"); return;
            }
            var part = Dev.Part(p.id); var t = part.D.type;
            string msg;
            switch (t)
            {
                case "psu": case "console_psu": msg = part.broken ? "ספק כוח: אין מתח בקו 12V. תקול!" : "ספק כוח: כל המתחים תקינים"; break;
                case "laptop_battery": case "phone_battery": case "pad_battery": msg = part.broken ? "סוללה: מתח נמוך, קיבולת 31%. תקולה" : "סוללה: מתח תקין, קיבולת 96%"; break;
                case "fan": case "console_fan": case "laptop_fan": msg = part.broken ? "מנוע המאוורר: אין רציפות. תקול" : "מנוע המאוורר: תקין"; break;
                case "cooler": msg = part.broken ? "מאוורר הקירור: אין רציפות. תקול" : "מאוורר הקירור: תקין"; break;
                case "hdmi_port": case "phone_port": case "laptop_dc": msg = part.broken ? "השקע: אין רציפות בפינים. תקול" : "השקע: רציפות תקינה"; break;
                case "stick_module": msg = part.broken ? "פוטנציומטר: 1.2 קילו-אוהם במנוחה, ולא 5 כמו שצריך. יש סחיפה!" : "פוטנציומטר: 5 קילו-אוהם במנוחה. תקין"; break;
                case "laptop_keyboard": msg = part.broken ? "פס המקלדת: קצר בקווים 3-7. תקולה" : "פס המקלדת: תקין"; break;
                case "phone_speaker": case "phone_vib": msg = part.broken ? "הסליל: נתק, אין התנגדות. תקול" : "הסליל: 8 אוהם. תקין"; break;
                case "mb": msg = part.broken ? "לוח האם: קצר בין 12V לאדמה ליד המייצבים. תקול" : "לוח האם: אין קצרים במתחים הראשיים"; break;
                default: msg = "את הרכיב הזה בודקים במסך הבדיקות או בכרטיס POST"; break;
            }
            if (part.broken && !msg.StartsWith("את הרכיב")) See(p.id);
            Sound.Play("meter"); Haptics.Light(); App.I.Toast(msg, 4);
            C.S.AddStat("measured"); Note("measure");
        }

        void UsbTest()
        {
            var port = Dev.Part("port"); var bat = Dev.Part("battery");
            bool flex = Dev.D.Cable("portflex") != null && !Dev.Cabled("portflex");
            bool batCable = Dev.D.Cable("batt") != null && !Dev.Cabled("batt");
            string msg;
            if (port != null && port.broken) { msg = "בודק USB: 0.00 אמפר, המגעים בשקע לא יציבים. שקע הטעינה תקול"; See("port"); }
            else if (flex) { msg = "בודק USB: 0.00 אמפר, אבל השקע עצמו תקין. הכבל הגמיש של השקע מנותק בפנים"; See("cable:portflex"); }
            else if (batCable) { msg = "בודק USB: המכשיר מושך 0.4 אמפר וכבה בלי כבל. מחבר הסוללה מנותק בפנים"; See("cable:batt"); }
            else if (bat != null && bat.broken) { msg = "בודק USB: הטעינה מתחילה ב-2 אמפר ונעצרת אחרי שניות. הסוללה תקולה"; See("battery"); }
            else msg = "בודק USB: טעינה של 2.1 אמפר, 5 וולט. הטעינה תקינה";
            Sound.Play("meter"); Haptics.Light(); App.I.Toast(msg, 4.5f);
            C.S.AddStat("measured"); Note("measure");
        }

        /// The digital microscope: a close look at a part shows burns, swollen capacitors, corrosion and cracked solder.
        public void Scope(Pick p)
        {
            if (!C.Has("magnifier")) { Refuse("צריך מיקרוסקופ דיגיטלי (שדרוגים)"); return; }
            if (p.kind != PickKind.Part) { App.I.Toast("כוון את המיקרוסקופ לרכיב בתוך המכשיר"); return; }
            var part = Dev.Part(p.id); if (part == null) return;
            var s = Dev.D.Slot(p.id);
            string what = part.D.type switch
            {
                "mb" => "קבלים נפוחים ליד תושבת המעבד",
                "gpu" => "סימני שריפה על מייצבי המתח של הכרטיס",
                "psu" or "console_psu" => "קבל שהתפוצץ בתוך הספק",
                "cpu" => "כתם שרוף במרכז המעבד",
                "ram" or "laptop_ram" => "מגעי זהב שחוקים ושבב סדוק",
                "ssd" or "m2" or "hdd" or "laptop_ssd" or "console_ssd" => "בקר שרוף על לוח הכונן",
                "hdmi_port" or "phone_port" or "laptop_dc" => "פינים עקומים והלחמות סדוקות בשקע",
                "stick_module" => "מסילת פחם שחוקה בפוטנציומטר",
                "phone_screen" or "laptop_screen" => "קרע בכבל הגמיש של המסך",
                "phone_camera" => "עדשה סדוקה וחיישן עם כתם",
                "laptop_keyboard" => "קורוזיה ירוקה מנוזל על פס המקלדת",
                "laptop_wifi" => "אנטנה שנתלשה מהמחבר שלה",
                "console_drive" => "עדשת לייזר שרוטה",
                _ => part.D.type.Contains("battery") ? "סוללה נפוחה" : part.D.type.Contains("fan") || part.D.type == "cooler" ? "מיסב שחוק וציר עקום" : "נזק נראה לעין"
            };
            if (part.broken) { App.I.Toast($"מיקרוסקופ: {what}. ה{s.label} תקול!", 4.5f); See(p.id); }
            else App.I.Toast($"מיקרוסקופ: ה{s.label} נראה תקין, בלי שריפות ובלי קורוזיה", 3);
            Sound.Play("meter"); Haptics.Light(); C.S.AddStat("measured"); Note("measure");
        }

        /// Marks a fault as found. Keys are slot ids (broken parts) or the fault itself ("cable:atx", "seat:ram_0").
        public void See(string key)
        {
            var j = JobNow; if (j == null || j.seen.Contains(key)) return;
            bool relevant = j.faults.Any(f => f == key || f == "broken:" + key || f.StartsWith(key + ":") || f == key);
            j.seen.Add(key);
            if (relevant) { Sound.Play("found"); App.I.Toast("נמצאה התקלה! היא נוספה לכרטיס העבודה", 2.4f); C.S.AddStat("diagnosed"); Note("diagnose"); }
            Changed?.Invoke();
        }

        /// Loose cables and unseated parts are found by looking: the moment the device is open and the player points at them.
        public void Inspect(Pick p)
        {
            var j = JobNow; if (j == null || p == null) return;
            if (p.kind == PickKind.Cable && !Dev.Cabled(p.id) && j.faults.Contains("cable:" + p.id)) See("cable:" + p.id);
            if (p.kind is PickKind.Part or PickKind.Latch && j.faults.Contains("seat:" + p.id)) See("seat:" + p.id);
        }

        float puffT;
        /// Continuous tools; returns true while something is happening (for sound and particles).
        public bool HoldTool(Pick p, float dt, Vector3 at = default)
        {
            if (!View || p == null || p.view != View || Busy) return false;
            switch (tool)
            {
                case Tool.Air:
                {
                    if (!Rules.DoorsOpen(Dev, Side.Any) && Dev.D.cat != Cat.Phone) { App.I.ToastOnce("קודם פותחים את המכשיר כדי לנקות בפנים"); return false; }
                    if (Dev.dust <= 0) return false;
                    float rate = C.Has("air") ? .45f : .11f;
                    Dev.dust = Mathf.Max(0, Dev.dust - rate * dt);
                    View.UpdateDust();
                    puffT -= dt;
                    if (puffT <= 0) { puffT = .07f; DeviceView.Puff(at == default ? View.Center : at, (Camera.main.transform.position - View.Center).normalized + Vector3.up * .6f, C.Has("air") ? 5 : 2); }
                    if (Dev.dust <= 0) { App.I.Toast("נקי מאבק!"); Sound.Play("done"); Forget(); Note("dust"); Changed?.Invoke(); }
                    return true;
                }
                case Tool.Heat:
                {
                    if (p.kind != PickKind.Part) return false;
                    var s = Dev.D.Slot(p.id); var st = Dev.S(p.id);
                    if (s.fasten != "heat") { App.I.ToastOnce("אין כאן דבק לחמם"); return false; }
                    if (!st.fastened) return false;
                    st.work += dt / 2.2f;
                    if (st.work >= 1) { st.fastened = false; st.work = 0; Sound.Play("done"); Haptics.Medium(); App.I.Toast(s.hinge ? "הדבק התרכך. לחץ על המסך כדי לפתוח אותו" : "הדבק התרכך. אפשר להוציא", 2.4f); Forget(); Rebuild(); Note("heat"); }
                    return true;
                }
                case Tool.Solder:
                {
                    if (p.kind != PickKind.Part) return false;
                    var s = Dev.D.Slot(p.id); var st = Dev.S(p.id);
                    if (s.fasten != "solder") { App.I.ToastOnce("אין כאן מה להלחים"); return false; }
                    st.work += dt / (C.Has("solder") ? 1.4f : 3.2f);
                    puffT -= dt;
                    if (puffT <= 0) { puffT = .12f; DeviceView.Smoke(at == default ? View.parts[p.id].transform.position : at); }
                    if (st.work >= 1)
                    {
                        st.work = 0; st.fastened = !st.fastened; Sound.Play("done"); Haptics.Medium();
                        App.I.Toast(st.fastened ? "השקע הולחם למקומו" : "ההלחמה שוחררה. אפשר להוציא את השקע", 2.4f);
                        Forget(); Rebuild(); Note("solder");
                    }
                    return true;
                }
            }
            return false;
        }

        public float WorkOf(Pick p) => p != null && p.kind == PickKind.Part && View && p.view == View ? Dev.S(p.id).work : 0;

        // ------------------------------------------------------------ power
        public void TogglePower()
        {
            if (!View || Busy) return;
            if (View.Powered) { View.SetPower(false); View.Load = 0; stressT = -1; Sound.Play("power_off"); Haptics.Light(); Changed?.Invoke(); return; }
            var r = Rules.Boot(Dev);
            lastBoot = r; poweredOnce = true;
            View.SetPower(r.powers);
            View.Load = .15f;
            Haptics.Medium();
            if (r.powers) Sound.Play(r.beeps > 0 ? "beep3" : "boot");
            else Sound.Play("click_dead");
            if (r.beeps > 0) StartCoroutine(Beeps(r.beeps));
            // what the player learns from this boot
            if (r.faultySlot != null)
            {
                bool obvious = !r.powers || Dev.D.cat != Cat.Desktop || r.beeps > 0 || C.Has("post");
                if (obvious) See(r.faultySlot);
            }
            if (Dev.D.cat == Cat.Desktop && r.powers && Rules.DoorsOpen(Dev, Side.Any))
                foreach (var f in new[] { "fan_f0", "fan_f1", "fan_r", "cooler" }) if (Dev.Part(f)?.broken == true) See(f);
            if (Dev.D.cat == Cat.Console && r.powers && Dev.Part("fan")?.broken == true && Rules.DoorsOpen(Dev, Side.Any)) See("fan");
            App.I.Toast(r.message, 4);
            if (r.warning != null) App.I.Toast(r.warning, 4);
            Forget(); Note("power");
            Changed?.Invoke();
        }

        IEnumerator Beeps(int n)
        {
            for (int i = 0; i < n; i++) { yield return new WaitForSeconds(.55f); Sound.Play("beep"); }
        }

        void Update()
        {
            if (View && View.Powered && stressT >= 0)
            {
                stressT += Time.deltaTime;
                View.Load = 1;
            }
            var j = JobNow;
            if (j != null && App.I.InGame && UIRoot.I.stack.Count == 0) j.seconds += Time.deltaTime;
        }
    }

    /// Short vibrations on phones for the key actions. Silent on PC.
    public static class Haptics
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        static AndroidJavaObject vib; static AndroidJavaClass effect; static bool tried;
        static void Buzz(long ms, int amp)
        {
            if (App.I == null || !App.I.Settings.haptics) return;
            try
            {
                if (!tried)
                {
                    tried = true;
                    using var unity = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                    var act = unity.GetStatic<AndroidJavaObject>("currentActivity");
                    vib = act.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    effect = new AndroidJavaClass("android.os.VibrationEffect");
                }
                if (vib == null) return;
                using var e = effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amp);
                vib.Call("vibrate", e);
            }
            catch (Exception) { vib = null; }
        }
#else
        static void Buzz(long ms, int amp) { Count++; }
#endif
        public static int Count;
        public static void Light() => Buzz(12, 60);
        public static void Medium() => Buzz(22, 120);
        public static void Heavy() => Buzz(60, 255);
    }
}
