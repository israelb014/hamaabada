using System.Collections.Generic;
using System.Linq;

namespace Hamaabada
{
    public enum StepKind { Info, Flip, DoorScrew, DoorOpen, DoorClose, Screw, Latch, CoverScrew, Cover, Cable, Remove, Install, PasteClean, PasteApply, HoldTool, Power, PowerOff, Diag, Shop, Phone, Return, Measure }

    /// One thing to do next: what to click (kind + slot/id/index), the instruction, and what the part is.
    public class AStep
    {
        public StepKind kind; public string slot, id; public int index = -1;
        public string text, title, what, need;   // need: part type to take from the inventory or buy
        public Tool tool = Tool.Hand; public string app;
        public bool on;                          // desired state for toggles (screw in, cable connected, latch closed, cover on)
        public AStep T(string title, string what = null) { this.title = title; this.what = what; return this; }
    }

    /// The build assistant: turns the device state and the job into the next physical step.
    /// The same planner drives the hint panel, the 3D highlight and the automated playtest bot.
    public static class Assistant
    {
        static AStep S(StepKind k, string text, string slot = null, string id = null, int index = -1, bool on = false) => new AStep { kind = k, text = text, slot = slot, id = id, index = index, on = on };
        static AStep Named(AStep a, DeviceState d, SlotDef s)
        {
            if (a == null || a.title != null) return a;
            var p = d.Part(s.id);
            a.title = p != null ? Interact.ShortName(p.D) : s.label;
            a.what = Catalog.Types.TryGetValue(s.type, out var t) ? t.what : null;
            return a;
        }

        // ------------------------------------------------------------ access
        static AStep DoorStep(DeviceState d, DoorDef door)
        {
            var ds = d.Door(door.obj);
            if (door.side != Side.Any && Rules.Facing(d) != door.side) return S(StepKind.Flip, "הפוך את המכשיר (כפתור ההיפוך) כדי להגיע ל" + door.label).T(door.label);
            int i = System.Array.FindIndex(ds.screwsOut, x => !x);
            if (i >= 0) return S(StepKind.DoorScrew, $"שחרר את הברגים של ה{door.label}: לחץ על הבורג המסומן. נשארו {ds.screwsOut.Count(x => !x)}", null, door.obj, i).T(door.label, d.D.cat == Cat.Desktop ? "פנל הזכוכית מוחזק בארבעה ברגי אצבע בגב המארז." : "המכסה מוחזק בברגים קטנים. שמור עליהם!");
            return S(StepKind.DoorOpen, d.D.cat == Cat.Desktop ? $"החלק את ה{door.label} החוצה: לחץ עליו" : $"הרם את ה{door.label}: לחץ עליו", null, door.obj).T(door.label);
        }

        static AStep Access(DeviceState d, SlotDef s)
        {
            if (s.side != Side.Any && Rules.Facing(d) != s.side) return S(StepKind.Flip, "הפוך את המכשיר (כפתור ההיפוך בצד)").T(d.D.name);
            var door = Rules.DoorFor(d, s);
            if (door != null && !d.Door(door.obj).open) return DoorStep(d, door);
            return null;
        }

        static AStep AnyAccess(DeviceState d)
        {
            foreach (var door in d.D.doors) if (!d.Door(door.obj).open) return DoorStep(d, door);
            return null;
        }

        static AStep BatteryOff(DeviceState d)
        {
            if (!d.Cabled("batt") || d.Part("battery") == null) return null;
            var bs = d.D.Slot("battery");
            var a = Access(d, bs); if (a != null) return a;
            if (d.D.cat == Cat.Phone)
            {
                var sc = OpenScreen(d); if (sc != null) return sc;
                if (d.Part("shield") != null) return RemoveSteps(d, d.D.Slot("shield")) ?? Named(S(StepKind.Remove, "הוצא את לוחית המגן (לחץ עליה)", "shield"), d, d.D.Slot("shield"));
            }
            return S(StepKind.Cable, "בטיחות קודם: נתק את מחבר הסוללה (לחץ על המחבר המסומן)", null, "batt").T("מחבר הסוללה", "כל עוד הסוללה מחוברת יש מתח על הלוח, ורכיב שמוציאים עלול להישרף.");
        }

        static AStep OpenScreen(DeviceState d)
        {
            var s = d.D.Slot("screen"); var st = d.S("screen");
            if (st.part == null || st.opened) return null;
            if (Rules.Facing(d) != Side.Front) return S(StepKind.Flip, "הפוך את הטלפון כך שהמסך למעלה").T("טלפון");
            if (st.fastened) return Named(new AStep { kind = StepKind.HoldTool, tool = Tool.Heat, slot = "screen", text = "בחר את אקדח החום והחזק אותו על המסך עד שהדבק מתרכך" }, d, s);
            return Named(S(StepKind.Remove, "פתח את המסך בזהירות: לחץ עליו והוא ייפתח על הציר", "screen"), d, s);
        }

        // ------------------------------------------------------------ removing a part
        public static AStep RemoveSteps(DeviceState d, SlotDef s)
        {
            var st = d.S(s.id);
            if (st.part == null) return null;
            // the battery comes first, before the device is turned to reach the part
            if (s.needsBatteryOut || Rules.Live(d, s)) { var b = BatteryOff(d); if (b != null) return b; }
            var a = Access(d, s); if (a != null) return a;
            if (d.D.cat == Cat.Phone && s.id != "screen" && s.side == Side.Front) { var o = OpenScreen(d); if (o != null) return o; }
            foreach (var b in Rules.Blockers(d, s)) { var r = RemoveSteps(d, b); return r ?? Named(S(StepKind.Remove, $"הוצא את ה{b.label} (לחץ עליו)", b.id), d, b); }
            if (s.cover != null && s.coverBack && st.coverOn) return CoverOff(d, s);
            var cb = Rules.CableBlockers(d, s);
            if (cb.Count > 0)
            {
                if (d.D.cat == Cat.Phone && cb[0].id is "batt" or "lcd" or "camflex" && d.Part("shield") != null)
                { var sh = d.D.Slot("shield"); return RemoveSteps(d, sh) ?? Named(S(StepKind.Remove, "הוצא את לוחית המגן שמכסה את המחברים (לחץ עליה)", "shield"), d, sh); }
                return Named(S(StepKind.Cable, $"נתק את {cb[0].label}: לחץ על התקע המסומן", s.id, cb[0].id), d, s);
            }
            int i = System.Array.FindIndex(st.screws, x => x);
            if (i >= 0) return Named(S(StepKind.Screw, $"שחרר את הברגים של ה{s.label}: לחץ על הבורג המסומן. נשארו {st.ScrewsIn}", s.id, null, i), d, s);
            if (s.latch != null && st.latch)
                return Named(S(StepKind.Latch, s.latch switch { "lever" => "פתח את ידית התושבת: לחץ על הידית", "clips" => $"פתח את תפסי החריץ של ה{s.label}: לחץ על התפס", _ => "משוך את פסי הדבק שמתחת לסוללה: לחץ על הלשונית" }, s.id), d, s);
            if (s.fasten == "heat" && st.fastened) return Named(new AStep { kind = StepKind.HoldTool, tool = Tool.Heat, slot = s.id, text = $"בחר את אקדח החום והחזק אותו על ה{s.label} עד שהדבק מתרכך" }, d, s);
            if (s.fasten == "solder" && st.fastened) return Named(new AStep { kind = StepKind.HoldTool, tool = Tool.Solder, slot = s.id, text = $"בחר את המלחם והחזק אותו על ה{s.label} כדי לשחרר את ההלחמה" }, d, s);
            if (s.hinge && !st.opened) return Named(S(StepKind.Remove, $"פתח את ה{s.label}: לחץ עליו", s.id), d, s);
            return null;
        }

