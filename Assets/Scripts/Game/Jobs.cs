using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    /// Customers, job generation, evaluation on return and the step-by-step hint line.
    public static class Jobs
    {
        static readonly string[] First = { "יוסי", "מיכל", "אבי", "נועה", "דני", "שירה", "רונן", "טל", "איתי", "הילה", "משה", "ליאור", "עדי", "גיל", "מאיה", "עומר", "רחל", "אלון", "יעל", "סאמר", "מוחמד", "אולגה", "דימה", "אורית", "שלומי", "נתנאל", "אביטל", "עמית", "חן", "ויקטוריה", "יוסף", "רינה", "בן", "קרן" };
        static readonly string[] Last = { "כהן", "לוי", "מזרחי", "פרץ", "ביטון", "אברהם", "דהן", "אוחיון", "פרידמן", "שטרן", "אזולאי", "גבאי", "וקנין", "רוזן", "חדד", "סויסה", "אלמוג", "שמעוני", "קפלן", "חורי", "עבאס", "פטרוב", "קוזלוב", "בן דוד", "אשכנזי", "ממן", "טייב", "סלים" };
        static readonly string[] Cities = { "רמלה", "לוד", "רחובות", "מודיעין", "נס ציונה", "ראשון לציון", "באר יעקב", "שוהם", "יבנה", "גדרה", "קריית עקרון", "גני תקווה" };

        class Kind
        {
            public string id; public Cat cat; public int labor, xp, level = 1, deadline = 2;
            public string[] texts; public string[] faults; public bool clear;
            public System.Func<string[]> pick;   // optional: random fault choice
        }

        static readonly List<Kind> kinds = new()
        {
            // desktops
            new Kind { id = "pc_clean", cat = Cat.Desktop, labor = 180, xp = 40, clear = true, faults = new[] { "dust", "paste:cooler" },
                texts = new[] { "היי, תנקה לי את המחשב מאבק ותחליף משחה תרמית? הוא מרעיש נורא", "אפשר טיפול תקופתי למחשב? ניקוי אבק והחלפת משחה" } },
            new Kind { id = "pc_overheat", cat = Cat.Desktop, labor = 220, xp = 55, faults = new[] { "dust", "paste:cooler" },
                texts = new[] { "המחשב נכבה אחרי עשר דקות של משחק", "המאוורר מרעיש כמו מטוס והמחשב נכבה לבד באמצע עבודה", "המחשב נהיה רותח ונכבה. מה קורה איתו?" } },
            new Kind { id = "pc_ram", cat = Cat.Desktop, labor = 160, xp = 50, faults = new[] { "broken:ram_0" },
                texts = new[] { "המחשב קורס עם מסך כחול כמה פעמים ביום", "המחשב נהיה איטי, ואני רואה שיש פחות זיכרון ממה שקניתי" } },
            new Kind { id = "pc_psu", cat = Cat.Desktop, labor = 170, xp = 50, faults = new[] { "broken:psu" },
                texts = new[] { "לחצתי על כפתור ההדלקה ושום דבר לא קורה", "היה ריח של שרוף ומאז המחשב לא נדלק בכלל" } },
            new Kind { id = "pc_gpu", cat = Cat.Desktop, labor = 200, xp = 60, level = 2, faults = new[] { "broken:gpu" },
                texts = new[] { "היו פסים על המסך ועכשיו אין תמונה בכלל", "המחשב דולק, המאווררים עובדים, אבל המסך כותב 'אין אות'" } },
            new Kind { id = "pc_ssd", cat = Cat.Desktop, labor = 190, xp = 55, faults = new[] { "broken:ssd", "noos" },
                texts = new[] { "כתוב לי 'לא נמצא התקן אתחול', ואין לי גיבוי. תחליף כונן ותתקין מערכת", "המחשב לא מוצא את הכונן. צריך כונן חדש ומערכת הפעלה" } },
            new Kind { id = "pc_virus", cat = Cat.Desktop, labor = 120, xp = 35, clear = false, faults = new[] { "virus" },
                texts = new[] { "המחשב איטי נורא וקופצות לי פרסומות כל הזמן", "הבן שלי הוריד משהו ומאז המחשב מלא חלונות מוזרים" } },
            new Kind { id = "pc_os", cat = Cat.Desktop, labor = 100, xp = 30, clear = true, faults = new[] { "noos" },
                texts = new[] { "הרכבתי מחשב חדש, תתקין לי מערכת הפעלה בבקשה", "צריך פירמוט והתקנה נקייה של מערכת ההפעלה" } },
            new Kind { id = "pc_ramup", cat = Cat.Desktop, labor = 120, xp = 45, clear = true, faults = new[] { "ram:32" },
                texts = new[] { "תוסיף לי זיכרון, אני רוצה לפחות 32GB לעריכת וידאו", "המחשב נתקע עם הרבה כרטיסיות בכרום. תשדרג ל-32GB זיכרון" } },
            new Kind { id = "pc_storage", cat = Cat.Desktop, labor = 110, xp = 40, clear = true, faults = new[] { "storage:1500" },
                texts = new[] { "נגמר לי המקום. תוסיף כונן כך שיהיו לפחות 1.5TB בסך הכל", "צריך עוד מקום למשחקים, לפחות 1.5TB ביחד" } },
            new Kind { id = "pc_gpuup", cat = Cat.Desktop, labor = 250, xp = 70, level = 2, clear = true, faults = new[] { "gpu:75" },
                texts = new[] { "רוצה כרטיס מסך חזק לגיימינג, משהו ברמה של RTZ 4070 ומעלה", "תשדרג לי את כרטיס המסך, המשחקים החדשים לא רצים" } },
            new Kind { id = "pc_fan", cat = Cat.Desktop, labor = 140, xp = 40, faults = new[] { "broken:fan_f0" },
                texts = new[] { "יש רעש של שקשוק מהמחשב ומאוורר אחד לא מסתובב", "אחד המאווררים מקדימה תקוע" } },
            new Kind { id = "pc_mb", cat = Cat.Desktop, labor = 320, xp = 90, level = 3, faults = new[] { "broken:mb" },
                texts = new[] { "המאווררים מסתובבים אבל אין תמונה ואין שום צפצוף", "המחשב 'דולק' אבל לא עושה כלום" } },
            // laptops
            new Kind { id = "lap_bat", cat = Cat.Laptop, labor = 140, xp = 50, level = 3, clear = true, faults = new[] { "broken:battery" },
                texts = new[] { "הלפטופ לא מחזיק סוללה בכלל, רק על חשמל. תחליף לי סוללה", "הסוללה של המחשב הנייד מתה" } },
            new Kind { id = "lap_kb", cat = Cat.Laptop, labor = 160, xp = 55, level = 3, faults = new[] { "broken:keyboard" },
                texts = new[] { "שפכתי קפה על המקלדת וחצי מהמקשים לא עובדים", "כמה מקשים במקלדת הפסיקו לעבוד" } },
            new Kind { id = "lap_screen", cat = Cat.Laptop, labor = 200, xp = 60, level = 3, clear = true, faults = new[] { "broken:screen" },
                texts = new[] { "הלפטופ נפל והמסך נסדק", "יש סדק גדול במסך של המחשב הנייד" } },
            new Kind { id = "lap_heat", cat = Cat.Laptop, labor = 170, xp = 55, level = 3, faults = new[] { "dust", "paste:fan" },
                texts = new[] { "הלפטופ רותח והמאוורר מרעיש כל הזמן", "המחשב הנייד נכבה כשאני משחק" } },
            new Kind { id = "lap_up", cat = Cat.Laptop, labor = 120, xp = 45, level = 3, clear = true, faults = new[] { "ram:16" },
                texts = new[] { "הלפטופ איטי, תשדרג לי זיכרון ל-16GB לפחות", "צריך יותר זיכרון בלפטופ, לפחות 16GB" } },
            new Kind { id = "lap_ssd", cat = Cat.Laptop, labor = 160, xp = 55, level = 4, faults = new[] { "broken:ssd", "noos" },
                texts = new[] { "המחשב הנייד כותב שאין כונן", "הלפטופ לא עולה, מסך שחור עם הודעה באנגלית" } },
            // consoles and controllers
            new Kind { id = "con_heat", cat = Cat.Console, labor = 180, xp = 60, level = 5, faults = new[] { "dust", "paste:heatsink" },
                texts = new[] { "הקונסולה נכבית באמצע משחק ומרעישה מאוד", "הפלייבוקס של הילדים רותח ונכבה" } },
            new Kind { id = "con_fan", cat = Cat.Console, labor = 170, xp = 55, level = 5, faults = new[] { "broken:fan" },
                texts = new[] { "המאוורר של הקונסולה עושה רעש של שקשוק ואז היא נכבית", "יש רעש גירוד מהקונסולה" } },
            new Kind { id = "con_hdmi", cat = Cat.Console, labor = 220, xp = 70, level = 5, clear = true, faults = new[] { "broken:hdmi" },
                texts = new[] { "אין תמונה בטלוויזיה, הכבל נתקע והחיבור נשבר", "שקע ה-HDMI של הקונסולה רופף ואין תמונה" } },
            new Kind { id = "con_ssd", cat = Cat.Console, labor = 100, xp = 40, level = 5, clear = true, faults = new[] { "storage:1500" },
                texts = new[] { "אין מקום למשחקים, תוסיף לי SSD להרחבה", "צריך עוד אחסון בקונסולה" } },
            new Kind { id = "pad_drift", cat = Cat.Controller, labor = 90, xp = 35, level = 5, faults = new[] { "broken:stick_l" },
                texts = new[] { "השלט זז לבד, הדמות הולכת שמאלה בלי שאני נוגע", "יש סחיפה בסטיק של הבקר" } },
            new Kind { id = "pad_drift2", cat = Cat.Controller, labor = 90, xp = 35, level = 5, faults = new[] { "broken:stick_r" },
                texts = new[] { "המצלמה במשחק זזה לבד", "הסטיק הימני של הבקר לא חוזר למרכז" } },
            // phones
            new Kind { id = "ph_screen", cat = Cat.Phone, labor = 220, xp = 65, level = 7, clear = true, faults = new[] { "broken:screen" },
                texts = new[] { "הטלפון נפל והמסך מנופץ", "המסך סדוק ולא מגיב למגע בצד" } },
            new Kind { id = "ph_bat", cat = Cat.Phone, labor = 160, xp = 55, level = 7, clear = true, faults = new[] { "broken:battery" },
                texts = new[] { "הסוללה נגמרת תוך שעתיים והטלפון קצת התנפח", "תחליף לי סוללה בטלפון בבקשה" } },
            new Kind { id = "ph_port", cat = Cat.Phone, labor = 150, xp = 55, level = 7, faults = new[] { "broken:port" },
                texts = new[] { "הטלפון לא נטען, צריך להזיז את הכבל כדי שיתפוס", "הטלפון לא נטען בכלל" } },
            new Kind { id = "ph_back", cat = Cat.Phone, labor = 120, xp = 45, level = 7, clear = true, faults = new[] { "broken:back" },
                texts = new[] { "הזכוכית מאחורה נשברה", "נפל לי הטלפון על הגב והזכוכית האחורית התנפצה" } },
            new Kind { id = "ph_cam", cat = Cat.Phone, labor = 170, xp = 55, level = 8, faults = new[] { "broken:camera" },
                texts = new[] { "המצלמה מצלמת מטושטש ולפעמים רק שחור", "המצלמה הראשית לא עובדת" } },
        };

        static readonly Dictionary<Cat, string> tutorialKind = new() { { Cat.Desktop, "pc_clean" }, { Cat.Laptop, "lap_bat" }, { Cat.Console, "con_heat" }, { Cat.Controller, "pad_drift" }, { Cat.Phone, "ph_bat" } };

        public static bool Unlocked(SaveData s, Cat c) => s.free || s.level >= Catalog.CategoryLevel[(int)c];

        // ------------------------------------------------------------ devices
        static PartInst NewPart(SaveData s, string def) => new PartInst { uid = "p" + (s.nextId++), def = def };

        public static DeviceState NewDevice(SaveData s, string defId, int tier)
        {
            var d = new DeviceState { uid = "d" + (s.nextId++), def = defId };
            var D = d.D;
            foreach (var door in D.doors) d.doors.Add(new DoorState { obj = door.obj, screwsOut = new bool[door.screws] });
            void Put(string slot, string part) { if (part != null) d.S(slot).part = NewPart(s, part); }
            switch (D.cat)
            {
                case Cat.Desktop:
                    string[][] builds =
                    {
                        new[] { "mb_b760", "cpu_i3", "cool_stock", "ram_d4_8", "ram_d4_8", null, "ssd_500", "psu_550", null },
                        new[] { "mb_b550", "cpu_r5_4", "cool_stock", "ram_d4_16", "ram_d4_16", "gpu_3050", "ssd_1t", "psu_550", null },
                        new[] { "mb_b650", "cpu_r5", "cool_tower", "ram_d5_16", "ram_d5_16", "gpu_7600", "ssd_500", "psu_750", "m2_1t" },
                        new[] { "mb_z790", "cpu_i5", "cool_tower", "ram_d5_16", "ram_d5_16", "gpu_4060", "ssd_1t", "psu_750", "m2_512" },
                        new[] { "mb_z790", "cpu_i7", "cool_tower", "ram_d5_32", "ram_d5_32", "gpu_4070", "ssd_1t", "psu_750", "m2_2t" },
                    };
                    var b = builds[Mathf.Clamp(tier, 0, builds.Length - 1)];
                    Put("mb", b[0]); Put("cpu", b[1]); Put("cooler", b[2]); Put("ram_0", b[3]); Put("ram_2", b[4]); Put("gpu", b[5]);
                    Put("ssd", b[6]); Put("psu", b[7]); Put("m2", b[8]);
                    Put("fan_f0", "fan_120"); Put("fan_r", "fan_120"); if (tier >= 2) Put("fan_f1", "fan_120");
                    d.SetPaste("cooler", 1);
                    d.cables.AddRange(Rules.NeededCables(d));
                    break;
                case Cat.Laptop:
                    Put("battery", "lap_bat"); Put("ram_0", "lap_ram8"); if (tier > 1) Put("ram_1", "lap_ram8");
                    Put("ssd", "m2_512"); Put("fan", "lap_fan"); Put("keyboard", "lap_kb"); Put("screen", "lap_screen");
                    d.SetPaste("fan", 1); d.flipped = true;
                    break;
                case Cat.Console:
                    Put("fan", "con_fan_pb"); Put("heatsink", "con_hs"); Put("hdmi", "con_hdmi"); d.SetPaste("heatsink", 1);
                    break;
                case Cat.Controller:
                    Put("stick_l", "con_stick"); Put("stick_r", "con_stick");
                    break;
                case Cat.Phone:
                    bool g = defId == "galaxi";
                    Put("screen", g ? "ph_screen_g" : "ph_screen_a"); Put("battery", g ? "ph_bat_g" : "ph_bat_a"); Put("port", "ph_port");
                    Put("camera", "ph_cam"); Put("back", g ? "ph_back_g" : "ph_back_a");
                    break;
            }
            d.dust = Random.Range(.05f, .25f);
            return d;
        }

        // ------------------------------------------------------------ offers
        public static void DailyOffers(SaveData s)
        {
            foreach (var j in s.jobs.Where(j => j.status == "offered" && s.day - j.dayOffered >= 2)) j.status = "expired";
            int count = Mathf.Clamp(2 + s.level / 3, 2, 4);
            var cats = new List<Cat>();
            foreach (Cat c in System.Enum.GetValues(typeof(Cat))) if (Unlocked(s, c)) cats.Add(c);
            for (int i = 0; i < count; i++)
            {
                // a category reached for the first time gets its tutorial job first
                Cat cat = cats.FirstOrDefault(c => !s.tutorials.Contains(c.ToString()) && !s.jobs.Any(j => j.cat == c && j.tutorial && j.status != "expired" && j.status != "declined"));
                bool tut = !s.tutorials.Contains(cat.ToString()) && !s.jobs.Any(j => j.cat == cat && j.tutorial && j.status != "expired" && j.status != "declined");
                if (!tut) cat = cats[Random.Range(0, cats.Count)];
                Offer(s, cat, tut);
            }
        }

        public static Job Offer(SaveData s, Cat cat, bool tutorial, string kindId = null)
        {
            var pool = kinds.Where(k => k.cat == cat && k.level <= Mathf.Max(s.level, s.free ? 99 : 1)).ToList();
            var k = kindId != null ? kinds.First(x => x.id == kindId) : tutorial ? kinds.First(x => x.id == tutorialKind[cat]) : pool[Random.Range(0, pool.Count)];
            string devId = cat switch { Cat.Desktop => "pc", Cat.Laptop => "laptop", Cat.Console => Random.value < .5f ? "pb5" : "xs", Cat.Controller => "pad", _ => Random.value < .5f ? "galaxi" : "aphone" };
            int tier = Random.Range(0, Mathf.Clamp(1 + s.level, 2, 5));
            if (k.id == "pc_gpuup" || k.id == "pc_ramup") tier = Mathf.Min(tier, 2);
            if (k.id == "pc_gpu" && tier == 0) tier = 1;
            if (k.id == "pc_storage") tier = Mathf.Min(tier, 1);
            var d = NewDevice(s, devId, tier);
            var j = new Job
            {
                id = "j" + (s.nextId++), kind = k.id, cat = cat, device = d.uid, tutorial = tutorial,
                customer = First[Random.Range(0, First.Length)] + " " + Last[Random.Range(0, Last.Length)],
                city = Cities[Random.Range(0, Cities.Length)], avatar = Random.Range(0, 6), dayOffered = s.day, deadline = k.deadline + (tutorial ? 2 : 0)
            };
            d.owner = j.id;
            int partsCost = 0;
            foreach (var f in k.faults)
            {
                var p = f.Split(':');
                switch (p[0])
                {
                    case "broken":
                        var slot = p[1];
                        if (slot == "ram_0" && d.Part("ram_2") != null && Random.value < .5f) slot = "ram_2";
                        var part = d.Part(slot);
                        if (part == null) continue;
                        part.broken = true; j.faults.Add("broken:" + slot);
                        partsCost += CheapestFix(d, slot);
                        break;
                    case "dust": d.dust = Random.Range(.75f, .95f); j.faults.Add(f); break;
                    case "paste": d.SetPaste(p[1], 2); j.faults.Add(f); partsCost += 35; break;
                    case "noos": d.os = false; j.faults.Add(f); break;
                    case "virus": d.virus = true; j.faults.Add(f); break;
                    case "ram": j.faults.Add(f); partsCost += cat == Cat.Laptop ? 210 : 480; break;
                    case "storage": j.faults.Add(f); partsCost += 420; break;
                    case "gpu": j.faults.Add(f); partsCost += 2450; break;
                }
            }
            // a GPU upgrade on a small PSU also needs a PSU upgrade
            if (k.id == "pc_gpuup" && d.Part("psu")?.D.psu < 650) { j.faults.Add("psu"); partsCost += 520; }
            j.pay = Mathf.RoundToInt((k.labor + partsCost * 1.25f) / 10f) * 10;
            j.xp = k.xp + (tutorial ? 20 : 0);
            j.title = k.texts[Random.Range(0, k.texts.Length)];
            if (tutorial) j.title = k.texts[0];
            var dev = d.D;
            j.chat.Add(new ChatLine { text = "שלום! הגעתי אליכם דרך המלצה." });
            j.chat.Add(new ChatLine { text = $"יש לי {dev.name}{(dev.cat == Cat.Desktop || dev.cat == Cat.Laptop ? "" : $" של {dev.brand}")}. {j.title}" });
            j.chat.Add(new ChatLine { text = $"אני מ{j.city}. כמה זה יעלה? מוכן לשלם ₪{j.pay:N0}, אם אפשר תוך {j.deadline} ימים." });
            s.jobs.Add(j); s.devices.Add(d);
            return j;
        }

        static int CheapestFix(DeviceState d, string slot)
        {
            var sd = d.D.Slot(slot);
            var cur = d.Part(slot).D;
            var opts = Catalog.Parts.Where(p => Catalog.Fits(p, sd, d.D) && (p.socket == null || p.socket == cur.socket || p.socket == "ANY") && (p.ramType == null || p.ramType == cur.ramType)).Select(p => p.price);
            return opts.DefaultIfEmpty(cur.price).Min();
        }

        public static void Accept(SaveData s, Job j)
        {
            j.status = "accepted"; j.dayAccepted = s.day; j.unread = false;
            var d = s.devices.First(x => x.uid == j.device);
            j.original = d.slots.Where(x => x.part != null).Select(x => x.slot + "=" + x.part.uid).ToList();
            foreach (var f in j.faults)
            {
                var p = f.Split(':');
                if (p[0] != "broken") continue;
                var t = d.D.Slot(p[1]).type;
                if (t is "phone_screen" or "phone_back" or "laptop_screen") j.seen.Add(p[1]);   // cracks are visible
            }
            j.chat.Add(new ChatLine { me = true, text = "סגור, תביא אותו. נטפל בזה." });
            j.chat.Add(new ChatLine { text = "מעולה, תודה! 🙏".Replace("🙏", "") });
        }

        // ------------------------------------------------------------ return
        public class Outcome { public int pay, stars, xp; public List<string> notes = new(); public bool fixedAll; }

        public static Outcome Evaluate(SaveData s, Job j, DeviceState d)
        {
            var o = new Outcome();
            float factor = 1; int stars = 5;
            var unresolved = j.faults.Where(f => !Rules.FaultFixed(d, f)).ToList();
            o.fixedAll = unresolved.Count == 0;
            if (!o.fixedAll)
            {
                factor *= .25f; stars -= 3;
                o.notes.Add("התקלה לא תוקנה: " + string.Join(", ", unresolved.Select(Rules.FaultName)));
            }
            var broken = d.AllParts().Where(p => p.broken).ToList();
            foreach (var p in broken.Where(p => !unresolved.Any(f => f == "broken:" + Rules.SlotOf(d, p))))
            { stars -= 1; factor -= .2f; o.notes.Add("הוחזר עם רכיב תקול: " + p.D.name); }
            // unnecessary replacements
            var upgradeTypes = new HashSet<string>();
            foreach (var f in j.faults)
            {
                var k = f.Split(':')[0];
                if (k == "ram") { upgradeTypes.Add("ram"); upgradeTypes.Add("laptop_ram"); }
                if (k == "storage") { upgradeTypes.Add("ssd"); upgradeTypes.Add("hdd"); upgradeTypes.Add("m2"); }
                if (k == "gpu") upgradeTypes.Add("gpu");
                if (k == "psu") upgradeTypes.Add("psu");
                if (k == "broken" && f.EndsWith("mb")) { upgradeTypes.Add("mb"); }
            }
            foreach (var orig in j.original)
            {
                var kv = orig.Split('=');
                var cur = d.Part(kv[0]);
                if (cur != null && cur.uid == kv[1]) continue;
                var type = d.D.Slot(kv[0]).type;
                if (j.faults.Contains("broken:" + kv[0]) || upgradeTypes.Contains(type)) continue;
                if (cur == null) { stars -= 2; factor -= .3f; o.notes.Add("חסר רכיב שהיה במכשיר: " + d.D.Slot(kv[0]).label); continue; }
                stars -= 1; factor -= .15f; o.notes.Add("הוחלף בלי צורך: " + d.D.Slot(kv[0]).label + " (הלקוח לא ביקש)");
            }
            if (s.day > j.dayAccepted + j.deadline) { stars -= 1; factor -= .1f; o.notes.Add("איחור במסירה"); }
            if (s.upgrades.Contains("decor1")) factor += .05f;
            if (s.upgrades.Contains("decor2")) factor += .05f;
            o.stars = Mathf.Clamp(stars, 1, 5);
            o.pay = Mathf.Max(0, Mathf.RoundToInt(j.pay * Mathf.Max(factor, .1f)));
            o.xp = Mathf.RoundToInt(j.xp * (o.stars / 5f) * (o.fixedAll ? 1 : .3f));
            if (o.notes.Count == 0) o.notes.Add("עבודה מושלמת! הלקוח מרוצה מאוד");
            return o;
        }

        // ------------------------------------------------------------ hints
        static string DoorStep(DeviceState d, DoorDef door)
        {
            var ds = d.Door(door.obj);
            if (door.side != Side.Any && Rules.Facing(d) != door.side) return "הפוך את המכשיר (כפתור ההיפוך) כדי להגיע ל" + door.label;
            int left = ds.screwsOut.Count(x => !x);
            if (left > 0) return $"שחרר את {left} הברגים של ה{door.label} (לחץ על כל בורג)";
            return $"הסר את ה{door.label} (לחץ עליו)";
        }

        static string Access(DeviceState d, SlotDef s)
        {
            if (s.side != Side.Any && Rules.Facing(d) != s.side) return "הפוך את המכשיר (כפתור ההיפוך בצד)";
            if (d.D.cat != Cat.Phone && s.side != Side.Top)
                foreach (var door in d.D.doors)
                    if (!d.Door(door.obj).open && (door.side == Side.Any || door.side == s.side)) return DoorStep(d, door);
            return null;
        }

        static string RemoveSteps(DeviceState d, SlotDef s)
        {
            var a = Access(d, s); if (a != null) return a;
            if (s.needsBatteryOut && d.Part("battery") != null) return "בטיחות קודם: הפוך את המחשב והוצא את הסוללה";
            foreach (var b in Rules.Blockers(d, s)) { var r = RemoveSteps(d, b); return r ?? $"הוצא את {b.label}"; }
            var cb = Rules.CableBlockers(d, s); if (cb.Count > 0) return $"נתק את ה{cb[0].label} (לחץ על המחבר)";
            var st = d.S(s.id);
            if (s.fasten == "heat" && st.fastened) return $"בחר את אקדח החום והחזק אותו על {s.label} עד שהדבק מתרכך";
            if (s.fasten == "solder" && st.fastened) return $"בחר את המלחם והחזק אותו על {s.label} כדי לשחרר את ההלחמה";
            if (s.hinge && !st.opened) return $"לחץ על {s.label} כדי לפתוח אותו";
            if (d.D.cat == Cat.Phone && d.battConnected && s.electric) return "נתק את מחבר הסוללה (המחבר השחור הקטן על הלוח) לפני שמוציאים רכיבים!";
            return null;
        }

        public static string Hint(SaveData s, Job j, DeviceState d, BootResult lastBoot, bool poweredOnce)
        {
            var D = d.D;
            foreach (var f in j.faults)
            {
                if (Rules.FaultFixed(d, f)) continue;
                var p = f.Split(':');
                switch (p[0])
                {
                    case "dust":
                    {
                        var a = d.D.doors.Count > 0 ? Access(d, d.D.slots[0]) : null; if (a != null) return a;
                        return s.upgrades.Contains("air") ? "בחר את מדחס האוויר והחזק אותו על המכשיר כדי לנקות את האבק" : "בחר את המברשת והחזק אותה על המכשיר כדי לנקות את האבק (מדחס אוויר מהיר יותר)";
                    }
                    case "paste":
                    {
                        var sd = D.Slot(p[1]);
                        if (d.Part(sd.id) != null) { var r = RemoveSteps(d, sd); return r ?? $"הוצא את {sd.label} כדי להגיע למשחה התרמית"; }
                        int ps = d.Paste(sd.id);
                        if (ps == 2 || ps == 3) return "בחר את כלי הניקוי (אלכוהול) ולחץ על המעבד כדי לנקות את המשחה הישנה";
                        if (ps == 0) return "בחר את המשחה התרמית ולחץ על המעבד כדי למרוח שכבה חדשה";
                        break;
                    }
                    case "noos": if (Rules.NotClosed(d) == null || d.D.cat == Cat.Desktop) return "פתח את מסך הבדיקות (כפתור המסך) ובחר 'התקנת מערכת הפעלה'"; break;
                    case "virus": return poweredOnce ? "פתח את מסך הבדיקות והפעל 'סריקת וירוסים'" : "הדלק את המחשב ופתח את מסך הבדיקות";
                    case "ram": return $"התקן זיכרון נוסף מהמלאי (סה\"כ לפחות {p[1]}GB). חסר במלאי? קנה בחנות בקטגוריית זיכרון";
                    case "storage": return $"הוסף כונן כך שיהיו לפחות {int.Parse(p[1]) / 1000f:0.#}TB (חנות ← אחסון)";
                    case "gpu": { var g = d.Part("gpu"); if (g != null && g.D.perf < int.Parse(p[1])) { var r = RemoveSteps(d, D.Slot("gpu")); return r ?? "הוצא את כרטיס המסך הישן"; } return "התקן כרטיס מסך חזק (RTZ 4070 / RX 7800 ומעלה)"; }
                    case "psu": { var r = d.Part("psu") != null ? RemoveSteps(d, D.Slot("psu")) : null; return r ?? (d.Part("psu") != null ? "ספק הכוח חלש מדי לכרטיס החדש: הוצא אותו" : "התקן ספק כוח של 750W ומעלה"); }
                    case "broken":
                    {
                        var sd = D.Slot(p[1]);
                        var part = d.Part(sd.id);
                        bool known = j.seen.Contains(sd.id) || j.tutorial || IsClear(j);
                        if (part != null && part.broken && !known)
                        {
                            if (!poweredOnce) return D.cat == Cat.Phone && Rules.Facing(d) != Side.Front ? "הפוך את הטלפון ובדוק אותו" : "הדלק את המכשיר (כפתור ההפעלה) כדי לראות מה קורה";
                            return DiagnoseHint(s, d, sd, lastBoot);
                        }
                        if (part != null) { var r = RemoveSteps(d, sd); return r ?? $"הוצא את {sd.label} התקול (לחץ עליו)"; }
                        var a = Access(d, sd); if (a != null) return a;
                        bool have = s.free || s.inventory.Any(x => !x.broken && Catalog.Fits(x.D, sd, D));
                        return have ? $"פתח את המלאי וגרור {sd.label} חדש למקום המסומן" : $"אין במלאי {sd.label} מתאים: הזמן מהחנות (משלוח אקספרס מגיע מיד)";
                    }
                }
            }
            // everything fixed: put it back together
            var missing = Rules.NotClosed(d);
            if (missing != null) return "מה שנשאר: " + missing;
            return "הכול מוכן! לחץ 'החזר ללקוח' בכרטיס העבודה";
        }

        static bool IsClear(Job j) => kinds.FirstOrDefault(k => k.id == j.kind)?.clear ?? false;

        static string DiagnoseHint(SaveData s, DeviceState d, SlotDef sd, BootResult b)
        {
            switch (d.D.cat)
            {
                case Cat.Desktop:
                    if (b != null && !b.powers) return s.upgrades.Contains("meter") ? "שום דבר לא נדלק: בדוק את ספק הכוח עם המולטימטר" : "שום דבר לא נדלק: החשוד העיקרי הוא ספק הכוח (מולטימטר יעזור לוודא)";
                    if (b != null && b.code != "--" && !b.boots && s.upgrades.Contains("post")) return $"כרטיס ה-POST מראה {b.code}: {PostMeaning(b.code)}";
                    if (b != null && b.beeps == 3) return "שלושה צפצופים = בעיה בזיכרון. נסה להוציא כל מקל זיכרון בנפרד ולהדליק";
                    if (b != null && b.beeps == 1) return "צפצוף ארוך ושניים קצרים = בעיה בכרטיס המסך";
                    if (sd.type == "ram") return b != null && b.boots ? "המחשב עולה. פתח את הבדיקות ← 'מידע מערכת' ובדוק כמה זיכרון מזוהה" : "בעיה בזיכרון: בדוק את מקלות הזיכרון";
                    if (sd.type == "fan") return "הדלק את המחשב והסתכל איזה מאוורר לא מסתובב";
                    if (sd.type == "ssd") return "המחשב לא מוצא כונן: הכונן כנראה תקול";
                    return s.upgrades.Contains("post") ? "הסתכל בקוד על כרטיס ה-POST" : "אין צפצוף ואין תמונה: כנראה לוח האם. כרטיס POST (שדרוג) היה עוזר לוודא";
                case Cat.Laptop:
                    if (sd.type == "laptop_battery") return "פתח את מסך הבדיקות ובדוק 'בריאות סוללה'";
                    if (sd.type == "laptop_keyboard") return "פתח את מסך הבדיקות והפעל 'בדיקת מקלדת'";
                    return "פתח את מסך הבדיקות ובדוק את הרכיבים";
                case Cat.Console:
                    if (sd.type == "console_fan") return "הדלק את הקונסולה והסתכל אם המאוורר מסתובב";
                    return "אין תמונה: בדוק את שקע ה-HDMI (מצלמה תרמית או בדיקה ויזואלית)";
                case Cat.Controller: return "פתח את מסך הבדיקות והפעל 'בדיקת סטיקים'";
                default:
                    if (sd.type == "phone_port") return "פתח את מסך הבדיקות והפעל 'בדיקת טעינה'";
                    if (sd.type == "phone_camera") return "פתח את מסך הבדיקות והפעל 'בדיקת מצלמה'";
                    return "פתח את מסך הבדיקות ובדוק את הסוללה";
            }
        }

        public static string PostMeaning(string code) => code switch
        {
            "00" => "לוח האם לא מתחיל לעבוד (לוח אם תקול)",
            "C0" => "אין מעבד",
            "C1" => "המעבד תקול",
            "C8" => "אין חשמל למעבד (כבל 8 פין)",
            "CF" => "אין קירור למעבד",
            "d3" => "בעיה בזיכרון",
            "b2" => "בעיה בכרטיס המסך",
            "b0" => "אין גרפיקה",
            "A2" => "אין כונן תקין",
            "PS" => "ספק כוח חלש מדי",
            "A0" => "הכול תקין",
            _ => "לא ידוע"
        };

        public static readonly Dictionary<string, string> PostSlot = new() { { "00", "mb" }, { "C1", "cpu" }, { "b2", "gpu" } };
    }
}
