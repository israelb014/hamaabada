using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    public class BootResult
    {
        public bool powers, post, display, boots;
        public string code = "--", message, detail, warning;
        public int beeps;
        public string faultySlot;   // what the POST code points at (for the hint and the POST card)
    }

    /// The repair rules: what can be removed or installed, how a device boots, how hot it runs and whether a job is done.
    public static class Rules
    {
        // ------------------------------------------------------------ state setup
        /// Sizes the screw arrays of a slot from its definition. A slot that holds a part starts fully fastened.
        public static void InitSlot(DeviceState d, SlotState st)
        {
            var s = d.D.Slot(st.slot); if (s == null) return;
            if (st.screws == null || st.screws.Length != s.screws) { st.screws = new bool[s.screws]; for (int i = 0; i < s.screws; i++) st.screws[i] = st.part != null; }
            if (st.coverScrews == null || st.coverScrews.Length != s.coverScrews)
            {
                st.coverScrews = new bool[s.coverScrews];
                // PCIe covers are off when a card is in; the M.2 heatsink and shields are on
                st.coverOn = s.cover != null && (s.coverBack || st.part == null);
                for (int i = 0; i < s.coverScrews; i++) st.coverScrews[i] = st.coverOn;
            }
            if (s.cover == null) st.coverOn = false;
            if (s.latch == null) st.latch = true;
        }

        /// Brings a device from an older save up to the current model (screws, latches, split cables).
        public static void Migrate(DeviceState d)
        {
            // Unity's JSON turns a null part into an empty object: put the nulls back
            foreach (var x in d.slots) if (x.part != null && string.IsNullOrEmpty(x.part.def)) x.part = null;
            d.slots.RemoveAll(x => d.D.Slot(x.slot) == null);
            foreach (var s in d.D.slots) { var st = d.slots.FirstOrDefault(x => x.slot == s.id); if (st == null) { st = new SlotState { slot = s.id }; d.slots.Add(st); } InitSlot(d, st); }
            foreach (var door in d.D.doors)
            {
                var ds = d.Door(door.obj);
                if (ds == null) d.doors.Add(new DoorState { obj = door.obj, screwsOut = new bool[door.screws] });
                else if (ds.screwsOut.Length != door.screws) { bool any = ds.screwsOut.Any(x => x); ds.screwsOut = Enumerable.Repeat(any || ds.open, door.screws).ToArray(); }
            }
            if (d.owner == "") d.owner = null;
            foreach (var x in d.slots) if (x.part != null && x.part.job == "") x.part.job = null;
            if (d.version < 2)
            {
                // from 1.0.0: everything that is in the device was fastened and plugged in; phones gain the shield plate they lacked
                if (d.D.Slot("shield") != null && d.Part("shield") == null) { var sh = d.slots.First(x => x.slot == "shield"); sh.part = new PartInst { uid = "ps" + d.uid, def = "ph_shield", used = true }; InitSlot(d, sh); }
                foreach (var x in d.slots) { if (x.part != null) for (int i = 0; i < x.screws.Length; i++) x.screws[i] = true; x.latch = true; }
                bool sata = d.cables.Remove("sata");
                d.cables.RemoveAll(c => d.D.Cable(c) == null);
                foreach (var c in NeededCables(d)) if (!d.cables.Contains(c) && (c is "fp" or "batt" || c.StartsWith("fan") || (sata && c.StartsWith("sata")) || d.D.cat != Cat.Desktop)) d.cables.Add(c);
                if (!d.battConnected) d.cables.Remove("batt");
                d.version = 2;
            }
        }

        // ------------------------------------------------------------ access
        public static bool DoorsOpen(DeviceState d, Side side)
        {
            foreach (var door in d.D.doors)
            {
                if (door.side != Side.Any && side != Side.Any && door.side != side) continue;
                if (!(d.Door(door.obj)?.open ?? false)) return false;
            }
            return true;
        }

        public static Side Facing(DeviceState d) => d.D.cat switch
        {
            Cat.Laptop => d.flipped ? Side.Bottom : Side.Top,
            Cat.Phone => d.flipped ? Side.Back : Side.Front,
            _ => Side.Any
        };

        public static DoorDef DoorFor(DeviceState d, SlotDef s) => d.D.cat == Cat.Phone || s.side == Side.Top ? null : d.D.doors.FirstOrDefault(x => x.side == Side.Any || x.side == s.side);

        public static bool Accessible(DeviceState d, SlotDef s, out string why)
        {
            why = null;
            if (s.side != Side.Any && Facing(d) != s.side)
            {
                why = s.side switch { Side.Bottom => "צריך להפוך את המחשב הנייד (צד תחתון למעלה)", Side.Top => "צריך להפוך את המחשב הנייד (מקלדת למעלה)", Side.Back => "צריך להפוך את הטלפון (גב למעלה)", _ => "צריך להפוך את הטלפון (מסך למעלה)" };
                return false;
            }
            var door = DoorFor(d, s);
            if (door != null && !(d.Door(door.obj)?.open ?? false)) { why = "קודם צריך לפתוח את ה" + door.label; return false; }
            if (s.parent != null && d.Part(s.parent) == null) { why = "חסר " + d.D.Slot(s.parent).label; return false; }
            return true;
        }

        public static List<SlotDef> Blockers(DeviceState d, SlotDef s)
        {
            var list = new List<SlotDef>();
            foreach (var b in s.blockedBy)
            {
                var st = d.slots.FirstOrDefault(x => x.slot == b);
                if (st?.part == null) continue;
                var bd = d.D.Slot(b);
                if (bd.hinge && st.opened) continue;
                list.Add(bd);
            }
            return list;
        }

        public static List<CableDef> CableBlockers(DeviceState d, SlotDef s) =>
            s.cables.Where(c => d.cables.Contains(c)).Select(c => d.D.Cable(c)).Where(c => c != null).ToList();

        /// True when a battery is connected and the slot is live: pulling the part shorts it.
        public static bool Live(DeviceState d, SlotDef s) => s.electric && s.id != "battery" && (d.D.cat == Cat.Phone || d.D.cat == Cat.Laptop) && d.Part("battery") != null && d.Cabled("batt");

        // ------------------------------------------------------------ remove / install
        public static bool CanRemove(DeviceState d, SlotDef s, out string why)
        {
            var st = d.S(s.id);
            if (st.part == null) { why = "המקום ריק"; return false; }
            if (!Accessible(d, s, out why)) return false;
            var bl = Blockers(d, s);
            if (bl.Count > 0) { why = "כדי להוציא את ה" + s.label + " צריך להוציא קודם: " + string.Join(", ", bl.Select(b => b.label)); return false; }
            if (s.cover != null && s.coverBack && st.coverOn) { why = "קודם מסירים את " + s.cover; return false; }
            var cb = CableBlockers(d, s);
            if (cb.Count > 0) { why = "קודם צריך לנתק: " + string.Join(", ", cb.Select(c => c.label)); return false; }
            if (s.needsBatteryOut && d.Cabled("batt") && d.Part("battery") != null) { why = "בטיחות: קודם מנתקים את מחבר הסוללה (מהצד התחתון)"; return false; }
            if (st.ScrewsIn > 0) { why = $"ה{s.label} עדיין מוברג ב-{st.ScrewsIn} ברגים"; return false; }
            if (s.latch != null && st.latch) { why = s.latch switch { "lever" => "קודם פותחים את ידית התושבת", "clips" => "קודם פותחים את התפסים", _ => "קודם מושכים את פסי הדבק" }; return false; }
            if (st.fastened && s.fasten == "heat") { why = "הדבק מחזיק חזק. חמם קודם עם אקדח החום (החזק על החלק)"; return false; }
            if (st.fastened && s.fasten == "solder") { why = "השקע מולחם ללוח. השתמש במלחם (החזק על השקע) כדי לשחרר אותו"; return false; }
            why = null; return true;
        }

        /// Removes the part. Returns a short-circuit message when a live part comes out with the battery still connected.
        public static PartInst Remove(DeviceState d, SlotDef s, out string shortCircuit)
        {
            shortCircuit = null;
            var st = d.S(s.id);
            var p = st.part;
            if (Live(d, s))
            {
                p.broken = true;
                shortCircuit = "קצר חשמלי! הסוללה עדיין מחוברת והחלק נשרף. תמיד לנתק את מחבר הסוללה לפני שמוציאים רכיבים.";
            }
            st.part = null; st.opened = false; st.work = 0; st.fastened = true;
            for (int i = 0; i < st.screws.Length; i++) st.screws[i] = false;
            foreach (var c in s.cables) d.cables.Remove(c);
            if (IsStorage(s.type) && !d.AllParts().Any(x => IsStorage(x.D.type))) d.os = false;
            if (s.id == "battery") d.cables.Remove("batt");
            return p;
        }

        public static bool IsStorage(string type) => type is "ssd" or "hdd" or "m2";

        /// Type and compatibility only: would this part work in this slot of this device (ignores what is in the way right now).
        public static bool Compatible(DeviceState d, SlotDef s, PartDef def, out string why)
        {
            why = null;
            if (!Catalog.Fits(def, s, d.D)) { why = def.fits != null && def.type == s.type ? "החלק מיועד למכשיר אחר" : "החלק לא מתאים למקום הזה"; return false; }
            if (d.D.cat != Cat.Desktop) return true;
            var mb = d.Part("mb")?.D;
            switch (def.type)
            {
                case "cpu": if (mb != null && mb.socket != def.socket) { why = $"המעבד בתושבת {def.socket} ולוח האם בתושבת {mb.socket}"; return false; } break;
                case "ram": if (mb != null && mb.ramType != def.ramType) { why = $"לוח האם תומך ב-{mb.ramType} והזיכרון הוא {def.ramType}"; return false; } break;
                case "mb":
                {
                    var cpu = d.Part("cpu")?.D;
                    if (cpu != null && cpu.socket != def.socket) { why = $"המעבד שבמחשב בתושבת {cpu.socket} והלוח בתושבת {def.socket}"; return false; }
                    break;
                }
            }
            return true;
        }

        public static bool CanInstall(DeviceState d, SlotDef s, PartInst p, out string why)
        {
            var def = p.D;
            if (!Compatible(d, s, def, out why)) return false;
            if (d.Part(s.id) != null) { why = "המקום תפוס"; return false; }
            if (!Accessible(d, s, out why)) return false;
            if (s.id != "mb")
            {
                var bl = Blockers(d, s).Where(b => b.id != "mb").ToList();
                if (bl.Count > 0) { why = "צריך להוציא קודם: " + string.Join(", ", bl.Select(b => b.label)); return false; }
            }
            var st = d.S(s.id);
            if (s.cover != null && st.coverOn) { why = "קודם מסירים את " + s.cover; return false; }
            if (s.latch is "lever" or "clips" && st.latch) { why = s.latch == "lever" ? "קודם פותחים את ידית התושבת" : "קודם פותחים את תפסי החריץ"; return false; }
            if (s.needsBatteryOut && d.Cabled("batt") && d.Part("battery") != null) { why = "בטיחות: קודם מנתקים את מחבר הסוללה"; return false; }
            if (def.type == "cooler" && d.Part("cpu") == null) { why = "קודם מתקינים מעבד"; return false; }
            if (def.type == "cooler" && d.S("cpu").latch == false) { why = "קודם סוגרים את ידית התושבת על המעבד"; return false; }
            why = null; return true;
        }

        public static void Install(DeviceState d, SlotDef s, PartInst p)
        {
            var st = d.S(s.id);
            st.part = p; st.opened = false; st.work = 0;
            st.fastened = s.fasten != "solder";
            if (s.hinge) { st.opened = true; st.fastened = false; }   // a new screen goes in open: its cable is connected before it is pressed shut
            for (int i = 0; i < st.screws.Length; i++) st.screws[i] = false;
            if (s.latch == "clips" || s.latch == "tabs") st.latch = true;   // RAM clips snap shut; new adhesive tabs hold
            if (s.id == "cpu") d.SetPaste("cooler", 0);
            if (s.paste && d.Paste(s.id) == 5) d.SetPaste(s.id, 1);   // the fresh dot spreads under the cooler
        }

        // ------------------------------------------------------------ screws, latches, covers
        public static bool CanScrew(DeviceState d, SlotDef s, out string why)
        {
            if (!Accessible(d, s, out why)) return false;
            if (d.Part(s.id) == null) { why = "אין מה להבריג"; return false; }
            var bl = s.id == "mb" ? new List<SlotDef>() : Blockers(d, s).Where(b => b.id == "screen" || b.id == "shield").ToList();
            if (bl.Count > 0) { why = "צריך להוציא קודם: " + string.Join(", ", bl.Select(b => b.label)); return false; }
            if (s.cover != null && s.coverBack && d.S(s.id).coverOn) { why = "קודם מסירים את " + s.cover; return false; }
            return true;
        }

        public static bool CanLatch(DeviceState d, SlotDef s, out string why)
        {
            if (!Accessible(d, s, out why)) return false;
            var st = d.S(s.id);
            if (s.latch == "lever")
            {
                if (d.Part("cooler") != null) { why = "הקירור מסתיר את התושבת: מוציאים אותו קודם"; return false; }
            }
            if (s.latch == "tabs")
            {
                if (d.Part(s.id) == null) { why = "אין סוללה"; return false; }
                if (!st.latch) { why = "פסי הדבק כבר נמשכו"; return false; }
                if (d.Cabled("batt")) { why = "קודם מנתקים את מחבר הסוללה"; return false; }
                var bl = Blockers(d, s); if (bl.Count > 0) { why = "צריך לפתוח קודם: " + string.Join(", ", bl.Select(b => b.label)); return false; }
            }
            if (s.latch == "clips" && st.latch == false && d.Part(s.id) != null) { /* closing clips reseats the stick */ }
            return true;
        }

        public static bool CanCover(DeviceState d, SlotDef s, bool remove, out string why)
        {
            if (!Accessible(d, s, out why)) return false;
            var st = d.S(s.id);
            if (remove)
            {
                if (st.coverScrews.Any(x => x)) { why = $"קודם משחררים את הבורג של {s.cover}"; return false; }
                var bl = Blockers(d, s).Where(b => b.id != "mb").ToList();
                if (bl.Count > 0) { why = "צריך להוציא קודם: " + string.Join(", ", bl.Select(b => b.label)); return false; }
            }
            else if (!s.coverBack && d.Part(s.id) != null) { why = "הכרטיס תופס את מקום הכיסויים"; return false; }
            return true;
        }

        // ------------------------------------------------------------ doors and cables
        public static bool CanOpenDoor(DeviceState d, DoorDef door, out string why)
        {
            var ds = d.Door(door.obj);
            if (door.side != Side.Any && Facing(d) != door.side) { why = "צריך להפוך את המכשיר כדי להגיע ל" + door.label; return false; }
            if (ds.screwsOut.Any(x => !x)) { why = $"קודם צריך לשחרר את כל הברגים. נשארו {ds.screwsOut.Count(x => !x)}"; return false; }
            why = null; return true;
        }

        static bool Has(DeviceState d, string slot) => slot == "case" || d.Part(slot) != null;

        /// Cables whose two ends exist right now.
        public static List<string> NeededCables(DeviceState d)
        {
            var list = new List<string>();
            foreach (var c in d.D.cables)
            {
                if (!Has(d, c.from) || !Has(d, c.to)) continue;
                if (c.id == "pcie" && d.Part("gpu").D.watts <= 75) continue;
                if (c.id == "fp" && d.Part("psu") == null && false) continue;
                list.Add(c.id);
            }
            return list;
        }

        public static bool CanConnect(DeviceState d, CableDef c, out string why)
        {
            if (!Has(d, c.from) || !Has(d, c.to)) { why = "חסר רכיב באחד מקצוות הכבל"; return false; }
            foreach (var end in new[] { c.from, c.to })
            {
                if (end == "case") continue;
                var s = d.D.Slot(end);
                if (!Accessible(d, s, out why)) return false;
            }
            if (c.id == "pcie" && d.Part("gpu").D.watts <= 75) { why = "הכרטיס הזה מקבל חשמל מהחריץ ולא צריך כבל"; return false; }
            var sc = d.D.Slot(c.id == "lcd" || c.id == "camflex" || c.id == "portflex" || c.id == "batt" ? (c.from == "case" ? c.to : c.from) : c.to == "case" ? c.from : c.to);
            if (d.D.cat == Cat.Phone && sc.id != "screen" && d.Part("screen") != null && !d.S("screen").opened) { why = "קודם פותחים את המסך"; return false; }
            if (d.D.cat == Cat.Phone && (c.id == "lcd" || c.id == "camflex" || c.id == "batt") && d.Part("shield") != null) { why = "לוחית המגן מכסה את המחבר"; return false; }
            why = null; return true;
        }

        // ------------------------------------------------------------ boot and diagnostics
        public static int Watts(DeviceState d) => d.AllParts().Sum(p => p.D.watts) + 40;

        public static List<PartInst> Rams(DeviceState d, bool seatedOnly = true) =>
            d.slots.Where(s => s.part != null && s.part.D.type == "ram" && (!seatedOnly || s.latch)).Select(s => s.part).ToList();

        /// RAM sticks in a matched pair of slots (1+3 or 2+4) run in dual channel.
        public static bool DualChannel(DeviceState d)
        {
            bool Ok(string s) { var st = d.slots.FirstOrDefault(x => x.slot == s); return st?.part != null && !st.part.broken && st.latch; }
            int n = Enumerable.Range(0, 4).Count(i => Ok("ram_" + i));
            if (n < 2) return false;
            return (Ok("ram_0") && Ok("ram_2")) || (Ok("ram_1") && Ok("ram_3"));
        }

        public static bool DriveOnline(DeviceState d, string slot)
        {
            var p = d.Part(slot); if (p == null || p.broken) return false;
            if (d.D.cat != Cat.Desktop) return true;
            if (slot == "m2") return d.S("m2").ScrewsOut == 0 || true;
            return d.Cabled("sata_d_" + slot) && d.Cabled("sata_p_" + slot);
        }

        public static BootResult Boot(DeviceState d)
        {
            var r = new BootResult();
            var D = d.D;
            switch (D.cat)
            {
                case Cat.Desktop:
                {
                    var psu = d.Part("psu");
                    if (psu == null) { r.message = "אין ספק כוח: שום דבר לא קורה"; r.faultySlot = "psu"; return r; }
                    if (d.Part("mb") == null) { r.message = "שום דבר לא קורה: אין לוח אם"; r.faultySlot = "mb"; return r; }
                    if (!d.Cabled("fp")) { r.message = "לוחצים על כפתור ההפעלה ושום דבר לא קורה"; r.detail = "כבל כפתור ההפעלה לא מחובר ללוח האם"; r.code = "--"; return r; }
                    if (psu.broken) { r.message = "שום דבר לא קורה: אין מאווררים, אין אורות"; r.faultySlot = "psu"; r.detail = "ספק הכוח לא מספק מתח"; return r; }
                    if (!d.Cabled("atx")) { r.message = "שום דבר לא קורה: לוח האם לא מקבל חשמל"; r.detail = "כבל 24 פין לא מחובר"; return r; }
                    r.powers = true;
                    if (Watts(d) > psu.D.psu * 1.25f) { r.message = "המחשב נדלק ונכבה מיד: ספק הכוח חלש מדי לרכיבים"; r.code = "PS"; r.faultySlot = "psu"; return r; }
                    if (d.Part("mb").broken) { r.code = "00"; r.message = "המאווררים מסתובבים אבל אין תמונה ואין צפצוף"; r.faultySlot = "mb"; return r; }
                    var cpu = d.Part("cpu");
                    if (cpu == null) { r.code = "C0"; r.message = "אין מעבד: המאווררים מסתובבים ושום דבר לא עולה"; r.faultySlot = "cpu"; return r; }
                    if (!d.S("cpu").latch) { r.code = "C0"; r.message = "המעבד לא נעול בתושבת: אין מגע עם הפינים"; r.detail = "ידית התושבת פתוחה"; return r; }
                    if (!d.Cabled("cpu8")) { r.code = "C8"; r.message = "המעבד לא מקבל חשמל (כבל 8 פין)"; return r; }
                    if (cpu.broken) { r.code = "C1"; r.message = "המאווררים מסתובבים ואין תמונה"; r.faultySlot = "cpu"; return r; }
                    if (d.Part("cooler") == null) { r.code = "CF"; r.message = "המחשב נכבה אחרי שנייה: אין קירור למעבד"; r.faultySlot = "cooler"; return r; }
                    var rams = Rams(d);
                    if (rams.Count == 0 || rams.All(x => x.broken))
                    {
                        r.code = "d3"; r.beeps = 3; r.message = "שלושה צפצופים ארוכים ואין תמונה";
                        var all = Rams(d, false);
                        r.faultySlot = all.Count == 0 ? "ram_0" : SlotOf(d, all.FirstOrDefault(x => x.broken) ?? all[0]);
                        if (all.Count > 0 && rams.Count == 0) r.detail = "מקל הזיכרון לא יושב עד הסוף בחריץ";
                        return r;
                    }
                    var gpu = d.Part("gpu");
                    r.post = true;
                    bool gpuPower = gpu != null && (gpu.D.watts <= 75 || d.Cabled("pcie"));
                    if (gpu != null && (gpu.broken || !gpuPower))
                    {
                        r.code = "b2"; r.beeps = 1; r.message = gpu.broken ? "צפצוף ארוך ושניים קצרים: אין אות למסך" : "אין אות למסך: לכרטיס המסך אין חשמל";
                        r.faultySlot = gpu.broken ? "gpu" : null; return r;
                    }
                    if (gpu == null && cpu.D.igpu == 0) { r.code = "b0"; r.message = "אין אות למסך: למעבד הזה אין גרפיקה מובנית וצריך כרטיס מסך"; return r; }
                    r.display = true;
                    if (!d.bios) { r.code = "E5"; r.message = "\"הגדרות ה-BIOS אופסו. הקש F1\" - המחשב נעצר במסך שחור עם הודעה"; r.detail = "צריך לאפס ולהגדיר את ה-BIOS (במסך הבדיקות)"; return r; }
                    var online = new[] { "ssd", "hdd", "m2" }.Where(s => DriveOnline(d, s)).ToList();
                    if (online.Count == 0)
                    {
                        r.code = "A2"; r.message = "\"לא נמצא התקן אתחול\" - אין כונן תקין ומחובר";
                        var bad = d.AllParts().FirstOrDefault(x => IsStorage(x.D.type) && x.broken); r.faultySlot = bad != null ? SlotOf(d, bad) : null;
                        if (bad == null && d.AllParts().Any(x => IsStorage(x.D.type))) r.detail = "הכונן לא מחובר: בדוק כבל נתונים וכבל חשמל";
                        return r;
                    }
                    if (!d.os) { r.code = "A0"; r.message = "\"לא נמצאה מערכת הפעלה\" - אפשר להתקין מהבדיקות"; return r; }
                    r.code = "A0"; r.boots = true;
                    r.message = d.virus ? "המערכת עולה לאט מאוד, קופצים חלונות פרסומת" : !d.drivers ? "המערכת עולה ברזולוציה נמוכה ובלי קול: חסרים מנהלי התקנים" : "המערכת עלתה בהצלחה";
                    if (!d.Cabled("fan_cpu")) r.warning = "אזהרה: \"CPU FAN ERROR\" - מאוורר המעבד לא מחובר ללוח";
                    else if (d.S("cooler").ScrewsOut > 0) r.warning = "הקירור לא מהודק עד הסוף: הטמפרטורות יהיו גבוהות";
                    return r;
                }
                case Cat.Laptop:
                {
                    var bat = d.Part("battery");
                    bool batOk = bat != null && !bat.broken && d.Cabled("batt");
                    var dc = d.Part("dc");
                    bool dcOk = D.Slot("dc") == null || (dc != null && !dc.broken && d.Cabled("dc"));
                    if (!batOk && !dcOk) { r.message = dc != null && dc.broken ? "המחשב לא נדלק ולא נטען: נורית הטעינה כבויה" : "המחשב לא נדלק: אין סוללה ואין חשמל מהמטען"; r.faultySlot = dc != null && dc.broken ? "dc" : null; return r; }
                    r.powers = true;
                    if (d.Part("fan") == null) { r.message = "נכבה אחרי שנייה: אין קירור"; return r; }
                    if (RamGb(d) == 0) { r.beeps = 3; r.message = "שלושה צפצופים ומסך שחור: אין זיכרון תקין"; r.faultySlot = d.Part("ram_0") != null ? "ram_0" : d.Part("ram_1") != null ? "ram_1" : null; return r; }
                    r.post = true; r.display = DisplayOk(d);
                    if (!r.display) { r.message = d.Part("screen") != null && !d.Cabled("lcd") ? "המחשב דולק אבל המסך שחור: כבל התצוגה מנותק" : "המחשב דולק אבל המסך שחור"; r.faultySlot = d.Part("screen") != null && d.Cabled("lcd") ? "screen" : null; return r; }
                    if (d.Part("ssd") == null || d.Part("ssd").broken) { r.message = "\"לא נמצא התקן אתחול\""; r.faultySlot = d.Part("ssd") == null ? null : "ssd"; return r; }
                    if (!d.bios) { r.message = "\"הגדרות ה-BIOS אופסו\" - המחשב נעצר בהודעת שגיאה"; return r; }
                    r.boots = d.os;
                    r.message = !d.os ? "\"לא נמצאה מערכת הפעלה\"" : d.virus ? "המערכת עולה לאט מאוד, קופצים חלונות פרסומת" : !batOk ? "עובד רק על מטען: הסוללה לא נטענת" : !dcOk ? "עובד על סוללה אבל לא נטען מהמטען" : "המערכת עלתה";
                    if (!batOk && bat != null && bat.broken) r.faultySlot = null;
                    return r;
                }
                case Cat.Console:
                {
                    var psu = d.Part("psu");
                    if (D.Slot("psu") != null && (psu == null || psu.broken || !d.Cabled("pwr"))) { r.message = "הקונסולה לא מגיבה: אין נורית ואין צפצוף"; r.faultySlot = psu != null && psu.broken ? "psu" : null; return r; }
                    r.powers = true; r.post = true;
                    if (d.Part("fan") == null || d.Part("heatsink") == null) { r.message = "הקונסולה נכבית מיד: חסר קירור"; return r; }
                    var h = d.Part("hdmi");
                    if (h == null || h.broken || !d.S("hdmi").fastened) { r.message = "הקונסולה דולקת (נורית לבנה) אבל אין תמונה בטלוויזיה"; r.faultySlot = "hdmi"; return r; }
                    r.display = true; r.boots = true;
                    var drv = d.Part("drive");
                    r.message = D.Slot("drive") != null && (drv == null || drv.broken || !d.Cabled("odd")) ? "תפריט הקונסולה מופיע, אבל היא לא קוראת דיסקים" : "תפריט הקונסולה מופיע";
                    return r;
                }
                case Cat.Controller:
                {
                    var bat = d.Part("battery");
                    r.powers = r.post = r.display = r.boots = true;
                    r.message = D.Slot("battery") != null && (bat == null || bat.broken || !d.Cabled("batt")) ? "הבקר עובד רק כשהוא מחובר בכבל" : "הבקר מחובר";
                    return r;
                }
                default:
                {
                    var bat = d.Part("battery");
                    if (bat == null || !d.Cabled("batt")) { r.message = "הטלפון לא נדלק: הסוללה מנותקת"; return r; }
                    if (bat.broken) { r.powers = true; r.message = "נדלק ונכבה אחרי רגע: הסוללה חלשה ונפוחה"; r.faultySlot = "battery"; return r; }
                    r.powers = true; r.post = true;
                    var sc = d.Part("screen");
                    if (sc == null) { r.message = "הטלפון רוטט אבל אין מסך"; return r; }
                    if (!d.Cabled("lcd")) { r.message = "הטלפון רוטט אבל המסך שחור: הכבל הגמיש של המסך מנותק"; return r; }
                    r.display = !sc.broken;
                    r.boots = true; r.message = sc.broken ? "המסך סדוק ואזורים בו לא מגיבים למגע" : "מסך הבית מופיע";
                    return r;
                }
            }
        }

        static bool DisplayOk(DeviceState d) { var s = d.Part("screen"); return s != null && !s.broken && d.Cabled("lcd"); }

        public static string SlotOf(DeviceState d, PartInst p) => d.slots.FirstOrDefault(s => s.part == p)?.slot;

        public static float PasteFactor(int state) => state switch { 1 or 5 => 1f, 2 => .45f, 3 => .6f, _ => .25f };

        /// Case fans that actually spin: present, healthy, screwed in and plugged into a header.
        public static int WorkingFans(DeviceState d) => new[] { "fan_f0", "fan_f1", "fan_r" }.Count(f => FanSpins(d, f));
        public static bool FanSpins(DeviceState d, string slot) { var p = d.Part(slot); return p != null && !p.broken && d.Cabled(slot); }

        /// Steady temperatures at a load from 0 to 1. Returns (cpu, gpu); for phones and controllers gpu is unused.
        /// The cooler capacity that keeps the processor under `maxTemp` at full load with all three case fans turning.
        public static int CoolNeeded(DeviceState d, int maxTemp)
        {
            var cpu = d.Part("cpu"); if (cpu == null) return 0;
            float heat = cpu.D.watts * (1 + d.ocCpu / 100f * 2.2f);
            return Mathf.CeilToInt(heat * 52f / Mathf.Max(1, maxTemp - 33) / (.82f + 3 * .07f));
        }

        public static (float cpu, float gpu) Temps(DeviceState d, float load)
        {
            float dust = 1 - d.dust * .6f;
            switch (d.D.cat)
            {
                case Cat.Desktop:
                {
                    var cpu = d.Part("cpu"); var cooler = d.Part("cooler"); var gpu = d.Part("gpu");
                    float air = .82f + WorkingFans(d) * .07f;
                    float heat = (cpu?.D.watts ?? 0) * (1 + d.ocCpu / 100f * 2.2f);
                    float cap = (cooler == null || cooler.broken ? 5 : cooler.D.cool) * PasteFactor(d.Paste("cooler")) * dust * air;
                    if (cooler != null && !d.Cabled("fan_cpu")) cap *= .35f;
                    if (cooler != null && d.S("cooler").ScrewsOut > 0) cap *= .5f;
                    float tc = 32 + load * heat / Mathf.Max(cap, 1) * 52;
                    float gh = (gpu?.D.watts ?? 0) * (1 + d.ocGpu / 100f * 2.2f);
                    float gcap = (gpu?.D.watts ?? 1) * 1.55f * dust * air * (gpu != null && gpu.broken ? .3f : 1);
                    float tg = gpu == null ? 0 : 30 + load * gh / Mathf.Max(gcap, 1) * 52;
                    return (tc, tg);
                }
                case Cat.Laptop:
                {
                    var fan = d.Part("fan");
                    float cap = (fan == null || fan.broken || !d.Cabled("fan") ? 10 : 70) * PasteFactor(d.Paste("fan")) * dust;
                    return (35 + load * 45 / cap * 48, 0);
                }
                case Cat.Console:
                {
                    var fan = d.Part("fan"); var hs = d.Part("heatsink");
                    float cap = (fan == null || fan.broken || !d.Cabled("fan") ? .25f : 1) * (hs == null ? .1f : 1) * 260 * PasteFactor(d.Paste("heatsink")) * dust;
                    return (34 + load * 180 / Mathf.Max(cap, 1) * 50, 0);
                }
                default: return (30 + load * 8, 0);
            }
        }

        public const float ShutdownTemp = 97;

        public static int Benchmark(DeviceState d)
        {
            if (d.D.cat != Cat.Desktop) return 0;
            var cpu = d.Part("cpu")?.D; var gpu = d.Part("gpu")?.D;
            int ram = RamGb(d);
            float storage = new[] { "ssd", "hdd", "m2" }.Where(s => DriveOnline(d, s)).Select(s => (float)d.Part(s).D.perf).DefaultIfEmpty(0).Max();
            float score = (cpu?.perf ?? 0) * (1 + d.ocCpu / 100f) * 55 + (gpu?.perf ?? (cpu?.igpu > 0 ? 6 : 0)) * (1 + d.ocGpu / 100f) * 115 + Mathf.Min(ram, 64) * 18 + storage * 6;
            if (Rams(d).Count >= 2) score *= DualChannel(d) ? 1.04f : .93f;
            if (!d.drivers) score *= .6f;
            var t = Temps(d, 1);
            if (t.cpu > 92 || t.gpu > 90) score *= .72f;
            return Mathf.RoundToInt(score);
        }

        public static int RamGb(DeviceState d) => d.slots.Where(s => s.part != null && (s.part.D.type == "ram" || s.part.D.type == "laptop_ram") && !s.part.broken && s.latch).Sum(s => s.part.D.gb);
        public static int StorageGb(DeviceState d) => new[] { "ssd", "hdd", "m2" }.Where(s => DriveOnline(d, s)).Sum(s => d.Part(s).D.gb);

        // ------------------------------------------------------------ jobs
        public static bool FaultFixed(DeviceState d, string f)
        {
            var parts = f.Split(':');
            switch (parts[0])
            {
                case "broken": { var p = d.Part(parts[1]); return p != null && !p.broken; }
                case "dust": return d.dust < .15f;
                case "paste": return d.Paste(parts[1]) == 1 && d.Part(parts[1]) != null;
                case "noos": return d.os;
                case "virus": return !d.virus;
                case "bios": return d.bios;
                case "drivers": return d.drivers;
                case "clone": return d.cloned;
                case "ram": return RamGb(d) >= int.Parse(parts[1]);
                case "storage": return StorageGb(d) >= int.Parse(parts[1]);
                case "fast": return new[] { "ssd", "m2" }.Any(s => DriveOnline(d, s));
                case "gpu": { var g = d.Part("gpu"); return g != null && !g.broken && g.D.perf >= int.Parse(parts[1]); }
                case "cpu": { var c = d.Part("cpu"); return c != null && !c.broken && c.D.perf >= int.Parse(parts[1]); }
                case "psu": { var p = d.Part("psu"); return p != null && !p.broken && p.D.psu >= Watts(d); }
                case "cable": return d.Cabled(parts[1]);
                case "seat": { var st = d.S(parts[1]); return st.part != null && st.latch && st.ScrewsOut == 0; }
                case "dual": return DualChannel(d);
                case "fans": return WorkingFans(d) >= int.Parse(parts[1]);
                case "rgb": return d.AllParts().Count(p => p.D.rgb && !p.broken) >= int.Parse(parts[1]);
                case "temp": { var t = Temps(d, 1); return t.cpu <= int.Parse(parts[1]) && t.gpu <= int.Parse(parts[1]) + 4; }
                case "bench": return Benchmark(d) >= int.Parse(parts[1]) && Boot(d).boots;
                case "oc": return d.ocCpu >= int.Parse(parts[1]) && Temps(d, 1).cpu < 92;
                case "build": return Boot(d).boots;
            }
            return true;
        }

        public static string FaultName(string f)
        {
            var p = f.Split(':');
            return p[0] switch
            {
                "broken" => "רכיב תקול",
                "dust" => "ניקוי אבק",
                "paste" => "משחה תרמית חדשה",
                "noos" => "התקנת מערכת הפעלה",
                "virus" => "הסרת וירוסים",
                "bios" => "הגדרת ה-BIOS",
                "drivers" => "התקנת מנהלי התקנים",
                "clone" => "העברת הנתונים לכונן החדש",
                "ram" => $"זיכרון {p[1]}GB לפחות",
                "storage" => $"אחסון {(int.Parse(p[1]) >= 1000 ? int.Parse(p[1]) / 1000f + "TB" : p[1] + "GB")} לפחות",
                "fast" => "כונן SSD מהיר",
                "gpu" => "כרטיס מסך חזק יותר",
                "cpu" => "מעבד חזק יותר",
                "psu" => "ספק כוח שמספיק לרכיבים",
                "cable" => "כבל מנותק",
                "seat" => "רכיב שלא יושב במקום",
                "dual" => "זיכרון בערוץ כפול",
                "fans" => $"{p[1]} מאווררי מארז עובדים",
                "rgb" => $"{p[1]} רכיבי RGB לפחות",
                "temp" => $"עד {p[1]} מעלות במבחן עומס",
                "bench" => $"ציון {int.Parse(p[1]):N0} לפחות במבחן הביצועים",
                "oc" => $"אוברקלוקינג יציב של {p[1]}%",
                "build" => "מחשב מורכב שעולה",
                _ => f
            };
        }

        /// What is still open under a phone's screen (so it is not glued shut over loose parts).
        public static string NotClosedInside(DeviceState d)
        {
            foreach (var s in d.D.slots)
            {
                if (s.hinge || s.side == Side.Back) continue;
                var st = d.S(s.id);
                if (st.part == null && !s.optional) return "חסר " + s.label;
                if (st.part != null && st.ScrewsOut > 0) return $"ה{s.label} לא מוברג";
                if (st.part != null && s.latch != null && !st.latch) return $"ה{s.label} לא מקובע";
            }
            foreach (var c in NeededCables(d)) if (!d.cables.Contains(c)) return "לא מחובר: " + d.D.Cable(c).label;
            return null;
        }

        /// Everything that must be true before the device goes back, with the first missing thing in Hebrew.
        public static string NotClosed(DeviceState d)
        {
            var D = d.D;
            foreach (var s in D.slots)
            {
                var st = d.S(s.id);
                if (st.part == null && !s.optional) return "חסר " + s.label;
                if (st.part != null && s.latch != null && !st.latch) return s.latch == "lever" ? "צריך לסגור את ידית התושבת" : s.latch == "clips" ? $"ה{s.label} לא נעול בתפסים" : $"צריך להדביק את ה{s.label}";
                if (st.part != null && st.ScrewsOut > 0) return $"צריך להבריג את ה{s.label}: חסרים {st.ScrewsOut} ברגים";
                if (st.part != null && !st.fastened) return s.fasten == "solder" ? $"צריך להלחים את ה{s.label}" : $"צריך להדביק את ה{s.label}";
                if (st.part != null && st.opened) return $"צריך לסגור את ה{s.label}";
                if (s.cover != null && !st.coverOn && (s.coverBack || st.part == null)) return $"צריך להחזיר את {s.cover}";
                if (s.cover != null && st.coverOn && st.coverScrews.Any(x => !x)) return $"צריך להבריג את {s.cover}";
            }
            foreach (var c in NeededCables(d)) if (!d.cables.Contains(c)) return "לא מחובר: " + D.Cable(c).label;
            foreach (var s in D.slots.Where(x => x.paste))
                if (d.Part(s.id) != null && d.Paste(s.id) == 0) return $"אין משחה תרמית מתחת ל{s.label}";
            foreach (var door in D.doors)
            {
                var ds = d.Door(door.obj);
                if (ds.open) return $"צריך לסגור את ה{door.label}";
                if (ds.screwsOut.Any(x => x)) return $"צריך להבריג בחזרה את הברגים של ה{door.label}";
            }
            return null;
        }
    }
}
