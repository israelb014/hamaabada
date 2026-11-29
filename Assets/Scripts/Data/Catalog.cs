using System.Collections.Generic;
using System.Linq;

namespace Hamaabada
{
    public enum Cat { Desktop, Laptop, Console, Controller, Phone }

    /// One item that can be bought, installed and owned. Brand names are parodies.
    public class PartDef
    {
        public string id, type, name, model, shopCat;
        public int price, level = 1;
        public Dictionary<string, string> skin = new();
        public string socket, ramType, form, fits;   // fits: device family for device-specific parts
        public int watts, psu, gb, perf, cool, igpu;
        public float stars = 4.5f;
        public bool rgb;
        public string Spec;   // one-line Hebrew spec shown on cards
    }

    public enum Side { Any, Front, Back, Top, Bottom }

    public class SlotDef
    {
        public string id, type, anchor, parent;      // parent = slot whose part carries the anchor
        public string[] blockedBy = new string[0];   // slots that must be empty (or opened, for hinge slots)
        public string[] cables = new string[0];      // cables that must be disconnected before removal
        public Side side = Side.Any;
        public string fasten;                        // null, "heat" or "solder"
        public bool paste, electric, hinge, needsBatteryOut, optional = true;
        public string label;                         // Hebrew name of the slot
    }