        static AStep CoverOff(DeviceState d, SlotDef s)
        {
            var st = d.S(s.id);
            foreach (var b in Rules.Blockers(d, s).Where(b => b.id != "mb")) { var r = RemoveSteps(d, b); return r ?? Named(S(StepKind.Remove, $"הוצא את ה{b.label} (לחץ עליו)", b.id), d, b); }
            int i = System.Array.FindIndex(st.coverScrews, x => x);
            if (i >= 0) return S(StepKind.CoverScrew, $"שחרר את הבורג של {s.cover}: לחץ על הבורג המסומן", s.id, null, i).T(s.cover);
            return S(StepKind.Cover, $"הסר את {s.cover}: לחץ עליו", s.id).T(s.cover);
        }

        // ------------------------------------------------------------ installing a part
        /// Steps to get a working part into the slot and fully fastened. `have` tells whether the stock holds a fitting part.
        public static AStep InstallSteps(DeviceState d, SlotDef s, System.Func<SlotDef, bool> have)
        {
            var st = d.S(s.id);
            if (st.part == null)
            {
                if (s.needsBatteryOut) { var b = BatteryOff(d); if (b != null) return b; }
                var a = Access(d, s); if (a != null) return a;
                if (s.parent != null && d.Part(s.parent) == null) return InstallSteps(d, d.D.Slot(s.parent), have);
                if (d.D.cat == Cat.Phone && s.id != "screen" && s.side == Side.Front) { var o = OpenScreen(d); if (o != null) return o; }
                foreach (var b in Rules.Blockers(d, s).Where(b => b.id != "mb")) { var r = RemoveSteps(d, b); return r ?? Named(S(StepKind.Remove, $"הוצא קודם את ה{b.label} (לחץ עליו)", b.id), d, b); }
                if (s.cover != null && st.coverOn) return CoverOff(d, s);
                if (s.latch is "lever" or "clips" && st.latch)
                    return Named(S(StepKind.Latch, s.latch == "lever" ? "פתח את ידית התושבת: לחץ על הידית שליד התושבת" : $"פתח את תפסי החריץ: לחץ על התפס בקצה החריץ", s.id), d, s);
                if (s.type == "cooler")
                {
                    if (d.Part("cpu") == null) return InstallSteps(d, d.D.Slot("cpu"), have);
                    if (!d.S("cpu").latch) return Named(S(StepKind.Latch, "סגור את ידית התושבת כדי לנעול את המעבד", "cpu", null, -1, true), d, d.D.Slot("cpu"));
                }
                if (s.paste) { var p = PasteSteps(d, s); if (p != null) return p; }
                if (!have(s)) return Named(new AStep { kind = StepKind.Shop, slot = s.id, need = s.type, text = $"אין במלאי {Catalog.TypeName(s.type)} מתאים: פתח את החנות והזמן (משלוח אקספרס מגיע מיד)" }, d, s);
                return Named(new AStep { kind = StepKind.Install, slot = s.id, need = s.type, text = InstallText(s) }, d, s);
            }
            return Fasten(d, s);
        }

        static string InstallText(SlotDef s) => s.type switch
        {
            "cpu" => "פתח את המלאי וגרור את המעבד לתושבת. המשולש המוזהב בפינה מתיישר עם המשולש שעל התושבת",
            "ram" => "פתח את המלאי וגרור מקל זיכרון לחריץ המסומן, עד שהתפסים נסגרים בקליק. שני מקלות שמים בחריצים 1 ו-3 (ערוץ כפול)",
            "mb" => "פתח את המלאי וגרור את לוח האם אל העמודונים שבמארז. הלוח חייב להתאים לתושבת המעבד ולסוג הזיכרון",
            "cooler" => "פתח את המלאי וגרור את הקירור אל המעבד",
            "gpu" => "פתח את המלאי וגרור את כרטיס המסך לחריץ ה-PCIe הארוך",
            "m2" => "פתח את המלאי וגרור את כונן ה-M.2 לחריץ שלו",
            "psu" => "פתח את המלאי וגרור את ספק הכוח לתחתית המארז",
            _ => $"פתח את המלאי וגרור {s.label} למקום המסומן"
        };

        /// Steps that finish a part that is already in its slot: latch, screws, cover, cables, solder.
        static AStep Fasten(DeviceState d, SlotDef s)
        {
            var st = d.S(s.id);
            if (st.part == null) return null;
            if (s.latch != null && !st.latch)
            {
                var a = Access(d, s); if (a != null) return a;
                return Named(S(StepKind.Latch, s.latch == "lever" ? "סגור את ידית התושבת כדי לנעול את המעבד: לחץ על הידית" : $"לחץ על ה{s.label} כדי לנעול אותו בתפסים", s.id, null, -1, true), d, s);
            }
            int i = System.Array.FindIndex(st.screws, x => !x);
            if (i >= 0)
            {
                var a = Access(d, s); if (a != null) return a;
                if (d.D.cat == Cat.Phone && s.id != "screen") { var o = OpenScreen(d); if (o != null) return o; }
                return Named(S(StepKind.Screw, $"הברג את ה{s.label}: לחץ על הבורג המסומן. נשארו {st.ScrewsOut}", s.id, null, i, true), d, s);
            }
            if (s.fasten == "solder" && !st.fastened) return Named(new AStep { kind = StepKind.HoldTool, tool = Tool.Solder, slot = s.id, text = $"בחר את המלחם והחזק אותו על ה{s.label} כדי להלחים אותו ללוח" }, d, s);
            if (s.hinge && st.opened) return null;   // closed later, after the inside is done
            if (s.cover != null && s.coverBack)
            {
                if (!st.coverOn) return S(StepKind.Cover, $"החזר את {s.cover} למקומו: לחץ עליו", s.id, null, -1, true).T(s.cover);
                int c = System.Array.FindIndex(st.coverScrews, x => !x);
                if (c >= 0) return S(StepKind.CoverScrew, $"הברג את {s.cover}: לחץ על הבורג המסומן", s.id, null, c, true).T(s.cover);
            }
            return null;
        }

