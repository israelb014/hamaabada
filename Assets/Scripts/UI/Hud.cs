using System.Linq;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hamaabada
{
    /// In-game overlay (mockups #2-#5): top bar with money and level ring, hint pill, round bottom buttons, device actions and the job card.
    public class Hud
    {
        RectTransform root, hintPill, jobCard, toolTray, sideBar, holdBar, benchBar;
        RTLTextMeshPro money, dayTxt, levelTxt, hint, jobTitle, jobBody, jobFaults, toolName, holdTxt, deliveries;
        Image xpFill, holdFill, phoneBadge;
        Button returnBtn, powerBtn, flipBtn, diagBtn, closeBtn, endDayBtn;
        RTLTextMeshPro returnTxt;
        float hintT;
        string lastHint;
        Career C => App.I.Career;
        Workshop W => Workshop.I;

        public void Build(RectTransform parent)
        {
            root = parent;
            // ---- top bar
            var top = UI.Img(root, new Color(.04f, .07f, .12f, .78f), null, "topbar");
            top.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -92), Vector2.zero);
            var menuB = UI.Btn(root, null, () => UIRoot.I.Open(App.I.Pause), Theme.Panel2, Theme.Text, 40, "menu", "round16");
            ((RectTransform)menuB.transform).At(new Vector2(0, 1), new Vector2(14, -10), new Vector2(96, 72), new Vector2(0, 1));
            var title = UI.Txt(root, "המעבדה", 46, Theme.Text, TextAlignmentOptions.Left, true);
            title.rectTransform.At(new Vector2(0, 1), new Vector2(130, -14), new Vector2(360, 64), new Vector2(0, 1));
            // money pill + deliveries button (top right)
            var pill = UI.Img(root, Theme.Panel2, "round16", "money").rectTransform.At(new Vector2(1, 1), new Vector2(-116, -12), new Vector2(260, 66), new Vector2(1, 1));
            money = UI.Txt(pill, "", 38, Theme.Green, TextAlignmentOptions.Center, true); money.rectTransform.Fill(6);
            var box = UI.Btn(root, null, () => UIRoot.I.Open(App.I.Inventory), Theme.TealDim, Theme.Text, 40, "box", "round16");
            ((RectTransform)box.transform).At(new Vector2(1, 1), new Vector2(-12, -12), new Vector2(92, 66), new Vector2(1, 1));
            deliveries = UI.Txt(box.transform, "", 20, Theme.Orange, TextAlignmentOptions.Center, true); deliveries.rectTransform.At(new Vector2(.5f, 0), new Vector2(0, -22), new Vector2(120, 24));
            // level ring + day
            var ringHost = UI.Rect("level", root).At(new Vector2(1, 1), new Vector2(-24, -104), new Vector2(150, 150), new Vector2(1, 1));
            var disc = UI.Img(ringHost, Theme.Navy, "circle"); disc.rectTransform.Fill(8);
            var ring = UI.Ring(ringHost, 150, .3f, Theme.Teal, out xpFill); ring.rectTransform.Fill();
            levelTxt = UI.Txt(ringHost, "1", 60, Theme.Text, TextAlignmentOptions.Center, true); levelTxt.rectTransform.Place(new Vector2(0, .3f), new Vector2(1, 1), Vector2.zero, new Vector2(0, -16));
            var lvl = UI.Txt(ringHost, "רמה", 26, Theme.Muted, TextAlignmentOptions.Center, true); lvl.rectTransform.Place(new Vector2(0, .18f), new Vector2(1, .42f));
            var dayPill = UI.Img(root, Theme.Panel2, "round16", "day").rectTransform.At(new Vector2(1, 1), new Vector2(-14, -266), new Vector2(170, 52), new Vector2(1, 1));
            dayTxt = UI.Txt(dayPill, "", 30, Theme.Text, TextAlignmentOptions.Center, true); dayTxt.rectTransform.Fill(4); dayTxt.enableAutoSizing = true; dayTxt.fontSizeMin = 16; dayTxt.fontSizeMax = 30;
            endDayBtn = UI.Btn(root, "סיום יום", () => App.I.EndDayAsk(), Theme.Orange, Theme.TextDark, 26, "clock", "round16");
            ((RectTransform)endDayBtn.transform).At(new Vector2(1, 1), new Vector2(-14, -330), new Vector2(170, 58), new Vector2(1, 1));
            // ---- hint pill (mockup #4)
            hintPill = UI.Img(root, Theme.H("#DDF3F0", .95f), "pill", "hint").rectTransform.At(new Vector2(.5f, 1), new Vector2(0, -112), new Vector2(980, 74), new Vector2(.5f, 1));
            hint = UI.Txt(hintPill, "", 30, Theme.TextDark, TextAlignmentOptions.Center, false); hint.rectTransform.Fill(10);
            hint.overflowMode = TextOverflowModes.Ellipsis;
            // ---- bottom bar: tools, inventory, phone, shop, upgrades (right to left)
            var bar = UI.Rect("bottom", root).At(new Vector2(.5f, 0), new Vector2(0, 6), new Vector2(760, 150), new Vector2(.5f, 0));
            var barBg = UI.Img(bar, new Color(.04f, .07f, .12f, .55f), "pill", "bg"); barBg.rectTransform.Place(new Vector2(0, 0), new Vector2(1, .62f), new Vector2(-30, 0), new Vector2(30, 0));
            UI.HList(bar, 4, 0, TextAnchor.LowerCenter);
            UI.Round(bar, "tools", "כלים", () => ToggleTools());
            UI.Round(bar, "box", "מלאי", () => UIRoot.I.Open(App.I.Inventory));
            var ph = UI.Round(bar, "phone", "טלפון", () => UIRoot.I.Open(App.I.Phone));
            phoneBadge = UI.Img(ph.transform, Theme.Orange, "circle", "badge"); phoneBadge.rectTransform.At(new Vector2(1, 1), new Vector2(4, 4), new Vector2(30, 30), new Vector2(1, 1));
            UI.Round(bar, "cart", "חנות", () => UIRoot.I.Open(App.I.Shop));
            UI.Round(bar, "upgrade", "שדרוגים", () => UIRoot.I.Open(App.I.Upgrades));
            // ---- tool tray (above the bottom bar)
            toolTray = UI.Img(root, Theme.Panel, "round32", "tools").rectTransform.At(new Vector2(.5f, 0), new Vector2(0, 162), new Vector2(980, 136), new Vector2(.5f, 0));
            UI.HList(toolTray, 10, 14, TextAnchor.MiddleCenter);
            toolTray.gameObject.SetActive(false);
            toolName = UI.Txt(root, "", 26, Theme.Teal, TextAlignmentOptions.Center, true); toolName.rectTransform.At(new Vector2(.5f, 0), new Vector2(0, 300), new Vector2(600, 40), new Vector2(.5f, 0));
            // ---- side actions (left): power, flip, diagnostics, close cover
            sideBar = UI.Rect("side", root).At(new Vector2(0, .5f), new Vector2(20, -10), new Vector2(120, 520), new Vector2(0, .5f));
            var sv = UI.VList(sideBar, 16, 0, TextAnchor.MiddleCenter); sv.childForceExpandWidth = false;
            powerBtn = UI.Round(sideBar, "power", "הפעלה", () => W.TogglePower(), 84);
            flipBtn = UI.Round(sideBar, "flip", "היפוך", () => W.Flip(), 84);
            diagBtn = UI.Round(sideBar, "monitor", "בדיקות", () => UIRoot.I.Open(App.I.Diag), 84);
            closeBtn = UI.Round(sideBar, "check", "סגור מכסה", () => W.CloseDoors(), 84);
            // ---- bench switch (bottom left)
            benchBar = UI.Rect("benches", root).At(new Vector2(0, 0), new Vector2(20, 20), new Vector2(330, 80), Vector2.zero);
            UI.HList(benchBar, 10, 0, TextAnchor.MiddleLeft);
            UI.Btn(benchBar, "שולחן 1", () => W.FocusBench(0), Theme.Panel2, Theme.Text, 24, "bench", "round16").Size(158, 70);
            UI.Btn(benchBar, "שולחן 2", () => W.FocusBench(1), Theme.Panel2, Theme.Text, 24, "bench", "round16").Size(158, 70);
            // ---- job card (right, under the level ring)
            jobCard = UI.Img(root, Theme.Panel, "round32", "job").rectTransform.At(new Vector2(1, 1), new Vector2(-14, -400), new Vector2(430, UI.Touch ? 300 : 470), new Vector2(1, 1));
            jobCard.GetComponent<Image>().raycastTarget = true;
            var jv = UI.VList(jobCard, 8, 22, TextAnchor.UpperRight);
            jobTitle = UI.Txt(jobCard, "", 30, Theme.Teal, TextAlignmentOptions.Right, true);
            jobBody = UI.Txt(jobCard, "", 24, Theme.Text, TextAlignmentOptions.TopRight);
            jobBody.Size(-1, UI.Touch ? 70 : 110);
            jobFaults = UI.Txt(jobCard, "", 24, Theme.Muted, TextAlignmentOptions.TopRight);
            jobFaults.Size(-1, UI.Touch ? 60 : 130);
            returnBtn = UI.Btn(jobCard, "החזר ללקוח", () => App.I.ReturnJob(), Theme.Teal, Theme.TextDark, 28, "check");
            returnBtn.Size(-1, 70);
            returnTxt = returnBtn.GetComponentInChildren<RTLTextMeshPro>();
            // ---- hold progress
            holdBar = UI.Img(root, new Color(0, 0, 0, .6f), "pill", "hold").rectTransform.At(new Vector2(.5f, .5f), new Vector2(0, -120), new Vector2(360, 28));
            holdFill = UI.Img(holdBar, Theme.Orange, "pill", "fill"); holdFill.rectTransform.Fill(4);
            holdFill.type = Image.Type.Filled; holdFill.fillMethod = Image.FillMethod.Horizontal; holdFill.fillOrigin = 1;
            holdTxt = UI.Txt(holdBar, "", 22, Theme.Text, TextAlignmentOptions.Center, true); holdTxt.rectTransform.At(new Vector2(.5f, 1), new Vector2(0, 26), new Vector2(500, 36));
            holdBar.gameObject.SetActive(false);
            BuildTools();
        }

        void ToggleTools() { toolTray.gameObject.SetActive(!toolTray.gameObject.activeSelf); if (toolTray.gameObject.activeSelf) { BuildTools(); Tween.Show(toolTray.GetComponent<CanvasGroup>() ?? toolTray.gameObject.AddComponent<CanvasGroup>()); } }

        static readonly (Tool t, string icon, string name, string need)[] tools =
        {
            (Tool.Hand, "hand", "יד / מברג", null), (Tool.Air, "air", "ניקוי אבק", null), (Tool.Paste, "paste", "משחה תרמית", null), (Tool.Cleaner, "trash", "ניקוי משחה", null),
            (Tool.Heat, "heat", "אקדח חום", "heatgun"), (Tool.Solder, "solder", "מלחם", null), (Tool.Meter, "meter", "מולטימטר", "meter"), (Tool.Thermal, "camera", "מצלמה תרמית", "thermal")
        };

        public void BuildTools()
        {
            UI.Clear(toolTray);
            foreach (var (t, icon, name, need) in tools)
            {
                bool locked = need != null && !(C?.Has(need) ?? false);
                bool sel = W.tool == t;
                var b = UI.Btn(toolTray, null, () =>
                {
                    if (locked) { App.I.Toast(need == "heatgun" ? "אקדח החום נפתח ברמה 7 (טלפונים)" : "נפתח בשדרוגים"); return; }
                    W.tool = t; W.Hold(null); BuildTools(); App.I.Toast(name, 1.2f);
                }, sel ? Theme.Teal : Theme.Panel2, sel ? Theme.TextDark : (locked ? Theme.Muted : Theme.Text), 44, locked ? "lock" : icon, "round16");
                b.Size(104, 104);
                b.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            }
        }

        public void Show(bool on) { root.gameObject.SetActive(on); if (on) Refresh(); }

        public void Refresh()
        {
            if (C == null) return;
            var s = C.S;
            money.text = C.Free ? "∞" : UI.Money(s.money);
            levelTxt.text = s.free ? "10" : s.level.ToString();
            xpFill.fillAmount = s.free ? 1 : s.xp / (float)Career.XpFor(s.level);
            dayTxt.text = C.Free ? "הרכבה חופשית" : $"יום {s.day}";
            int pend = s.deliveries.Count;
            deliveries.text = pend > 0 ? $"{pend} במשלוח" : "";
            phoneBadge.gameObject.SetActive(!C.Free && s.jobs.Any(j => j.status == "offered" && j.unread));
            endDayBtn.gameObject.SetActive(!C.Free);
            benchBar.gameObject.SetActive(C.Has("bench2"));
            UpdateDevice();
            hintT = 0;
        }

        void UpdateDevice()
        {
            bool has = W.View;
            sideBar.gameObject.SetActive(has);
            if (has)
            {
                var d = W.Dev;
                flipBtn.transform.parent.gameObject.SetActive(d.D.flips);
                closeBtn.transform.parent.gameObject.SetActive(d.doors.Any(x => x.open));
                powerBtn.GetComponentInChildren<Image>().color = W.View.Powered ? Theme.Green : Theme.Panel2;
                diagBtn.transform.parent.gameObject.SetActive(true);
            }
            var job = W.JobNow;
            jobCard.gameObject.SetActive(has && (job != null || C.Free));
            if (!has) return;
            if (C.Free && job == null)
            {
                jobTitle.text = "הרכבה חופשית";
                jobBody.text = "כל החלקים זמינים במלאי. בנה מחשב, הדלק אותו והרץ מבחן ביצועים.";
                jobFaults.text = $"ציון אחרון: {(App.I.LastBench > 0 ? App.I.LastBench.ToString("N0") : "-")}";
                returnTxt.text = "מכשיר אחר";
                return;
            }
            jobTitle.text = $"{job.customer} · {job.city}";
            jobBody.text = "\"" + job.title + "\"";
            var lines = job.faults.Select(f =>
            {
                bool done = Rules.FaultFixed(W.Dev, f);
                bool hidden = f.StartsWith("broken") && !job.seen.Contains(f.Split(':')[1]) && !job.tutorial && !done;
                string name = hidden ? "אבחון נדרש" : f.StartsWith("broken") ? "להחליף: " + W.Dev.D.Slot(f.Split(':')[1]).label : Rules.FaultName(f);
                return (done ? "<color=#4CD38A>• בוצע: </color>" : "<color=#FF9F45>•</color> ") + name;
            });
            jobFaults.text = string.Join("\n", lines) + $"\n<color=#8EA3BA>תשלום: {UI.Money(job.pay)} · עד יום {job.dayAccepted + job.deadline}</color>";
            var why = Rules.NotClosed(W.Dev);
            returnTxt.text = why == null ? "החזר ללקוח" : "החזר ללקוח";
            returnBtn.GetComponent<Image>().color = why == null ? Theme.Teal : Theme.H("#3A4C6A");
        }

        public void Tick()
        {
            if (!root.gameObject.activeSelf) return;
            // tooltip
            var hov = Interact.I.hover;
            UIRoot.I.Tip(hov && UIRoot.I.stack.Count == 0 ? Interact.Describe(hov) : null, Input.mousePosition);
            // highlight
            if (hov && UIRoot.I.stack.Count == 0) DeviceView.DrawHighlight(hov.gameObject, hov.kind == PickKind.Ghost ? Theme.Orange : Theme.Teal, hov.kind == PickKind.Ghost ? .25f : .06f);
            if (W.holding != null) toolName.text = "מתקין: " + Interact.ShortName(W.holding.D) + " – לחץ על המקום המסומן (Esc לביטול)";
            else toolName.text = W.tool == Tool.Hand ? "" : tools.First(t => t.t == W.tool).name;
            // thermal camera overlay
            if (W.tool == Tool.Thermal && W.View && W.View.Powered) DrawThermal();
            // hold-tool progress
            float work = Workshop.I.WorkOf(hov);
            bool showHold = Interact.I.holdingTool && (W.tool is Tool.Heat or Tool.Solder) && work > 0;
            holdBar.gameObject.SetActive(showHold || (Interact.I.holdingTool && W.tool == Tool.Air));
            if (W.tool == Tool.Air && W.Dev != null) { holdFill.fillAmount = 1 - W.Dev.dust; holdTxt.text = $"אבק: {Mathf.RoundToInt(W.Dev.dust * 100)}%"; }
            else { holdFill.fillAmount = work; holdTxt.text = W.tool == Tool.Heat ? "מחמם את הדבק..." : "מלחים..."; }
            // hint line
            hintT -= Time.unscaledDeltaTime;
            if (hintT <= 0)
            {
                hintT = .3f;
                string h = null;
                var job = W.JobNow;
                bool showHints = App.I.Settings.hints || (job != null && job.tutorial);
                if (!W.View) h = C.Free ? "בחר מכשיר להרכבה" : C.S.jobs.Any(j => j.status == "accepted") ? "פתח את הטלפון ושים מכשיר על השולחן" : "פתח את הטלפון כדי לקבל עבודות חדשות";
                else if (job != null && showHints) h = Jobs.Hint(C.S, job, W.Dev, W.lastBoot, W.poweredOnce);
                else if (C.Free) h = FreeHint();
                hintPill.gameObject.SetActive(h != null && UIRoot.I.stack.Count == 0);
                if (h != null && h != lastHint) { hint.text = h; lastHint = h; Tween.Run(Tween.Anim(.25f, t => hintPill.localScale = Vector3.one * Mathf.Lerp(1.05f, 1, t))); }
                UpdateDevice();
            }
        }

        string FreeHint()
        {
            var d = W.Dev;
            if (d.D.cat != Cat.Desktop) return "פרק והרכב בחופשיות. כל החלקים במלאי";
            foreach (var s in new[] { "mb", "cpu", "cooler", "ram_0", "psu" })
                if (d.Part(s) == null) return $"התקן {d.D.Slot(s).label} (מלאי, גרור למקום המסומן)";
            if (d.Paste("cooler") == 0 && d.Part("cooler") != null) return "הוצא את הקירור ומרח משחה תרמית על המעבד";
            if (!d.AllParts().Any(p => Rules.IsStorage(p.D.type))) return "התקן כונן (SSD או M.2)";
            foreach (var c in Rules.NeededCables(d)) if (!d.cables.Contains(c)) return "חבר את ה" + d.D.cables.First(x => x.id == c).label;
            if (!d.os) return "הדלק ופתח את הבדיקות כדי להתקין מערכת הפעלה";
            return "המחשב מוכן! הדלק אותו ופתח 'מבחן ביצועים' בבדיקות";
        }

        void DrawThermal()
        {
            var d = W.Dev; var t = Rules.Temps(d, W.View.Load);
            foreach (var kv in W.View.parts)
            {
                var p = d.Part(kv.Key); if (p == null) continue;
                float temp = p.D.type switch
                {
                    "cpu" or "cooler" or "laptop_fan" or "console_heatsink" => t.cpu,
                    "gpu" => t.gpu,
                    "psu" => p.broken ? 25 : 45,
                    "fan" or "console_fan" => p.broken ? 70 : 30,
                    "hdmi_port" or "phone_port" => p.broken ? 85 : 35,
                    "phone_battery" or "laptop_battery" => p.broken ? 75 : 33,
                    _ => p.broken ? 80 : 36
                };
                if (temp > 68 && p.broken) W.See(kv.Key);
                float k = Mathf.InverseLerp(25, 95, temp);
                var c = Color.Lerp(Color.Lerp(new Color(.1f, .2f, 1), new Color(1, .9f, .1f), Mathf.Clamp01(k * 2)), new Color(1, .1f, .05f), Mathf.Clamp01(k * 2 - 1));
                c.a = .9f;
                DeviceView.DrawHighlight(kv.Value, c, .55f);
            }
        }
    }
}
