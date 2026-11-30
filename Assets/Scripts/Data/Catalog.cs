using System.Collections.Generic;
using System.Linq;

namespace Hamaabada
{
    public enum Cat { Desktop, Laptop, Console, Controller, Phone }

    /// One item that can be bought, installed and owned. Brand names are parodies.
    public class PartDef
    {
        public string id, type, name, model, shopCat, sub, brand;
        public int price, level = 1, tier = 1;       // tier 1 budget .. 4 enthusiast
        public Dictionary<string, string> skin = new();
        public string socket, ramType, form, fits;   // fits: device family for device-specific parts
        public int watts, psu, gb, perf, cool, igpu;
        public float stars = 4.5f;
        public bool rgb;
        public string Spec;                          // one-line Hebrew spec shown on cards
    }

    public enum Side { Any, Front, Back, Top, Bottom }

    public class SlotDef
    {
        public string id, type, anchor, parent;      // parent = slot whose part carries the anchor
        public string[] blockedBy = new string[0];   // slots that must be empty (or opened, for hinge slots)
        public string[] cables = new string[0];      // cables plugged into this part: all must be disconnected before removal
        public Side side = Side.Any;
        public string fasten;                        // null, "heat" or "solder"
        public bool paste, electric, hinge, needsBatteryOut, optional = true;
        public string label;                         // Hebrew name of the slot
        public int screws;                           // screws that hold the part
        public string latch, latchLabel;             // "lever" (CPU socket), "clips" (RAM), "tabs" (battery pull tabs): closed while the part is in
        public string cover; public int coverScrews; // something in the way of the slot: PCIe slot covers, the M.2 heatsink, a shield plate
        public bool coverBack;                       // the cover goes back on after the part is installed (M.2 heatsink, shield)
    }

    public class DoorDef { public string obj, label; public int screws; public Side side = Side.Any; }
    public class CableDef { public string id, label, from, fromConn, to, toConn, kind = "power"; }

    public class DeviceDef
    {
        public string id, name, model, brand;
        public Cat cat;
        public List<SlotDef> slots = new();
        public List<DoorDef> doors = new();
        public List<CableDef> cables = new();
        public bool flips;                 // laptop/phone: can be turned over
        public float camDist = .75f;
        public SlotDef Slot(string id) => slots.FirstOrDefault(s => s.id == id);
        public CableDef Cable(string id) => cables.FirstOrDefault(c => c.id == id);
    }

    public class UpgradeDef { public string id, name, desc, icon, group; public int price, level; }

    public static class Catalog
    {
        public static readonly List<PartDef> Parts = new();
        public static readonly Dictionary<string, DeviceDef> Devices = new();
        public static readonly List<UpgradeDef> Upgrades = new();
        public static readonly string[] ShopCats = { "מעבדים", "לוחות אם", "זיכרון", "כרטיסי מסך", "אחסון", "ספקי כוח", "קירור", "חלקי לפטופים", "חלקי קונסולות", "חלקי טלפונים" };

        static readonly Dictionary<string, PartDef> byId = new();
        public static PartDef Part(string id) => id != null && byId.TryGetValue(id, out var p) ? p : null;

        /// What a part type is, in one line, for the build assistant and the part cards.
        public static readonly Dictionary<string, (string name, string what)> Types = new()
        {
            { "cpu", ("מעבד", "המוח של המחשב. יושב בתושבת שבלוח האם, לפי המשולש המוזהב בפינה.") },
            { "mb", ("לוח אם", "הלוח שמחבר את כל הרכיבים. מוברג למארז על גבי עמודוני פליז.") },
            { "cooler", ("קירור מעבד", "גוף קירור ומאוורר שיושבים על המעבד, עם משחה תרמית ביניהם.") },
            { "ram", ("זיכרון RAM", "מקלות זיכרון. נכנסים לחריצים ליד המעבד עד שהתפסים ננעלים.") },
            { "gpu", ("כרטיס מסך", "מייצר את התמונה. נכנס לחריץ PCIe הארוך ומוברג לגב המארז.") },
            { "m2", ("כונן M.2", "כונן SSD מהיר בצורת מקל. נכנס באלכסון לחריץ ומוברג בקצה.") },
            { "ssd", ("כונן SSD", "כונן 2.5 אינץ'. מוברג למגש וצריך כבל נתונים וכבל חשמל.") },
            { "hdd", ("כונן קשיח", "כונן מכני 3.5 אינץ'. הרבה מקום בזול, אבל איטי.") },
            { "psu", ("ספק כוח", "מספק חשמל לכל הרכיבים. מוברג לגב המארז מבפנים.") },
            { "fan", ("מאוורר מארז", "מזרים אוויר דרך המארז. מוברג בארבע פינות ומתחבר ללוח האם.") },
            { "laptop_battery", ("סוללת מחשב נייד", "מנתקים אותה ראשונה, לפני שנוגעים בכל רכיב אחר.") },
            { "laptop_ram", ("זיכרון SO-DIMM", "זיכרון קטן למחשב נייד. מוחזק בשני תפסי מתכת בצדדים.") },
            { "laptop_fan", ("מאוורר וקירור", "מאוורר עם צינור חום שיושב על המעבד. צריך משחה תרמית.") },
            { "laptop_keyboard", ("מקלדת", "מחוברת ללוח בכבל שטוח עדין.") },
            { "laptop_screen", ("מסך", "פאנל המסך. מוברג למכסה ומחובר בכבל תצוגה.") },
            { "laptop_wifi", ("כרטיס אלחוטי", "כרטיס Wi-Fi קטן עם שני כבלי אנטנה.") },
            { "laptop_dc", ("שקע טעינה", "השקע שאליו מתחבר המטען. מחובר ללוח בכבל קצר.") },
            { "console_fan", ("מאוורר קונסולה", "מאוורר גדול ששואב אוויר דרך גוף הקירור.") },
            { "console_heatsink", ("גוף קירור", "יושב על השבב הראשי עם משחה תרמית.") },
            { "hdmi_port", ("שקע HDMI", "מולחם ללוח. מוציאים ומחזירים עם מלחם.") },
            { "console_psu", ("ספק כוח פנימי", "ממיר את החשמל מהקיר למתח של הקונסולה.") },
            { "console_drive", ("כונן דיסקים", "קורא את דיסקי המשחקים. מחובר בכבל שטוח וכבל חשמל.") },
            { "stick_module", ("מודול סטיק", "הג'ויסטיק האנלוגי. מולחם ללוח הבקר.") },
            { "pad_battery", ("סוללת בקר", "סוללה נטענת קטנה עם מחבר.") },
            { "phone_screen", ("מסך טלפון", "מודבק למסגרת. מחממים, פותחים בזהירות ומנתקים את הכבל הגמיש.") },
            { "phone_shield", ("לוחית מגן", "לוחית מתכת שמכסה את המחברים. חמישה ברגים זעירים.") },
            { "phone_battery", ("סוללת טלפון", "מודבקת בפסי דבק. קודם מנתקים את המחבר, אחר כך מושכים את הפסים.") },
            { "phone_port", ("שקע טעינה", "לוחית קטנה עם שקע USB-C ומיקרופון.") },
            { "phone_camera", ("מצלמה", "מודול המצלמה הראשית עם כבל גמיש.") },
            { "phone_back", ("זכוכית אחורית", "מודבקת. מחממים ומרימים.") },
            { "phone_speaker", ("רמקול", "הרמקול התחתון, מוברג ליד שקע הטעינה.") },
            { "phone_vib", ("מנוע רטט", "מנוע קטן שמרעיד את הטלפון.") },
            { "paste", ("משחה תרמית", "ממלאת את הרווח בין המעבד לקירור. טיפה בגודל אפונה מספיקה.") },
        };
        public static string TypeName(string type) => Types.TryGetValue(type, out var t) ? t.name : type;