        static AStep CableSteps(DeviceState d, System.Func<string, bool> only = null)
        {
            foreach (var c in Rules.NeededCables(d).OrderBy(c => c == "batt" ? 1 : 0))
            {
                if (d.Cabled(c) || (only != null && !only(c))) continue;
                var cd = d.D.Cable(c);
                if (!Rules.CanConnect(d, cd, out _))
                {
                    var end = d.D.Slot(cd.from == "case" ? cd.to : cd.from);
                    var a = Access(d, end); if (a != null) return a;
                    if (d.D.cat == Cat.Phone)
                    {
                        var o = OpenScreen(d); if (o != null) return o;
                        if (c is "batt" or "lcd" or "camflex" && d.Part("shield") != null) { var sh = d.D.Slot("shield"); return RemoveSteps(d, sh) ?? Named(S(StepKind.Remove, "הוצא את לוחית המגן שמכסה את המחברים (לחץ עליה)", "shield"), d, sh); }
                    }
                    continue;
                }
                return S(StepKind.Cable, $"חבר את {cd.label}: לחץ על המחבר המסומן", cd.to == "case" ? cd.from : cd.to, c, -1, true).T(cd.label, CableWhat(cd));
            }
            return null;
        }

        static string CableWhat(CableDef c) => c.id switch
        {
            "atx" => "הכבל הרחב מספק הכוח. מזין את לוח האם כולו.",
            "cpu8" => "כבל נפרד שמזין את המעבד. המחבר בפינה העליונה של הלוח.",
            "pcie" => "כרטיסי מסך חזקים צריכים חשמל ישירות מהספק.",
            "fp" => "הכבלים הדקים מהפנל הקדמי. בלעדיהם כפתור ההפעלה לא עובד.",
            "fan_cpu" => "בלי הכבל הזה מאוורר המעבד לא מסתובב.",
            "batt" => "המחבר שמזין את המכשיר מהסוללה.",
            _ => c.kind switch { "fan" => "מאוורר שלא מחובר ללוח לא מסתובב.", "data" => "כבל נתונים דק.", "flex" => "כבל שטוח ועדין. נלחץ למקומו בקליק.", _ => "כבל חשמל מספק הכוח." }
        };

        static AStep PasteSteps(DeviceState d, SlotDef s)
        {
            if (d.Part(s.id) != null) return null;
            int ps = d.Paste(s.id);
            string chip = d.D.cat == Cat.Desktop ? "המעבד" : "השבב";
            if (ps is 2 or 3) return new AStep { kind = StepKind.PasteClean, tool = Tool.Cleaner, slot = s.id, text = $"בחר את כלי הניקוי (אלכוהול) ולחץ על {chip} כדי לנקות את המשחה הישנה" }.T("משחה תרמית", "משחה ישנה מתייבשת ומפסיקה להעביר חום.");
            if (ps == 0) return new AStep { kind = StepKind.PasteApply, tool = Tool.Paste, slot = s.id, text = $"בחר את המשחה התרמית ולחץ על {chip}: טיפה אחת במרכז" }.T("משחה תרמית", Catalog.Types["paste"].what);
            return null;
        }

        // ------------------------------------------------------------ closing up
        public static AStep CloseSteps(DeviceState d, System.Func<SlotDef, bool> have)
        {
            var D = d.D;
            // inside first: missing parts, fasteners, covers. A shield plate goes on last, over the connected cables.
            AStep Slot(SlotDef s)
            {
                var st = d.S(s.id);
                if (st.part == null && !s.optional) return InstallSteps(d, s, have);
                if (st.part != null) { var f = Fasten(d, s); if (f != null) return f; }
                if (s.cover != null && !s.coverBack && st.part == null && !st.coverOn) return S(StepKind.Cover, $"החזר את {s.cover}: לחץ עליהם", s.id, null, -1, true).T(s.cover);
                if (s.cover != null && st.coverOn) { int c = System.Array.FindIndex(st.coverScrews, x => !x); if (c >= 0) return S(StepKind.CoverScrew, $"הברג את {s.cover}: לחץ על הבורג המסומן", s.id, null, c, true).T(s.cover); }
                return null;
            }
            foreach (var s in D.slots.Where(s => s.id != "shield").OrderBy(s => s.parent == null ? 0 : 1)) { var a = Slot(s); if (a != null) return a; }
            var cab = CableSteps(d); if (cab != null) return cab;
            var shield = D.Slot("shield"); if (shield != null) { var a = Slot(shield); if (a != null) return a; }
            foreach (var s in D.slots.Where(x => x.paste))
                if (d.Part(s.id) != null && d.Paste(s.id) == 0) return RemoveSteps(d, s) ?? Named(S(StepKind.Remove, $"אין משחה תרמית מתחת ל{s.label}: הוצא אותו ומרח משחה", s.id), d, s);
            foreach (var s in D.slots.Where(x => x.hinge))
            {
                var st = d.S(s.id);
                if (st.part != null && st.opened) return Named(S(StepKind.Remove, $"סגור את ה{s.label}: לחץ עליו", s.id, null, -1, true), d, s);
                if (st.part != null && !st.fastened) return Named(S(StepKind.Remove, $"הדבק את ה{s.label}: לחץ עליו", s.id, null, -1, true), d, s);
            }
            foreach (var door in D.doors)
            {
                var ds = d.Door(door.obj);
                if (door.side != Side.Any && Rules.Facing(d) != door.side && (ds.open || ds.screwsOut.Any(x => x))) return S(StepKind.Flip, "הפוך את המכשיר כדי לסגור את ה" + door.label).T(door.label);
                if (ds.open) return S(StepKind.DoorClose, D.cat == Cat.Desktop ? $"החזר את ה{door.label}: לחץ על הפנל שנשען ליד המארז" : $"החזר את ה{door.label}: לחץ עליו", null, door.obj).T(door.label);
                int i = System.Array.FindIndex(ds.screwsOut, x => x);
                if (i >= 0) return S(StepKind.DoorScrew, $"הברג את ה{door.label}: לחץ על הבורג המסומן. נשארו {ds.screwsOut.Count(x => x)}", null, door.obj, i, true).T(door.label);
            }
            return null;
        }

