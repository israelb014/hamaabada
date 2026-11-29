using System.Collections;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    public enum Tool { Hand, Air, Paste, Cleaner, Heat, Solder, Meter, Thermal }

    /// Owns the device views on the benches and performs every hands-on action (remove, install, screws, cables,
    /// paste, cleaning, heating, soldering, measuring, power). UI and input call into it.
    public class Workshop : MonoBehaviour
    {
        public static Workshop I;
        public DeviceView[] views = new DeviceView[2];
        public Transform[] anchors = new Transform[2];
        public int bench;
        public Tool tool = Tool.Hand;
        public PartInst holding;           // part chosen in the inventory for installing
        public BootResult lastBoot;
        public bool poweredOnce;
        public float stressT = -1;          // >= 0 while a stress test runs
        public event System.Action Changed;
        Career C => App.I.Career;

        void Awake() { I = this; }

        public DeviceView View => views[bench];
        public DeviceState Dev => View ? View.State : null;
        public Job JobNow => C?.JobOf(Dev);

        public void Init()
        {
            anchors[0] = GameObject.Find("Lab/Bench1/DeviceAnchor")?.transform;
            anchors[1] = GameObject.Find("Lab/Upgrades/UPG_bench2/DeviceAnchor")?.transform;
        }

        /// Matches the views to the save's benches.
        public void Sync()
        {
            for (int i = 0; i < 2; i++)
            {
                var uid = C?.S.bench[i];
                var d = string.IsNullOrEmpty(uid) ? null : C.Device(uid);
                if (views[i] && (d == null || views[i].State != d)) { Destroy(views[i].gameObject); views[i] = null; }
                if (d != null && !views[i] && anchors[i]) views[i] = DeviceView.Create(d, anchors[i]);
            }
            Changed?.Invoke();
        }

        public void Clear() { for (int i = 0; i < 2; i++) if (views[i]) { Destroy(views[i].gameObject); views[i] = null; } }

        public void FocusBench(int i, bool snap = false)
        {
            bench = i;
            var v = views[i];
            var c = v ? v.Center : (anchors[i] ? anchors[i].position + Vector3.up * .2f : Vector3.up);
            float d = v ? v.State.D.camDist : .8f;
            if (snap) { CameraRig.I.yaw = -12; CameraRig.I.pitch = 20; }
            CameraRig.I.Focus(c, d, snap);
            poweredOnce = false; lastBoot = null;
            Changed?.Invoke();
        }

        public void Refocus() { if (View) CameraRig.I.target = View.Center; }

        void Rebuild() { if (View) { View.Rebuild(); if (holding != null) View.ShowGhosts(holding); } Changed?.Invoke(); }

        bool CheckPowerOff()
        {
            if (View && View.Powered) { App.I.Toast("קודם מכבים את המכשיר"); return false; }
            return true;
        }

        // ------------------------------------------------------------ hand actions
        public void ClickPart(string slot)
        {
            var s = Dev.D.Slot(slot); var st = Dev.S(slot);
            if (!CheckPowerOff()) return;
            if (s.hinge && !st.opened && !st.fastened)
            {
                st.opened = true; Sound.Play("click"); Rebuild(); return;
            }
            if (!Rules.CanRemove(Dev, s, out var why)) { App.I.Toast(why); Sound.Play("deny"); return; }
            var g = View.parts.TryGetValue(slot, out var go) ? go : null;
            var p = Rules.Remove(Dev, s, out var shortMsg);
            C.Stow(p, Dev);
            if (shortMsg != null)
            {
                Sound.Play("zap"); App.I.Toast(shortMsg, 5);
                if (!C.Free) { C.S.money -= 150; C.S.todayExpense += 150; App.I.Toast("קנס: ₪150 על החלק שנשרף", 4); }
            }
            else Sound.Play(s.type is "ram" or "laptop_ram" or "m2" ? "click" : "remove");
            if (g) { var dir = (CameraRig.I.transform.position - g.transform.position).normalized; StartCoroutine(View.FlyOut(Instantiate(g, g.transform.position, g.transform.rotation), dir)); }
            Rebuild(); C.Notify();
        }

        public void Install(string slot, PartInst p)
        {
            if (!CheckPowerOff()) return;
            var s = Dev.D.Slot(slot);
            if (!Rules.CanInstall(Dev, s, p, out var why)) { App.I.Toast(why); Sound.Play("deny"); return; }
            if (C.S.inventory.Contains(p)) C.S.inventory.Remove(p);
            else if (C.Free) { }
            if (p.job != null && p.job != Dev.owner) { }
            p.job = null;
            Rules.Install(Dev, s, p);
            Sound.Play("install");
            if (s.fasten == "solder") App.I.Toast("עכשיו צריך להלחים את השקע (מלחם, החזק על השקע)");
            holding = null; View.ClearGhosts();
            Rebuild(); C.Notify();
        }

        public void Hold(PartInst p)
        {
            holding = p;
            if (View) View.ShowGhosts(p);
            if (p != null && View && View.GhostCount == 0)
            {
                var reason = Dev.D.slots.Where(s => Catalog.Fits(p.D, s, Dev.D)).Select(s => { Rules.CanInstall(Dev, s, p, out var w); return w; }).FirstOrDefault(w => w != null);
                App.I.Toast(reason ?? "אין לחלק הזה מקום במכשיר הזה");
            }
            Changed?.Invoke();
        }

        public void ClickScrew(string door, int i)
        {
            var ds = Dev.Door(door);
            if (ds.open) return;
            ds.screwsOut[i] = !ds.screwsOut[i];
            Sound.Play("screw");
            View.UpdateScrews(); Changed?.Invoke();
            if (ds.screwsOut.All(x => x)) App.I.Toast("כל הברגים שוחררו. לחץ על המכסה כדי להסיר אותו");
        }

        public void ClickDoor(string door)
        {
            var dd = Dev.D.doors.First(x => x.obj == door);
            var ds = Dev.Door(door);
            if (!ds.open)
            {
                if (!Rules.CanOpenDoor(Dev, dd, out var why)) { App.I.Toast(why); Sound.Play("deny"); return; }
                ds.open = true; Sound.Play("panel");
            }
            Rebuild();
        }

        /// Puts a removed door back (from the job card button, since an open door has no object to click).
        public void CloseDoors()
        {
            if (Dev == null) return;
            bool any = false;
            foreach (var dd in Dev.D.doors)
            {
                var ds = Dev.Door(dd.obj);
                if (!ds.open) continue;
                if (dd.side != Side.Any && Rules.Facing(Dev) != dd.side) { App.I.Toast("הפוך את המכשיר כדי לסגור את ה" + dd.label); continue; }
                ds.open = false; any = true;
            }
            if (any) { Sound.Play("panel"); App.I.Toast("המכסה הוחזר. עכשיו להבריג את הברגים"); }
            Rebuild();
        }

        public void ClickCable(string id)
        {
            var c = Dev.D.cables.First(x => x.id == id);
            if (Dev.cables.Contains(id)) { if (!CheckPowerOff()) return; Dev.cables.Remove(id); Sound.Play("click"); }
            else
            {
                if (!Rules.CanConnect(Dev, c, out var why)) { App.I.Toast(why); return; }
                Dev.cables.Add(id); Sound.Play("click");
            }
            Rebuild();
        }

        public void ClickBattery()
        {
            if (!CheckPowerOff()) return;
            Dev.battConnected = !Dev.battConnected;
            Sound.Play("click");
            App.I.Toast(Dev.battConnected ? "מחבר הסוללה חובר" : "מחבר הסוללה נותק. עכשיו בטוח לעבוד");
            Rebuild();
        }

        public void Flip()
        {
            if (!View || !Dev.D.flips) return;
            if (!CheckPowerOff()) return;
            if (Dev.D.cat == Cat.Phone && Dev.S("screen").opened) { App.I.Toast("סגור קודם את המסך הפתוח"); return; }
            View.Flip(!Dev.flipped); Sound.Play("panel");
            Changed?.Invoke();
        }

        // ------------------------------------------------------------ tools
        public void PasteClick(string slot)
        {
            var s = Dev.D.Slot(slot);
            if (Dev.Part(slot) != null) { App.I.Toast("קודם מוציאים את " + s.label); return; }
            int ps = Dev.Paste(slot);
            if (tool == Tool.Cleaner)
            {
                if (ps == 0) { App.I.Toast("כבר נקי"); return; }
                Dev.SetPaste(slot, 0); Sound.Play("wipe"); App.I.Toast("המשחה הישנה נוקתה");
            }
            else if (tool == Tool.Paste)
            {
                if (!C.Free && C.S.pasteUses <= 0) { App.I.Toast("נגמרה המשחה התרמית. קנה בחנות (קירור)"); return; }
                if (ps == 1) { App.I.Toast("כבר יש משחה טרייה"); return; }
                if (!C.Free) C.S.pasteUses--;
                Dev.SetPaste(slot, ps == 0 ? 1 : 3); Sound.Play("paste");
                App.I.Toast(ps == 0 ? "נמרחה שכבה דקה של משחה תרמית" : "מרחת משחה על משחה ישנה! צריך לנקות קודם");
            }
            Rebuild();
        }

        public void Measure(Pick p)
        {
            if (!C.Has("meter")) { App.I.Toast("צריך מולטימטר (שדרוגים)"); return; }
            if (p.kind != PickKind.Part) { App.I.Toast("כוון את המולטימטר לרכיב: ספק, סוללה, מאוורר או שקע"); return; }
            var part = Dev.Part(p.id); var t = part.D.type;
            string msg;
            switch (t)
            {
                case "psu": msg = part.broken ? "ספק כוח: 0.0V בפסי 12V - תקול!" : "ספק כוח: 12.1V / 5.0V / 3.3V - תקין"; break;
                case "laptop_battery": case "phone_battery": msg = part.broken ? "סוללה: 2.9V, קיבולת 31% - תקולה" : "סוללה: 3.9V, קיבולת 96% - תקינה"; break;
                case "fan": case "console_fan": case "laptop_fan": msg = part.broken ? "מנוע המאוורר: אין רציפות - תקול" : "מנוע המאוורר: תקין"; break;
                case "hdmi_port": case "phone_port": msg = part.broken ? "השקע: אין רציפות בפינים - תקול" : "השקע: רציפות תקינה"; break;
                case "stick_module": msg = part.broken ? "פוטנציומטר: 1.2kΩ במנוחה במקום 5kΩ - סחיפה!" : "פוטנציומטר: 5.0kΩ במנוחה - תקין"; break;
                case "laptop_keyboard": msg = part.broken ? "פס המקלדת: קצר בקווים 3-7 - תקולה" : "פס המקלדת: תקין"; break;
                default: msg = "את הרכיב הזה בודקים במסך הבדיקות או בכרטיס POST"; break;
            }
            if (part.broken) See(p.id);
            Sound.Play("beep"); App.I.Toast(msg, 4);
        }

        public void See(string slot) { var j = JobNow; if (j != null && !j.seen.Contains(slot)) { j.seen.Add(slot); Changed?.Invoke(); } }

        /// Continuous tools; returns true while something is happening (for sound and particles).
        public bool HoldTool(Pick p, float dt)
        {
            if (!View || p == null || p.view != View) return false;
            switch (tool)
            {
                case Tool.Air:
                {
                    if (!Rules.DoorsOpen(Dev, Side.Any) && Dev.D.cat != Cat.Phone) { App.I.ToastOnce("קודם פותחים את המכשיר כדי לנקות בפנים"); return false; }
                    if (Dev.dust <= 0) return false;
                    float rate = C.Has("air") ? .45f : .11f;
                    Dev.dust = Mathf.Max(0, Dev.dust - rate * dt);
                    View.UpdateDust();
                    if (Dev.dust <= 0) { App.I.Toast("נקי מאבק!"); Changed?.Invoke(); }
                    return true;
                }
                case Tool.Heat:
                {
                    if (p.kind != PickKind.Part) return false;
                    var s = Dev.D.Slot(p.id); var st = Dev.S(p.id);
                    if (s.fasten != "heat") { App.I.ToastOnce("אין כאן דבק לחמם"); return false; }
                    if (!st.fastened) return false;
                    st.work += dt / 2.2f;
                    if (st.work >= 1) { st.fastened = false; st.work = 0; Sound.Play("click"); App.I.Toast(s.hinge ? "הדבק התרכך. לחץ על המסך כדי לפתוח אותו" : "הדבק התרכך. אפשר להוציא"); Rebuild(); }
                    return true;
                }
                case Tool.Solder:
                {
                    if (p.kind != PickKind.Part) return false;
                    var s = Dev.D.Slot(p.id); var st = Dev.S(p.id);
                    if (s.fasten != "solder") { App.I.ToastOnce("אין כאן מה להלחים"); return false; }
                    st.work += dt / (C.Has("solder") ? 1.4f : 3.2f);
                    if (st.work >= 1)
                    {
                        st.work = 0; st.fastened = !st.fastened; Sound.Play("click");
                        App.I.Toast(st.fastened ? "השקע הולחם למקומו" : "ההלחמה שוחררה. אפשר להוציא את השקע");
                        Rebuild();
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
            if (!View) return;
            if (View.Powered) { View.SetPower(false); View.Load = 0; stressT = -1; Sound.Play("click"); Changed?.Invoke(); return; }
            if (Dev.D.cat == Cat.Phone && Rules.Facing(Dev) == Side.Back) { }
            var r = Rules.Boot(Dev);
            lastBoot = r; poweredOnce = true;
            View.SetPower(r.powers);
            View.Load = .15f;
            if (r.powers) Sound.Play(r.beeps > 0 ? "beep3" : "boot");
            else Sound.Play("click");
            if (r.beeps > 0) StartCoroutine(Beeps(r.beeps));
            // what the player learns from this boot
            if (r.faultySlot != null)
            {
                bool obvious = !r.powers || Dev.D.cat != Cat.Desktop || r.beeps > 0 || C.Has("post");
                if (obvious) See(r.faultySlot);
            }
            if (Dev.D.cat == Cat.Desktop) foreach (var f in new[] { "fan_f0", "fan_f1", "fan_r" }) if (r.powers && Dev.Part(f)?.broken == true) See(f);
            if (Dev.D.cat == Cat.Console && r.powers && Dev.Part("fan")?.broken == true) See("fan");
            App.I.Toast(r.message, 4);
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
        }
    }
}