        static PartDef P(string id, string type, string name, string model, string cat, int price, int level = 1, int tier = 1)
        {
            var p = new PartDef { id = id, type = type, name = name, model = model, shopCat = cat, price = price, level = level, tier = tier, brand = name.Split(' ')[0] };
            Parts.Add(p); byId[id] = p; return p;
        }
        static PartDef Skin(this PartDef p, params string[] kv) { for (int i = 0; i + 1 < kv.Length; i += 2) p.skin[kv[i]] = kv[i + 1]; return p; }
        static PartDef S(this PartDef p, string spec, float stars = 4.5f) { p.Spec = spec; p.stars = stars; return p; }
        static PartDef Sub(this PartDef p, string sub) { p.sub = sub; return p; }
        static PartDef Set(this PartDef p, System.Action<PartDef> a) { a(p); return p; }

        static void Cpu(string id, string name, string socket, int cores, int watts, int perf, int price, int level, int tier, bool igpu, float stars)
        {
            bool amb = name.StartsWith("AMB");
            var p = P(id, "cpu", name, amb ? "cpu_amb" : "cpu_intol", "מעבדים", price, level, tier).S($"{cores} ליבות · {socket} · {watts}W" + (igpu ? " · גרפיקה מובנית" : ""), stars).Sub(socket);
            p.socket = socket; p.watts = watts; p.perf = perf; p.igpu = igpu ? 1 : 0;
            if (amb) p.Skin("M_LblCPU", "L_lbl_cpu_amb");
        }

        static void Mb(string id, string name, string form, string socket, string ram, int price, int level, int tier, string pcb, float stars)
        {
            var p = P(id, "mb", name, form == "mATX" ? "mb_matx" : "mb_atx", "לוחות אם", price, level, tier).S($"{form} · {socket} · {ram}", stars).Sub(socket);
            p.socket = socket; p.ramType = ram; p.form = form; p.watts = form == "ATX" ? 30 : 25;
            if (pcb != null) p.Skin("M_PCB_MB", pcb);
        }

        static void Ram(string id, string name, string type, int gb, int mhz, bool rgb, int price, int level, int tier, string lbl)
        {
            var p = P(id, "ram", name, "ram_ddr", "זיכרון", price, level, tier).S($"{gb}GB · {type} {mhz}" + (rgb ? " · RGB" : ""), rgb ? 4.7f : 4.4f).Sub(type);
            p.ramType = type; p.gb = gb; p.watts = 4 + gb / 16; p.rgb = rgb;
            if (lbl != null) p.Skin("M_LblRam", lbl);
        }

        static void Gpu(string id, string name, int vram, int watts, int perf, int fans, int price, int level, int tier, string shroud, float stars)
        {
            bool radian = name.Contains("Radian");
            var p = P(id, "gpu", name, fans == 3 ? "gpu_3fan" : "gpu_2fan", "כרטיסי מסך", price, level, tier).S($"{vram}GB · {watts}W" + (watts <= 75 ? " · בלי כבל חשמל" : ""), stars).Sub(radian ? "AMB Radian" : name.StartsWith("Intol") ? "Intol Ark" : "Nvidra");
            p.watts = watts; p.perf = perf; p.gb = vram;
            if (radian) p.Skin("M_LblGPU", "L_lbl_gpu_radian");
            if (shroud != null) p.Skin("M_Shroud", shroud);
        }

        static void Drive(string id, string type, string name, int gb, int perf, int price, int level, int tier, string lbl, float stars)
        {
            string size = gb >= 1000 ? (gb / 1000f).ToString("0.#") + "TB" : gb + "GB";
            string spec = type == "m2" ? $"NVMe M.2 · {size}" : type == "ssd" ? $"SSD 2.5\" · {size}" : $"HDD 3.5\" · {size} · 7200RPM";
            var p = P(id, type, name, type == "m2" ? "m2" : type == "ssd" ? "ssd25" : "hdd35", "אחסון", price, level, tier).S(spec, stars).Sub(type == "m2" ? "M.2 NVMe" : type == "ssd" ? "SSD 2.5\"" : "כונן קשיח");
            p.gb = gb; p.perf = perf; p.watts = type == "hdd" ? 8 : type == "m2" ? 5 : 3;
            if (lbl != null) p.Skin(type == "ssd" ? "M_LblSSD" : type == "m2" ? "M_LblM2" : "M_LblHDD", lbl);
        }