        // ------------------------------------------------------------ jobs
        public static AStep ForJob(SaveData save, Job j, DeviceState d, BootResult lastBoot, bool poweredOnce, bool powered)
        {
            var D = d.D;
            bool Have(SlotDef s) => save.free || save.inventory.Any(x => !x.broken && (x.job == null || x.job == j.id) && Rules.Compatible(d, s, x.D, out _));
            AStep Off() => powered ? S(StepKind.PowerOff, "כבה את המכשיר לפני שנוגעים בפנים (כפתור ההפעלה)").T(D.name) : null;
            foreach (var f in j.faults)
            {
                if (Rules.FaultFixed(d, f)) continue;
                var p = f.Split(':');
                bool known = j.seen.Contains(f) || j.seen.Contains(p.Length > 1 ? p[1] : f) || j.tutorial || Jobs.IsClear(j);
                switch (p[0])
                {
                    case "dust":
                    {
                        var off = Off(); if (off != null) return off;
                        var a = AnyAccess(d); if (a != null) return a;
                        bool air = save.upgrades.Contains("air") || save.free;
                        return new AStep { kind = StepKind.HoldTool, tool = Tool.Air, text = air ? "בחר את מדחס האוויר והחזק אותו על המכשיר עד שהאבק נעלם" : "בחר את המברשת והחזק אותה על המכשיר עד שהאבק נעלם (מדחס אוויר מהיר פי 4)" }.T("ניקוי אבק", "אבק חוסם את זרימת האוויר וגורם להתחממות.");
                    }
                    case "paste":
                    {
                        var off = Off(); if (off != null) return off;
                        var sd = D.Slot(p[1]);
                        if (d.Part(sd.id) != null && d.Paste(sd.id) != 1) return RemoveSteps(d, sd) ?? Named(S(StepKind.Remove, $"הוצא את ה{sd.label} כדי להגיע למשחה התרמית (לחץ עליו)", sd.id), d, sd);
                        var ps = PasteSteps(d, sd); if (ps != null) return ps;
                        return InstallSteps(d, sd, Have);
                    }
                    case "noos": if (!known && !poweredOnce) break; return DiagStep(d, powered, "os", "התקנת מערכת הפעלה", "פתח את מסך הבדיקות ובחר 'התקנת מערכת הפעלה'", Have);
                    case "virus": if (!known && !poweredOnce) break; return DiagStep(d, powered, "virus", "סריקת וירוסים", "פתח את מסך הבדיקות והפעל 'סריקת וירוסים'", Have);
                    case "bios": if (!known && !poweredOnce) break; return DiagStep(d, powered, "bios", "הגדרות BIOS", "פתח את מסך הבדיקות ובחר 'הגדרות BIOS' כדי לאפס ולהגדיר מחדש", Have);
                    case "drivers": if (!known && !poweredOnce) break; return DiagStep(d, powered, "drivers", "מנהלי התקנים", "פתח את מסך הבדיקות והפעל 'עדכון מנהלי התקנים'", Have);
                    case "clone":
                    {
                        if (D.slots.Count(x => Rules.IsStorage(x.type)) == 1)
                        {
                            // one drive bay: back up to an external disk, swap the drive, restore
                            var only = d.AllParts().FirstOrDefault(x => Rules.IsStorage(x.D.type));
                            if (string.IsNullOrEmpty(d.backupDrive)) return DiagStep(d, powered, "clone", "גיבוי", "לפני שמחליפים את הכונן: פתח את מסך הבדיקות והפעל 'שיבוט כונן' כדי לגבות את הקבצים לדיסק חיצוני", Have);
                            if (only == null || only.uid == d.backupDrive) break;   // the storage step that follows swaps the drive
                            return DiagStep(d, powered, "clone", "שחזור", "פתח את מסך הבדיקות והפעל 'שיבוט כונן' כדי לשחזר את המערכת והקבצים לכונן החדש", Have);
                        }
                        var src = d.AllParts().Count(x => Rules.IsStorage(x.D.type));
                        if (src < 2) { var off = Off(); if (off != null) return off; var slot = new[] { "m2", "ssd", "hdd" }.Select(D.Slot).FirstOrDefault(s => s != null && d.Part(s.id) == null); if (slot == null) break; return InstallSteps(d, slot, Have); }
                        return DiagStep(d, powered, "clone", "שיבוט כונן", "פתח את מסך הבדיקות והפעל 'שיבוט כונן' כדי להעתיק את הנתונים לכונן החדש", Have);
                    }
                    case "ram":
                    {
                        var off = Off(); if (off != null) return off;
                        var slots = D.slots.Where(s => s.type is "ram" or "laptop_ram").ToList();
                        var free = slots.Where(s => d.Part(s.id) == null).OrderByDescending(s => s.blockedBy.Length).FirstOrDefault();
                        if (free == null) { var small = slots.OrderBy(s => d.Part(s.id).D.gb).First(); return RemoveSteps(d, small) ?? Named(S(StepKind.Remove, $"כל החריצים תפוסים: הוצא את המקל הקטן ({d.Part(small.id).D.gb}GB) והחלף בגדול יותר", small.id), d, small); }
                        var st = InstallSteps(d, free, Have);
                        if (st != null && st.kind is StepKind.Install or StepKind.Shop) st.text = $"צריך לפחות {p[1]}GB זיכרון (כרגע {Rules.RamGb(d)}GB). " + st.text;
                        return st;
                    }
                    case "storage": case "fast":
                    {
                        var off = Off(); if (off != null) return off;
                        bool noBay = !new[] { "ssd", "hdd", "m2" }.Select(D.Slot).Any(s => s != null && d.Part(s.id) == null && (p[0] != "fast" || s.type != "hdd"));
                        if (!noBay)
                        {
                            var unfinished = D.slots.Where(s => Rules.IsStorage(s.type) && d.Part(s.id) != null).Select(s => Fasten(d, s)).FirstOrDefault(x => x != null); if (unfinished != null) return unfinished;
                            var cab = CableSteps(d, c => c.StartsWith("sata")); if (cab != null) return cab;
                        }
                        // the bay that needs the least taken apart first: a 2.5" drive, then a hard drive, then the M.2 under the graphics card
                        var free = new[] { "ssd", "hdd", "m2" }.Select(D.Slot).FirstOrDefault(s => s != null && d.Part(s.id) == null && (p[0] != "fast" || s.type != "hdd"));
                        if (free == null)
                        {
                            var bays = D.slots.Where(x => Rules.IsStorage(x.type) && d.Part(x.id) != null && (p[0] != "fast" || x.type == "hdd")).OrderBy(x => d.Part(x.id).D.gb).ToList();
                            if (bays.Count == 0) break;
                            return RemoveSteps(d, bays[0]) ?? Named(S(StepKind.Remove, $"אין מקום לכונן נוסף: הוצא את הכונן הקיים ({UI.Size(d.Part(bays[0].id).D.gb)}) והחלף בגדול יותר", bays[0].id), d, bays[0]);
                        }
                        var st = InstallSteps(d, free, Have);
                        if (st != null && st.kind is StepKind.Install or StepKind.Shop) st.text = (p[0] == "fast" ? "הלקוח רוצה כונן SSD מהיר. " : $"צריך לפחות {int.Parse(p[1]) / 1000f:0.#}TB אחסון בסך הכול. ") + st.text;
                        return st;
                    }
                    case "gpu": case "cpu":
                    {
                        var off = Off(); if (off != null) return off;
                        var sd = D.Slot(p[0]); var cur = d.Part(sd.id);
                        if (cur != null && cur.D.perf < int.Parse(p[1])) return RemoveSteps(d, sd) ?? Named(S(StepKind.Remove, $"הוצא את ה{sd.label} הישן (לחץ עליו)", sd.id), d, sd);
                        bool HaveStrong(SlotDef s) => save.free || save.inventory.Any(x => !x.broken && x.D.type == s.type && x.D.perf >= int.Parse(p[1]) && Rules.Compatible(d, s, x.D, out _));
                        var st = InstallSteps(d, sd, HaveStrong);
                        if (st != null && st.kind is StepKind.Install or StepKind.Shop) st.text = (p[0] == "gpu" ? "צריך כרטיס מסך חזק יותר (רמת ביצועים " : "צריך מעבד חזק יותר שמתאים לתושבת (רמת ביצועים ") + p[1] + " ומעלה). " + st.text;
                        return st;
                    }
                    case "psu":
                    {
                        var off = Off(); if (off != null) return off;
                        var sd = D.Slot("psu");
                        if (d.Part("psu") != null) return RemoveSteps(d, sd) ?? Named(S(StepKind.Remove, $"ספק הכוח חלש מדי ({d.Part("psu").D.psu}W מול {Rules.Watts(d)}W): הוצא אותו", "psu"), d, sd);
                        bool HaveBig(SlotDef s) => save.free || save.inventory.Any(x => !x.broken && x.D.type == "psu" && x.D.psu >= Rules.Watts(d));
                        var st = InstallSteps(d, sd, HaveBig);
                        if (st != null && st.kind is StepKind.Install or StepKind.Shop) st.text = $"צריך ספק כוח של {Rules.Watts(d)}W ומעלה. " + st.text;
                        return st;
                    }
                    case "cable":
                    {
                        var cd = D.Cable(p[1]);
                        if (!known) break;
                        var off = Off(); if (off != null) return off;
                        var cab = CableSteps(d); if (cab != null) return cab;
                        break;
                    }
                    case "seat":
                    {
                        if (!known) break;
                        var off = Off(); if (off != null) return off;
                        var f2 = InstallSteps(d, D.Slot(p[1]), Have); if (f2 != null) return f2;
                        break;
                    }
                    case "dual":
                    {
                        var off = Off(); if (off != null) return off;
                        var a = AnyAccess(d); if (a != null) return a;
                        // move a stick from an odd slot to the matching free slot
                        var filled = Enumerable.Range(0, 4).Where(i => d.Part("ram_" + i) != null).ToList();
                        if (filled.Count >= 2)
                        {
                            int keep = filled[0], move = filled[1], target = (keep + 2) % 4;
                            if (d.Part("ram_" + target) == null && move != target) return RemoveSteps(d, D.Slot("ram_" + move)) ?? Named(S(StepKind.Remove, $"המקלות יושבים בחריצים צמודים. הוצא את המקל מחריץ {move + 1} והעבר אותו לחריץ {target + 1}", "ram_" + move), d, D.Slot("ram_" + move));
                        }
                        var unfinished = filled.Select(i => Fasten(d, D.Slot("ram_" + i))).FirstOrDefault(x => x != null); if (unfinished != null) return unfinished;
                        if (filled.Count == 1) { int target = (filled[0] + 2) % 4; var st = InstallSteps(d, D.Slot("ram_" + target), Have); if (st != null && st.kind == StepKind.Install) st.text = $"התקן את המקל השני בחריץ {target + 1} (ערוץ כפול: חריצים {filled[0] + 1} ו-{target + 1})"; return st; }
                        break;
                    }
                    case "fans": case "rgb":
                    {
                        var off = Off(); if (off != null) return off;
                        var fans = new[] { "fan_r", "fan_f0", "fan_f1" }.Select(D.Slot).ToList();
                        var unfinished = fans.Where(s => d.Part(s.id) != null).Select(s => Fasten(d, s)).FirstOrDefault(x => x != null); if (unfinished != null) return unfinished;
                        var cab = CableSteps(d); if (cab != null) return cab;
                        if (p[0] == "rgb")
                        {
                            var plain = fans.FirstOrDefault(s => d.Part(s.id) != null && !d.Part(s.id).D.rgb);
                            var freeR = fans.FirstOrDefault(s => d.Part(s.id) == null);
                            bool HaveRgb(SlotDef s) => save.free || save.inventory.Any(x => !x.broken && x.D.type == "fan" && x.D.rgb);
                            if (freeR != null) { var st = InstallSteps(d, freeR, HaveRgb); if (st != null && st.kind is StepKind.Install or StepKind.Shop) st.text = "הלקוח רוצה תאורת RGB: התקן מאוורר RGB. " + st.text; return st; }
                            if (plain != null) return RemoveSteps(d, plain) ?? Named(S(StepKind.Remove, "החלף את המאוורר הרגיל במאוורר RGB: הוצא אותו", plain.id), d, plain);
                            break;
                        }
                        var free = fans.FirstOrDefault(s => d.Part(s.id) == null);
                        if (free != null) return InstallSteps(d, free, Have);
                        break;
                    }
                    case "temp":
                    {
                        // cooling work: dust, paste, fans, a bigger cooler
                        if (!poweredOnce && !known) break;
                        var off = Off(); if (off != null) return off;
                        if (d.dust > .15f) { var a = AnyAccess(d); if (a != null) return a; return new AStep { kind = StepKind.HoldTool, tool = Tool.Air, text = "המחשב מלא אבק: נקה אותו עם המברשת או מדחס האוויר" }.T("ניקוי אבק"); }
                        var cs = D.Slot(D.cat == Cat.Desktop ? "cooler" : D.cat == Cat.Laptop ? "fan" : "heatsink");
                        if (D.cat == Cat.Desktop && d.Part("cooler") != null && d.Part("cpu") != null && d.Part("cooler").D.cool < Rules.CoolNeeded(d, int.Parse(p[1])))
                            return RemoveSteps(d, cs) ?? Named(S(StepKind.Remove, $"הקירור הזה חלש מדי למעבד ({d.Part("cooler").D.cool}W מול {d.Part("cpu").D.watts}W): הוצא אותו והחלף בקירור מגדל", cs.id), d, cs);
                        if (d.Part(cs.id) != null && d.Paste(cs.id) != 1) return RemoveSteps(d, cs) ?? Named(S(StepKind.Remove, $"המשחה התרמית יבשה: הוצא את ה{cs.label}", cs.id), d, cs);
                        if (d.Part(cs.id) == null)
                        {
                            var ps = PasteSteps(d, cs); if (ps != null) return ps;
                            bool HaveCool(SlotDef s) => save.free || D.cat != Cat.Desktop || save.inventory.Any(x => !x.broken && x.D.type == "cooler" && x.D.cool >= Rules.CoolNeeded(d, int.Parse(p[1])) && Rules.Compatible(d, s, x.D, out _));
                            return InstallSteps(d, cs, HaveCool);
                        }
                        var fin = Fasten(d, cs); if (fin != null) return fin;
                        var cab = CableSteps(d); if (cab != null) return cab;
                        if (D.cat == Cat.Desktop)
                        {
                            var fans = new[] { "fan_r", "fan_f0", "fan_f1" }.Select(D.Slot).ToList();
                            var loose = fans.Where(s => d.Part(s.id) != null).Select(s => Fasten(d, s)).FirstOrDefault(x => x != null); if (loose != null) return loose;
                            var freeFan = fans.FirstOrDefault(s => d.Part(s.id) == null);
                            if (freeFan != null) { var st = InstallSteps(d, freeFan, Have); if (st != null && st.kind is StepKind.Install or StepKind.Shop) st.text = "עדיין חם מדי: הוסף מאוורר מארז. " + st.text; return st; }
                            return S(StepKind.Info, "עדיין חם מדי: צריך קירור חזק יותר או פחות אוברקלוקינג").T("קירור");
                        }
                        break;
                    }
                    case "bench": case "build": case "oc":
                    {
                        if (p[0] != "oc")
                        {
                            var bs = BuildSteps(d, Have, p[0] == "bench" || j.faults.Any(x => x.StartsWith("bench")));
                            if (bs != null) { var off = Off(); if (off != null) return off; return bs; }
                        }
                        var close = CloseSteps(d, Have);
                        if (close != null && close.kind != StepKind.DoorClose && close.kind != StepKind.DoorScrew) { var off = Off(); if (off != null) return off; return close; }
                        if (!powered) return S(StepKind.Power, "הדלק את המחשב (כפתור ההפעלה)").T(D.name);
                        if (p[0] == "oc") return new AStep { kind = StepKind.Diag, app = "oc", text = $"פתח את מסך הבדיקות, 'אוברקלוקינג', והעלה את המעבד ל-{p[1]}% לפחות. אחר כך הרץ מבחן עומס" }.T("אוברקלוקינג");
                        if (!d.os) return new AStep { kind = StepKind.Diag, app = "os", text = "פתח את מסך הבדיקות והתקן מערכת הפעלה" }.T("מערכת הפעלה");
                        if (p[0] == "bench") return new AStep { kind = StepKind.Diag, app = "bench", text = $"הרץ 'מבחן ביצועים' במסך הבדיקות. היעד: {int.Parse(p[1]):N0} נקודות (כרגע בערך {Rules.Benchmark(d):N0}). חסר? שדרג מעבד או כרטיס מסך" }.T("מבחן ביצועים");
                        break;
                    }
                    case "broken":
                    {
                        var sd = D.Slot(p[1]);
                        var part = d.Part(sd.id);
                        if (part != null && part.broken && !known)
                        {
                            if (!poweredOnce) return S(StepKind.Power, D.cat == Cat.Phone && Rules.Facing(d) != Side.Front ? "הפוך את הטלפון והדלק אותו כדי לראות מה קורה" : "הדלק את המכשיר (כפתור ההפעלה) כדי לראות מה קורה").T("אבחון", "קודם מבינים מה התקלה, ורק אז מחליפים חלקים.");
                            return Diagnose(save, d, sd, lastBoot, powered);
                        }
                        var off = Off(); if (off != null) return off;
                        if (part != null && part.broken) return RemoveSteps(d, sd) ?? Named(S(StepKind.Remove, $"הוצא את ה{sd.label} התקול (לחץ עליו)", sd.id), d, sd);
                        return InstallSteps(d, sd, Have);
                    }
                }
            }
            // hidden faults that are not diagnosed yet
            var hidden = j.faults.FirstOrDefault(f => !Rules.FaultFixed(d, f));
            if (hidden != null)
            {
                if (!poweredOnce) return S(StepKind.Power, "הדלק את המכשיר (כפתור ההפעלה) כדי לראות מה קורה").T("אבחון", "קודם מבינים מה התקלה, ורק אז מחליפים חלקים.");
                return DiagnoseHidden(save, j, d, hidden, lastBoot, powered);
            }
            // everything fixed: the customer's own working parts go back where they were
            var missing = new List<SlotDef>();
            foreach (var orig in j.original)
            {
                var kv = orig.Split('=');
                var sd = D.Slot(kv[0]); if (sd == null || !sd.optional || d.Part(kv[0]) != null) continue;
                if (save.inventory.Any(x => x.uid == kv[1] && !x.broken)) missing.Add(sd);
            }
            // a part that would block another one waiting to go back is fitted after it (the M.2 drive before the graphics card)
            var next = missing.FirstOrDefault(m => !missing.Any(o => o != m && o.blockedBy.Contains(m.id)));
            if (next != null)
            {
                if (powered) return S(StepKind.PowerOff, "כבה את המכשיר לפני שמחזירים חלקים").T(D.name);
                // the board is screwed down before anything is fitted on it
                if (next.parent != null && d.Part(next.parent) != null) { var pf = Fasten(d, D.Slot(next.parent)); if (pf != null && pf.kind == StepKind.Screw) return pf; }
                var back = InstallSteps(d, next, _ => true);
                if (back != null) { if (back.kind == StepKind.Install) back.text = $"החזר את ה{next.label} של הלקוח למקומו: " + back.text; return back; }
            }
            if (powered) return S(StepKind.PowerOff, "הכול תוקן! כבה את המכשיר לפני שסוגרים אותו").T(D.name);
            var rest = CloseSteps(d, Have);
            if (rest != null) return rest;
            return S(StepKind.Return, "הכול מוכן! לחץ 'החזר ללקוח' בכרטיס העבודה").T("סיום העבודה");
        }

