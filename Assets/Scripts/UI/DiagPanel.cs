using System.Collections;
using System.Linq;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hamaabada
{
    /// The bench monitor: a small "operating system" with test apps for the device on the bench.
    public class DiagPanel : Panel
    {
        RectTransform apps, view; RTLTextMeshPro status;
        Coroutine running;
        Workshop W => Workshop.I;
        DeviceState D => W.Dev;

        RectTransform desk, win, bar; RTLTextMeshPro winTitle, clock; Image winIcon;
        string openApp;

        public override void Build()
        {
            // the bench monitor: a dark bezel around a bright desktop
            Frame(null, new Vector2(1620, 960), Theme.H("#15181D"), false);
            body.Place(Vector2.zero, Vector2.one, new Vector2(16, 44), new Vector2(-16, -16));
            var brand = UI.Txt(card, "FANTEX", 18, new Color(1, 1, 1, .45f), TextAlignmentOptions.Center, true, "brand", false, true); brand.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(0, 38));
            var close = UI.Btn(card, "סגור", () => UIRoot.I.Close(this), new Color(1, 1, 1, .12f), Theme.Text, 20, "close"); ((RectTransform)close.transform).At(new Vector2(0, 0), new Vector2(18, 4), new Vector2(130, 36), new Vector2(0, 0)); close.name = "close"; close.Min(-1, 30);
            var screen = UI.Img(body, Theme.H("#2E7FA8"), "round8", "screen"); screen.rectTransform.Fill(); screen.raycastTarget = true;
            screen.gameObject.AddComponent<UnityEngine.UI.RectMask2D>();
            var g1 = UI.Img(screen.transform, Theme.H("#7FD8D0", .85f), "glow", "wall1"); g1.rectTransform.At(new Vector2(.2f, .25f), Vector2.zero, new Vector2(1500, 1500));
            var g2 = UI.Img(screen.transform, Theme.H("#F4C98A", .55f), "glow", "wall2"); g2.rectTransform.At(new Vector2(.85f, .9f), Vector2.zero, new Vector2(1300, 1300));
            float barH = UI.Phone ? 62 : 56;
            // taskbar
            bar = UI.Img(screen.transform, Theme.H("#F4F6F8", .92f), null, "taskbar").rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, barH));
            var bh = UI.HList(bar, 10, 0, TextAnchor.MiddleRight); bh.padding = new RectOffset(14, 14, 6, 6);
            var start = UI.Img(bar, Theme.TealDim, "round8", "start"); start.Size(barH - 14, barH - 14); UI.Icon(start.transform, "chip", Color.white, 26).Free().rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(26, 26));
            UI.Txt(bar, "חלונות 12", 22, Theme.TextDark, TextAlignmentOptions.Right, true, "os", false, true).Size(120, 30);
            status = UI.Txt(bar, "", 21, Theme.MutedDark, TextAlignmentOptions.Right, false, "status", true, true); status.Flex(1); status.Size(-1, barH - 20);
            clock = UI.Txt(bar, "", 21, Theme.TextDark, TextAlignmentOptions.Left, true, "clock", false, true); clock.Size(150, 30);
            // desktop icons (right) and the window area (left)
            float iconsW = UI.Phone ? 480 : 500;   // three columns: a desktop has eleven test apps
            desk = UI.Rect("desktop", screen.transform).Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-iconsW, barH + 12), new Vector2(-14, -14));
            var grid = desk.gameObject.AddComponent<UnityEngine.UI.GridLayoutGroup>(); grid.cellSize = new Vector2((iconsW - 32) / 3, UI.Phone ? 124 : 132); grid.spacing = new Vector2(8, 8);
            grid.startCorner = UnityEngine.UI.GridLayoutGroup.Corner.UpperRight; grid.childAlignment = TextAnchor.UpperRight;
            apps = desk;
            var ws = UI.Img(screen.transform, new Color(0, 0, 0, .25f), "shadow", "winshadow"); ws.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(0, barH - 4), new Vector2(-iconsW - 2, 10));
            win = UI.Img(screen.transform, Color.white, "round16", "window").rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(22, barH + 18), new Vector2(-iconsW - 22, -14));
            var tb = UI.Img(win, Theme.H("#E9EDF1"), "round16", "titlebar"); tb.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -52), Vector2.zero);
            var th = UI.HList(tb.transform, 10, 0, TextAnchor.MiddleRight); th.padding = new RectOffset(16, 16, 6, 6);
            winIcon = UI.Icon(tb.transform, "monitor", Theme.TealDim, 28);
            winTitle = UI.Txt(tb.transform, "", 24, Theme.TextDark, TextAlignmentOptions.Right, true, "wintitle", false, true); winTitle.Flex(1); winTitle.Size(-1, 34);
            view = UI.Rect("view", win).Place(Vector2.zero, Vector2.one, new Vector2(28, 22), new Vector2(-28, -66));
        }

        public override void OnClose() { if (running != null) App.I.StopCoroutine(running); running = null; if (W.View) { W.stressT = -1; W.View.Load = W.View.Powered ? .15f : 0; } }

        void App1(string name, string icon, System.Action a, bool enabled = true, string id = null)
        {
            var tile = UI.Rect("app_" + (id ?? icon), apps);
            var b = tile.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None;
            var hit = tile.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, .001f);
            tile.gameObject.AddComponent<Press>();
            var sq = UI.Img(tile, enabled ? Color.white : new Color(1, 1, 1, .45f), "round16", "sq"); sq.rectTransform.At(new Vector2(.5f, 1), new Vector2(0, -4), new Vector2(72, 72), new Vector2(.5f, 1));
            UI.Icon(sq.transform, icon, enabled ? Theme.TealDim : Theme.MutedDark, 40).Free().rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40));
            var lb = UI.Img(tile, new Color(1, 1, 1, enabled ? .78f : .4f), "round8", "labelbg"); lb.rectTransform.Place(Vector2.zero, new Vector2(1, 1), new Vector2(4, 2), new Vector2(-4, -82));
            var t = UI.Txt(lb.transform, name, 19, Theme.TextDark, TextAlignmentOptions.Center, true, "label"); t.rectTransform.Fill(4);
            b.interactable = enabled;
            b.onClick.AddListener(() =>
            {
                Sound.Play("select", .6f);
                if (running != null) { App.I.StopCoroutine(running); running = null; W.stressT = -1; }
                UI.Clear(view); winTitle.text = name; winIcon.sprite = UI.S(icon); a();
            });
        }

        void Screen(bool on) { win.gameObject.SetActive(on); win.parent.Find("winshadow").gameObject.SetActive(on); }

        public override void Refresh()
        {
            UI.Clear(apps); UI.Clear(view);
            clock.text = App.I.Career != null && !App.I.Career.Free ? $"יום {App.I.Career.S.day} · {System.DateTime.Now:HH:mm}" : System.DateTime.Now.ToString("HH:mm");
            winTitle.text = "ברוכים הבאים"; winIcon.sprite = UI.S("monitor");
            if (!W.View) { status.text = "אין מכשיר על השולחן"; Big("אין מכשיר על השולחן", "קבל עבודה בהזמנות ושים מכשיר על השולחן"); return; }
            var b = W.View.Powered ? (W.lastBoot ?? Rules.Boot(D)) : null;
            status.text = $"{D.D.name} · " + (b == null ? "כבוי" : b.message);
            if (b == null)
            {
                Big("המכשיר כבוי", "הדלק אותו כדי להריץ בדיקות");
                var pb = UI.Btn(view, "הדלק את המכשיר", () => { W.TogglePower(); Refresh(); }, Theme.Teal, Theme.TextDark, 30, "power");
                ((RectTransform)pb.transform).At(new Vector2(.5f, .25f), Vector2.zero, new Vector2(340, 80)); pb.name = "poweron";
                return;
            }
            if (D.D.cat == Cat.Desktop && App.I.Career.Has("post"))
            {
                var post = UI.Img(view, Theme.H("#10161C"), "round16", "post"); post.rectTransform.At(new Vector2(0, 0), new Vector2(0, 0), new Vector2(330, 110), Vector2.zero);
                var pv = UI.VList(post.transform, 0, 0, TextAnchor.MiddleCenter); pv.padding = new RectOffset(10, 10, 8, 8);
                var t = UI.Txt(post.transform, $"POST  {b.code}", 40, Theme.H("#FF5A3C"), TextAlignmentOptions.Center, true, "code", false, true); t.font = UI.Heavy; t.Size(-1, 50);
                UI.Txt(post.transform, Jobs.PostMeaning(b.code), 19, Theme.H("#FFB4A6"), TextAlignmentOptions.Center, false, "meaning", true, true).Size(-1, 34);
                if (!b.boots && Jobs.PostSlot.TryGetValue(b.code, out var ps)) W.See(ps);
            }
            bool display = b.display;
            switch (D.D.cat)
            {
                case Cat.Desktop:
                    App1("מידע מערכת", "info", SysInfo, display, "info");
                    App1("הגדרות BIOS", "settings", Bios, display, "bios");
                    App1("התקנת מערכת הפעלה", "download", InstallOs, display && D.bios && !D.os && D.AllParts().Any(p => Rules.IsStorage(p.D.type) && !p.broken), "os");
                    App1("סריקת וירוסים", "virus", Virus, b.boots, "virus");
                    App1("מנהלי התקנים", "chip", Drivers, b.boots, "drivers");
                    App1("בדיקת זיכרון", "zoom", MemTest, display, "memtest");
                    App1("בריאות כוננים", "save", Smart, display, "smart");
                    App1("שיבוט כונן", "next", Clone, b.boots, "clone");
                    App1("מבחן עומס", "thermo", Stress, b.boots, "stress");
                    App1("מבחן ביצועים", "chart", Bench, b.boots, "bench");
                    App1("אוברקלוקינג", "upgrade", Overclock, b.boots, "oc");
                    break;
                case Cat.Laptop:
                    App1("מידע מערכת", "info", SysInfo, display, "info");
                    App1("הגדרות BIOS", "settings", Bios, display, "bios");
                    App1("בריאות סוללה", "battery", Battery, b.post, "battery");
                    App1("בדיקת מקלדת", "chip", Keyboard, b.boots, "keyboard");
                    App1("בדיקת רשת", "search", Network, b.boots, "network");
                    App1("בדיקת זיכרון", "zoom", MemTest, display, "memtest");
                    App1("סריקת וירוסים", "virus", Virus, b.boots, "virus");
                    App1("שיבוט כונן", "next", Clone, b.boots, "clone");
                    App1("מבחן עומס", "thermo", Stress, b.boots, "stress");
                    App1("התקנת מערכת הפעלה", "download", InstallOs, b.post && D.bios && !D.os && D.Part("ssd") != null && !D.Part("ssd").broken, "os");
                    break;
                case Cat.Console:
                    App1("מידע מערכת", "info", SysInfo, display, "info");
                    App1("מבחן עומס", "thermo", Stress, b.powers && D.Part("fan") != null, "stress");
                    if (D.D.Slot("drive") != null) App1("בדיקת כונן דיסקים", "play", Disc, display, "disc");
                    break;
                case Cat.Controller:
                    App1("בדיקת סטיקים", "zoom", Sticks, true, "sticks");
                    App1("בריאות סוללה", "battery", Battery, true, "battery");
                    break;
                default:
                    App1("בדיקת מסך", "phone", ScreenTest, b.powers && D.Part("screen") != null, "screen");
                    App1("בריאות סוללה", "battery", Battery, b.powers, "battery");
                    App1("בדיקת טעינה", "power", Charging, b.powers, "charging");
                    App1("בדיקת מצלמה", "camera", CameraTest, b.boots, "camera");
                    App1("בדיקת שמע ורטט", "play", Audio, b.boots, "audio");
                    break;
            }
            if (!display && D.D.cat != Cat.Controller && D.D.cat != Cat.Phone) { winTitle.text = "אין אות"; Big("אין אות מהמכשיר", b.message); }
            else Big("בחר בדיקה", "הסמלים מימין פותחים את כלי הבדיקה");
        }

        public bool Running => running != null;

        /// Starts a test app by its id (the assistant and the playtest bot use the same ids).
        public bool Launch(string app)
        {
            if (!W.View || !W.View.Powered) return false;
            if (running != null) { App.I.StopCoroutine(running); running = null; W.stressT = -1; }
            UI.Clear(view);
            winTitle.text = app switch { "info" => "מידע מערכת", "os" => "התקנת מערכת הפעלה", "virus" => "סריקת וירוסים", "stress" => "מבחן עומס", "bench" => "מבחן ביצועים", "oc" => "אוברקלוקינג", "battery" => "בריאות סוללה", "keyboard" => "בדיקת מקלדת", "sticks" => "בדיקת סטיקים", "charging" => "בדיקת טעינה", "camera" => "בדיקת מצלמה", "screen" => "בדיקת מסך", "bios" => "הגדרות BIOS", "drivers" => "מנהלי התקנים", "memtest" => "בדיקת זיכרון", "smart" => "בריאות כוננים", "clone" => "שיבוט כונן", "network" => "בדיקת רשת", "disc" => "בדיקת כונן דיסקים", "audio" => "בדיקת שמע ורטט", _ => "" };
            switch (app)
            {
                case "info": SysInfo(); return true;
                case "os": if (D.os) return false; InstallOs(); return true;
                case "virus": Virus(); return true;
                case "stress": Stress(); return true;
                case "bench": Bench(); return true;
                case "oc": Overclock(); return true;
                case "battery": Battery(); return true;
                case "keyboard": Keyboard(); return true;
                case "sticks": Sticks(); return true;
                case "charging": Charging(); return true;
                case "camera": CameraTest(); return true;
                case "screen": ScreenTest(); return true;
                case "bios": Bios(); if (!D.bios) BiosFix(); return true;
                case "drivers": Drivers(); if (!D.drivers) DriversFix(); return true;
                case "memtest": MemTest(); return true;
                case "smart": Smart(); return true;
                case "clone": Clone(); if (CanClone(out _)) CloneRun(); return true;
                case "network": Network(); return true;
                case "disc": Disc(); return true;
                case "audio": Audio(); return true;
            }
            return false;
        }

        void Big(string a, string b)
        {
            var t = UI.Txt(view, a, 64, Theme.TextDark, TextAlignmentOptions.Center, true); t.rectTransform.Place(new Vector2(0, .5f), new Vector2(1, .8f));
            var s = UI.Txt(view, b, 30, Theme.MutedDark, TextAlignmentOptions.Center); s.rectTransform.Place(new Vector2(0, .3f), new Vector2(1, .5f));
        }

        RTLTextMeshPro Line(string text, float y, float size = 30, Color? c = null)
        {
            var t = UI.Txt(view, text, size, c ?? Theme.TextDark, TextAlignmentOptions.Right); t.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -y - size * 1.6f), new Vector2(0, -y));
            return t;
        }

        Image Progress(float y, out RTLTextMeshPro label)
        {
            var bg = UI.Img(view, Theme.H("#DAD6CD"), "pill"); bg.rectTransform.Place(new Vector2(.1f, 1), new Vector2(.9f, 1), new Vector2(0, -y - 40), new Vector2(0, -y));
            var f = UI.Img(bg.transform, Theme.TealDim, "pill"); f.rectTransform.Fill(4); f.type = Image.Type.Filled; f.fillMethod = Image.FillMethod.Horizontal; f.fillOrigin = 1; f.fillAmount = 0;
            label = UI.Txt(view, "", 28, Theme.MutedDark, TextAlignmentOptions.Center); label.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -y - 100), new Vector2(0, -y - 50));
            return f;
        }

        void Run(IEnumerator e) => running = App.I.StartCoroutine(e);

        // ------------------------------------------------------------ apps
        void SysInfo()
        {
            float y = 0;
            void L(string s, Color? c = null) { Line(s, y, 30, c); y += 54; }
            var parts = D.D.slots.Where(s => D.Part(s.id) != null).ToList();
            if (D.D.cat == Cat.Desktop)
            {
                var cpu = D.Part("cpu"); L("מעבד: " + (cpu?.D.name ?? "-"));
                L("לוח אם: " + (D.Part("mb")?.D.name ?? "-"));
                int installed = D.slots.Where(s => s.part != null && s.part.D.type == "ram").Sum(s => s.part.D.gb), ok = Rules.RamGb(D);
                L(ok < installed ? $"זיכרון: מזוהים רק {ok}GB מתוך {installed}GB מותקנים" : $"זיכרון: {ok}GB", ok < installed ? Theme.H("#D97706") : (Color?)null);
                if (ok < installed) foreach (var s in D.slots.Where(s => s.part != null && s.part.D.type == "ram" && s.part.broken)) W.See(s.slot);
                L("כרטיס מסך: " + (D.Part("gpu")?.D.name ?? (cpu?.D.igpu > 0 ? "גרפיקה מובנית" : "-")));
                L($"אחסון: {UI.Size(Rules.StorageGb(D))} בסך הכול");
                foreach (var dp in D.AllParts().Where(p => Rules.IsStorage(p.D.type) && !p.broken)) L("כונן: " + dp.D.name, Theme.MutedDark);
                var psu = D.Part("psu"); int need = Rules.Watts(D);
                L($"ספק כוח: {psu?.D.psu ?? 0}W · צריכה משוערת {need}W", psu != null && psu.D.psu < need ? Theme.RedDark : (Color?)null);
                L("מערכת הפעלה: " + (D.os ? (D.virus ? "מותקנת · איטית מאוד" : "מותקנת") : "לא מותקנת"));
            }
            else if (D.D.cat == Cat.Laptop)
            {
                L($"זיכרון: {Rules.RamGb(D)}GB"); L("אחסון: " + (D.Part("ssd")?.D.name ?? "-")); L("סוללה: " + (D.Part("battery") == null ? "לא מותקנת" : "מותקנת"));
            }
            else if (D.D.cat == Cat.Console)
            {
                L($"{D.D.name} · {D.D.brand}"); L($"אחסון: 825GB פנימי + {Rules.StorageGb(D)}GB הרחבה"); L("שקע HDMI: " + (D.Part("hdmi") != null && !D.Part("hdmi").broken ? "תקין" : "אין אות"));
            }
        }

        void InstallOs()
        {
            var bar = Progress(160, out var lab);
            Line("התקנת מערכת ההפעלה \"חלונות 12\"", 40, 36);
            Run(Steps(4.5f, bar, lab, new[] { "מעתיק קבצים...", "מתקין מנהלי התקנים...", "מגדיר את המערכת...", "כמעט סיימנו..." }, () =>
            {
                D.os = true; D.virus = false; lab.text = "ההתקנה הסתיימה! המחשב יופעל מחדש";
                W.lastBoot = Rules.Boot(D); Sound.Play("coin"); App.I.Hud.Refresh();
            }));
        }

        void Virus()
        {
            var bar = Progress(160, out var lab);
            Line("סורק וירוסים \"מגן-על\"", 40, 36);
            int found = D.virus ? Random.Range(7, 31) : 0;
            Run(Steps(4f, bar, lab, new[] { "סורק קבצי מערכת...", "סורק דפדפנים...", "סורק תוכנות הפעלה..." }, () =>
            {
                lab.text = found > 0 ? $"נמצאו ונוקו {found} איומים! המחשב נקי" : "לא נמצאו איומים";
                D.virus = false; W.lastBoot = Rules.Boot(D); Sound.Play(found > 0 ? "coin" : "click");
            }));
        }

        IEnumerator Steps(float dur, Image bar, RTLTextMeshPro lab, string[] steps, System.Action done)
        {
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                bar.fillAmount = t / dur; lab.text = steps[Mathf.Min(steps.Length - 1, (int)(t / dur * steps.Length))];
                yield return null;
            }
            bar.fillAmount = 1; done(); running = null;
        }

        void Stress()
        {
            Line("מבחן עומס: 10 דקות של עומס מלא, בהילוך מהיר", 0, 34);
            var rowR = UI.Rect("rings", view).Place(new Vector2(0, .25f), new Vector2(1, .85f));
            UI.HList(rowR, 80, 0, TextAnchor.MiddleCenter);
            RTLTextMeshPro Ring(string name, out Image fill)
            {
                var host = UI.Rect("r", rowR); host.Size(260, 300);
                var r = UI.Ring(host, 240, 0, Theme.TealDim, out fill); r.color = new Color(0, 0, 0, .1f); r.rectTransform.At(new Vector2(.5f, 1), Vector2.zero, new Vector2(240, 240), new Vector2(.5f, 1));
                var v = UI.Txt(r.transform, "--", 54, Theme.TextDark, TextAlignmentOptions.Center, true); v.rectTransform.Fill();
                var n = UI.Txt(host, name, 28, Theme.MutedDark, TextAlignmentOptions.Center, true); n.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, 50));
                return v;
            }
            var cpuT = Ring(D.D.cat == Cat.Console ? "שבב" : "מעבד", out var cf);
            RTLTextMeshPro gpuT = null; Image gf = null;
            if (D.D.cat == Cat.Desktop && D.Part("gpu") != null) gpuT = Ring("כרטיס מסך", out gf);
            var lab = Line("", 520, 32, Theme.MutedDark);
            W.stressT = 0;
            Run(StressRun(cpuT, cf, gpuT, gf, lab));
        }

        IEnumerator StressRun(RTLTextMeshPro cpuT, Image cf, RTLTextMeshPro gpuT, Image gf, RTLTextMeshPro lab)
        {
            var target = Rules.Temps(D, 1);
            float c = 35, g = 33, dur = 8;
            bool weakPsu = D.D.cat == Cat.Desktop && D.Part("psu") != null && Rules.Watts(D) > D.Part("psu").D.psu;
            for (float t = 0; t < dur; t += Time.deltaTime)
            {
                c = Mathf.Lerp(c, target.cpu, Time.deltaTime * .7f); g = Mathf.Lerp(g, target.gpu, Time.deltaTime * .7f);
                cpuT.text = Mathf.RoundToInt(c) + "°"; cf.fillAmount = c / 110f; cf.color = c > 90 ? Theme.RedDark : c > 78 ? Theme.H("#D97706") : Theme.Teal;
                if (gpuT) { gpuT.text = Mathf.RoundToInt(g) + "°"; gf.fillAmount = g / 110f; gf.color = g > 88 ? Theme.RedDark : g > 78 ? Theme.H("#D97706") : Theme.Teal; }
                lab.text = $"דקה {Mathf.FloorToInt(t / dur * 10) + 1} מתוך 10";
                if (weakPsu && t > 2.5f) { Shutdown(lab, "המחשב כבה תחת עומס: ספק הכוח חלש מדי לרכיבים"); W.See("psu"); yield break; }
                if (c > Rules.ShutdownTemp || g > Rules.ShutdownTemp + 3) { Shutdown(lab, D.D.cat == Cat.Console ? "הקונסולה התחממה ונכבתה!" : "המכשיר התחמם יותר מדי ונכבה!"); yield break; }
                if (D.ocCpu + D.ocGpu > 0 && (c > 92 || g > 92) && t > 5) { Shutdown(lab, "קריסה! האוברקלוקינג לא יציב בטמפרטורה הזו"); yield break; }
                yield return null;
            }
            lab.text = gpuT ? $"עבר בהצלחה · מעבד עד {Mathf.RoundToInt(c)} מעלות, כרטיס מסך עד {Mathf.RoundToInt(g)} מעלות" : $"עבר בהצלחה · עד {Mathf.RoundToInt(c)} מעלות";
            lab.color = Theme.GreenDark; Sound.Play("coin");
            W.stressT = -1; W.View.Load = .15f; running = null;
        }

        void Shutdown(RTLTextMeshPro lab, string msg)
        {
            lab.text = msg; lab.color = Theme.RedDark; Sound.Play("deny");
            W.stressT = -1; W.View.SetPower(false); W.View.Load = 0; running = null;
            App.I.Toast(msg, 4);
            foreach (var f in new[] { "fan", "fan_f0", "fan_f1", "fan_r", "cooler" }) if (D.Part(f)?.broken == true) W.See(f);
            App.I.Hud.Refresh();
        }

        void Bench()
        {
            Line("מבחן ביצועים בתלת-ממד", 0, 36);
            var bar = Progress(120, out var lab);
            var score = UI.Txt(view, "", 110, Theme.TealDim, TextAlignmentOptions.Center, true); score.rectTransform.Place(new Vector2(0, .2f), new Vector2(1, .55f));
            W.stressT = 0;
            Run(Steps(5f, bar, lab, new[] { "סצנה 1: מעבד", "סצנה 2: גרפיקה", "סצנה 3: משולב" }, () =>
            {
                int s = Rules.Benchmark(D);
                App.I.LastBench = s;
                score.text = s.ToString("N0");
                string tier = s > 17000 ? "מפלצת גיימינג" : s > 11000 ? "מחשב גיימינג" : s > 6000 ? "מחשב ביתי טוב" : "מחשב משרדי";
                lab.text = $"דירוג: {tier}"; Sound.Play("levelup");
                W.stressT = -1; W.View.Load = .15f;
            }));
        }

        void Overclock()
        {
            Line("אוברקלוקינג: יותר ביצועים, יותר חום", 0, 34);
            void MakeSlider(string label, float y, int value, System.Action<int> set)
            {
                var t = Line($"{label}: +{value}%", y, 32);
                var sl = UI.Rect("slider", view).Place(new Vector2(.1f, 1), new Vector2(.9f, 1), new Vector2(0, -y - 130), new Vector2(0, -y - 70));
                var s = sl.gameObject.AddComponent<UnityEngine.UI.Slider>();
                var bg = UI.Img(sl, Theme.H("#DAD6CD"), "pill"); bg.rectTransform.Place(new Vector2(0, .3f), new Vector2(1, .7f));
                var fill = UI.Img(UI.Rect("fa", sl).Place(new Vector2(0, .3f), new Vector2(1, .7f)), Theme.H("#D97706"), "pill"); fill.rectTransform.Fill();
                var knob = UI.Img(UI.Rect("ha", sl).Fill(), Color.white, "circle"); knob.rectTransform.sizeDelta = new Vector2(50, 50); knob.raycastTarget = true;
                s.fillRect = fill.rectTransform; s.handleRect = knob.rectTransform; s.targetGraphic = knob; s.direction = UnityEngine.UI.Slider.Direction.RightToLeft;
                s.minValue = 0; s.maxValue = 30; s.wholeNumbers = true; s.value = value;
                s.onValueChanged.AddListener(v => { set((int)v); t.text = $"{label}: +{(int)v}%"; });
            }
            MakeSlider("מעבד", 90, D.ocCpu, v => D.ocCpu = v);
            MakeSlider("כרטיס מסך", 260, D.ocGpu, v => D.ocGpu = v);
            Line("טיפ: אחרי שינוי, הרץ מבחן עומס ומבחן ביצועים", 440, 26, Theme.MutedDark);
        }

        // ---- BIOS setup
        RTLTextMeshPro biosLab; Image biosBar;
        void Bios()
        {
            UI.Clear(view);
            Line("הגדרות BIOS", 0, 40);
            Line(D.bios ? "ההגדרות תקינות" : "ההגדרות אופסו: השעון חזר ל-01/01/2000 וסדר האתחול ריק", 70, 28, D.bios ? Theme.GreenDark : Theme.RedDark);
            var mb = D.Part("mb");
            Line("לוח אם: " + (mb?.D.name ?? D.D.name), 130, 26, Theme.MutedDark);
            Line("סוללת השעון (CR2032): " + (D.bios ? "3.0 וולט, תקינה" : "הוחלפה. צריך להגדיר מחדש"), 175, 26, Theme.MutedDark);
            Line("סדר אתחול: " + (D.bios ? "הכונן הראשי ראשון" : "לא מוגדר"), 220, 26, Theme.MutedDark);
            biosBar = Progress(280, out biosLab);
            if (!D.bios)
            {
                var fix = UI.Btn(view, "טען ברירות מחדל והגדר שעון ואתחול", BiosFix, Theme.Teal, Theme.TextDark, 28, "settings");
                ((RectTransform)fix.transform).At(new Vector2(.5f, 1), new Vector2(0, -(280 + 108)), new Vector2(620, 70), new Vector2(.5f, 1)); fix.name = "bios_fix";
            }
        }

        void BiosFix()
        {
            if (running != null || D.bios) return;
            Run(Steps(3f, biosBar, biosLab, new[] { "טוען ברירות מחדל...", "מגדיר תאריך ושעה...", "מגדיר סדר אתחול...", "שומר ויוצא..." }, () =>
            {
                D.bios = true; W.lastBoot = Rules.Boot(D); Sound.Play("coin"); App.I.Hud.Refresh();
                biosLab.text = "ההגדרות נשמרו. המחשב ממשיך לעלות"; status.text = $"{D.D.name} · " + W.lastBoot.message;
            }));
        }

        // ---- drivers
        RTLTextMeshPro drvLab; Image drvBar;
        void Drivers()
        {
            UI.Clear(view);
            Line("מנהל ההתקנים", 0, 40);
            float y = 70;
            var gpu = D.Part("gpu");
            foreach (var (name, has) in new[] { ("כרטיס מסך: " + (gpu?.D.name ?? "גרפיקה מובנית"), true), ("כרטיס קול", true), ("כרטיס רשת", true), ("ערכת השבבים של לוח האם", true) })
            { Line(name + (D.drivers ? " · מנהל התקן מעודכן" : " · חסר מנהל התקן"), y, 26, D.drivers ? Theme.GreenDark : Theme.H("#D97706")); y += 46; }
            drvBar = Progress(y + 30, out drvLab);
            if (!D.drivers)
            {
                var fix = UI.Btn(view, "הורד והתקן את כל מנהלי ההתקנים", DriversFix, Theme.Teal, Theme.TextDark, 28, "download");
                ((RectTransform)fix.transform).At(new Vector2(.5f, 1), new Vector2(0, -(y + 30 + 108)), new Vector2(620, 70), new Vector2(.5f, 1)); fix.name = "drivers_fix";
            }
        }

        void DriversFix()
        {
            if (running != null || D.drivers) return;
            Run(Steps(4f, drvBar, drvLab, new[] { "מוריד מנהל התקן לכרטיס המסך...", "מתקין כרטיס קול...", "מתקין כרטיס רשת...", "מתקין ערכת שבבים..." }, () =>
            {
                D.drivers = true; W.lastBoot = Rules.Boot(D); Sound.Play("coin"); App.I.Hud.Refresh();
                drvLab.text = "כל מנהלי ההתקנים הותקנו. הרזולוציה והקול חזרו"; status.text = $"{D.D.name} · " + W.lastBoot.message;
            }));
        }

        // ---- memory test
        void MemTest()
        {
            Line("בדיקת זיכרון: ארבעה מעברים על כל מקל", 0, 34);
            var bar = Progress(70, out var lab);
            var sticks = D.slots.Where(s => s.part != null && s.part.D.type is "ram" or "laptop_ram").ToList();
            Run(Steps(4f, bar, lab, new[] { "מעבר 1 מתוך 4...", "מעבר 2 מתוך 4...", "מעבר 3 מתוך 4...", "מעבר 4 מתוך 4..." }, () =>
            {
                float y = 200; bool any = false;
                foreach (var st in sticks)
                {
                    bool seated = st.latch; bool bad = st.part.broken;
                    string label = D.D.Slot(st.slot).label;
                    Line($"{label}: {st.part.D.name} · " + (!seated ? "לא מזוהה (לא יושב בתושבת)" : bad ? $"{Random.Range(900, 9000):N0} שגיאות. המקל תקול!" : "0 שגיאות"), y, 27, bad || !seated ? Theme.RedDark : Theme.GreenDark); y += 48;
                    if (bad) { W.See(st.slot); any = true; }
                }
                if (sticks.Count == 0) Line("לא נמצא זיכרון", y, 27, Theme.RedDark);
                lab.text = any ? "נמצא מקל זיכרון תקול" : "הבדיקה הסתיימה"; Sound.Play(any ? "found" : "click");
            }));
        }

        // ---- drive health
        void Smart()
        {
            Line("בריאות כוננים", 0, 40);
            float y = 80; bool any = false;
            foreach (var st in D.slots.Where(s => s.part != null && Rules.IsStorage(s.part.D.type)))
            {
                bool online = Rules.DriveOnline(D, st.slot); bool bad = st.part.broken;
                string label = D.D.Slot(st.slot).label;
                string state = bad ? "לא מגיב. הכונן תקול!" : !online ? "לא מזוהה: בדוק את הכבלים שלו" : st.part.D.type == "hdd" ? "תקין · 87% · כונן מכני איטי" : "תקין · 98%";
                Line($"{label}: {st.part.D.name}", y, 28); Line(state, y + 40, 25, bad ? Theme.RedDark : !online ? Theme.H("#D97706") : Theme.GreenDark); y += 100;
                if (bad) { W.See(st.slot); any = true; }
            }
            if (y < 100) Line("לא נמצאו כוננים", y, 28, Theme.RedDark);
            Sound.Play(any ? "found" : "click");
        }

        // ---- clone the old drive to the new one
        RTLTextMeshPro cloneLab; Image cloneBar;
        bool SingleBay => D.D.slots.Count(x => Rules.IsStorage(x.type)) == 1;
        PartInst OnlyDrive => D.AllParts().FirstOrDefault(x => Rules.IsStorage(x.D.type) && !x.broken);

        bool CanClone(out string why)
        {
            why = null;
            if (D.cloned) { why = "הנתונים כבר הועברו"; return false; }
            if (SingleBay)
            {
                var only = OnlyDrive;
                if (only == null) { why = "לא נמצא כונן תקין"; return false; }
                if (string.IsNullOrEmpty(D.backupDrive)) { if (!D.os) { why = "אין מערכת לגבות"; return false; } return true; }
                if (only.uid == D.backupDrive) { why = "הגיבוי שמור בדיסק החיצוני. החלף את הכונן ואז חזור לכאן לשחזור"; return false; }
                return true;
            }
            var online = D.slots.Where(s => s.part != null && Rules.IsStorage(s.part.D.type) && !s.part.broken && Rules.DriveOnline(D, s.slot)).ToList();
            if (online.Count < 2) { why = "צריך שני כוננים מחוברים: הישן עם הנתונים והחדש"; return false; }
            return true;
        }

        void Clone()
        {
            UI.Clear(view);
            bool backup = SingleBay && string.IsNullOrEmpty(D.backupDrive), restore = SingleBay && !backup;
            Line(backup ? "גיבוי: העתקת המערכת והקבצים לדיסק חיצוני" : restore ? "שחזור: העתקת הגיבוי לכונן החדש" : "שיבוט כונן: העתקת המערכת והקבצים לכונן החדש", 0, 32);
            bool ok = CanClone(out var why);
            float y = 70;
            foreach (var st in D.slots.Where(s => s.part != null && Rules.IsStorage(s.part.D.type)))
            { Line($"{D.D.Slot(st.slot).label}: {st.part.D.name}", y, 26, Theme.MutedDark); y += 44; }
            if (SingleBay) { Line("דיסק חיצוני של המעבדה: " + (backup ? "ריק" : "מכיל גיבוי"), y, 26, Theme.MutedDark); y += 44; }
            cloneBar = Progress(y + 30, out cloneLab);
            if (!ok) { cloneLab.text = why; return; }
            var go = UI.Btn(view, backup ? "התחל גיבוי" : restore ? "התחל שחזור" : "התחל העתקה", CloneRun, Theme.Teal, Theme.TextDark, 28, "next");
            ((RectTransform)go.transform).At(new Vector2(.5f, 1), new Vector2(0, -(y + 30 + 108)), new Vector2(420, 70), new Vector2(.5f, 1)); go.name = "clone_go";
        }

        void CloneRun()
        {
            if (running != null || !CanClone(out _)) return;
            bool backup = SingleBay && string.IsNullOrEmpty(D.backupDrive);
            Run(Steps(5f, cloneBar, cloneLab, new[] { "מעתיק את מערכת ההפעלה...", "מעתיק מסמכים...", "מעתיק תמונות...", "מאמת את ההעתקה..." }, () =>
            {
                if (backup) { D.backupDrive = OnlyDrive.uid; cloneLab.text = "הגיבוי הושלם. עכשיו אפשר להחליף את הכונן"; }
                else { D.cloned = true; D.os = true; cloneLab.text = SingleBay ? "המערכת והקבצים שוחזרו לכונן החדש" : "כל הנתונים הועברו. אפשר להוציא את הכונן הישן"; }
                W.lastBoot = Rules.Boot(D); Sound.Play("coin"); App.I.Hud.Refresh();
            }));
        }

        // ---- wireless network (laptops)
        void Network()
        {
            var w = D.Part("wifi"); bool ant = D.D.Cable("ant") == null || D.Cabled("ant");
            bool bad = w == null || w.broken;
            Line("בדיקת רשת אלחוטית", 0, 40);
            var icon = UI.Icon(view, "search", bad || !ant ? Theme.RedDark : Theme.GreenDark, 200); icon.rectTransform.At(new Vector2(.5f, .58f), Vector2.zero, new Vector2(200, 200));
            Line(w == null ? "לא נמצא כרטיס אלחוטי" : bad ? "הכרטיס האלחוטי לא מגיב. הכרטיס תקול" : !ant ? "הכרטיס עובד, אבל הקליטה אפסית: כבלי האנטנה מנותקים" : "מחובר · קליטה מלאה · 480 מגה-ביט", 520, 30, bad || !ant ? Theme.RedDark : Theme.GreenDark);
            if (w != null && bad) W.See("wifi"); else if (!ant) W.See("cable:ant");
            Sound.Play(bad || !ant ? "found" : "click");
        }

        // ---- optical drive (consoles)
        void Disc()
        {
            var dr = D.Part("drive"); bool cab = D.D.Cable("odd") == null || D.Cabled("odd");
            bool bad = dr == null || dr.broken;
            Line("בדיקת כונן דיסקים", 0, 40);
            var bar = Progress(110, out var lab);
            Run(Steps(3f, bar, lab, new[] { "מכניס דיסק בדיקה...", "מסובב...", "קורא..." }, () =>
            {
                lab.text = dr == null ? "לא נמצא כונן דיסקים" : bad ? "הדיסק מסתובב ולא נקרא: הכונן תקול" : !cab ? "הכונן לא מגיב: הכבל שלו מנותק" : "הדיסק נקרא בהצלחה";
                lab.color = bad || !cab ? Theme.RedDark : Theme.GreenDark;
                if (dr != null && bad) W.See("drive"); else if (!cab) W.See("cable:odd");
                Sound.Play(bad || !cab ? "found" : "coin");
            }));
        }

        // ---- speaker and vibration (phones)
        void Audio()
        {
            var sp = D.Part("speaker"); var vb = D.Part("vib");
            Line("בדיקת שמע ורטט", 0, 40);
            bool sBad = sp == null || sp.broken, vBad = D.D.Slot("vib") != null && (vb == null || vb.broken);
            Line("רמקול: " + (sp == null ? "לא מותקן" : sBad ? "אין צליל. הרמקול תקול" : "צליל בדיקה נשמע היטב"), 130, 30, sBad ? Theme.RedDark : Theme.GreenDark);
            if (D.D.Slot("vib") != null) Line("מנוע רטט: " + (vb == null ? "לא מותקן" : vBad ? "אין רטט. המנוע תקול" : "רטט תקין"), 200, 30, vBad ? Theme.RedDark : Theme.GreenDark);
            if (sp != null && sBad) W.See("speaker");
            if (vb != null && vBad) W.See("vib");
            if (!sBad) Sound.Play("notify"); else Sound.Play("found");
            if (!vBad) Haptics.Medium();
        }

        void Battery()
        {
            var bat = D.Part("battery");
            bool bad = bat == null || bat.broken;
            Line("בריאות סוללה", 0, 40);
            var r = UI.Ring(view, 300, bad ? .31f : .96f, bad ? Theme.RedDark : Theme.GreenDark, out _); r.color = new Color(0, 0, 0, .1f); r.rectTransform.At(new Vector2(.5f, .55f), Vector2.zero, new Vector2(300, 300));
            var v = UI.Txt(r.transform, bat == null ? "-" : bad ? "31%" : "96%", 70, Theme.TextDark, TextAlignmentOptions.Center, true); v.rectTransform.Fill();
            Line(bat == null ? "אין סוללה" : bad ? "הסוללה שחוקה ויש להחליף אותה" : "הסוללה תקינה", 520, 32, bad ? Theme.RedDark : Theme.GreenDark);
            if (bad && bat != null) W.See("battery");
        }

        void Keyboard()
        {
            var kb = D.Part("keyboard");
            Line("בדיקת מקלדת: הקש על כל המקשים", 0, 34);
            var grid = UI.Rect("keys", view).Place(new Vector2(.05f, .15f), new Vector2(.95f, .8f));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>(); g.cellSize = new Vector2(64, 64); g.spacing = new Vector2(8, 8); g.startCorner = GridLayoutGroup.Corner.UpperLeft;
            var rnd = new System.Random(7);
            foreach (char ch in "QWERTYUIOPASDFGHJKLZXCVBNM1234567890")
            {
                bool dead = kb != null && kb.broken && rnd.NextDouble() < .45;
                var k = UI.Img(grid, dead ? Theme.RedDark : Theme.GreenDark, "round16");
                UI.Txt(k.transform, ch.ToString(), 28, Color.white, TextAlignmentOptions.Center, true).rectTransform.Fill();
            }
            Line(kb != null && kb.broken ? "חלק מהמקשים לא מגיבים: המקלדת תקולה" : "כל המקשים עובדים", 560, 30, kb != null && kb.broken ? Theme.RedDark : Theme.GreenDark);
            if (kb != null && kb.broken) W.See("keyboard");
        }

        void Sticks()
        {
            Line("בדיקת סטיקים: אל תיגע בבקר", 0, 34);
            var row = UI.Rect("pads", view).Place(new Vector2(0, .2f), new Vector2(1, .85f)); UI.HList(row, 120, 0, TextAnchor.MiddleCenter);
            foreach (var s in new[] { "stick_l", "stick_r" })
            {
                var p = D.Part(s);
                var circ = UI.Img(row, Theme.H("#DAD6CD"), "circle"); circ.Size(280, 280);
                UI.Img(circ.transform, new Color(0, 0, 0, .15f), "ring").rectTransform.Fill();
                var dot = UI.Img(circ.transform, Theme.TealDim, "circle"); dot.rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34));
                bool bad = p == null || p.broken;
                if (bad) { W.See(s); Tween.Run(Drift(dot.rectTransform)); dot.color = Theme.RedDark; }
                UI.Txt(circ.transform, s == "stick_l" ? "שמאל" : "ימין", 26, Theme.MutedDark, TextAlignmentOptions.Center, true).rectTransform.At(new Vector2(.5f, 0), new Vector2(0, -36), new Vector2(200, 40));
            }
            bool any = D.Part("stick_l")?.broken == true || D.Part("stick_r")?.broken == true;
            Line(any ? "יש סחיפה: הנקודה זזה בלי מגע" : "שני הסטיקים במרכז. תקין", 560, 30, any ? Theme.RedDark : Theme.GreenDark);
        }

        IEnumerator Drift(RectTransform dot)
        {
            float t = 0;
            while (dot) { t += Time.deltaTime; dot.anchoredPosition = new Vector2(-60 + Mathf.Sin(t * 1.3f) * 25, -20 + Mathf.Cos(t * .9f) * 15); yield return null; }
        }

        void ScreenTest()
        {
            var s = D.Part("screen");
            Line("בדיקת מסך מגע", 0, 36);
            var grid = UI.Rect("cells", view).Place(new Vector2(.3f, .1f), new Vector2(.7f, .85f));
            var g = grid.gameObject.AddComponent<GridLayoutGroup>(); g.cellSize = new Vector2(70, 70); g.spacing = new Vector2(6, 6); g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 5;
            var rnd = new System.Random(3);
            for (int i = 0; i < 35; i++) UI.Img(grid, s.broken && (i % 5 > 2 && rnd.NextDouble() < .7) ? Theme.RedDark : Theme.GreenDark, "round16");
            Line(s.broken ? "אזורים במסך לא מגיבים. המסך סדוק" : "כל המסך מגיב", 580, 30, s.broken ? Theme.RedDark : Theme.GreenDark);
        }

        void Charging()
        {
            var p = D.Part("port");
            bool bad = p == null || p.broken || !true;
            Line("בדיקת טעינה", 0, 36);
            var icon = UI.Icon(view, "battery", bad ? Theme.RedDark : Theme.GreenDark, 220); icon.rectTransform.At(new Vector2(.5f, .55f), Vector2.zero, new Vector2(220, 220));
            Line(bad ? "המטען מחובר אבל הטלפון לא נטען" : "נטען · 18W", 520, 32, bad ? Theme.RedDark : Theme.GreenDark);
            if (bad && p != null) W.See("port");
        }

        void CameraTest()
        {
            var p = D.Part("camera");
            bool bad = p == null || p.broken;
            Line("בדיקת מצלמה", 0, 36);
            var frame = UI.Img(view, bad ? Theme.H("#0A0A0A") : Theme.H("#2B4D6B"), "round16"); frame.rectTransform.At(new Vector2(.5f, .55f), Vector2.zero, new Vector2(520, 340));
            if (!bad) UI.Img(frame.transform, new Color(1, .9f, .7f, .5f), "glow").rectTransform.Fill(40);
            UI.Txt(frame.transform, bad ? "תמונה שחורה ומטושטשת" : "תמונה חדה", 30, Theme.TextDark, TextAlignmentOptions.Center, true).rectTransform.Fill();
            if (bad && p != null) W.See("camera");
        }
    }
}
