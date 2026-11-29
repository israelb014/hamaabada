using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    public class BootResult
    {
        public bool powers, post, display, boots;
        public string code = "--", message, detail;
        public int beeps;
        public string faultySlot;   // what the POST code points at (for the hint and the POST card)
    }

    /// The repair rules: what can be removed or installed, how a device boots, how hot it runs and whether a job is done.
    public static class Rules
    {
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

        public static bool Accessible(DeviceState d, SlotDef s, out string why)
        {
            why = null;
            if (s.side != Side.Any && Facing(d) != s.side)
            {
                why = s.side switch { Side.Bottom => "צריך להפוך את המחשב הנייד (צד תחתון למעלה)", Side.Top => "צריך להפוך את המחשב הנייד (מקלדת למעלה)", Side.Back => "צריך להפוך את הטלפון (גב למעלה)", _ => "צריך להפוך את הטלפון (מסך למעלה)" };
                return false;
            }
            if (d.D.cat != Cat.Phone && !DoorsOpen(d, s.side == Side.Top ? Side.Top : s.side))
            {
                if (s.side == Side.Top) return true;
                var door = d.D.doors.First(x => x.side == Side.Any || x.side == s.side);
                why = "קודם צריך לפתוח את ה" + door.label;
                return false;
            }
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
            s.cables.Where(c => d.cables.Contains(c)).Select(c => d.D.cables.First(x => x.id == c)).ToList();

        // ------------------------------------------------------------ remove / install
        public static bool CanRemove(DeviceState d, SlotDef s, out string why)
        {
            var st = d.S(s.id);
            if (st.part == null) { why = "המקום ריק"; return false; }
            if (!Accessible(d, s, out why)) return false;
            var bl = Blockers(d, s);
            if (bl.Count > 0) { why = "כדי להוציא את " + PartLabel(d, s) + " צריך להוציא קודם: " + string.Join(", ", bl.Select(b => b.label)); return false; }
            var cb = CableBlockers(d, s);
            if (cb.Count > 0) { why = "קודם צריך לנתק: " + string.Join(", ", cb.Select(c => c.label)); return false; }
            if (s.needsBatteryOut && d.Part("battery") != null) { why = "בטיחות: קודם מוציאים את הסוללה (מהצד התחתון)"; return false; }
            if (!st.fastened)
            {
                why = null; return true;
            }
            if (s.fasten == "heat") { why = "הדבק מחזיק חזק. חמם קודם עם אקדח החום (החזק על החלק)"; return false; }
            if (s.fasten == "solder") { why = "השקע מולחם ללוח. השתמש במלחם (החזק על השקע) כדי לשחרר אותו"; return false; }
            why = null; return true;
        }

        public static string PartLabel(DeviceState d, SlotDef s) => s.label;

        /// Removes the part. Returns a short-circuit message when a phone part comes out with the battery still connected.
        public static PartInst Remove(DeviceState d, SlotDef s, out string shortCircuit)
        {
            shortCircuit = null;
            var st = d.S(s.id);
            var p = st.part;
            if (d.D.cat == Cat.Phone && s.electric && d.battConnected)
            {
                p.broken = true;
                shortCircuit = "קצר חשמלי! הסוללה עדיין מחוברת והחלק נשרף. תמיד לנתק את מחבר הסוללה לפני שמנתקים רכיבים.";
            }
            st.part = null; st.opened = false; st.work = 0; st.fastened = true;
            foreach (var c in d.D.cables)
                if ((c.to == s.id || c.from == s.id || (c.to == "storage" && (s.id == "ssd" || s.id == "hdd") && d.Part("ssd") == null && d.Part("hdd") == null)) && d.cables.Contains(c.id))
                    d.cables.Remove(c.id);
            if (s.paste && d.Paste(s.id) == 0) { }
            if (IsStorage(s.type) && !d.AllParts().Any(x => IsStorage(x.D.type))) d.os = false;
            return p;
        }

        public static bool IsStorage(string type) => type is "ssd" or "hdd" or "m2";

        public static bool CanInstall(DeviceState d, SlotDef s, PartInst p, out string why)
        {
            var def = p.D;
            if (!Catalog.Fits(def, s, d.D)) { why = "החלק לא מתאים למקום הזה"; return false; }
            if (d.Part(s.id) != null) { why = "המקום תפוס"; return false; }
            if (!Accessible(d, s, out why)) return false;
            if (s.blockedBy.Length > 0 && s.id != "mb")
            {
                var bl = Blockers(d, s).Where(b => b.id != "mb").ToList();
                if (bl.Count > 0 && s.id != "cpu") { why = "צריך להוציא קודם: " + string.Join(", ", bl.Select(b => b.label)); return false; }
                if (s.id == "cpu" && d.Part("cooler") != null) { why = "צריך להוציא קודם את הקירור"; return false; }
            }
            if (s.needsBatteryOut && d.Part("battery") != null) { why = "בטיחות: קודם מוציאים את הסוללה"; return false; }
            if (d.D.cat == Cat.Desktop)
            {
                var mb = d.Part("mb")?.D;
                switch (def.type)
                {
                    case "cpu": if (mb != null && mb.socket != def.socket) { why = $"המעבד בתושבת {def.socket} ולוח האם בתושבת {mb.socket}"; return false; } break;
                    case "ram": if (mb != null && mb.ramType != def.ramType) { why = $"לוח האם תומך ב-{mb.ramType} והזיכרון הוא {def.ramType}"; return false; } break;
                    case "cooler": if (d.Part("cpu") == null) { why = "קודם מתקינים מעבד"; return false; } break;
                    case "mb":
                        var cpu = d.Part("cpu");
                        if (def.form == "ATX" && d.D.model == "case_tower") { }
                        break;
                }
            }
            why = null; return true;
        }

        public static void Install(DeviceState d, SlotDef s, PartInst p)
        {
            var st = d.S(s.id);
            st.part = p; st.opened = false; st.work = 0;
            st.fastened = s.fasten != "solder";
            if (s.id == "cpu") d.SetPaste("cooler", 0);
        }

        // ------------------------------------------------------------ doors, screws, cables, paste
        public static bool CanOpenDoor(DeviceState d, DoorDef door, out string why)
        {
            var ds = d.Door(door.obj);
            if (door.side != Side.Any && Facing(d) != door.side) { why = "צריך להפוך את המכשיר כדי להגיע ל" + door.label; return false; }
            if (ds.screwsOut.Any(x => !x)) { why = $"קודם צריך לשחרר את כל הברגים ({ds.screwsOut.Count(x => !x)} נשארו)"; return false; }
            why = null; return true;
        }

        public static bool CanCloseDoor(DeviceState d, DoorDef door, out string why)
        {
            if (d.D.cat == Cat.Desktop && d.cables.Count < NeededCables(d).Count)
            { why = null; return true; }
            why = null; return true;
        }

        public static List<string> NeededCables(DeviceState d)
        {
            var list = new List<string>();
            if (d.D.cat != Cat.Desktop) return list;
            if (d.Part("psu") == null) return list;
            if (d.Part("mb") != null) { list.Add("atx"); list.Add("cpu8"); }
            if (d.Part("gpu") != null) list.Add("pcie");
            if (d.Part("mb") != null && (d.Part("ssd") != null || d.Part("hdd") != null)) list.Add("sata");
            return list;
        }

        public static bool CanConnect(DeviceState d, CableDef c, out string why)
        {
            bool Has(string slot) => slot == "storage" ? d.Part("ssd") != null || d.Part("hdd") != null : d.Part(slot) != null;
            if (!Has(c.from) || !Has(c.to)) { why = "חסר רכיב באחד מקצוות הכבל"; return false; }
            if (!DoorsOpen(d, Side.Any)) { why = "פתח קודם את המארז"; return false; }
            why = null; return true;
        }

        // ------------------------------------------------------------ boot and diagnostics
        public static int Watts(DeviceState d) => d.AllParts().Sum(p => p.D.watts) + 40;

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
                    if (psu.broken) { r.message = "שום דבר לא קורה: אין מאווררים, אין אורות"; r.faultySlot = "psu"; r.detail = "ספק הכוח לא מספק מתח"; return r; }
                    if (d.Part("mb") == null || !d.cables.Contains("atx")) { r.message = "שום דבר לא קורה: לוח האם לא מקבל חשמל"; r.faultySlot = d.Part("mb") == null ? "mb" : null; r.detail = "כבל 24 פין"; return r; }
                    r.powers = true;
                    if (Watts(d) > psu.D.psu * 1.25f) { r.message = "המחשב נדלק ונכבה מיד: ספק הכוח חלש מדי לרכיבים"; r.code = "PS"; r.faultySlot = "psu"; return r; }
                    if (d.Part("mb").broken) { r.code = "00"; r.message = "המאווררים מסתובבים אבל אין תמונה ואין צפצוף"; r.faultySlot = "mb"; return r; }
                    var cpu = d.Part("cpu");
                    if (cpu == null) { r.code = "C0"; r.message = "אין מעבד: המאווררים מסתובבים ושום דבר לא עולה"; r.faultySlot = "cpu"; return r; }
                    if (!d.cables.Contains("cpu8")) { r.code = "C8"; r.message = "המעבד לא מקבל חשמל (כבל 8 פין)"; return r; }
                    if (cpu.broken) { r.code = "C1"; r.message = "המאווררים מסתובבים ואין תמונה"; r.faultySlot = "cpu"; return r; }
                    if (d.Part("cooler") == null) { r.code = "CF"; r.message = "המחשב נכבה אחרי שנייה: אין קירור למעבד"; r.faultySlot = "cooler"; return r; }
                    var rams = Enumerable.Range(0, 4).Select(i => d.Part("ram_" + i)).Where(x => x != null).ToList();
                    if (rams.Count == 0 || rams.All(x => x.broken)) { r.code = "d3"; r.beeps = 3; r.message = "שלושה צפצופים ארוכים ואין תמונה"; r.faultySlot = rams.Count == 0 ? "ram_0" : SlotOf(d, rams.First(x => x.broken)); return r; }
                    var gpu = d.Part("gpu");
                    r.post = true;
                    if (gpu != null && (gpu.broken || !d.cables.Contains("pcie")))
                    {
                        r.code = "b2"; r.beeps = 1; r.message = gpu.broken ? "צפצוף ארוך ושניים קצרים: אין אות למסך" : "אין אות למסך: לכרטיס המסך אין חשמל";
                        r.faultySlot = gpu.broken ? "gpu" : null; return r;
                    }
                    if (gpu == null && cpu.D.igpu == 0) { r.code = "b0"; r.message = "אין אות למסך: למעבד הזה אין גרפיקה מובנית וצריך כרטיס מסך"; return r; }
                    r.display = true;
                    var storage = d.AllParts().Where(x => IsStorage(x.D.type)).ToList();
                    bool sataOk = d.cables.Contains("sata");
                    var usable = storage.Where(x => !x.broken && (x.D.type == "m2" || sataOk)).ToList();
                    if (usable.Count == 0)
                    {
                        r.code = "A2"; r.message = "\"לא נמצא התקן אתחול\" - אין כונן תקין ומחובר";
                        var bad = storage.FirstOrDefault(x => x.broken); r.faultySlot = bad != null ? SlotOf(d, bad) : null; return r;
                    }
                    if (!d.os) { r.code = "A0"; r.message = "\"לא נמצאה מערכת הפעלה\" - אפשר להתקין מהבדיקות"; return r; }
                    r.code = "A0"; r.boots = true; r.message = d.virus ? "המערכת עולה לאט מאוד, קופצים חלונות פרסומת" : "המערכת עלתה בהצלחה";
                    return r;
                }
                case Cat.Laptop:
                {
                    r.powers = true;
                    var bat = d.Part("battery");
                    if (d.Part("ssd") == null || d.Part("ssd").broken) { r.post = true; r.display = DisplayOk(d); r.message = "\"לא נמצא התקן אתחול\""; r.faultySlot = d.Part("ssd") == null ? null : "ssd"; return r; }
                    if (d.Part("fan") == null) { r.message = "נכבה אחרי שנייה: אין קירור"; return r; }
                    r.post = true; r.display = DisplayOk(d);
                    if (!r.display) { r.message = "המחשב דולק אבל המסך שחור"; r.faultySlot = "screen"; return r; }
                    r.boots = d.os; r.message = d.os ? (bat == null ? "עובד על מטען, אין סוללה" : "המערכת עלתה") : "\"לא נמצאה מערכת הפעלה\"";
                    return r;
                }
                case Cat.Console:
                {
                    r.powers = true; r.post = true;
                    if (d.Part("fan") == null || d.Part("heatsink") == null) { r.powers = true; r.message = "הקונסולה נכבית מיד: חסר קירור"; return r; }
                    var h = d.Part("hdmi");
                    if (h == null || h.broken || !d.S("hdmi").fastened) { r.message = "הקונסולה דולקת (נורית לבנה) אבל אין תמונה בטלוויזיה"; r.faultySlot = "hdmi"; return r; }
                    r.display = true; r.boots = true; r.message = "תפריט הקונסולה מופיע";
                    return r;
                }
                case Cat.Controller:
                    r.powers = r.post = r.display = r.boots = true; r.message = "הבקר מחובר"; return r;
                default:
                {
                    var bat = d.Part("battery");
                    if (bat == null || !d.battConnected) { r.message = "הטלפון לא נדלק: הסוללה מנותקת"; return r; }
                    if (bat.broken) { r.powers = true; r.message = "נדלק ונכבה אחרי רגע: הסוללה חלשה ונפוחה"; r.faultySlot = "battery"; return r; }
                    r.powers = true; r.post = true;
                    var sc = d.Part("screen");
                    r.display = sc != null && !sc.broken;
                    if (sc == null) { r.message = "הטלפון רוטט אבל אין מסך"; return r; }
                    r.boots = true; r.message = sc.broken ? "המסך סדוק ואזורים בו לא מגיבים למגע" : "מסך הבית מופיע";
                    return r;
                }
            }
        }

        static bool DisplayOk(DeviceState d) { var s = d.Part("screen"); return s != null && !s.broken; }

        public static string SlotOf(DeviceState d, PartInst p) => d.slots.FirstOrDefault(s => s.part == p)?.slot;

        public static float PasteFactor(int state) => state switch { 1 => 1f, 2 => .45f, 3 => .6f, _ => .25f };

        /// Steady temperatures at a load from 0 to 1. Returns (cpu, gpu); for phones and controllers gpu is unused.
        public static (float cpu, float gpu) Temps(DeviceState d, float load)
        {
            float dust = 1 - d.dust * .6f;
            switch (d.D.cat)
            {
                case Cat.Desktop:
                {
                    var cpu = d.Part("cpu"); var cooler = d.Part("cooler"); var gpu = d.Part("gpu");
                    int fans = new[] { "fan_f0", "fan_f1", "fan_r" }.Count(f => d.Part(f) != null && !d.Part(f).broken);
                    float air = .82f + fans * .07f;
                    float heat = (cpu?.D.watts ?? 0) * (1 + d.ocCpu / 100f * 2.2f);
                    float cap = (cooler == null || cooler.broken ? 5 : cooler.D.cool) * PasteFactor(d.Paste("cooler")) * dust * air;
                    float tc = 32 + load * heat / Mathf.Max(cap, 1) * 52;
                    float gh = (gpu?.D.watts ?? 0) * (1 + d.ocGpu / 100f * 2.2f);
                    float gcap = (gpu?.D.watts ?? 1) * 1.55f * dust * air * (gpu != null && gpu.broken ? .3f : 1);
                    float tg = gpu == null ? 0 : 30 + load * gh / Mathf.Max(gcap, 1) * 52;
                    return (tc, tg);
                }
                case Cat.Laptop:
                {
                    var fan = d.Part("fan");
                    float cap = (fan == null || fan.broken ? 10 : 70) * PasteFactor(d.Paste("fan")) * dust;
                    return (35 + load * 45 / cap * 48, 0);
                }
                case Cat.Console:
                {
                    var fan = d.Part("fan"); var hs = d.Part("heatsink");
                    float cap = (fan == null || fan.broken ? .25f : 1) * (hs == null ? .1f : 1) * 260 * PasteFactor(d.Paste("heatsink")) * dust;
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
            float storage = d.AllParts().Where(p => IsStorage(p.D.type) && !p.broken).Select(p => (float)p.D.perf).DefaultIfEmpty(0).Max();
            float score = (cpu?.perf ?? 0) * (1 + d.ocCpu / 100f) * 55 + (gpu?.perf ?? (cpu?.igpu > 0 ? 6 : 0)) * (1 + d.ocGpu / 100f) * 115 + Mathf.Min(ram, 64) * 18 + storage * 6;
            var t = Temps(d, 1);
            if (t.cpu > 92 || t.gpu > 90) score *= .72f;
            return Mathf.RoundToInt(score);
        }

        public static int RamGb(DeviceState d) => d.slots.Where(s => s.part != null && (s.part.D.type == "ram" || s.part.D.type == "laptop_ram") && !s.part.broken).Sum(s => s.part.D.gb);
        public static int StorageGb(DeviceState d) => d.AllParts().Where(p => IsStorage(p.D.type) && !p.broken).Sum(p => p.D.gb);

        // ------------------------------------------------------------ jobs
        public static bool FaultFixed(DeviceState d, string f)
        {
            var parts = f.Split(':');
            switch (parts[0])
            {
                case "broken": { var p = d.Part(parts[1]); return p != null && !p.broken; }
                case "dust": return d.dust < .15f;
                case "paste": return d.Paste(parts[1]) == 1;
                case "noos": return d.os;
                case "virus": return !d.virus;
                case "ram": return RamGb(d) >= int.Parse(parts[1]);
                case "storage": return StorageGb(d) >= int.Parse(parts[1]);
                case "gpu": { var g = d.Part("gpu"); return g != null && !g.broken && g.D.perf >= int.Parse(parts[1]); }
                case "psu": { var p = d.Part("psu"); return p != null && !p.broken && p.D.psu >= Watts(d); }
            }
            return true;
        }

        public static string FaultName(string f)
        {
            var p = f.Split(':');
            return p[0] switch
            {
                "broken" => "רכיב תקול",
                "dust" => "אבק",
                "paste" => "משחה תרמית",
                "noos" => "מערכת הפעלה",
                "virus" => "וירוסים",
                "ram" => $"זיכרון {p[1]}GB",
                "storage" => $"אחסון {p[1]}GB",
                "gpu" => "כרטיס מסך חזק יותר",
                "psu" => "ספק כוח מתאים",
                _ => f
            };
        }

        /// Everything that must be true before the device goes back, with the first missing thing in Hebrew.
        public static string NotClosed(DeviceState d)
        {
            var D = d.D;
            foreach (var s in D.slots)
            {
                var st = d.S(s.id);
                if (st.part == null && !s.optional) return "חסר " + s.label;
                if (st.part != null && !st.fastened) return s.fasten == "solder" ? $"צריך להלחים את {s.label}" : $"צריך להדביק את {s.label}";
                if (st.part != null && st.opened) return $"צריך לסגור את {s.label}";
            }
            foreach (var c in NeededCables(d)) if (!d.cables.Contains(c)) return "לא מחובר: " + D.cables.First(x => x.id == c).label;
            foreach (var door in D.doors)
            {
                var ds = d.Door(door.obj);
                if (!ds.open && ds.screwsOut.Any(x => x)) return $"צריך להבריג בחזרה את הברגים של ה{door.label}";
                if (ds.open) return $"צריך לסגור את ה{door.label}";
            }
            if (D.cat == Cat.Phone && !d.battConnected) return "צריך לחבר בחזרה את מחבר הסוללה";
            foreach (var s in D.slots.Where(x => x.paste))
                if (d.Part(s.id) != null && d.Paste(s.id) == 0) return $"אין משחה תרמית מתחת ל{s.label}";
            return null;
        }
    }
}