        static AStep DiagStep(DeviceState d, bool powered, string app, string title, string text, System.Func<SlotDef, bool> have)
        {
            var b = Rules.Boot(d);
            bool needsBoot = app is "virus" or "drivers" || (app == "clone" && (string.IsNullOrEmpty(d.backupDrive) || d.D.slots.Count(x => Rules.IsStorage(x.type)) > 1));
            if (needsBoot ? !b.boots : !b.display)
            {
                // the device cannot show a picture yet: finish the hardware first
                var close = CloseSteps(d, have);
                if (close != null && close.kind != StepKind.DoorClose && close.kind != StepKind.DoorScrew) return powered ? S(StepKind.PowerOff, "כבה את המכשיר לפני שנוגעים בפנים").T(d.D.name) : close;
            }
            if (!powered) return S(StepKind.Power, "הדלק את המכשיר (כפתור ההפעלה)").T(d.D.name);
            return new AStep { kind = StepKind.Diag, app = app, text = text }.T(title);
        }

        static AStep DiagnoseHidden(SaveData s, Job j, DeviceState d, string fault, BootResult b, bool powered)
        {
            var p = fault.Split(':');
            switch (p[0])
            {
                case "cable":
                {
                    var a = powered ? S(StepKind.PowerOff, "כבה את המכשיר ופתח אותו כדי לבדוק את הכבלים").T("אבחון") : AnyAccess(d);
                    if (a != null) return a;
                    if (d.D.cat == Cat.Phone)
                    {
                        var o = OpenScreen(d); if (o != null) return o;
                        if (d.Part("shield") != null) { var sh = d.D.Slot("shield"); return RemoveSteps(d, sh) ?? Named(S(StepKind.Remove, "המחברים מתחת ללוחית המגן: הוצא אותה (לחץ עליה)", "shield"), d, sh); }
                    }
                    return S(StepKind.Info, "בדוק את הכבלים בפנים: הצבע על תקע שנראה רופף כדי לבדוק אותו").T("בדיקת כבלים", "כבל שהשתחרר בהובלה הוא תקלה נפוצה וזולה.");
                }
                case "seat":
                {
                    var a = powered ? S(StepKind.PowerOff, "כבה את המכשיר ופתח אותו כדי לבדוק שכל הרכיבים יושבים במקום").T("אבחון") : AnyAccess(d);
                    if (a != null) return a;
                    return S(StepKind.Info, "בדוק שכל הרכיבים יושבים עד הסוף: מקלות זיכרון, כרטיס מסך, מעבד").T("בדיקה ויזואלית");
                }
                case "noos": case "bios": case "drivers": case "virus":
                    return new AStep { kind = StepKind.Diag, app = "info", text = "פתח את מסך הבדיקות ובדוק את 'מידע מערכת' כדי להבין מה לא בסדר" }.T("אבחון");
                case "temp":
                    return new AStep { kind = StepKind.Diag, app = "stress", text = "הרץ 'מבחן עומס' במסך הבדיקות כדי לראות אם המכשיר מתחמם" }.T("אבחון");
            }
            return S(StepKind.Info, "המשך לבדוק: מסך הבדיקות, מולטימטר ומצלמה תרמית יעזרו").T("אבחון");
        }