        static void Psu(string id, string name, int w, string cert, int price, int level, int tier, string lbl, float stars)
        {
            var p = P(id, "psu", name, "psu", "ספקי כוח", price, level, tier).S($"{w}W · 80+ {cert}", stars).Sub(w < 650 ? "עד 600W" : w < 900 ? "650-850W" : "1000W ומעלה");
            p.psu = w; if (lbl != null) p.Skin("M_LblPSU", lbl);
        }

        static Catalog()
        {
            // ---- CPUs: id, name, socket, cores, watts, perf, price, level, tier, igpu, stars
            Cpu("cpu_i3", "Intol Kore i3-12100", "LGA1700", 4, 60, 30, 420, 1, 1, true, 4.2f);
            Cpu("cpu_i5_12", "Intol Kore i5-12400", "LGA1700", 6, 65, 44, 620, 1, 1, true, 4.5f);
            Cpu("cpu_i5", "Intol Kore i5-13400", "LGA1700", 10, 95, 55, 780, 2, 2, true, 4.6f);
            Cpu("cpu_i5k", "Intol Kore i5-13600K", "LGA1700", 14, 125, 70, 1150, 6, 3, true, 4.7f);
            Cpu("cpu_i7", "Intol Kore i7-14700K", "LGA1700", 20, 180, 85, 1650, 9, 3, false, 4.8f);
            Cpu("cpu_i9", "Intol Kore i9-14900K", "LGA1700", 24, 250, 98, 2450, 14, 4, false, 4.8f);
            Cpu("cpu_r3_4", "AMB Raizen 3 4100", "AM4", 4, 65, 26, 290, 1, 1, false, 4.1f);
            Cpu("cpu_r5_4", "AMB Raizen 5 5600", "AM4", 6, 65, 42, 520, 1, 1, false, 4.6f);
            Cpu("cpu_r7_4", "AMB Raizen 7 5800X3D", "AM4", 8, 105, 74, 1290, 7, 3, false, 4.9f);
            Cpu("cpu_r5", "AMB Raizen 5 7600", "AM5", 6, 105, 62, 890, 3, 2, true, 4.7f);
            Cpu("cpu_r7", "AMB Raizen 7 7800X3D", "AM5", 8, 120, 90, 1690, 10, 3, true, 4.9f);
            Cpu("cpu_r9", "AMB Raizen 9 7950X", "AM5", 16, 170, 100, 2390, 15, 4, true, 4.8f);
            // ---- motherboards: id, name, form, socket, ram, price, level, tier, pcb skin, stars
            Mb("mb_h610", "Mikro H610M", "mATX", "LGA1700", "DDR4", 340, 1, 1, "M_PCB_MB2", 4.1f);
            Mb("mb_b760", "Titan B760", "ATX", "LGA1700", "DDR4", 620, 1, 2, "M_PCB_MB3", 4.3f);
            Mb("mb_z790", "ProBoard X770 Gamer", "ATX", "LGA1700", "DDR5", 990, 5, 3, null, 4.6f);
            Mb("mb_z790e", "ProBoard X770 Extreme", "ATX", "LGA1700", "DDR5", 1890, 13, 4, null, 4.8f);
            Mb("mb_a520", "Mikro A520M", "mATX", "AM4", "DDR4", 290, 1, 1, "M_PCB_MB2", 4.0f);
            Mb("mb_b550", "Titan B550", "ATX", "AM4", "DDR4", 480, 1, 2, "M_PCB_MB3", 4.3f);
            Mb("mb_b650", "Mikro B650M", "mATX", "AM5", "DDR5", 640, 3, 2, "M_PCB_MB2", 4.4f);
            Mb("mb_x670", "ProBoard X670 Elite", "ATX", "AM5", "DDR5", 1150, 8, 3, null, 4.7f);
            // ---- RAM: id, name, type, gb, mhz, rgb, price, level, tier, label skin
            Ram("ram_d4_8", "Kingstown Furie 8GB DDR4", "DDR4", 8, 3200, false, 110, 1, 1, "L_lbl_ram_kingstown");
            Ram("ram_d4_16", "Kingstown Furie 16GB DDR4", "DDR4", 16, 3200, false, 190, 1, 2, "L_lbl_ram_kingstown");
            Ram("ram_d4_16r", "Corsiar Venjeance RGB 16GB DDR4", "DDR4", 16, 3600, true, 250, 4, 2, null);
            Ram("ram_d4_32", "Kingstown Furie 32GB DDR4", "DDR4", 32, 3600, false, 380, 6, 3, "L_lbl_ram_kingstown");
            Ram("ram_d5_8", "Kingstown Furie 8GB DDR5", "DDR5", 8, 5200, false, 150, 3, 1, "L_lbl_ram_kingstown");
            Ram("ram_d5_16", "Corsiar Venjeance 16GB DDR5", "DDR5", 16, 6000, true, 260, 3, 2, null);
            Ram("ram_d5_32", "Corsiar Venjeance 32GB DDR5", "DDR5", 32, 6000, true, 480, 7, 3, null);
            Ram("ram_d5_48", "Corsiar Dominatrix 48GB DDR5", "DDR5", 48, 7200, true, 890, 13, 4, null);
            // ---- GPUs: id, name, vram, watts, perf, fans, price, level, tier, shroud skin, stars
            Gpu("gpu_1030", "Nvidra GeFarce GT 1030", 2, 30, 8, 2, 320, 1, 1, null, 3.9f);
            Gpu("gpu_3050", "Nvidra GeFarce RTZ 3050", 8, 130, 35, 2, 980, 1, 1, null, 4.3f);
            Gpu("gpu_4060", "Nvidra GeFarce RTZ 4060", 8, 115, 55, 2, 1350, 2, 2, null, 4.6f);
            Gpu("gpu_4060t", "Nvidra GeFarce RTZ 4060 Ti", 16, 165, 64, 2, 1890, 5, 2, "L_ShroudSilver", 4.5f);
            Gpu("gpu_4070", "Nvidra GeFarce RTZ 4070", 12, 200, 78, 3, 2450, 8, 3, "L_ShroudSilver", 4.8f);
            Gpu("gpu_4080", "Nvidra GeFarce RTZ 4080", 16, 320, 92, 3, 4690, 12, 4, null, 4.8f);
            Gpu("gpu_4090", "Nvidra GeFarce RTZ 4090", 24, 450, 100, 3, 7200, 16, 4, "L_ShroudWhite", 5f);
            Gpu("gpu_a750", "Intol Ark A750", 8, 190, 46, 2, 890, 3, 1, "L_ShroudSilver", 4.0f);
            Gpu("gpu_6600", "AMB Radian RX 6600", 8, 132, 44, 2, 890, 1, 1, "L_ShroudRed", 4.4f);
            Gpu("gpu_7600", "AMB Radian RX 7600", 8, 165, 50, 2, 1180, 2, 2, "L_ShroudRed", 4.5f);
            Gpu("gpu_7700", "AMB Radian RX 7700 XT", 12, 245, 72, 3, 1850, 7, 3, "L_ShroudRed", 4.6f);
            Gpu("gpu_7800", "AMB Radian RX 7800 XT", 16, 260, 82, 3, 2290, 9, 3, "L_ShroudRed", 4.7f);
            Gpu("gpu_7900", "AMB Radian RX 7900 XTX", 24, 355, 95, 3, 4190, 14, 4, "L_ShroudRed", 4.7f);
            // ---- storage: id, type, name, gb, perf, price, level, tier, label, stars
            Drive("ssd_250", "ssd", "Westorn Digit Green 250GB", 250, 35, 110, 1, 1, "L_lbl_ssd_westorn", 4.1f);
            Drive("ssd_500", "ssd", "Westorn Digit Blue 500GB", 500, 40, 170, 1, 1, "L_lbl_ssd_westorn", 4.4f);
            Drive("ssd_1t", "ssd", "Sumsang 870 Eva 1TB", 1000, 45, 310, 1, 2, null, 4.7f);
            Drive("ssd_2t", "ssd", "Sumsang 870 Eva 2TB", 2000, 45, 590, 6, 3, null, 4.7f);
            Drive("hdd_1t", "hdd", "Westorn Digit Blue 1TB", 1000, 12, 190, 1, 1, null, 4.0f);
            Drive("hdd_2t", "hdd", "Westorn Digit Black 2TB", 2000, 15, 290, 1, 2, null, 4.2f);
            Drive("hdd_4t", "hdd", "Seegate Barakuda 4TB", 4000, 16, 430, 5, 2, null, 4.3f);
            Drive("m2_256", "m2", "Kingstown NV2 256GB", 256, 60, 120, 1, 1, null, 4.1f);
            Drive("m2_512", "m2", "Kingstown NV2 512GB", 512, 70, 190, 1, 1, null, 4.3f);
            Drive("m2_1t", "m2", "Sumsang 990 Pro 1TB", 1000, 95, 420, 2, 2, null, 4.8f);
            Drive("m2_2t", "m2", "Sumsang 990 Pro 2TB", 2000, 95, 690, 6, 3, null, 4.8f);
            Drive("m2_4t", "m2", "Sumsang 990 Pro 4TB", 4000, 100, 1390, 12, 4, null, 4.9f);
            // ---- PSUs: id, name, watts, cert, price, level, tier, label, stars
            Psu("psu_450", "Coolermeister Elite 450", 450, "White", 170, 1, 1, "L_lbl_psu2", 3.8f);
            Psu("psu_550", "Corsiar RM550e", 550, "Bronze", 290, 1, 1, "L_lbl_psu2", 4.3f);
            Psu("psu_650", "Corsiar RM650e", 650, "Gold", 390, 2, 2, "L_lbl_psu2", 4.5f);
            Psu("psu_750", "Seasonix Focus GX-750", 750, "Gold", 520, 4, 2, null, 4.8f);
            Psu("psu_850", "Seasonix Focus GX-850", 850, "Gold", 650, 7, 3, null, 4.8f);
            Psu("psu_1000", "Seasonix Prime 1000", 1000, "Platinum", 890, 11, 4, null, 4.9f);
            Psu("psu_1200", "Seasonix Prime 1200", 1200, "Titanium", 1290, 15, 4, null, 4.9f);
            // ---- cooling
            P("cool_stock", "cooler", "Coolermeister Basic RGB", "cooler_stock", "קירור", 90, 1, 1).S("קירור בסיסי · עד 95W", 3.9f).Sub("קירור מעבד").Set(c => { c.cool = 95; c.watts = 3; c.socket = "ANY"; c.rgb = true; });
            P("cool_tower", "cooler", "Be Quiet-ish Dark Rock 4", "cooler_tower", "קירור", 290, 2, 2).S("קירור מגדל · עד 200W", 4.8f).Sub("קירור מעבד").Set(c => { c.cool = 200; c.watts = 4; c.socket = "ANY"; c.rgb = true; });
            P("cool_tower2", "cooler", "Noktua NH-D15 Chromax", "cooler_tower", "קירור", 520, 9, 4).S("קירור מגדל כפול · עד 280W", 4.9f).Sub("קירור מעבד").Set(c => { c.cool = 280; c.watts = 5; c.socket = "ANY"; });
            P("fan_basic", "fan", "Fantex F120 Basic", "fan120", "קירור", 35, 1, 1).S("מאוורר מארז 120mm", 4.1f).Sub("מאווררי מארז").Set(c => { c.watts = 2; });
            P("fan_120", "fan", "Fantex F120 RGB", "fan120", "קירור", 60, 1, 2).S("מאוורר מארז 120mm · RGB", 4.4f).Sub("מאווררי מארז").Set(c => { c.watts = 3; c.rgb = true; });
            P("fan_quiet", "fan", "Noktua NF-A12 Chromax", "fan120", "קירור", 120, 6, 3).S("מאוורר שקט במיוחד 120mm", 4.9f).Sub("מאווררי מארז").Set(c => { c.watts = 2; });
            P("paste", "paste", "משחה תרמית Arktik MX-5", null, "קירור", 35, 1, 1).S("מזרק 4 גרם · 6 מריחות", 4.8f).Sub("משחה תרמית");
            // ---- laptop parts
            const string L = "חלקי לפטופים";
            P("lap_bat", "laptop_battery", "סוללה ללפטופ LB-56A", "laptop_battery", L, 260, 3).S("56Wh · 11.4V", 4.4f).Sub("סוללות").Set(c => c.fits = "laptop");
            P("lap_ram8", "laptop_ram", "Kingstown SO-DIMM 8GB", "ram_sodimm", L, 120, 3).S("8GB · DDR4 SO-DIMM", 4.5f).Sub("זיכרון").Set(c => { c.fits = "laptop"; c.gb = 8; c.ramType = "SO4"; });
            P("lap_ram16", "laptop_ram", "Kingstown SO-DIMM 16GB", "ram_sodimm", L, 210, 3, 2).S("16GB · DDR4 SO-DIMM", 4.6f).Sub("זיכרון").Set(c => { c.fits = "laptop"; c.gb = 16; c.ramType = "SO4"; });
            P("lap_ram32", "laptop_ram", "Corsiar SO-DIMM 32GB", "ram_sodimm", L, 420, 8, 3).S("32GB · DDR4 SO-DIMM", 4.7f).Sub("זיכרון").Set(c => { c.fits = "laptop"; c.gb = 32; c.ramType = "SO4"; });
            P("lap_fan", "laptop_fan", "מאוורר וצינור חום ללפטופ", "laptop_fan", L, 140, 3).S("כולל צינור חום", 4.2f).Sub("קירור").Set(c => c.fits = "laptop");
            P("lap_kb", "laptop_keyboard", "מקלדת ללפטופ (עברית/אנגלית)", "laptop_keyboard", L, 180, 3).S("פריסה עברית", 4.3f).Sub("מקלדות").Set(c => c.fits = "laptop");
            P("lap_screen", "laptop_screen", "מסך 15.6\" FHD ללפטופ", "laptop_screen", L, 420, 3).S("IPS · 1920×1080", 4.4f).Sub("מסכים").Set(c => c.fits = "laptop");
            P("lap_wifi", "laptop_wifi", "כרטיס Wi-Fi 6 AX210", "proc_wifi", L, 95, 4).S("Wi-Fi 6 · Bluetooth 5.2", 4.5f).Sub("תקשורת").Set(c => c.fits = "laptop");
            P("lap_dc", "laptop_dc", "שקע טעינה ללפטופ עם כבל", "proc_dcjack", L, 60, 4).S("4.5mm · כולל כבל", 4.2f).Sub("שקעים").Set(c => c.fits = "laptop");
            // ---- console parts
            const string K = "חלקי קונסולות";
            P("con_fan_pb", "console_fan", "מאוורר לקונסולה 120mm", "console_fan", K, 160, 5).S("מאוורר רדיאלי מקורי", 4.4f).Sub("קירור").Set(c => c.fits = "console");
            P("con_hs", "console_heatsink", "גוף קירור לקונסולה", "console_heatsink", K, 190, 5).S("נחושת ואלומיניום", 4.3f).Sub("קירור").Set(c => c.fits = "console");
            P("con_hdmi", "hdmi_port", "שקע HDMI 2.1 לקונסולה", "port_hdmi", K, 70, 5).S("דורש הלחמה", 4.5f).Sub("שקעים").Set(c => c.fits = "console");
            P("con_psu", "console_psu", "ספק כוח פנימי לקונסולה", "proc_conpsu", K, 240, 6).S("350W · מקורי", 4.4f).Sub("חשמל").Set(c => c.fits = "console");
            P("con_drive", "console_drive", "כונן דיסקים Blu-Ray לקונסולה", "proc_condrive", K, 310, 6).S("Blu-Ray 4K", 4.3f).Sub("כוננים").Set(c => c.fits = "console");
            P("con_stick", "stick_module", "מודול סטיק לבקר", "stick_module", K, 45, 5).S("חיישן Hall ללא סחיפה", 4.7f).Sub("בקרים").Set(c => c.fits = "controller");
            P("pad_bat", "pad_battery", "סוללה לבקר 1560mAh", "proc_padbat", K, 55, 5).S("ליתיום · 1560mAh", 4.4f).Sub("בקרים").Set(c => c.fits = "controller");
            // ---- phone parts
            const string T = "חלקי טלפונים";
            P("ph_screen_g", "phone_screen", "מסך OLED ל-Galaxi S23", "phone_screen", T, 690, 7).S("OLED 6.1\" מקורי", 4.5f).Sub("מסכים").Set(c => c.fits = "galaxi");
            P("ph_screen_a", "phone_screen", "מסך OLED ל-aPhone 14", "phone_screen", T, 790, 7).S("OLED 6.1\"", 4.4f).Sub("מסכים").Set(c => c.fits = "aphone");
            P("ph_bat_g", "phone_battery", "סוללה ל-Galaxi S23", "phone_battery", T, 180, 7).S("3900mAh", 4.5f).Sub("סוללות").Set(c => c.fits = "galaxi");
            P("ph_bat_a", "phone_battery", "סוללה ל-aPhone 14", "phone_battery", T, 210, 7).S("3279mAh", 4.4f).Sub("סוללות").Set(c => c.fits = "aphone");
            P("ph_port", "phone_port", "שקע טעינה USB-C עם כבל גמיש", "phone_port", T, 90, 7).S("מתאים לשני הדגמים", 4.3f).Sub("שקעים").Set(c => c.fits = "phone");
            P("ph_cam", "phone_camera", "מודול מצלמה ראשית 50MP", "phone_camera", T, 260, 7).S("50MP · ייצוב אופטי", 4.4f).Sub("מצלמות").Set(c => c.fits = "phone");
            P("ph_back_g", "phone_back", "זכוכית אחורית ל-Galaxi S23", "phone_back", T, 120, 7).S("כולל דבק", 4.2f).Sub("גב").Set(c => c.fits = "galaxi");
            P("ph_back_a", "phone_back", "זכוכית אחורית ל-aPhone 14", "phone_back", T, 150, 7).S("כולל דבק", 4.2f).Sub("גב").Set(c => c.fits = "aphone").Skin("M_BackGlass", "M_PlasticWhite", "M_LblPhone", "L_lbl_aphone");
            P("ph_speaker", "phone_speaker", "רמקול תחתון לטלפון", "proc_phspeaker", T, 70, 8).S("רמקול ראשי", 4.3f).Sub("שמע").Set(c => c.fits = "phone");
            P("ph_vib", "phone_vib", "מנוע רטט לטלפון", "proc_phvib", T, 50, 8).S("מנוע ליניארי", 4.3f).Sub("שמע").Set(c => c.fits = "phone");
            P("ph_shield", "phone_shield", "לוחית מגן לטלפון", "proc_phshield", T, 30, 7).S("כולל ברגים", 4.0f).Sub("גב").Set(c => c.fits = "phone");

            BuildDevices();
            BuildUpgrades();
        }

