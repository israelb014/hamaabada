using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    /// A customer of the lab. The trait changes how they write, how much they pay and how patient they are.
    public class Customer
    {
        public string id, name, city, trait, about;
        public int avatar;
        public float pay = 1;       // payment factor
        public int patience;        // extra days on the deadline
        public float tip;           // chance of a tip for five stars
    }

    /// Customers, job kinds, offers, evaluation on return.
    public static class Jobs
    {
        // ------------------------------------------------------------ customers
        public static readonly List<Customer> Customers = new();
        static void Cu(string name, string city, string trait, string about)
        {
            var c = new Customer { id = "c" + Customers.Count, name = name, city = city, trait = trait, about = about, avatar = Customers.Count % 8 };
            switch (trait)
            {
                case "patient": c.patience = 2; c.tip = .15f; break;
                case "rushed": c.patience = -1; c.pay = 1.15f; break;
                case "cheap": c.pay = .88f; c.patience = 1; break;
                case "generous": c.pay = 1.1f; c.tip = .5f; break;
                case "techie": c.pay = 1.0f; c.tip = .2f; break;
                case "grumpy": c.pay = 1.05f; break;
                case "business": c.pay = 1.2f; c.patience = -1; c.tip = .1f; break;
                case "kind": c.tip = .35f; c.patience = 1; break;
            }
            Customers.Add(c);
        }

        static Jobs()
        {
            Cu("יוסי כהן", "רמלה", "kind", "נהג מונית. המחשב בבית הוא של הילדים");
            Cu("מיכל לוי", "לוד", "business", "רואת חשבון. כל שעה בלי מחשב היא הפסד");
            Cu("אבי מזרחי", "רחובות", "cheap", "מתמקח על כל שקל, אבל תמיד חוזר");
            Cu("נועה פרץ", "מודיעין", "techie", "סטודנטית להנדסת תוכנה");
            Cu("דני ביטון", "נס ציונה", "rushed", "גיימר. יש לו טורניר בסוף השבוע");
            Cu("שירה אברהם", "ראשון לציון", "patient", "מורה ליסודי");
            Cu("רונן דהן", "באר יעקב", "grumpy", "כבר היה אצל שלושה טכנאים");
            Cu("טל אוחיון", "שוהם", "generous", "בעל מסעדה. מעריך עבודה טובה");
            Cu("איתי פרידמן", "יבנה", "techie", "מרכיב מחשבים בעצמו, אבל הפעם נתקע");
            Cu("הילה שטרן", "גדרה", "kind", "אחות בבית חולים");
            Cu("משה אזולאי", "קריית עקרון", "patient", "פנסיונר. משתמש במחשב לשיחות וידאו עם הנכדים");
            Cu("ליאור גבאי", "גני תקווה", "business", "מנהל משרד תיווך");
            Cu("עדי וקנין", "גדרה", "cheap", "מחפשת את הפתרון הזול ביותר");
            Cu("גיל רוזן", "רמלה", "rushed", "עורך וידאו עצמאי עם דדליינים");
            Cu("מאיה חדד", "לוד", "kind", "מעצבת גרפית");
            Cu("עומר סויסה", "רחובות", "techie", "סטרימר מתחיל");
            Cu("רחל אלמוג", "מודיעין", "patient", "סבתא לשישה. הנכד שלח אותה אליך");
            Cu("אלון שמעוני", "נס ציונה", "grumpy", "לא סומך על אף אחד");
            Cu("יעל קפלן", "ראשון לציון", "generous", "רופאת שיניים");
            Cu("סאמר חורי", "רמלה", "kind", "בעל מכולת ליד המעבדה");
            Cu("מוחמד עבאס", "לוד", "business", "קבלן שיפוצים. המחשב הנייד הוא המשרד שלו");
            Cu("אולגה פטרוב", "רחובות", "patient", "מורה לפסנתר");
            Cu("דימה קוזלוב", "באר יעקב", "techie", "מתכנת. יודע בדיוק מה הוא רוצה");
            Cu("אורית בן דוד", "שוהם", "rushed", "עיתונאית");
            Cu("שלומי אשכנזי", "יבנה", "cheap", "קנה את המחשב יד שנייה");
            Cu("נתנאל ממן", "גדרה", "kind", "חייל בסדיר. חוסך לכל שדרוג");
            Cu("אביטל טייב", "קריית עקרון", "generous", "בעלת מספרה");
            Cu("עמית סלים", "גני תקווה", "techie", "מהנדס חומרה");
            Cu("חן ברק", "רמלה", "rushed", "שליח. הטלפון הוא כלי העבודה שלו");
            Cu("ויקטוריה לבדב", "לוד", "patient", "ספרנית");
            Cu("יוסף נסים", "רחובות", "grumpy", "בטוח שהבעיה קטנה ושמנפחים לו מחיר");
            Cu("רינה גולן", "מודיעין", "kind", "גננת");
            Cu("בן שלום", "נס ציונה", "techie", "תיכוניסט. בונה את המחשב הראשון שלו");
            Cu("קרן אדלר", "ראשון לציון", "business", "עורכת דין");
            Cu("אהרון זכאי", "רמלה", "patient", "שען בפנסיה. מעריך עבודה מדויקת");
            Cu("תמר שגיא", "לוד", "generous", "צלמת אירועים");
            Cu("נדב אילוז", "רחובות", "rushed", "מנהל קבוצת גיימינג");
            Cu("לאה וייס", "שוהם", "cheap", "שואלת תמיד אם יש הנחה לוותיקים");
            Cu("אמיר חביב", "יבנה", "kind", "מדריך נהיגה");
            Cu("סיוון דיין", "גדרה", "techie", "אנליסטית נתונים");
            Cu("עידו מלכה", "קריית עקרון", "generous", "יזם צעיר");
            Cu("פנינה ששון", "גני תקווה", "patient", "מתנדבת במועדון גמלאים");
            Cu("רועי טל", "באר יעקב", "business", "בעל חברת הסעות");
            Cu("גליה מור", "רמלה", "kind", "הבעלים של הקיוסק ממול");
            BuildKinds();
        }

        public static Customer CustomerById(string id) => Customers.FirstOrDefault(c => c.id == id);
        public static string TraitName(string trait) => trait switch
        {
            "patient" => "בלי לחץ", "rushed" => "תמיד בלחץ זמן", "cheap" => "תקציב הדוק", "generous" => "טיפים נדיבים", "techie" => "הבנה בחומרה",
            "grumpy" => "קשה לרצות", "business" => "חשבון עסקי", "kind" => "נעים לעבוד יחד", _ => ""
        };

        static string Greeting(Customer c, bool returning, System.Random r)
        {
            if (returning) return c.trait switch
            {
                "grumpy" => "שוב אני. בפעם שעברה זה היה בסדר, אז חזרתי.",
                "cheap" => "היי, זה שוב אני. לקוח קבוע מקבל הנחה, נכון?",
                "business" => "שלום, עוד עבודה בשבילך. אני צריך את זה מהר כמו בפעם הקודמת.",
                _ => new[] { "היי, זה שוב אני! הייתי מרוצה מאוד בפעם שעברה.", "שלום! חזרתי אליך כי אתה היחיד שאני סומך עליו.", "מה נשמע? יש לי עוד משהו בשבילך." }[r.Next(3)]
            };
            return c.trait switch
            {
                "grumpy" => "שלום. אני מקווה שאתה לא כמו הטכנאי הקודם.",
                "rushed" => "היי, דחוף לי! יש לך זמן?",
                "techie" => "היי, ראיתי את המעבדה שלך בקבוצת החומרה.",
                "business" => "שלום, קיבלתי המלצה עליך. אני צריך שירות מהיר ומקצועי.",
                "cheap" => "שלום, אמרו לי שאתה לא יקר.",
                "patient" => "שלום! אין לחץ, תטפל בזה כשנוח לך.",
                _ => new[] { "שלום! הגעתי אליך דרך המלצה.", "היי, השכן שלי אמר שאתה מצוין.", "שלום, ראיתי את השלט ברחוב." }[r.Next(3)]
            };
        }

        // ------------------------------------------------------------ job kinds
        public class Kind
        {
            public string id, name; public Cat cat; public int labor, xp, level = 1, deadline = 2, budget, tierMin = 0, tierMax = 4;
            public string[] texts; public string[][] causes; public bool clear;
            public System.Action<SaveData, DeviceState> setup;
        }

        public static readonly List<Kind> Kinds = new();
        static Kind K(string id, string name, Cat cat, int labor, int xp, int level, bool clear, string[] texts, params string[][] causes)
        {
            var k = new Kind { id = id, name = name, cat = cat, labor = labor, xp = xp, level = level, clear = clear, texts = texts, causes = causes };
            Kinds.Add(k); return k;
        }
        static string[] F(params string[] f) => f;
        static string[] T(params string[] t) => t;

        static void BuildKinds()
        {
            const Cat PC = Cat.Desktop, LAP = Cat.Laptop, CON = Cat.Console, PAD = Cat.Controller, PH = Cat.Phone;
            // ---------------- desktops
            K("pc_clean", "ניקוי והחלפת משחה", PC, 200, 40, 1, true, T("היי, תנקה לי את המחשב מאבק ותחליף משחה תרמית? הוא מרעיש נורא", "אפשר טיפול תקופתי למחשב? ניקוי אבק והחלפת משחה"), F("dust", "paste:cooler"));
            K("pc_overheat", "מחשב שמתחמם", PC, 240, 55, 1, false, T("המחשב נכבה אחרי עשר דקות של משחק", "המאוורר מרעיש כמו מטוס והמחשב נכבה לבד באמצע עבודה", "המחשב נהיה רותח ונכבה. מה קורה איתו?"),
                F("dust", "paste:cooler"), F("cable:fan_cpu"), F("seat:cooler"), F("dust"), F("broken:cooler"));
            K("pc_bsod", "מסכים כחולים", PC, 170, 50, 1, false, T("המחשב קורס עם מסך כחול כמה פעמים ביום", "המחשב נהיה איטי, ואני רואה שיש פחות זיכרון ממה שקניתי", "משחקים נסגרים לי פתאום עם שגיאת זיכרון"), F("broken:ram_0"));
            K("pc_nopower", "לא נדלק", PC, 180, 55, 1, false, T("לחצתי על כפתור ההדלקה ושום דבר לא קורה", "היה ריח של שרוף ומאז המחשב לא נדלק בכלל", "המחשב מת. אין אורות, אין מאווררים, כלום"),
                F("broken:psu"), F("cable:fp"), F("cable:atx"), F("broken:psu"));
            K("pc_nodisplay", "אין תמונה", PC, 200, 60, 3, false, T("היו פסים על המסך ועכשיו אין תמונה בכלל", "המחשב דולק, המאווררים עובדים, אבל המסך כותב 'אין אות'", "המחשב מצפצף ואין תמונה"),
                F("broken:gpu"), F("cable:pcie"), F("seat:ram_0"), F("broken:gpu")).tierMin = 1;
            K("pc_nodrive", "לא מוצא כונן", PC, 190, 55, 2, false, T("כתוב לי 'לא נמצא התקן אתחול'. אין לי גיבוי", "המחשב לא מוצא את הכונן. מה עושים?", "מסך שחור עם הודעה שאין מערכת הפעלה"),
                F("broken:ssd", "noos"), F("cable:sata_d_ssd"), F("cable:sata_p_ssd"), F("noos"));
            K("pc_virus", "וירוסים", PC, 90, 35, 1, false, T("המחשב איטי נורא וקופצות לי פרסומות כל הזמן", "הבן שלי הוריד משהו ומאז המחשב מלא חלונות מוזרים"), F("virus"));
            K("pc_os", "התקנת מערכת הפעלה", PC, 80, 30, 1, true, T("הרכבתי מחשב חדש, תתקין לי מערכת הפעלה בבקשה", "צריך פירמוט והתקנה נקייה של מערכת ההפעלה"), F("noos"));
            K("pc_ramup", "שדרוג זיכרון", PC, 120, 45, 2, true, T("תוסיף לי זיכרון, אני רוצה לפחות 32GB לעריכת וידאו", "המחשב נתקע עם הרבה כרטיסיות בדפדפן. תשדרג ל-32GB זיכרון"), F("ram:32")).tierMax = 2;
            K("pc_storage", "הוספת אחסון", PC, 110, 40, 1, true, T("נגמר לי המקום. תוסיף כונן כך שיהיו לפחות 1.5TB בסך הכול", "צריך עוד מקום למשחקים, לפחות 1.5TB ביחד"), F("storage:1500")).tierMax = 1;
            K("pc_gpuup", "שדרוג כרטיס מסך", PC, 250, 70, 11, true, T("רוצה כרטיס מסך חזק לגיימינג, משהו ברמה של RTZ 4070 ומעלה", "תשדרג לי את כרטיס המסך, המשחקים החדשים לא רצים"), F("gpu:72")).tierMax = 2;
            K("pc_gpuup2", "כרטיס מסך למתחילים", PC, 200, 55, 2, true, T("יש לי מחשב בלי כרטיס מסך טוב. רוצה לשחק במשהו, מה שזול ועובד", "תתקין לי כרטיס מסך בסיסי, שיהיה אפשר לשחק"), F("gpu:35")).tierMax = 0;
            K("pc_fan", "מאוורר רועש", PC, 160, 40, 1, false, T("יש רעש של שקשוק מהמחשב ומאוורר אחד לא מסתובב", "אחד המאווררים תקוע ויש רעש מעצבן"), F("broken:fan_f0"), F("broken:fan_r"), F("cable:fan_r"));
            K("pc_mb", "לוח אם מת", PC, 480, 95, 5, false, T("המאווררים מסתובבים אבל אין תמונה ואין שום צפצוף", "המחשב 'דולק' אבל לא עושה כלום"), F("broken:mb"));
            K("pc_cpu", "מעבד שרוף", PC, 300, 90, 10, false, T("ניסיתי לעשות אוברקלוקינג ועכשיו המחשב לא עולה", "המאווררים עובדים, אין תמונה. החליפו לי כבר כרטיס מסך וזה לא עזר"), F("broken:cpu"));
            K("pc_bios", "הגדרות BIOS", PC, 110, 35, 3, false, T("השעון במחשב מתאפס כל הזמן ועכשיו הוא נתקע במסך שחור עם הודעה באנגלית", "המחשב מבקש ללחוץ F1 בכל הדלקה ולא ממשיך"), F("bios"));
            K("pc_drivers", "מנהלי התקנים", PC, 110, 35, 3, false, T("התקנתי מערכת מחדש ועכשיו אין קול והכול ענק על המסך", "המשחקים רצים נורא לאט אחרי הפירמוט, למרות שיש כרטיס מסך טוב"), F("drivers"));
            K("pc_ssdup", "מעבר ל-SSD", PC, 190, 60, 5, true, T("המחשב עולה חמש דקות. שמעתי ש-SSD עוזר. רק אל תמחק לי את התמונות!", "תחליף לי את הכונן הישן ל-SSD ותעביר את כל הקבצים"), F("fast", "clone"));
            K("pc_dual", "ערוץ כפול", PC, 100, 40, 4, false, T("קניתי שני מקלות זיכרון ולא מרגיש שום שיפור", "חבר אמר שהזיכרון שלי מותקן לא נכון. אפשר לבדוק?"), F("dual"));
            K("pc_cool", "קירור טוב יותר", PC, 170, 55, 6, true, T("רוצה שהמחשב יהיה קריר ושקט. שלא יעבור 75 מעלות בעומס", "המעבד מגיע ל-95 מעלות. תעשה מה שצריך כדי שירד מתחת ל-75"), F("temp:75"));
            K("pc_rgb", "תאורת RGB", PC, 130, 45, 6, true, T("רוצה שהמחשב יאיר! תוסיף מאווררי RGB מקדימה", "הבן רוצה מחשב 'כמו של יוטיוברים', עם אורות"), F("rgb:4"));
            K("pc_fans", "הוספת מאווררים", PC, 110, 40, 2, true, T("יש לי רק מאוורר אחד במארז. תשלים לשלושה", "תוסיף מאווררים, המארז שלי חם"), F("fans:3"));
            K("pc_cpuup", "שדרוג מעבד", PC, 220, 70, 12, true, T("רוצה מעבד חזק יותר לאותו לוח אם, בלי להחליף את כל המחשב", "המעבד שלי כבר לא מספיק לעבודה. תשדרג אותו"), F("cpu:70")).tierMax = 2;
            K("pc_psu", "ספק כוח חלש", PC, 200, 60, 8, false, T("המחשב נכבה בדיוק כשהמשחק נהיה כבד", "שדרגתי כרטיס מסך לבד ומאז המחשב נכבה תחת עומס"), F("psu"));
            K("pc_build_office", "הרכבת מחשב משרדי", PC, 0, 110, 4, true, T("אני צריך מחשב פשוט למשרד: גלישה, מיילים ואופיס. יש לי תקציב של ₪2,100 כולל הכול", "תבנה לי מחשב בסיסי להורים. התקציב: ₪2,100"), F("build", "fast")).budget = 2100;
            K("pc_build_game", "הרכבת מחשב גיימינג", PC, 0, 160, 9, true, T("תבנה לי מחשב גיימינג! יש לי ₪4,400. אני רוצה לפחות 9,000 נקודות במבחן הביצועים", "הבן חוגג בר מצווה ורוצה מחשב למשחקים. תקציב: ₪4,400, ושיהיה חזק"), F("build", "bench:9000")).budget = 4400;
            K("pc_build_pro", "הרכבת מחשב חזק", PC, 0, 240, 16, true, T("אני רוצה מפלצת. ₪9,200, לפחות 14,500 נקודות במבחן הביצועים", "מחשב לעריכת וידאו ב-4K. תקציב ₪9,200. צריך לפחות 14,500 נקודות"), F("build", "bench:14500")).budget = 9200;
            K("pc_oc", "אוברקלוקינג", PC, 180, 65, 13, true, T("תעשה לי אוברקלוקינג למעבד, לפחות 10%, אבל שיהיה יציב", "רוצה לסחוט עוד קצת מהמעבד. 10% לפחות, בלי שיתחמם"), F("oc:10")).tierMin = 2;
            K("pc_hdd", "כונן גיבוי מת", PC, 150, 45, 4, false, T("הכונן השני שלי מתקתק ונעלם מהמחשב", "כונן הגיבוי הפסיק להופיע. יש עליו רק סרטים, אפשר להחליף"), F("broken:hdd"));
            K("pc_m2", "כונן M.2 מת", PC, 200, 60, 9, false, T("המחשב נתקע ועכשיו הוא לא מוצא את הכונן המהיר", "קיבלתי מסך כחול ומאז אין מערכת הפעלה"), F("broken:m2", "noos")).tierMin = 2;
            K("pc_moved", "אחרי מעבר דירה", PC, 160, 55, 6, false, T("עברנו דירה ומאז המחשב לא עובד כמו שצריך", "המחשב נפל מהשולחן. הוא נראה שלם אבל לא עולה"),
                F("cable:pcie", "seat:ram_0"), F("cable:sata_d_ssd", "cable:fan_f0"), F("seat:ram_0", "cable:fan_cpu"), F("cable:atx", "cable:sata_p_ssd"));
            K("pc_service", "טיפול מלא", PC, 320, 85, 8, true, T("תעשה לו טיפול מלא: ניקוי, משחה, וירוסים ועדכונים. שיהיה כמו חדש", "המחשב בן חמש. תחזיר אותו לחיים: ניקוי, משחה, סריקה והכול"), F("dust", "paste:cooler", "virus", "drivers"));
            K("pc_surge", "נזק מהפסקת חשמל", PC, 380, 120, 14, false, T("הייתה הפסקת חשמל ומאז המחשב מת לגמרי", "ברק פגע בבניין. המחשב היה מחובר ועכשיו הוא לא מגיב"), F("broken:psu", "broken:mb"));
            // ---------------- laptops
            K("lap_bat", "החלפת סוללה", LAP, 140, 50, 3, true, T("הלפטופ לא מחזיק סוללה בכלל, רק על חשמל. תחליף לי סוללה", "הסוללה של המחשב הנייד מתה"), F("broken:battery"));
            K("lap_kb", "מקלדת תקולה", LAP, 180, 55, 4, false, T("שפכתי קפה על המקלדת וחצי מהמקשים לא עובדים", "כמה מקשים במקלדת הפסיקו לעבוד"), F("broken:keyboard"));
            K("lap_screen", "מסך שבור", LAP, 200, 60, 4, true, T("הלפטופ נפל והמסך נסדק", "יש סדק גדול במסך של המחשב הנייד"), F("broken:screen"));
            K("lap_heat", "לפטופ רותח", LAP, 250, 55, 3, false, T("הלפטופ רותח והמאוורר מרעיש כל הזמן", "המחשב הנייד נכבה כשאני משחק"), F("dust", "paste:fan"), F("broken:fan"), F("cable:fan"), F("dust", "paste:fan"));
            K("lap_up", "שדרוג זיכרון", LAP, 120, 45, 3, true, T("הלפטופ איטי, תשדרג לי זיכרון ל-16GB לפחות", "צריך יותר זיכרון בלפטופ, לפחות 16GB"), F("ram:16"));
            K("lap_ssd", "כונן תקול", LAP, 160, 55, 5, false, T("המחשב הנייד כותב שאין כונן", "הלפטופ לא עולה, מסך שחור עם הודעה באנגלית"), F("broken:ssd", "noos"), F("noos"));
            K("lap_wifi", "אין אינטרנט", LAP, 130, 50, 6, false, T("הלפטופ לא מוצא שום רשת אלחוטית", "האינטרנט מתנתק כל דקה, רק בלפטופ הזה"), F("broken:wifi"), F("cable:ant"));
            K("lap_charge", "לא נטען", LAP, 150, 55, 8, false, T("הלפטופ לא נטען. צריך להחזיק את המטען בזווית", "נורית הטעינה לא נדלקת בכלל"), F("broken:dc"), F("cable:dc"), F("broken:battery"));
            K("lap_virus", "וירוסים", LAP, 120, 35, 3, false, T("הלפטופ איטי ומלא פרסומות", "קופצים חלונות מוזרים ואני לא מצליחה לסגור אותם"), F("virus"));
            K("lap_os", "התקנה מחדש", LAP, 100, 30, 3, true, T("תתקין לי מערכת הפעלה נקייה, הכול מגובה", "קניתי לפטופ בלי מערכת הפעלה. תתקין לי"), F("noos"));
            K("lap_black", "מסך שחור", LAP, 180, 60, 9, false, T("המחשב נדלק, שומעים את המאוורר, אבל המסך שחור", "הלפטופ נפל מהמיטה. אין סדק, אבל אין תמונה"), F("cable:lcd"), F("broken:screen"), F("seat:ram_0"));
            K("lap_bsod", "קריסות", LAP, 150, 50, 6, false, T("הלפטופ קורס כמה פעמים ביום עם מסך כחול", "המחשב הנייד נתקע ומאתחל לבד"), F("broken:ram_0"));
            K("lap_storage", "עוד מקום", LAP, 130, 45, 11, true, T("נגמר לי המקום בלפטופ. צריך לפחות 1TB", "תחליף לי את הכונן לגדול יותר, 1TB לפחות, עם העברת הקבצים"), F("clone", "storage:1000"));
            K("lap_bios", "שגיאת BIOS", LAP, 110, 35, 10, false, T("הלפטופ נתקע בהודעת שגיאה לפני שהמערכת עולה", "אחרי שהסוללה התרוקנה לגמרי הלפטופ לא ממשיך מעבר למסך הראשון"), F("bios"));
            K("lap_service", "טיפול מלא", LAP, 280, 80, 13, true, T("טיפול מלא ללפטופ: ניקוי, משחה חדשה וסריקת וירוסים", "הלפטופ בן ארבע. תרענן אותו"), F("dust", "paste:fan", "virus"));
            K("lap_ram32", "זיכרון לעבודה כבדה", LAP, 140, 55, 15, true, T("אני מריץ מכונות וירטואליות. צריך 32GB בלפטופ", "לעריכת וידאו צריך לפחות 32GB. אפשר?"), F("ram:32"));
            // ---------------- consoles and controllers
            K("con_heat", "קונסולה מתחממת", CON, 250, 60, 5, false, T("הקונסולה נכבית באמצע משחק ומרעישה מאוד", "הפלייבוקס של הילדים רותח ונכבה"), F("dust", "paste:heatsink"));
            K("con_fan", "מאוורר תקול", CON, 170, 55, 6, false, T("המאוורר של הקונסולה עושה רעש של שקשוק ואז היא נכבית", "יש רעש גירוד מהקונסולה"), F("broken:fan"), F("cable:fan"));
            K("con_hdmi", "שקע HDMI שבור", CON, 220, 70, 8, true, T("אין תמונה בטלוויזיה, הכבל נתקע והחיבור נשבר", "שקע ה-HDMI של הקונסולה רופף ואין תמונה"), F("broken:hdmi"));
            K("con_ssd", "הרחבת אחסון", CON, 100, 40, 5, true, T("אין מקום למשחקים, תוסיף לי SSD של 1TB להרחבה", "צריך עוד אחסון בקונסולה, לפחות 1TB"), F("storage:1000"));
            K("con_dead", "קונסולה מתה", CON, 200, 65, 10, false, T("הקונסולה לא נדלקת בכלל. אין נורית ואין צפצוף", "אחרי הפסקת חשמל הקונסולה מתה"), F("broken:psu"), F("cable:pwr"));
            K("con_disc", "לא קוראת דיסקים", CON, 190, 60, 12, false, T("הקונסולה לא קוראת דיסקים. מכניסים דיסק וכלום", "הדיסק מסתובב ונפלט החוצה"), F("broken:drive"), F("cable:odd"));
            K("con_noise", "רעש חזק", CON, 130, 40, 5, false, T("הקונסולה מרעישה כמו שואב אבק", "המאוורר עובד על מקסימום גם בתפריט"), F("dust"));
            K("con_service", "טיפול מלא", CON, 260, 75, 14, true, T("טיפול מלא לקונסולה לפני שהאחריות נגמרת: ניקוי ומשחה", "הקונסולה בת ארבע. ניקוי, משחה חדשה, שתהיה שקטה"), F("dust", "paste:heatsink"));
            K("pad_drift", "סחיפה בסטיק שמאלי", PAD, 110, 35, 5, false, T("השלט זז לבד, הדמות הולכת שמאלה בלי שאני נוגע", "יש סחיפה בסטיק של הבקר"), F("broken:stick_l"));
            K("pad_drift2", "סחיפה בסטיק ימני", PAD, 110, 35, 5, false, T("המצלמה במשחק זזה לבד", "הסטיק הימני של הבקר לא חוזר למרכז"), F("broken:stick_r"));
            K("pad_bat", "בקר שלא מחזיק סוללה", PAD, 80, 35, 7, false, T("הבקר עובד רק כשהוא מחובר בכבל", "הסוללה של השלט נגמרת אחרי עשר דקות"), F("broken:battery"), F("cable:batt"));
            K("pad_both", "שני הסטיקים", PAD, 150, 55, 12, true, T("שני הסטיקים בבקר גמורים. תחליף את שניהם", "הבקר עבר שלוש שנים של משחקי כדורגל. שני הסטיקים סוחפים"), F("broken:stick_l", "broken:stick_r"));
            // ---------------- phones
            K("ph_screen", "מסך מנופץ", PH, 220, 65, 7, true, T("הטלפון נפל והמסך מנופץ", "המסך סדוק ולא מגיב למגע בצד"), F("broken:screen"));
            K("ph_bat", "החלפת סוללה", PH, 160, 55, 7, true, T("הסוללה נגמרת תוך שעתיים והטלפון קצת התנפח", "תחליף לי סוללה בטלפון בבקשה"), F("broken:battery"));
            K("ph_port", "לא נטען", PH, 180, 55, 8, false, T("הטלפון לא נטען, צריך להזיז את הכבל כדי שיתפוס", "הטלפון לא נטען בכלל"), F("broken:port"), F("cable:portflex"));
            K("ph_back", "גב שבור", PH, 80, 45, 7, true, T("הזכוכית מאחורה נשברה", "נפל לי הטלפון על הגב והזכוכית האחורית התנפצה"), F("broken:back"));
            K("ph_cam", "מצלמה תקולה", PH, 190, 55, 9, false, T("המצלמה מצלמת מטושטש ולפעמים רק שחור", "המצלמה הראשית לא עובדת"), F("broken:camera"), F("cable:camflex"));
            K("ph_speaker", "אין צליל", PH, 140, 50, 10, false, T("לא שומעים צלצול ולא מוזיקה, רק באוזניות", "הרמקול של הטלפון חורק ומעוות"), F("broken:speaker"));
            K("ph_vib", "אין רטט", PH, 120, 45, 11, false, T("הטלפון הפסיק לרטוט ואני מפספס שיחות", "הרטט נשמע כמו זמזום חלש"), F("broken:vib"));
            K("ph_dead", "טלפון מת", PH, 170, 60, 12, false, T("הטלפון לא נדלק בכלל, גם אחרי לילה על המטען", "הטלפון כבה ולא חוזר"), F("broken:battery"), F("cable:batt"));
            K("ph_black", "מסך שחור", PH, 180, 60, 13, false, T("הטלפון רוטט ומצלצל אבל המסך שחור", "אחרי נפילה המסך נשאר שחור, בלי שום סדק"), F("cable:lcd"));
            K("ph_combo", "מסך וסוללה", PH, 300, 90, 15, true, T("המסך שבור והסוללה גמורה. תחליף את שניהם", "טלפון ישן: מסך סדוק וסוללה שמחזיקה שעה. כדאי לתקן?"), F("broken:screen", "broken:battery"));
            K("ph_drop", "נפילה קשה", PH, 240, 80, 17, true, T("הטלפון נפל מהקומה השנייה. הגב שבור והמצלמה לא עובדת", "נדרס לי הטלפון. הגב מרוסק והמצלמה שחורה"), F("broken:back", "broken:camera"));
            K("ph_water", "נזק מים", PH, 260, 90, 18, false, T("הטלפון נפל לבריכה. הוא נדלק אבל לא נטען ואין צליל", "נשפכה עליו כוס מים. מאז אין טעינה ואין רמקול"), F("broken:port", "broken:speaker"));

            foreach (var k in Kinds) k.deadline = k.id.Contains("build") ? 4 : k.labor >= 260 ? 3 : 2;
        }

        public static Kind KindOf(Job j) => Kinds.FirstOrDefault(k => k.id == j.kind);
        public static bool IsClear(Job j) => KindOf(j)?.clear ?? false;

        static readonly Dictionary<Cat, string> tutorialKind = new() { { Cat.Desktop, "pc_clean" }, { Cat.Laptop, "lap_bat" }, { Cat.Console, "con_heat" }, { Cat.Controller, "pad_drift" }, { Cat.Phone, "ph_bat" } };

        public static bool Unlocked(SaveData s, Cat c) => s.free || s.level >= Catalog.CategoryLevel[(int)c];

        // ------------------------------------------------------------ devices
        static PartInst NewPart(SaveData s, string def) => new PartInst { uid = "p" + (s.nextId++), def = def, used = true };

        static readonly string[][] builds =
        {
            // mb, cpu, cooler, ram a, ram b, gpu, ssd, psu, m2
            new[] { "mb_h610", "cpu_i3", "cool_stock", "ram_d4_8", null, null, "ssd_250", "psu_450", null },
            new[] { "mb_b550", "cpu_r5_4", "cool_stock", "ram_d4_8", "ram_d4_8", "gpu_3050", "ssd_500", "psu_550", null },
            new[] { "mb_b760", "cpu_i5_12", "cool_stock", "ram_d4_16", "ram_d4_16", "gpu_6600", "ssd_1t", "psu_550", null },
            new[] { "mb_b650", "cpu_r5", "cool_tower", "ram_d5_16", "ram_d5_16", "gpu_7600", "ssd_500", "psu_650", "m2_1t" },
            new[] { "mb_z790", "cpu_i5", "cool_tower", "ram_d5_16", "ram_d5_16", "gpu_4060", "ssd_1t", "psu_750", "m2_512" },
            new[] { "mb_x670", "cpu_r7", "cool_tower", "ram_d5_32", "ram_d5_32", "gpu_4070", "ssd_1t", "psu_850", "m2_2t" },
        };

        public static DeviceState EmptyCase(SaveData s, bool open)
        {
            var d = new DeviceState { uid = "d" + (s.nextId++), def = "pc", os = false, version = 2 };
            foreach (var door in d.D.doors) d.doors.Add(new DoorState { obj = door.obj, open = open && door.obj == "door_side", screwsOut = Enumerable.Repeat(open && door.obj == "door_side", door.screws).ToArray() });
            Rules.Migrate(d);
            return d;
        }

        public static DeviceState NewDevice(SaveData s, string defId, int tier)
        {
            var d = new DeviceState { uid = "d" + (s.nextId++), def = defId, version = 2 };
            var D = d.D;
            foreach (var door in D.doors) d.doors.Add(new DoorState { obj = door.obj, screwsOut = new bool[door.screws] });
            void Put(string slot, string part) { if (part != null) { var st = new SlotState { slot = slot, part = NewPart(s, part) }; d.slots.Add(st); } }
            switch (D.cat)
            {
                case Cat.Desktop:
                    var b = builds[Mathf.Clamp(tier, 0, builds.Length - 1)];
                    Put("mb", b[0]); Put("cpu", b[1]); Put("cooler", b[2]); Put("ram_0", b[3]); Put("ram_2", b[4]); Put("gpu", b[5]);
                    Put("ssd", b[6]); Put("psu", b[7]); Put("m2", b[8]);
                    Put("fan_r", tier >= 3 ? "fan_120" : "fan_basic"); if (tier >= 1) Put("fan_f0", tier >= 3 ? "fan_120" : "fan_basic"); if (tier >= 3) Put("fan_f1", "fan_120");
                    d.SetPaste("cooler", 1);
                    break;
                case Cat.Laptop:
                    Put("battery", "lap_bat"); Put("ram_0", "lap_ram8"); if (tier > 1) Put("ram_1", "lap_ram8");
                    Put("ssd", tier > 2 ? "m2_1t" : "m2_512"); Put("fan", "lap_fan"); Put("keyboard", "lap_kb"); Put("screen", "lap_screen"); Put("wifi", "lap_wifi"); Put("dc", "lap_dc");
                    d.SetPaste("fan", 1); d.flipped = true;
                    break;
                case Cat.Console:
                    Put("fan", "con_fan_pb"); Put("heatsink", "con_hs"); Put("hdmi", "con_hdmi"); Put("psu", "con_psu"); Put("drive", "con_drive"); d.SetPaste("heatsink", 1);
                    break;
                case Cat.Controller:
                    Put("stick_l", "con_stick"); Put("stick_r", "con_stick"); Put("battery", "pad_bat");
                    break;
                case Cat.Phone:
                    bool g = defId == "galaxi";
                    Put("screen", g ? "ph_screen_g" : "ph_screen_a"); Put("battery", g ? "ph_bat_g" : "ph_bat_a"); Put("port", "ph_port");
                    Put("camera", "ph_cam"); Put("back", g ? "ph_back_g" : "ph_back_a"); Put("shield", "ph_shield"); Put("speaker", "ph_speaker"); Put("vib", "ph_vib");
                    break;
            }
            Rules.Migrate(d);
            foreach (var st in d.slots) { for (int i = 0; i < st.screws.Length; i++) st.screws[i] = st.part != null; }
            d.cables.Clear(); d.cables.AddRange(Rules.NeededCables(d));
            d.battConnected = true;
            d.dust = Random.Range(.05f, .25f);
            return d;
        }

        // ------------------------------------------------------------ offers
        public static string EventFor(SaveData s)
        {
            if (s.level < 2) return null;
            if (s.day % 30 == 0) return "month";              // end of month: a business orders several machines
            if (s.day % 30 is >= 20 and <= 22) return "holiday";   // the days before a holiday
            if (s.day % 7 == 5) return "rush";                  // Thursday: everyone wants it before the weekend
            if (s.level >= 6 && s.day % 11 == 3) return "vip";
            return null;
        }

        public static string EventName(string e) => e switch { "month" => "הזמנה גדולה של סוף חודש", "holiday" => "עומס של ערב חג", "rush" => "יום חמישי: כולם רוצים עד סוף השבוע", "vip" => "לקוח VIP בדרך", _ => null };

        public static void DailyOffers(SaveData s)
        {
            foreach (var j in s.jobs.Where(j => j.status == "offered" && s.day - j.dayOffered >= 2)) j.status = "expired";
            int count = Mathf.Clamp(2 + s.level / 4, 2, 5) + (s.upgrades.Contains("biglab") ? 1 : 0);
            string ev = EventFor(s); s.eventToday = ev;
            if (ev == "holiday") count += 2;
            var cats = new List<Cat>();
            foreach (Cat c in System.Enum.GetValues(typeof(Cat))) if (Unlocked(s, c)) cats.Add(c);
            int made = 0;
            // a category reached for the first time gets its tutorial job first
            foreach (var c in cats)
                if (!s.tutorials.Contains(c.ToString()) && !s.jobs.Any(j => j.cat == c && j.tutorial && j.status is "offered" or "accepted")) { Offer(s, c, true); made++; }
            if (ev == "month")
            {
                var biz = Customers.Where(c => c.trait == "business").OrderBy(_ => Random.value).First();
                string kind = s.level >= 6 ? "pc_build_office" : "pc_service";
                if (s.level < 5) kind = "pc_clean";
                for (int i = 0; i < 3; i++) { var j = Offer(s, Cat.Desktop, false, kind, biz); j.eventId = "month"; j.pay = Mathf.RoundToInt(j.pay * 1.2f / 10f) * 10; j.deadline += 2; made++; }
            }
            for (int i = made; i < count; i++)
            {
                // newer categories come up a little more often so they do not drown among desktop jobs
                Cat cat = cats[Random.Range(0, cats.Count)];
                if (cats.Count > 1 && Random.value < .25f) cat = cats[^1];
                var j = Offer(s, cat, false);
                if (ev == "rush" && i == made) MakeRush(j);
                if (ev == "vip" && i == made) MakeVip(j);
                if (ev == "holiday" && Random.value < .5f) MakeRush(j);
            }
        }

        static void MakeRush(Job j)
        {
            j.rush = true; j.eventId = "rush"; j.deadline = 1; j.pay = Mathf.RoundToInt(j.pay * 1.4f / 10f) * 10;
            j.chat.Add(new ChatLine { text = "זה דחוף! אני צריך את זה עד מחר, ומשלם תוספת על המהירות." });
        }

        static void MakeVip(Job j)
        {
            j.vip = true; j.eventId = "vip"; j.pay = Mathf.RoundToInt(j.pay * 1.8f / 10f) * 10; j.xp = Mathf.RoundToInt(j.xp * 1.5f);
            j.chat.Add(new ChatLine { text = "אני משלם הרבה ומצפה לעבודה מושלמת. חמישה כוכבים, לא פחות." });
        }

        public static Job Offer(SaveData s, Cat cat, bool tutorial, string kindId = null, Customer who = null)
        {
            int lvl = s.free ? 99 : s.level;
            var pool = Kinds.Where(k => k.cat == cat && k.level <= lvl).ToList();
            // avoid offering the kind that was offered most recently
            var recent = s.jobs.Skip(Mathf.Max(0, s.jobs.Count - 4)).Select(j => j.kind).ToList();
            var fresh = pool.Where(k => !recent.Contains(k.id)).ToList();
            if (fresh.Count >= 2) pool = fresh;
            var k = kindId != null ? Kinds.First(x => x.id == kindId) : tutorial ? Kinds.First(x => x.id == tutorialKind[cat]) : pool[Random.Range(0, pool.Count)];
            cat = k.cat;
            string devId = cat switch { Cat.Desktop => "pc", Cat.Laptop => "laptop", Cat.Console => Random.value < .5f ? "pb5" : "xs", Cat.Controller => "pad", _ => Random.value < .5f ? "galaxi" : "aphone" };
            int tier = Random.Range(0, Mathf.Clamp(1 + s.level / 2, 2, builds.Length));
            tier = Mathf.Clamp(tier, k.tierMin, k.tierMax);
            bool build = k.causes[0].Contains("build");
            var d = build ? EmptyCase(s, false) : NewDevice(s, devId, tier);
            var cause = tutorial ? k.causes[0] : k.causes[Random.Range(0, k.causes.Length)];
            // returning customers: someone who was served well comes back
            var rnd = new System.Random(s.nextId * 7919 + s.day);
            var known = s.customers.Where(m => m.jobs > 0 && m.starsSum >= m.jobs * 4 && s.day - m.lastDay >= 2).ToList();
            if (who == null && known.Count > 0 && Random.value < .3f) who = CustomerById(known[Random.Range(0, known.Count)].id);
            who ??= Customers[Random.Range(0, Customers.Count)];
            bool returning = s.customers.Any(m => m.id == who.id && m.jobs > 0);
            var j = new Job
            {
                id = "j" + (s.nextId++), kind = k.id, cat = cat, device = d.uid, tutorial = tutorial,
                customer = who.name, customerId = who.id, city = who.city, avatar = who.avatar, dayOffered = s.day, deadline = Mathf.Max(1, k.deadline + who.patience + (tutorial ? 2 : 0)), budget = k.budget
            };
            d.owner = j.id;
            int partsCost = 0;
            foreach (var f in cause)
            {
                var p = f.Split(':');
                switch (p[0])
                {
                    case "broken":
                    {
                        var slot = p[1];
                        if (slot == "ram_0" && d.Part("ram_2") != null && Random.value < .5f) slot = "ram_2";
                        if (slot == "fan_f0" && d.Part("fan_f0") == null) slot = "fan_r";
                        if (slot == "hdd" && d.Part("hdd") == null) { d.S("hdd").part = NewPart(s, "hdd_1t"); Rules.InitSlot(d, d.S("hdd")); for (int i = 0; i < d.S("hdd").screws.Length; i++) d.S("hdd").screws[i] = true; d.cables.Add("sata_d_hdd"); d.cables.Add("sata_p_hdd"); }
                        if (slot == "m2" && d.Part("m2") == null) continue;
                        var part = d.Part(slot);
                        if (part == null) continue;
                        part.broken = true; j.faults.Add("broken:" + slot);
                        partsCost += CheapestFix(d, slot);
                        break;
                    }
                    case "dust": d.dust = Random.Range(.75f, .95f); j.faults.Add(f); break;
                    case "paste": d.SetPaste(p[1], 2); j.faults.Add(f); partsCost += 35; break;
                    case "noos": d.os = false; j.faults.Add(f); break;
                    case "virus": d.virus = true; j.faults.Add(f); break;
                    case "bios": d.bios = false; j.faults.Add(f); break;
                    case "drivers": d.drivers = false; j.faults.Add(f); break;
                    case "cable": if (d.cables.Remove(p[1])) { j.faults.Add(f); if (p[1] == "batt") d.battConnected = false; } break;
                    case "seat":
                    {
                        var st = d.S(p[1]); if (st.part == null) break;
                        if (d.D.Slot(p[1]).latch == "clips") st.latch = false; else for (int i = 0; i < st.screws.Length; i++) st.screws[i] = false;
                        j.faults.Add(f); break;
                    }
                    case "ram":
                    {
                        // the machine arrives with less memory than the customer wants and with a free slot for the new stick
                        int want = int.Parse(p[1]);
                        if (cat == Cat.Desktop && tier <= 1 && want == 32) want = 16;
                        if (cat == Cat.Laptop)
                        {
                            var r1 = d.S("ram_1"); r1.part = null;
                            d.S("ram_0").part.def = want >= 32 ? "lap_ram16" : "lap_ram8";
                        }
                        else
                        {
                            foreach (var rs in new[] { "ram_0", "ram_2" }) { var rp = d.Part(rs); if (rp != null && rp.D.gb * 2 >= want) rp.def = rp.D.ramType == "DDR5" ? (want >= 32 ? "ram_d5_16" : "ram_d5_8") : (want >= 32 ? "ram_d4_16" : "ram_d4_8"); }
                            if (Rules.RamGb(d) >= want) d.S("ram_2").part = null;
                        }
                        j.faults.Add("ram:" + want); partsCost += cat == Cat.Laptop ? (want >= 32 ? 210 : 120) : want >= 32 ? 260 : 150; break;
                    }
                    case "storage":
                    {
                        // the machine arrives with less room than the customer asks for
                        int wantGb = int.Parse(p[1]);
                        if (cat != Cat.Console)
                            foreach (var ds in d.slots.Where(x => x.part != null && Rules.IsStorage(x.part.D.type)).OrderByDescending(x => x.part.D.gb).ToList())
                            {
                                if (Rules.StorageGb(d) < wantGb) break;
                                ds.part.def = ds.part.D.type == "m2" ? (wantGb > 600 ? "m2_512" : "m2_256") : ds.part.D.type == "ssd" ? (wantGb > 600 ? "ssd_500" : "ssd_250") : "hdd_1t";
                                if (Rules.StorageGb(d) >= wantGb && ds.part.D.type == "hdd") { d.cables.Remove("sata_d_hdd"); d.cables.Remove("sata_p_hdd"); for (int i = 0; i < ds.screws.Length; i++) ds.screws[i] = false; ds.part = null; }
                            }
                        j.faults.Add(f); partsCost += int.Parse(p[1]) >= 1500 ? 310 : cat == Cat.Console ? 420 : 310; break;
                    }
                    case "fast":
                        // an old machine on a slow hard drive
                        if (!build) { var ssd = d.S("ssd"); if (ssd.part != null) { d.cables.Remove("sata_d_ssd"); d.cables.Remove("sata_p_ssd"); ssd.part = null; for (int i = 0; i < ssd.screws.Length; i++) ssd.screws[i] = false; }
                            var m2 = d.S("m2"); m2.part = null; for (int i = 0; i < m2.screws.Length; i++) m2.screws[i] = false;
                            var hdd = d.S("hdd"); hdd.part = NewPart(s, "hdd_1t"); Rules.InitSlot(d, hdd); for (int i = 0; i < hdd.screws.Length; i++) hdd.screws[i] = true; d.cables.Add("sata_d_hdd"); d.cables.Add("sata_p_hdd"); }
                        j.faults.Add(f); partsCost += build ? 0 : 170; break;
                    case "clone": d.cloned = false; j.faults.Add(f); break;
                    case "gpu":
                        if (int.Parse(p[1]) <= 40) { var g = d.S("gpu"); if (g.part != null) { g.part = null; d.cables.Remove("pcie"); g.coverOn = true; for (int i = 0; i < g.coverScrews.Length; i++) g.coverScrews[i] = true; } partsCost += 980; }
                        else partsCost += 2450;
                        j.faults.Add(f); break;
                    case "cpu":
                    {
                        // an upgrade within the same socket
                        var cur = d.Part("cpu").D;
                        var best = Catalog.Parts.Where(x => x.type == "cpu" && x.socket == cur.socket && x.perf >= 70).OrderBy(x => x.price).FirstOrDefault();
                        if (best == null || cur.perf >= 70) { j.faults.Add("ram:" + Mathf.Max(32, Rules.RamGb(d) * 2)); partsCost += 380; break; }
                        j.faults.Add("cpu:" + Mathf.Min(70, best.perf)); partsCost += best.price;
                        if (best.watts > 110 && d.Part("cooler").D.cool < best.watts) partsCost += 290;
                        break;
                    }
                    case "psu":
                    {
                        // someone fitted a hungry card on a small supply
                        var g = d.S("gpu"); if (g.part == null) { g.part = NewPart(s, "gpu_7700"); g.coverOn = false; Rules.InitSlot(d, g); for (int i = 0; i < g.screws.Length; i++) g.screws[i] = true; } else g.part.def = "gpu_7700";
                        d.Part("psu").def = "psu_450"; if (!d.cables.Contains("pcie")) d.cables.Add("pcie");
                        j.faults.Add("psu"); partsCost += 390; break;
                    }
                    case "dual":
                    {
                        var a = d.S("ram_0"); var b2 = d.S("ram_2"); var one = d.S("ram_1");
                        if (a.part == null) break;
                        if (b2.part == null) b2.part = NewPart(s, a.part.def);
                        one.part = b2.part; one.latch = true; b2.part = null; b2.latch = true;
                        j.faults.Add("dual"); break;
                    }
                    case "fans":
                    {
                        foreach (var fs in new[] { "fan_f0", "fan_f1" }) { var st = d.S(fs); if (st.part != null) { st.part = null; d.cables.Remove(fs); for (int i = 0; i < st.screws.Length; i++) st.screws[i] = false; } }
                        j.faults.Add(f); partsCost += 2 * 35; break;
                    }
                    case "rgb":
                    {
                        // two free fan positions at the front: two RGB fans there reach the goal
                        foreach (var fs in new[] { "fan_f0", "fan_f1" }) { var st = d.S(fs); if (st.part != null) { st.part = null; d.cables.Remove(fs); for (int i = 0; i < st.screws.Length; i++) st.screws[i] = false; } }
                        int have = d.AllParts().Count(x => x.D.rgb);
                        j.faults.Add("rgb:" + (have + 2)); partsCost += 2 * 60; break;
                    }
                    case "temp":
                    {
                        d.Part("cooler").def = "cool_stock"; d.SetPaste("cooler", 2); d.dust = Random.Range(.5f, .8f);
                        if (d.Part("cpu").D.watts < 90) d.Part("cpu").def = d.Part("cpu").D.socket == "LGA1700" ? "cpu_i5" : d.Part("cpu").D.socket == "AM5" ? "cpu_r5" : "cpu_r7_4";
                        j.faults.Add(f); partsCost += 290 + 35 + 70; break;
                    }
                    case "oc": j.faults.Add(f); break;
                    case "bench": case "build": j.faults.Add(f); break;
                }
            }
            if (j.faults.Count == 0) { j.faults.Add("dust"); d.dust = .85f; }
            // a GPU upgrade on a small PSU also needs a PSU upgrade
            if (k.id.StartsWith("pc_gpuup") && d.Part("psu") != null)
            {
                int need = Rules.Watts(d) - (d.Part("gpu")?.D.watts ?? 0) + (k.id == "pc_gpuup" ? 200 : 130);
                if (d.Part("psu").D.psu < need) { j.faults.Add("psu"); partsCost += 390; }
            }
            // faults that are plainly visible when the device arrives
            foreach (var f in j.faults)
            {
                var p = f.Split(':');
                if (p[0] != "broken") continue;
                var t = d.D.Slot(p[1]).type;
                if (t is "phone_screen" or "phone_back" or "laptop_screen") j.seen.Add(p[1]);
            }
            float payF = who.pay * (returning ? 1.05f : 1);
            j.pay = build ? k.budget : Mathf.RoundToInt((k.labor * LaborScale(s) + partsCost * 1.25f) * payF / 10f) * 10;
            j.xp = k.xp + (tutorial ? 20 : 0);
            j.title = k.texts[tutorial ? 0 : Random.Range(0, k.texts.Length)];
            var dev = d.D;
            j.chat.Add(new ChatLine { text = Greeting(who, returning, rnd) });
            j.chat.Add(new ChatLine { text = build ? j.title : $"יש לי {dev.name}{(dev.cat == Cat.Desktop || dev.cat == Cat.Laptop ? "" : $" של {dev.brand}")}. {j.title}" });
            j.chat.Add(new ChatLine { text = build ? $"אני מ{j.city}. את החלקים אתה קונה, ומה שנשאר מהתקציב שלך. צריך את זה תוך {j.deadline} ימים." : $"אני מ{j.city}. מוכן לשלם {UI.Money(j.pay)}, אם אפשר תוך {(j.deadline == 1 ? "יום" : j.deadline + " ימים")}." });
            s.jobs.Add(j); s.devices.Add(d);
            return j;
        }

        /// Labour is worth a little more as the lab's name grows.
        public static float LaborScale(SaveData s) => 1 + Mathf.Min(s.level - 1, 19) * .035f;

        static int CheapestFix(DeviceState d, string slot)
        {
            var sd = d.D.Slot(slot);
            var cur = d.Part(slot).D;
            var opts = Catalog.Parts.Where(p => Catalog.Fits(p, sd, d.D) && (p.socket == null || p.socket == cur.socket || p.socket == "ANY") && (p.ramType == null || p.ramType == cur.ramType)
                && (p.type != "psu" || p.psu >= Rules.Watts(d)) && (p.type != "cooler" || p.cool >= (d.Part("cpu")?.D.watts ?? 0) * .9f) && (p.type != "ram" || p.gb >= cur.gb) && (p.type != "gpu" || p.perf >= cur.perf * .8f)
                && (!Rules.IsStorage(p.type) || p.gb >= cur.gb * .9f) && (p.type != "cpu" || p.perf >= cur.perf * .8f)).Select(p => p.price);
            return opts.DefaultIfEmpty(cur.price).Min();
        }

        public static void Accept(SaveData s, Job j)
        {
            j.status = "accepted"; j.dayAccepted = s.day; j.unread = false;
            var d = s.devices.First(x => x.uid == j.device);
            j.original = d.slots.Where(x => x.part != null).Select(x => x.slot + "=" + x.part.uid).ToList();
            var who = CustomerById(j.customerId);
            j.chat.Add(new ChatLine { me = true, text = "סגור, תביא אותו. נטפל בזה." });
            j.chat.Add(new ChatLine { text = who?.trait switch { "grumpy" => "טוב. נראה.", "rushed" => "מעולה, אני כבר בדרך!", "business" => "מצוין. שליח יביא אותו תוך שעה.", _ => "מעולה, תודה!" } });
        }

        // ------------------------------------------------------------ return
        public class Outcome { public int pay, stars, xp, tip, partsCost; public List<string> notes = new(); public bool fixedAll; }

        public static Outcome Evaluate(SaveData s, Job j, DeviceState d)
        {
            var o = new Outcome();
            float factor = 1; int stars = 5;
            var unresolved = j.faults.Where(f => !Rules.FaultFixed(d, f)).ToList();
            o.fixedAll = unresolved.Count == 0;
            if (!o.fixedAll)
            {
                factor *= .25f; stars -= 3;
                o.notes.Add("לא בוצע: " + string.Join(", ", unresolved.Select(Rules.FaultName)));
            }
            var broken = d.AllParts().Where(p => p.broken).ToList();
            foreach (var p in broken.Where(p => !unresolved.Any(f => f == "broken:" + Rules.SlotOf(d, p))))
            { stars -= 1; factor -= .2f; o.notes.Add("הוחזר עם רכיב תקול: " + p.D.name); }
            // unnecessary replacements
            var free = new HashSet<string>();
            foreach (var f in j.faults)
            {
                var k = f.Split(':')[0];
                if (k is "ram" or "dual") { free.Add("ram"); free.Add("laptop_ram"); }
                if (k is "storage" or "fast" or "clone") { free.Add("ssd"); free.Add("hdd"); free.Add("m2"); }
                if (k is "gpu" or "bench") free.Add("gpu");
                if (k is "psu" or "gpu" or "bench" or "cpu") free.Add("psu");
                if (k is "cpu" or "bench") { free.Add("cpu"); free.Add("cooler"); }
                if (k is "temp" or "oc") { free.Add("cooler"); free.Add("fan"); }
                if (k is "fans" or "rgb") { free.Add("fan"); free.Add("ram"); free.Add("cooler"); }
                if (k == "build") foreach (var t in Catalog.Types.Keys) free.Add(t);
            }
            foreach (var orig in j.original)
            {
                var kv = orig.Split('=');
                var cur = d.Part(kv[0]);
                if (cur != null && cur.uid == kv[1]) continue;
                var type = d.D.Slot(kv[0]).type;
                if (j.faults.Contains("broken:" + kv[0]) || free.Contains(type)) continue;
                // the same part moved to another slot is fine (dual channel)
                if (d.AllParts().Any(p => p.uid == kv[1])) continue;
                if (cur == null) { stars -= 2; factor -= .3f; o.notes.Add("חסר רכיב שהיה במכשיר: " + d.D.Slot(kv[0]).label); continue; }
                stars -= 1; factor -= .15f; o.notes.Add("הוחלף בלי צורך: " + d.D.Slot(kv[0]).label + " (הלקוח לא ביקש)");
            }
            // downgrades: the customer notices a weaker part than before
            if (d.D.cat == Cat.Desktop && !j.faults.Contains("build"))
            {
                // nothing to compare for a new build
            }
            int late = s.day - (j.dayAccepted + j.deadline);
            if (late > 0) { stars -= j.rush ? 2 : 1; factor -= j.rush ? .3f : .1f; o.notes.Add(j.rush ? "איחור בעבודה דחופה" : "איחור במסירה"); }
            foreach (var u in new[] { "decor1", "decor2", "decor3", "decor4" }) if (s.upgrades.Contains(u)) factor += .05f;
            if (s.upgrades.Contains("decor5")) factor += .1f;
            if (s.upgrades.Contains("authorized")) factor += .15f;
            if (j.vip && stars < 5) { factor -= .25f; o.notes.Add("לקוח ה-VIP ציפה לעבודה מושלמת"); }
            o.stars = Mathf.Clamp(stars, 1, 5);
            o.pay = Mathf.Max(0, Mathf.RoundToInt(j.pay * Mathf.Max(factor, .1f)));
            var who = CustomerById(j.customerId);
            if (o.stars == 5 && who != null && Random.value < who.tip) { o.tip = Mathf.RoundToInt(j.pay * .1f / 10f) * 10 + 20; o.notes.Add($"הלקוח השאיר טיפ: {UI.Money(o.tip)}"); }
            o.xp = Mathf.RoundToInt(j.xp * (o.stars / 5f) * (o.fixedAll ? 1 : .3f));
            if (o.notes.Count == 0 || (o.notes.Count == 1 && o.tip > 0)) o.notes.Insert(0, "עבודה מושלמת! הלקוח מרוצה מאוד");
            return o;
        }

        public static string Goodbye(Job j, Outcome o)
        {
            var who = CustomerById(j.customerId);
            int total = o.pay + o.tip;
            if (o.stars >= 5) return who?.trait switch
            {
                "grumpy" => $"טוב, אני מודה: עבודה טובה. העברתי {UI.Money(total)}.",
                "techie" => $"עבודה נקייה, בדקתי הכול. העברתי {UI.Money(total)}. תודה!",
                "business" => $"מקצועי ומהיר. {UI.Money(total)} בחשבונך. נעבוד שוב.",
                "generous" => $"מושלם! העברתי {UI.Money(total)}. אמליץ עליך לכולם.",
                _ => $"קיבלתי, עובד מצוין! העברתי {UI.Money(total)}. תודה רבה!"
            };
            if (o.stars >= 4) return $"קיבלתי, עובד טוב. העברתי {UI.Money(total)}. תודה!";
            if (o.stars >= 2) return who?.trait == "grumpy" ? $"ידעתי. העברתי {UI.Money(total)} וזהו." : $"קיבלתי... ציפיתי ליותר. העברתי {UI.Money(total)}.";
            return $"זה לא בסדר. העברתי רק {UI.Money(total)}.";
        }

        public static string PostMeaning(string code) => code switch
        {
            "00" => "לוח האם לא מתחיל לעבוד (לוח אם תקול)",
            "C0" => "אין מעבד, או שהוא לא נעול בתושבת",
            "C1" => "המעבד תקול",
            "C8" => "אין חשמל למעבד (כבל 8 פין)",
            "CF" => "אין קירור למעבד",
            "d3" => "בעיה בזיכרון",
            "b2" => "בעיה בכרטיס המסך",
            "b0" => "אין גרפיקה",
            "A2" => "אין כונן תקין",
            "E5" => "הגדרות ה-BIOS אופסו",
            "PS" => "ספק כוח חלש מדי",
            "A0" => "הכול תקין",
            _ => "לא ידוע"
        };

        public static readonly Dictionary<string, string> PostSlot = new() { { "00", "mb" }, { "C1", "cpu" }, { "b2", "gpu" } };

        public static string Hint(SaveData s, Job j, DeviceState d, BootResult lastBoot, bool poweredOnce, bool powered = false) => Assistant.ForJob(s, j, d, lastBoot, poweredOnce, powered)?.text;
    }
}