        static AStep Diagnose(SaveData s, DeviceState d, SlotDef sd, BootResult b, bool powered)
        {
            bool Up(string u) => s.free || s.upgrades.Contains(u);
            AStep Tool_(Tool t, string slot, string text) => new AStep { kind = StepKind.Measure, tool = t, slot = slot, text = text }.T("אבחון");
            AStep App(string app, string text) => powered ? new AStep { kind = StepKind.Diag, app = app, text = text }.T("אבחון") : S(StepKind.Power, "הדלק את המכשיר כדי להריץ בדיקות").T("אבחון");
            switch (d.D.cat)
            {
                case Cat.Desktop:
                    if (b != null && !b.powers)
                    {
                        if (!Up("meter")) return S(StepKind.Info, "שום דבר לא נדלק. החשודים: ספק הכוח או כבל שהשתחרר. מולטימטר (בשדרוגים) יגיד בוודאות אם הספק תקין").T("אבחון");
                        var a = powered ? S(StepKind.PowerOff, "כבה את המכשיר").T("אבחון") : AnyAccess(d); if (a != null) return a;
                        if (sd.type == "mb") return Tool_(Tool.Meter, "mb", "הספק תקין ועדיין שום דבר לא נדלק: מדוד עם המולטימטר את לוח האם");
                        return Tool_(Tool.Meter, "psu", "שום דבר לא נדלק: בחר את המולטימטר ולחץ על ספק הכוח כדי למדוד אותו");
                    }
                    if (b != null && b.beeps == 3) return sd.type == "ram" && b.boots ? App("memtest", "פתח את 'בדיקת זיכרון' במסך הבדיקות כדי למצוא את המקל התקול") : S(StepKind.Info, "שלושה צפצופים = בעיה בזיכרון. המקל התקול סומן בכרטיס העבודה").T("אבחון");
                    if (b != null && b.beeps == 1) return S(StepKind.Info, "צפצוף ארוך ושניים קצרים = בעיה בכרטיס המסך").T("אבחון");
                    if (sd.type == "ram") return App("memtest", "המחשב עולה אבל לא יציב: הרץ 'בדיקת זיכרון' במסך הבדיקות כדי למצוא מקל תקול");
                    if (sd.type == "fan") return S(StepKind.Info, "הדלק את המחשב עם פנל פתוח והסתכל איזה מאוורר לא מסתובב").T("אבחון");
                    if (Rules.IsStorage(sd.type)) return b != null && b.display ? App("smart", "הרץ 'בריאות כוננים' במסך הבדיקות כדי לראות איזה כונן לא מגיב") : S(StepKind.Info, "המחשב לא מוצא כונן תקין: הכונן כנראה תקול").T("אבחון");
                    if (sd.type == "cooler") return App("stress", "הרץ 'מבחן עומס' והסתכל אם מאוורר המעבד מסתובב");
                    if (b != null && b.code != "--" && !b.boots && Up("post")) return S(StepKind.Info, $"כרטיס ה-POST מראה {b.code}: {Jobs.PostMeaning(b.code)}").T("אבחון");
                    if (!Up("post") && Up("magnifier") && (b == null || !b.display))
                    {
                        var a = powered ? S(StepKind.PowerOff, "כבה את המכשיר").T("אבחון") : AnyAccess(d); if (a != null) return a;
                        return Tool_(Tool.Scope, sd.id, $"אין תמונה: בחר את המיקרוסקופ ובדוק מקרוב את ה{sd.label}");
                    }
                    return S(StepKind.Info, Up("post") ? "הסתכל בקוד שעל כרטיס ה-POST (במסך הבדיקות)" : "אין צפצוף ואין תמונה: לוח האם או המעבד. כרטיס POST (בשדרוגים) יגיד מי מהם").T("אבחון");
                case Cat.Laptop:
                    if (sd.type == "laptop_battery") return App("battery", "פתח את מסך הבדיקות ובדוק 'בריאות סוללה'");
                    if (sd.type == "laptop_keyboard") return App("keyboard", "פתח את מסך הבדיקות והפעל 'בדיקת מקלדת'");
                    if (sd.type == "laptop_wifi") return App("network", "פתח את מסך הבדיקות והפעל 'בדיקת רשת'");
                    if (sd.type == "laptop_ram") return App("memtest", "המחשב קורס: הרץ 'בדיקת זיכרון' במסך הבדיקות");
                    if (sd.type == "m2") return App("info", "פתח את 'מידע מערכת' במסך הבדיקות");
                    if (sd.type == "laptop_fan") return App("stress", "הרץ 'מבחן עומס' ובדוק אם המאוורר מסתובב");
                    if (sd.type == "laptop_dc") return Up("meter") ? Tool_(Tool.Meter, "dc", "המחשב לא נטען: פתח אותו ומדוד את שקע הטעינה עם המולטימטר") : App("battery", "בדוק ב'בריאות סוללה' אם המחשב מקבל חשמל מהמטען");
                    return App("info", "פתח את מסך הבדיקות ובדוק את הרכיבים");
                case Cat.Console:
                    if (sd.type == "console_fan") return S(StepKind.Info, "הדלק את הקונסולה פתוחה והסתכל אם המאוורר מסתובב").T("אבחון");
                    if (sd.type == "console_psu") return Up("meter") ? Tool_(Tool.Meter, "psu", "הקונסולה מתה: פתח אותה ומדוד את ספק הכוח עם המולטימטר") : S(StepKind.Info, "אין שום סימן חיים: ספק הכוח הפנימי חשוד. מולטימטר יאשר").T("אבחון");
                    if (sd.type == "console_drive") return App("disc", "פתח את מסך הבדיקות והפעל 'בדיקת כונן דיסקים'");
                    return Up("thermal") ? Tool_(Tool.Thermal, "hdmi", "אין תמונה: בחר את המצלמה התרמית והסתכל על שקע ה-HDMI") : S(StepKind.Info, "אין תמונה: שקע ה-HDMI חשוד. מצלמה תרמית או מולטימטר יאשרו").T("אבחון");
                case Cat.Controller:
                    if (sd.type == "pad_battery") return App("battery", "פתח את מסך הבדיקות ובדוק 'בריאות סוללה'");
                    return App("sticks", "פתח את מסך הבדיקות והפעל 'בדיקת סטיקים'");
                default:
                    if (sd.type == "phone_port") return App("charging", "פתח את מסך הבדיקות והפעל 'בדיקת טעינה'");
                    if (sd.type == "phone_camera") return App("camera", "פתח את מסך הבדיקות והפעל 'בדיקת מצלמה'");
                    if (sd.type is "phone_speaker" or "phone_vib") return App("audio", "פתח את מסך הבדיקות והפעל 'בדיקת שמע ורטט'");
                    return App("battery", "פתח את מסך הבדיקות ובדוק את הסוללה");
            }
        }