        static SlotDef Sl(DeviceDef d, string id, string type, string anchor, string label, string parent = null)
        {
            var s = new SlotDef { id = id, type = type, anchor = anchor, label = label, parent = parent };
            d.slots.Add(s); return s;
        }
        static SlotDef B(this SlotDef s, params string[] b) { s.blockedBy = b; return s; }
        static SlotDef Cb(this SlotDef s, params string[] c) { s.cables = c; return s; }
        static SlotDef On(this SlotDef s, Side side) { s.side = side; return s; }
        static SlotDef Scr(this SlotDef s, int n) { s.screws = n; return s; }
        static SlotDef Latch(this SlotDef s, string kind, string label) { s.latch = kind; s.latchLabel = label; return s; }
        static SlotDef Cover(this SlotDef s, string label, int screws, bool back) { s.cover = label; s.coverScrews = screws; s.coverBack = back; return s; }
        static SlotDef Req(this SlotDef s) { s.optional = false; return s; }
        static void Cable(DeviceDef d, string id, string label, string from, string fromConn, string to, string toConn, string kind = "power") =>
            d.cables.Add(new CableDef { id = id, label = label, from = from, fromConn = fromConn, to = to, toConn = toConn, kind = kind });

        static void BuildDevices()
        {
            // ---- desktop tower
            var pc = new DeviceDef { id = "pc", name = "מחשב נייח", model = "case_tower", cat = Cat.Desktop, camDist = 1.0f, brand = "Fantex" };
            pc.doors.Add(new DoorDef { obj = "door_side", label = "פנל צד", screws = 4 });
            Sl(pc, "mb", "mb", "slot_mb", "לוח אם").B("cpu", "cooler", "ram_0", "ram_1", "ram_2", "ram_3", "gpu", "m2").Cb("atx", "cpu8", "fp", "sata_d_ssd", "sata_d_hdd", "fan_cpu", "fan_f0", "fan_f1", "fan_r").Scr(6).Req();
            Sl(pc, "cpu", "cpu", "slot_cpu", "מעבד", "mb").B("cooler").Latch("lever", "ידית התושבת").Req();
            var cooler = Sl(pc, "cooler", "cooler", "slot_cooler", "קירור מעבד", "mb").Cb("fan_cpu").Scr(4).Req(); cooler.paste = true;
            for (int i = 0; i < 4; i++) Sl(pc, "ram_" + i, "ram", "slot_ram_" + i, "זיכרון " + (i + 1), "mb").Latch("clips", "תפסי החריץ");
            Sl(pc, "gpu", "gpu", "slot_gpu", "כרטיס מסך", "mb").Cb("pcie").Scr(2).Cover("כיסויי החריצים בגב המארז", 2, false);
            Sl(pc, "m2", "m2", "slot_m2", "כונן M.2", "mb").B("gpu").Scr(1).Cover("גוף הקירור של ה-M.2", 1, true);
            Sl(pc, "psu", "psu", "slot_psu", "ספק כוח").Cb("atx", "cpu8", "pcie", "sata_p_ssd", "sata_p_hdd").Scr(4).Req();
            Sl(pc, "ssd", "ssd", "slot_ssd", "כונן SSD").Cb("sata_d_ssd", "sata_p_ssd").Scr(2);
            Sl(pc, "hdd", "hdd", "slot_hdd", "כונן קשיח").Cb("sata_d_hdd", "sata_p_hdd").Scr(2);
            Sl(pc, "fan_f0", "fan", "slot_fan_f0", "מאוורר קדמי תחתון").Cb("fan_f0").Scr(4);
            Sl(pc, "fan_f1", "fan", "slot_fan_f1", "מאוורר קדמי עליון").Cb("fan_f1").Scr(4);
            Sl(pc, "fan_r", "fan", "slot_fan_r", "מאוורר אחורי").Cb("fan_r").Scr(4);
            Cable(pc, "atx", "כבל 24 פין ללוח האם", "psu", "conn_out", "mb", "conn_atx");
            Cable(pc, "cpu8", "כבל 8 פין למעבד", "psu", "conn_out", "mb", "conn_cpu");
            Cable(pc, "pcie", "כבל חשמל לכרטיס המסך", "psu", "conn_out", "gpu", "conn_pcie");
            Cable(pc, "sata_p_ssd", "כבל חשמל SATA לכונן ה-SSD", "psu", "conn_out", "ssd", "conn_pwr");
            Cable(pc, "sata_d_ssd", "כבל נתונים SATA לכונן ה-SSD", "mb", "conn_sata", "ssd", "conn_data", "data");
            Cable(pc, "sata_p_hdd", "כבל חשמל SATA לכונן הקשיח", "psu", "conn_out", "hdd", "conn_pwr");
            Cable(pc, "sata_d_hdd", "כבל נתונים SATA לכונן הקשיח", "mb", "conn_sata1", "hdd", "conn_data", "data");
            Cable(pc, "fan_cpu", "כבל מאוורר המעבד, למחבר CPU_FAN", "cooler", "conn_fan", "mb", "conn_fan_cpu", "fan");
            Cable(pc, "fan_f0", "כבל המאוורר הקדמי התחתון", "fan_f0", "conn_fan", "mb", "conn_fan1", "fan");
            Cable(pc, "fan_f1", "כבל המאוורר הקדמי העליון", "fan_f1", "conn_fan", "mb", "conn_fan2", "fan");
            Cable(pc, "fan_r", "כבל המאוורר האחורי", "fan_r", "conn_fan", "mb", "conn_fan3", "fan");
            Cable(pc, "fp", "כבל כפתור ההפעלה (פנל קדמי)", "case", "conn_fp_case", "mb", "conn_fp", "data");
            Devices[pc.id] = pc;

            // ---- laptop
            var lap = new DeviceDef { id = "laptop", name = "מחשב נייד", model = "laptop", cat = Cat.Laptop, flips = true, camDist = .68f, brand = "Lenoro" };
            lap.doors.Add(new DoorDef { obj = "door_bottom", label = "מכסה תחתון", screws = 8, side = Side.Bottom });
            Sl(lap, "battery", "laptop_battery", "slot_battery", "סוללה").On(Side.Bottom).Cb("batt").Scr(2).Req();
            Sl(lap, "ram_0", "laptop_ram", "slot_ram_0", "זיכרון עליון").On(Side.Bottom).Latch("clips", "תפסי הזיכרון").electric = true;
            Sl(lap, "ram_1", "laptop_ram", "slot_ram_1", "זיכרון תחתון").On(Side.Bottom).B("ram_0").Latch("clips", "תפסי הזיכרון").electric = true;
            Sl(lap, "ssd", "m2", "slot_ssd", "כונן SSD").On(Side.Bottom).Scr(1).Req().electric = true;
            var lf = Sl(lap, "fan", "laptop_fan", "slot_fan", "מאוורר וקירור").On(Side.Bottom).Cb("fan").Scr(3).Req(); lf.paste = true; lf.electric = true;
            Sl(lap, "wifi", "laptop_wifi", "slot_wifi", "כרטיס אלחוטי").On(Side.Bottom).Cb("ant").Scr(1).Req().electric = true;
            Sl(lap, "dc", "laptop_dc", "slot_dc", "שקע טעינה").On(Side.Bottom).Cb("dc").Scr(1).Req().electric = true;
            var kb = Sl(lap, "keyboard", "laptop_keyboard", "slot_keyboard", "מקלדת").On(Side.Top).Cb("kb").Req(); kb.needsBatteryOut = true;
            var sc = Sl(lap, "screen", "laptop_screen", "slot_screen", "מסך").On(Side.Top).Cb("lcd").Scr(4).Req(); sc.needsBatteryOut = true;
            Cable(lap, "batt", "מחבר הסוללה", "battery", "conn_batt", "case", "conn_batt_board");
            Cable(lap, "fan", "כבל המאוורר", "fan", "conn_fan", "case", "conn_fan_board", "fan");
            Cable(lap, "ant", "כבלי האנטנה", "wifi", "conn_ant", "case", "conn_ant_board", "data");
            Cable(lap, "dc", "כבל שקע הטעינה", "dc", "conn_dc", "case", "conn_dc_board");
            Cable(lap, "kb", "הכבל השטוח של המקלדת", "keyboard", "conn_kb", "case", "conn_kb_board", "flex");
            Cable(lap, "lcd", "כבל התצוגה", "screen", "conn_lcd", "case", "conn_lcd_board", "flex");
            Devices[lap.id] = lap;

            // ---- consoles
            foreach (var (id, name, model, brand) in new[] { ("pb5", "PlayBox 5", "console_pb5", "Sonyx"), ("xs", "XStation", "console_xs", "Mikrosoft") })
            {
                var c = new DeviceDef { id = id, name = name, model = model, cat = Cat.Console, camDist = .6f, brand = brand };
                c.doors.Add(new DoorDef { obj = "door_top", label = "מעטפת עליונה", screws = 4 });
                Sl(c, "fan", "console_fan", "slot_fan", "מאוורר").Cb("fan").Scr(2).Req();
                var hs = Sl(c, "heatsink", "console_heatsink", "slot_heatsink", "גוף קירור").B("fan").Scr(4).Req(); hs.paste = true;
                var h = Sl(c, "hdmi", "hdmi_port", "slot_hdmi", "שקע HDMI").Req(); h.fasten = "solder";
                Sl(c, "ssd", "m2", "slot_ssd", "חריץ SSD להרחבה").Scr(1).Cover("מכסה חריץ ה-SSD", 1, true);
                Sl(c, "psu", "console_psu", "slot_cpsu", "ספק כוח פנימי").Cb("pwr").Scr(2).Req();
                Sl(c, "drive", "console_drive", "slot_drive", "כונן דיסקים").Cb("odd").Scr(2).Req();
                Cable(c, "fan", "כבל המאוורר", "fan", "conn_fan", "case", "conn_fan_board", "fan");
                Cable(c, "pwr", "כבל ספק הכוח ללוח", "psu", "conn_pwr", "case", "conn_pwr_board");
                Cable(c, "odd", "הכבל השטוח של כונן הדיסקים", "drive", "conn_odd", "case", "conn_odd_board", "flex");
                Devices[id] = c;
            }
            var pad = new DeviceDef { id = "pad", name = "בקר משחק", model = "gamepad", cat = Cat.Controller, camDist = .34f, brand = "Sonyx" };
            pad.doors.Add(new DoorDef { obj = "door_top", label = "מעטפת הבקר", screws = 4 });
            var sl = Sl(pad, "stick_l", "stick_module", "slot_stick_l", "סטיק שמאלי").Req(); sl.fasten = "solder";
            var sr = Sl(pad, "stick_r", "stick_module", "slot_stick_r", "סטיק ימני").Req(); sr.fasten = "solder";
            Sl(pad, "battery", "pad_battery", "slot_padbat", "סוללת הבקר").Cb("batt").Req();
            Cable(pad, "batt", "מחבר הסוללה", "battery", "conn_batt", "case", "conn_batt_board");
            Devices[pad.id] = pad;

            // ---- phones
            foreach (var (id, name, model, brand) in new[] { ("galaxi", "Galaxi S23", "phone_galaxi", "Sumsang"), ("aphone", "aPhone 14", "phone_aphone", "Orange") })
            {
                var p = new DeviceDef { id = id, name = name, model = model, cat = Cat.Phone, flips = true, camDist = .27f, brand = brand };
                var s = Sl(p, "screen", "phone_screen", "slot_screen", "מסך").On(Side.Front).Cb("lcd").Req(); s.fasten = "heat"; s.electric = true; s.hinge = true;
                Sl(p, "shield", "phone_shield", "slot_shield", "לוחית מגן").On(Side.Front).B("screen").Scr(5).Req();
                var b = Sl(p, "battery", "phone_battery", "slot_battery", "סוללה").On(Side.Front).B("screen").Cb("batt").Latch("tabs", "פסי הדבק").Req(); b.electric = true;
                var po = Sl(p, "port", "phone_port", "slot_port", "שקע טעינה").On(Side.Front).B("screen", "speaker").Cb("portflex").Scr(2).Req(); po.electric = true;
                var ca = Sl(p, "camera", "phone_camera", "slot_camera", "מצלמה").On(Side.Front).B("screen", "shield").Cb("camflex").Req(); ca.electric = true;
                var sp = Sl(p, "speaker", "phone_speaker", "slot_speaker", "רמקול").On(Side.Front).B("screen").Scr(2).Req(); sp.electric = true;
                var vb = Sl(p, "vib", "phone_vib", "slot_vib", "מנוע רטט").On(Side.Front).B("screen").Scr(1).Req(); vb.electric = true;
                var bk = Sl(p, "back", "phone_back", "slot_back", "זכוכית אחורית").On(Side.Back).Req(); bk.fasten = "heat";
                Cable(p, "batt", "מחבר הסוללה", "battery", "conn_batt", "case", "dyn_battconn", "flex");
                Cable(p, "lcd", "הכבל הגמיש של המסך", "screen", "conn_lcd", "case", "conn_lcd_board", "flex");
                Cable(p, "camflex", "הכבל הגמיש של המצלמה", "camera", "conn_cam", "case", "conn_cam_board", "flex");
                Cable(p, "portflex", "הכבל הגמיש של שקע הטעינה", "port", "conn_port", "case", "conn_port_board", "flex");
                Devices[id] = p;
            }
        }