    public class DoorDef { public string obj, label; public int screws; public Side side = Side.Any; }
    public class CableDef { public string id, label, from, fromConn, to, toConn; }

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
    }

    public class UpgradeDef { public string id, name, desc, icon; public int price, level; }

    public static class Catalog
    {
        public static readonly List<PartDef> Parts = new();
        public static readonly Dictionary<string, DeviceDef> Devices = new();
        public static readonly List<UpgradeDef> Upgrades = new();
        public static readonly string[] ShopCats = { "מעבדים", "כרטיסי מסך", "זיכרון", "אחסון", "ספקי כוח", "לוחות אם", "קירור", "מארזים", "חלקי לפטופים", "חלקי קונסולות", "חלקי טלפונים" };

        public static PartDef Part(string id) => Parts.FirstOrDefault(p => p.id == id);

        static PartDef P(string id, string type, string name, string model, string cat, int price, int level = 1)
        {
            var p = new PartDef { id = id, type = type, name = name, model = model, shopCat = cat, price = price, level = level };
            Parts.Add(p); return p;
        }
        static PartDef Skin(this PartDef p, params string[] kv) { for (int i = 0; i + 1 < kv.Length; i += 2) p.skin[kv[i]] = kv[i + 1]; return p; }
        static PartDef S(this PartDef p, string spec, float stars = 4.5f) { p.Spec = spec; p.stars = stars; return p; }

        static Catalog()
        {
            // ---- CPUs
            P("cpu_i3", "cpu", "Intol Kore i3-12100", "cpu_intol", "מעבדים", 420).S("4 ליבות · LGA1700 · 60W", 4.2f).Set(c => { c.socket = "LGA1700"; c.watts = 60; c.perf = 30; c.igpu = 1; });
            P("cpu_i5", "cpu", "Intol Kore i5-13400", "cpu_intol", "מעבדים", 780).S("10 ליבות · LGA1700 · 95W", 4.6f).Set(c => { c.socket = "LGA1700"; c.watts = 95; c.perf = 55; c.igpu = 1; });
            P("cpu_i7", "cpu", "Intol Kore i7-14700K", "cpu_intol", "מעבדים", 1650, 2).S("20 ליבות · LGA1700 · 180W", 4.8f).Set(c => { c.socket = "LGA1700"; c.watts = 180; c.perf = 85; });
            P("cpu_r5_4", "cpu", "AMB Raizen 5 5600", "cpu_amb", "מעבדים", 520).S("6 ליבות · AM4 · 65W", 4.6f).Set(c => { c.socket = "AM4"; c.watts = 65; c.perf = 42; }).Skin("M_LblCPU", "L_lbl_cpu_amb");
            P("cpu_r5", "cpu", "AMB Raizen 5 7600", "cpu_amb", "מעבדים", 890).S("6 ליבות · AM5 · 105W", 4.7f).Set(c => { c.socket = "AM5"; c.watts = 105; c.perf = 62; c.igpu = 1; }).Skin("M_LblCPU", "L_lbl_cpu_amb");
            P("cpu_r7", "cpu", "AMB Raizen 7 7800X", "cpu_amb", "מעבדים", 1580, 2).S("8 ליבות · AM5 · 120W", 4.9f).Set(c => { c.socket = "AM5"; c.watts = 120; c.perf = 88; }).Skin("M_LblCPU", "L_lbl_cpu_amb");
            // ---- motherboards
            P("mb_z790", "mb", "ProBoard X770 Gamer", "mb_atx", "לוחות אם", 990).S("ATX · LGA1700 · DDR5", 4.6f).Set(c => { c.socket = "LGA1700"; c.ramType = "DDR5"; c.form = "ATX"; c.watts = 30; });
            P("mb_b760", "mb", "Titan B760", "mb_atx", "לוחות אם", 620).S("ATX · LGA1700 · DDR4", 4.3f).Set(c => { c.socket = "LGA1700"; c.ramType = "DDR4"; c.form = "ATX"; c.watts = 25; }).Skin("M_PCB_MB", "M_PCB_MB3");
            P("mb_b650", "mb", "Mikro B650M", "mb_matx", "לוחות אם", 640).S("mATX · AM5 · DDR5", 4.4f).Set(c => { c.socket = "AM5"; c.ramType = "DDR5"; c.form = "mATX"; c.watts = 25; }).Skin("M_PCB_MB", "M_PCB_MB2");
            P("mb_x670", "mb", "ProBoard X670 Elite", "mb_atx", "לוחות אם", 1150, 2).S("ATX · AM5 · DDR5", 4.7f).Set(c => { c.socket = "AM5"; c.ramType = "DDR5"; c.form = "ATX"; c.watts = 30; });
            P("mb_b550", "mb", "Titan B550", "mb_atx", "לוחות אם", 480).S("ATX · AM4 · DDR4", 4.3f).Set(c => { c.socket = "AM4"; c.ramType = "DDR4"; c.form = "ATX"; c.watts = 25; }).Skin("M_PCB_MB", "M_PCB_MB3");
            // ---- RAM
            P("ram_d4_8", "ram", "Kingstown Furie 8GB DDR4", "ram_ddr", "זיכרון", 110).S("8GB · DDR4 3200", 4.4f).Set(c => { c.ramType = "DDR4"; c.gb = 8; c.watts = 4; }).Skin("M_LblRam", "L_lbl_ram_kingstown");
            P("ram_d4_16", "ram", "Kingstown Furie 16GB DDR4", "ram_ddr", "זיכרון", 190).S("16GB · DDR4 3200", 4.6f).Set(c => { c.ramType = "DDR4"; c.gb = 16; c.watts = 5; }).Skin("M_LblRam", "L_lbl_ram_kingstown");
            P("ram_d5_16", "ram", "Corsiar Venjeance 16GB DDR5", "ram_ddr", "זיכרון", 260).S("16GB · DDR5 6000 · RGB", 4.7f).Set(c => { c.ramType = "DDR5"; c.gb = 16; c.watts = 6; c.rgb = true; });
            P("ram_d5_32", "ram", "Corsiar Venjeance 32GB DDR5", "ram_ddr", "זיכרון", 480, 2).S("32GB · DDR5 6000 · RGB", 4.8f).Set(c => { c.ramType = "DDR5"; c.gb = 32; c.watts = 8; c.rgb = true; });
            // ---- GPUs
            P("gpu_3050", "gpu", "Nvidra GeFarce RTZ 3050", "gpu_2fan", "כרטיסי מסך", 980).S("8GB · 130W", 4.3f).Set(c => { c.watts = 130; c.perf = 35; });
            P("gpu_4060", "gpu", "Nvidra GeFarce RTZ 4060", "gpu_2fan", "כרטיסי מסך", 1350).S("8GB · 115W", 4.6f).Set(c => { c.watts = 115; c.perf = 55; });
            P("gpu_4070", "gpu", "Nvidra GeFarce RTZ 4070", "gpu_3fan", "כרטיסי מסך", 2450, 2).S("12GB · 200W", 4.8f).Set(c => { c.watts = 200; c.perf = 78; }).Skin("M_Shroud", "L_ShroudSilver");
            P("gpu_7600", "gpu", "AMB Radian RX 7600", "gpu_2fan", "כרטיסי מסך", 1180).S("8GB · 165W", 4.5f).Set(c => { c.watts = 165; c.perf = 50; }).Skin("M_LblGPU", "L_lbl_gpu_radian", "M_Shroud", "L_ShroudRed");
            P("gpu_7800", "gpu", "AMB Radian RX 7800 XT", "gpu_3fan", "כרטיסי מסך", 2290, 2).S("16GB · 260W", 4.7f).Set(c => { c.watts = 260; c.perf = 82; }).Skin("M_LblGPU", "L_lbl_gpu_radian", "M_Shroud", "L_ShroudRed");
            P("gpu_4090", "gpu", "Nvidra GeFarce RTZ 4090", "gpu_3fan", "כרטיסי מסך", 7200, 4).S("24GB · 450W", 5f).Set(c => { c.watts = 450; c.perf = 100; }).Skin("M_Shroud", "L_ShroudWhite");
            // ---- storage
            P("ssd_500", "ssd", "Westorn Digit Blue 500GB", "ssd25", "אחסון", 170).S("SSD 2.5\" · 500GB", 4.4f).Set(c => { c.gb = 500; c.watts = 3; c.perf = 40; }).Skin("M_LblSSD", "L_lbl_ssd_westorn");
            P("ssd_1t", "ssd", "Sumsang 870 Eva 1TB", "ssd25", "אחסון", 310).S("SSD 2.5\" · 1TB", 4.7f).Set(c => { c.gb = 1000; c.watts = 3; c.perf = 45; });
            P("hdd_2t", "hdd", "Westorn Digit Black 2TB", "hdd35", "אחסון", 290).S("HDD 3.5\" · 2TB · 7200RPM", 4.2f).Set(c => { c.gb = 2000; c.watts = 8; c.perf = 15; });
            P("m2_1t", "m2", "Sumsang 990 Pro 1TB", "m2", "אחסון", 420).S("NVMe M.2 · 1TB", 4.8f).Set(c => { c.gb = 1000; c.watts = 5; c.perf = 95; });
            P("m2_2t", "m2", "Sumsang 990 Pro 2TB", "m2", "אחסון", 690, 2).S("NVMe M.2 · 2TB", 4.8f).Set(c => { c.gb = 2000; c.watts = 6; c.perf = 95; });
            P("m2_512", "m2", "Kingstown NV2 512GB", "m2", "אחסון", 190).S("NVMe M.2 · 512GB", 4.3f).Set(c => { c.gb = 512; c.watts = 4; c.perf = 70; });
            // ---- PSUs
            P("psu_550", "psu", "Corsiar RM550e", "psu", "ספקי כוח", 290).S("550W · 80+ Bronze", 4.3f).Set(c => { c.psu = 550; }).Skin("M_LblPSU", "L_lbl_psu2");
            P("psu_750", "psu", "Seasonix Focus GX-750", "psu", "ספקי כוח", 520).S("750W · 80+ Gold", 4.8f).Set(c => { c.psu = 750; });
            P("psu_1000", "psu", "Seasonix Prime 1000", "psu", "ספקי כוח", 890, 3).S("1000W · 80+ Platinum", 4.9f).Set(c => { c.psu = 1000; });
            // ---- cooling
            P("cool_stock", "cooler", "Coolermeister Basic RGB", "cooler_stock", "קירור", 90).S("מאוורר בסיסי · עד 95W", 3.9f).Set(c => { c.cool = 95; c.watts = 3; c.socket = "ANY"; });
            P("cool_tower", "cooler", "Be Quiet-ish Dark Rock 4", "cooler_tower", "קירור", 290).S("קירור מגדל · עד 200W", 4.8f).Set(c => { c.cool = 200; c.watts = 4; c.socket = "ANY"; });
            P("fan_120", "fan", "Fantex F120 RGB", "fan120", "קירור", 60).S("מאוורר מארז 120mm", 4.4f).Set(c => { c.watts = 3; c.rgb = true; });
            P("paste", "paste", "משחה תרמית Arktik MX-5", null, "קירור", 35).S("מזרק 4 גרם · ל-6 מריחות", 4.8f);
            // ---- cases (free build and replacements)
            P("case_fantex", "case", "Fantex Eclipse G360", "case_tower", "מארזים", 420).S("ATX · זכוכית מחוסמת", 4.6f).Set(c => { c.form = "ATX"; });
            // ---- laptop parts
            P("lap_bat", "laptop_battery", "סוללה ללפטופ LB-56A", "laptop_battery", "חלקי לפטופים", 260, 3).S("56Wh · 11.4V", 4.4f).Set(c => c.fits = "laptop");
            P("lap_ram8", "laptop_ram", "Kingstown SO-DIMM 8GB", "ram_sodimm", "חלקי לפטופים", 120, 3).S("8GB · DDR4 SO-DIMM", 4.5f).Set(c => { c.fits = "laptop"; c.gb = 8; c.ramType = "SO4"; });
            P("lap_ram16", "laptop_ram", "Kingstown SO-DIMM 16GB", "ram_sodimm", "חלקי לפטופים", 210, 3).S("16GB · DDR4 SO-DIMM", 4.6f).Set(c => { c.fits = "laptop"; c.gb = 16; c.ramType = "SO4"; });
            P("lap_fan", "laptop_fan", "מאוורר + צלעות קירור ללפטופ", "laptop_fan", "חלקי לפטופים", 140, 3).S("כולל צינור חום", 4.2f).Set(c => c.fits = "laptop");
            P("lap_kb", "laptop_keyboard", "מקלדת ללפטופ (עברית/אנגלית)", "laptop_keyboard", "חלקי לפטופים", 180, 3).S("פריסה עברית", 4.3f).Set(c => c.fits = "laptop");
            P("lap_screen", "laptop_screen", "מסך 15.6\" FHD ללפטופ", "laptop_screen", "חלקי לפטופים", 420, 3).S("IPS · 1920×1080", 4.4f).Set(c => c.fits = "laptop");
            // ---- console parts
            P("con_fan_pb", "console_fan", "מאוורר ל-PlayBox 5", "console_fan", "חלקי קונסולות", 160, 5).S("מאוורר מקורי", 4.4f).Set(c => c.fits = "console");
            P("con_hs", "console_heatsink", "גוף קירור לקונסולה", "console_heatsink", "חלקי קונסולות", 190, 5).S("נחושת + אלומיניום", 4.3f).Set(c => c.fits = "console");
            P("con_hdmi", "hdmi_port", "שקע HDMI 2.1 לקונסולה", "port_hdmi", "חלקי קונסולות", 70, 5).S("דורש הלחמה", 4.5f).Set(c => c.fits = "console");
            P("con_stick", "stick_module", "מודול סטיק לבקר", "stick_module", "חלקי קונסולות", 45, 5).S("חיישן Hall ללא סחיפה", 4.7f).Set(c => c.fits = "controller");
            // ---- phone parts
            P("ph_screen_g", "phone_screen", "מסך OLED ל-Galaxi S23", "phone_screen", "חלקי טלפונים", 690, 7).S("OLED 6.1\" מקורי", 4.5f).Set(c => c.fits = "galaxi");
            P("ph_screen_a", "phone_screen", "מסך ל-aPhone 14", "phone_screen", "חלקי טלפונים", 790, 7).S("OLED 6.1\"", 4.4f).Set(c => c.fits = "aphone");
            P("ph_bat_g", "phone_battery", "סוללה ל-Galaxi S23", "phone_battery", "חלקי טלפונים", 180, 7).S("3900mAh", 4.5f).Set(c => c.fits = "galaxi");
            P("ph_bat_a", "phone_battery", "סוללה ל-aPhone 14", "phone_battery", "חלקי טלפונים", 210, 7).S("3279mAh", 4.4f).Set(c => c.fits = "aphone");
            P("ph_port", "phone_port", "שקע טעינה USB-C עם כבל גמיש", "phone_port", "חלקי טלפונים", 90, 7).S("מתאים לשני הדגמים", 4.3f).Set(c => c.fits = "phone");
            P("ph_cam", "phone_camera", "מודול מצלמה ראשית", "phone_camera", "חלקי טלפונים", 260, 7).S("50MP", 4.4f).Set(c => c.fits = "phone");
            P("ph_back_g", "phone_back", "זכוכית אחורית ל-Galaxi S23", "phone_back", "חלקי טלפונים", 120, 7).S("כולל דבק", 4.2f).Set(c => c.fits = "galaxi");
            P("ph_back_a", "phone_back", "זכוכית אחורית ל-aPhone 14", "phone_back", "חלקי טלפונים", 150, 7).S("כולל דבק", 4.2f).Set(c => c.fits = "aphone").Skin("M_BackGlass", "M_PlasticWhite", "M_LblPhone", "L_lbl_aphone");

            BuildDevices();
            BuildUpgrades();
        }

        static PartDef Set(this PartDef p, System.Action<PartDef> a) { a(p); return p; }

        static SlotDef Sl(DeviceDef d, string id, string type, string anchor, string label, string parent = null)
        {
            var s = new SlotDef { id = id, type = type, anchor = anchor, label = label, parent = parent };
            d.slots.Add(s); return s;
        }
        static SlotDef B(this SlotDef s, params string[] b) { s.blockedBy = b; return s; }
        static SlotDef Cb(this SlotDef s, params string[] c) { s.cables = c; return s; }
        static SlotDef On(this SlotDef s, Side side) { s.side = side; return s; }

        static void BuildDevices()
        {
            // ---- desktop tower
            var pc = new DeviceDef { id = "pc", name = "מחשב נייח", model = "case_tower", cat = Cat.Desktop, camDist = 1.1f, brand = "Fantex" };
            pc.doors.Add(new DoorDef { obj = "door_side", label = "דלת צד", screws = 2 });
            Sl(pc, "mb", "mb", "slot_mb", "לוח אם").B("cpu", "cooler", "ram_0", "ram_1", "ram_2", "ram_3", "gpu", "m2").Cb("atx", "cpu8", "sata").optional = false;
            Sl(pc, "cpu", "cpu", "slot_cpu", "מעבד", "mb").B("cooler").optional = false;
            var cooler = Sl(pc, "cooler", "cooler", "slot_cooler", "קירור מעבד", "mb"); cooler.paste = true; cooler.optional = false;
            for (int i = 0; i < 4; i++) Sl(pc, "ram_" + i, "ram", "slot_ram_" + i, "זיכרון " + (i + 1), "mb");
            Sl(pc, "gpu", "gpu", "slot_gpu", "כרטיס מסך", "mb").Cb("pcie");
            Sl(pc, "m2", "m2", "slot_m2", "כונן M.2", "mb").B("gpu");
            Sl(pc, "psu", "psu", "slot_psu", "ספק כוח").Cb("atx", "cpu8", "pcie", "sata").optional = false;
            Sl(pc, "ssd", "ssd", "slot_ssd", "כונן SSD").Cb("sata");
            Sl(pc, "hdd", "hdd", "slot_hdd", "כונן קשיח").Cb("sata");
            Sl(pc, "fan_f0", "fan", "slot_fan_f0", "מאוורר קדמי 1");
            Sl(pc, "fan_f1", "fan", "slot_fan_f1", "מאוורר קדמי 2");
            Sl(pc, "fan_r", "fan", "slot_fan_r", "מאוורר אחורי");
            pc.cables.Add(new CableDef { id = "atx", label = "כבל 24 פין ללוח האם", from = "psu", fromConn = "conn_out", to = "mb", toConn = "conn_atx" });
            pc.cables.Add(new CableDef { id = "cpu8", label = "כבל 8 פין למעבד", from = "psu", fromConn = "conn_out", to = "mb", toConn = "conn_cpu" });
            pc.cables.Add(new CableDef { id = "pcie", label = "כבל חשמל לכרטיס המסך", from = "psu", fromConn = "conn_out", to = "gpu", toConn = "conn_pcie" });
            pc.cables.Add(new CableDef { id = "sata", label = "כבל SATA לכונן", from = "mb", fromConn = "conn_sata", to = "storage", toConn = "conn_data" });
            Devices[pc.id] = pc;

            // ---- laptop
            var lap = new DeviceDef { id = "laptop", name = "מחשב נייד", model = "laptop", cat = Cat.Laptop, flips = true, camDist = .8f, brand = "Lenoro" };
            lap.doors.Add(new DoorDef { obj = "door_bottom", label = "מכסה תחתון", screws = 8, side = Side.Bottom });
            Sl(lap, "battery", "laptop_battery", "slot_battery", "סוללה").On(Side.Bottom).optional = false;
            Sl(lap, "ram_0", "laptop_ram", "slot_ram_0", "זיכרון עליון").On(Side.Bottom).B("battery");
            Sl(lap, "ram_1", "laptop_ram", "slot_ram_1", "זיכרון תחתון").On(Side.Bottom).B("battery", "ram_0");
            Sl(lap, "ssd", "m2", "slot_ssd", "כונן SSD").On(Side.Bottom).B("battery").optional = false;
            var lf = Sl(lap, "fan", "laptop_fan", "slot_fan", "מאוורר וקירור").On(Side.Bottom).B("battery"); lf.paste = true; lf.optional = false;
            var kb = Sl(lap, "keyboard", "laptop_keyboard", "slot_keyboard", "מקלדת").On(Side.Top); kb.needsBatteryOut = true; kb.optional = false;
            var sc = Sl(lap, "screen", "laptop_screen", "slot_screen", "מסך").On(Side.Top); sc.needsBatteryOut = true; sc.optional = false;
            Devices[lap.id] = lap;

            // ---- consoles
            foreach (var (id, name, model, brand) in new[] { ("pb5", "PlayBox 5", "console_pb5", "Sonyx"), ("xs", "XStation", "console_xs", "Mikrosoft") })
            {
                var c = new DeviceDef { id = id, name = name, model = model, cat = Cat.Console, camDist = .65f, brand = brand };
                c.doors.Add(new DoorDef { obj = "door_top", label = "מעטפת עליונה", screws = 4 });
                Sl(c, "fan", "console_fan", "slot_fan", "מאוורר").optional = false;
                var hs = Sl(c, "heatsink", "console_heatsink", "slot_heatsink", "גוף קירור").B("fan"); hs.paste = true; hs.optional = false;
                var h = Sl(c, "hdmi", "hdmi_port", "slot_hdmi", "שקע HDMI"); h.fasten = "solder"; h.optional = false;
                Sl(c, "ssd", "m2", "slot_ssd", "חריץ SSD להרחבה");
                Devices[id] = c;
            }
            var pad = new DeviceDef { id = "pad", name = "בקר משחק", model = "gamepad", cat = Cat.Controller, camDist = .38f, brand = "Sonyx" };
            pad.doors.Add(new DoorDef { obj = "door_top", label = "מעטפת הבקר", screws = 4 });
            Sl(pad, "stick_l", "stick_module", "slot_stick_l", "סטיק שמאלי").optional = false;
            Sl(pad, "stick_r", "stick_module", "slot_stick_r", "סטיק ימני").optional = false;
            Devices[pad.id] = pad;

            // ---- phones
            foreach (var (id, name, model, brand) in new[] { ("galaxi", "Galaxi S23", "phone_galaxi", "Sumsang"), ("aphone", "aPhone 14", "phone_aphone", "Orange") })
            {
                var p = new DeviceDef { id = id, name = name, model = model, cat = Cat.Phone, flips = true, camDist = .32f, brand = brand };
                var s = Sl(p, "screen", "phone_screen", "slot_screen", "מסך").On(Side.Front); s.fasten = "heat"; s.electric = true; s.hinge = true; s.optional = false;
                var b = Sl(p, "battery", "phone_battery", "slot_battery", "סוללה").On(Side.Front).B("screen"); b.electric = true; b.optional = false;
                var po = Sl(p, "port", "phone_port", "slot_port", "שקע טעינה").On(Side.Front).B("screen"); po.electric = true; po.fasten = "solder"; po.optional = false;
                var ca = Sl(p, "camera", "phone_camera", "slot_camera", "מצלמה").On(Side.Front).B("screen"); ca.electric = true; ca.optional = false;
                var bk = Sl(p, "back", "phone_back", "slot_back", "זכוכית אחורית").On(Side.Back); bk.fasten = "heat"; bk.optional = false;
                Devices[id] = p;
            }
        }

        static void BuildUpgrades()
        {
            void U(string id, string name, string desc, string icon, int price, int level) => Upgrades.Add(new UpgradeDef { id = id, name = name, desc = desc, icon = icon, price = price, level = level });
            U("air", "מדחס אוויר", "ניקוי אבק מהיר פי 4 מהמברשת", "air", 350, 1);
            U("meter", "מולטימטר", "בדיקת ספקי כוח, סוללות, שקעים ומאווררים", "meter", 250, 2);
            U("bench2", "שולחן עבודה שני", "עוד עמדה: שני מכשירים פתוחים במקביל", "bench", 1500, 2);
            U("shelves", "מדפים ואחסון", "מקום ל-40 חלקים נוספים במלאי", "shelf", 600, 2);
            U("post", "כרטיס בדיקת POST", "מציג קוד שגיאה שמצביע על החלק התקול במחשב נייח", "post", 400, 3);
            U("decor1", "עיצוב: צמחים ומדף ספרים", "המעבדה נראית מזמינה יותר: +5% לתשלום", "home", 500, 3);
            U("thermal", "מצלמה תרמית", "רואים איזה רכיב מתחמם יותר מדי כשהמכשיר דולק", "camera", 900, 4);
            U("solder", "תחנת הלחמה", "החלפת שקעים מהירה ונקייה", "solder", 700, 5);
            U("decor2", "שלט ניאון ותאורת לד", "שלט מואר עם שם המעבדה: +5% לתשלום", "star", 1200, 6);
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