        /// A desktop from an empty case: board, processor, cooler, memory, power supply, a drive, and a graphics card when one is needed.
        static AStep BuildSteps(DeviceState d, System.Func<SlotDef, bool> have, bool gaming)
        {
            if (d.D.cat != Cat.Desktop) return null;
            foreach (var id in new[] { "mb", "cpu", "cooler", "ram_0", "ram_2", "psu" })
            {
                var s = d.D.Slot(id);
                if (d.Part(id) == null || Fasten(d, s) != null) return InstallSteps(d, s, have);
            }
            if (!d.AllParts().Any(p => Rules.IsStorage(p.D.type))) return InstallSteps(d, d.D.Slot("m2"), have);
            var cpu = d.Part("cpu");
            if (d.Part("gpu") == null && (gaming || cpu.D.igpu == 0)) return InstallSteps(d, d.D.Slot("gpu"), have);
            // airflow: one exhaust fan for an office machine, intake fans as well for a gaming one
            foreach (var id in gaming ? new[] { "fan_r", "fan_f0", "fan_f1" } : new[] { "fan_r" })
            {
                var s = d.D.Slot(id);
                if (s != null && (d.Part(id) == null || Fasten(d, s) != null))
                {
                    var st = InstallSteps(d, s, have);
                    if (st != null && st.kind is StepKind.Install or StepKind.Shop) st.text = "מארז בלי מאווררים מתחמם: התקן מאוורר מארז. " + st.text;
                    return st;
                }
            }
            return null;
        }