        static void BuildUpgrades()
        {
            void U(string id, string name, string desc, string icon, int price, int level, string group) => Upgrades.Add(new UpgradeDef { id = id, name = name, desc = desc, icon = icon, price = price, level = level, group = group });
            // tools
            U("air", "מדחס אוויר", "ניקוי אבק מהיר פי 4 מהמברשת", "air", 350, 1, "כלים");
            U("meter", "מולטימטר", "בדיקת ספקי כוח, סוללות, שקעים ומאווררים", "meter", 250, 2, "כלים");
            U("driver", "מברגה חשמלית", "לחיצה אחת משחררת או מבריגה את כל הברגים של החלק", "wrench", 450, 3, "כלים");
            U("post", "כרטיס בדיקת POST", "מציג קוד שגיאה שמצביע על החלק התקול במחשב נייח", "post", 400, 3, "כלים");
            U("thermal", "מצלמה תרמית", "רואים איזה רכיב מתחמם יותר מדי כשהמכשיר דולק", "camera", 900, 4, "כלים");
            U("solder", "תחנת הלחמה", "הלחמה ושחרור של שקעים פי 2 מהר יותר", "solder", 700, 5, "כלים");
            U("usbtest", "בודק USB ומתחים", "מודד את זרם הטעינה בטלפונים ובבקרים בלי לפתוח אותם", "power", 1200, 8, "כלים");
            U("magnifier", "מיקרוסקופ דיגיטלי", "בדיקה ויזואלית מגלה קבלים נפוחים, שריפות וקורוזיה", "zoom", 2500, 10, "כלים");
            // lab
            U("shelves", "מדפים ואחסון", "מקום ל-40 חלקים נוספים במלאי", "shelf", 600, 2, "מעבדה");
            U("bench2", "שולחן עבודה שני", "עוד עמדה: שני מכשירים פתוחים במקביל ועבודה פתוחה נוספת", "bench", 1500, 4, "מעבדה");
            U("stock", "מחסן חלקים", "מקום ל-80 חלקים נוספים והנחה של 5% בחנות", "box", 3500, 9, "מעבדה");
            U("bench3", "שולחן עבודה שלישי", "עמדה שלישית ועוד עבודה פתוחה", "bench", 7000, 11, "מעבדה");
            U("biglab", "הרחבת המעבדה", "מעבדה גדולה יותר: עוד הזמנה כל יום ולקוחות עסקיים", "home", 16000, 15, "מעבדה");
            U("authorized", "מעבדה מורשית", "הסמכה רשמית מהיצרנים ושלט בכניסה: +15% לתשלום על כל עבודה", "check", 25000, 18, "מעבדה");
            U("branch", "סניף שני בלוד", "טכנאי שכיר מפעיל סניף נוסף: ₪600 הכנסה בכל יום", "truck", 60000, 20, "מעבדה");
            U("express", "מנוי משלוחים", "משלוח אקספרס בחצי מחיר", "truck", 1800, 6, "מעבדה");
            // decorations: each adds reputation, shown in the lab
            U("decor1", "צמחים ומדף ספרים", "המעבדה נראית מזמינה יותר: +5% לתשלום", "home", 500, 3, "עיצוב");
            U("decor2", "שלט ניאון", "שלט מואר עם שם המעבדה: +5% לתשלום", "star", 1200, 6, "עיצוב");
            U("decor3", "פינת קפה", "מכונת קפה וכורסה ללקוחות: +5% לתשלום", "coin", 2600, 8, "עיצוב");
            U("decor4", "קיר תעודות ופוסטרים", "תעודות הסמכה ופוסטרים של חומרה: +5% לתשלום", "chart", 4500, 12, "עיצוב");
            U("decor5", "תאורת RGB ורצפה חדשה", "פסי לד וריצוף חדש: +10% לתשלום", "upgrade", 12000, 17, "עיצוב");
        }

        public static readonly int[] CategoryLevel = { 1, 3, 5, 5, 7 };
        public static string CatName(Cat c) => c switch { Cat.Desktop => "מחשבים נייחים", Cat.Laptop => "מחשבים ניידים", Cat.Console => "קונסולות משחק", Cat.Controller => "בקרים", _ => "טלפונים חכמים" };

        /// Can this part go into this slot of this device (type and family only; electrical rules live in Rules).
        public static bool Fits(PartDef p, SlotDef s, DeviceDef d)
        {
            if (p.type != s.type) return false;
            if (p.fits == null) return true;
            if (p.fits == "phone") return d.cat == Cat.Phone;
            if (p.fits == "console") return d.cat == Cat.Console;
            return p.fits == d.id || (p.fits == "laptop" && d.cat == Cat.Laptop) || (p.fits == "controller" && d.cat == Cat.Controller);
        }
    }
}