        // ------------------------------------------------------------ free build
        public static AStep ForFree(DeviceState d, bool powered, int lastBench)
        {
            bool Have(SlotDef s) => true;
            if (d.D.cat != Cat.Desktop)
            {
                var c = powered ? null : CloseSteps(d, Have);
                return c ?? S(StepKind.Info, "פרק והרכב בחופשיות. כל החלקים במלאי").T(d.D.name);
            }
            AStep off = powered ? S(StepKind.PowerOff, "כבה את המחשב לפני שנוגעים בפנים").T(d.D.name) : null;
            var a = AnyAccess(d);
            foreach (var id in new[] { "mb", "cpu", "cooler", "ram_0", "ram_2", "psu" })
            {
                var s = d.D.Slot(id);
                if (d.Part(id) == null || Fasten(d, s) != null) return off ?? InstallSteps(d, s, Have);
            }
            if (!d.AllParts().Any(p => Rules.IsStorage(p.D.type))) return off ?? InstallSteps(d, d.D.Slot("m2"), Have);
            var cpu = d.Part("cpu");
            if (d.Part("gpu") == null && cpu.D.igpu == 0) return off ?? InstallSteps(d, d.D.Slot("gpu"), Have);
            var rest = CloseSteps(d, Have);
            if (rest != null) return off ?? rest;
            if (!powered) return S(StepKind.Power, "המחשב מורכב! הדלק אותו (כפתור ההפעלה)").T(d.D.name);
            if (!d.os) return new AStep { kind = StepKind.Diag, app = "os", text = "פתח את מסך הבדיקות והתקן מערכת הפעלה" }.T("מערכת הפעלה");
            if (lastBench <= 0) return new AStep { kind = StepKind.Diag, app = "bench", text = "המחשב מוכן! פתח את מסך הבדיקות והרץ 'מבחן ביצועים'" }.T("מבחן ביצועים");
            return S(StepKind.Info, $"ציון אחרון: {lastBench:N0}. נסה חלקים אחרים, אוברקלוקינג, או בחר 'מכשיר אחר'").T("הרכבה חופשית");
        }
    }
}
