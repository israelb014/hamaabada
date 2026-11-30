using System.Collections.Generic;
using System.Linq;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Hamaabada
{
    /// In-game overlay. Every block sits in its own corner or edge and sizes itself from its content:
    /// top bar (menu, money, level, day), build assistant (top left), job card (top right),
    /// device actions (bottom left), tools (bottom centre), lab menus (bottom right).
    public class Hud
    {
        RectTransform root, top, assist, assistMini, jobCard, jobBody, toolBar, navBar, actionBar, holdBar, benchBar;
        RTLTextMeshPro money, dayTxt, levelTxt, jobTitle, jobQuote, jobPay, toolName, holdTxt, deliveries, stepTitle, stepText, stepWhat, eventTxt;
        Image xpFill, holdFill, phoneBadge, upBadge;
        Button returnBtn, powerBtn, flipBtn, diagBtn, endDayBtn, undoBtn, showBtn;
        RectTransform faultList;
        Image powerDisc;
        float hintT, focusT;
        public AStep Step;
        string lastStepKey;
        GameObject flash; float flashT;
        bool jobOpen = true;
        readonly List<(Button b, Tool t, string need)> toolBtns = new();
        Career C => App.I.Career;
        Workshop W => Workshop.I;
        static float P(float pc, float phone) => UI.Phone ? phone : pc;

        public void Build(RectTransform parent)
        {
            root = parent;
            float pad = 14, topH = P(74, 70);
            // ---- top bar
            var topBg = UI.Img(root, new Color(.04f, .07f, .12f, .82f), null, "topbar");
            topBg.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -topH), Vector2.zero);
            top = UI.Rect("top", root).Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(pad, -topH + 6), new Vector2(-pad, -6));
            var th = UI.HList(top, 10, 0, TextAnchor.MiddleRight);
            // right to left: money, level, day, end day ... spacer ... title, menu
            var moneyPill = UI.Img(top, Theme.Panel2, "round16", "money"); moneyPill.Size(P(210, 190), -1); moneyPill.Min(-1, topH - 12);
            UI.HList(moneyPill.transform, 6, 0, TextAnchor.MiddleCenter).padding = new RectOffset(12, 12, 0, 0);
            UI.Icon(moneyPill.transform, "coin", Theme.Green, 30);
            money = UI.Txt(moneyPill.transform, "", P(34, 32), Theme.Green, TextAlignmentOptions.Center, true, "money", true, true); money.Flex(1); money.Size(-1, topH - 20);
            var lvl = UI.Img(top, Theme.Panel2, "round16", "level"); lvl.Size(P(200, 176), -1); lvl.Min(-1, topH - 12); lvl.raycastTarget = true;
            var lb = lvl.gameObject.AddComponent<Button>(); lb.transition = Selectable.Transition.None; 
            var lv = UI.VList(lvl.transform, 2, 0, TextAnchor.MiddleCenter); lv.padding = new RectOffset(14, 14, 6, 8);
            levelTxt = UI.Txt(lvl.transform, "רמה 1", P(26, 25), Theme.Text, TextAlignmentOptions.Center, true, "level", true, true); levelTxt.Size(-1, P(32, 30));
            xpFill = UI.Bar(lvl.transform, new Color(1, 1, 1, .14f), Theme.Teal, 10);
            var dayPill = UI.Img(top, Theme.Panel2, "round16", "day"); dayPill.Size(P(150, 136), -1); dayPill.Min(-1, topH - 12);
            dayTxt = UI.Txt(dayPill.transform, "", P(28, 26), Theme.Text, TextAlignmentOptions.Center, true, "day", true, true); dayTxt.rectTransform.Fill(8);
            endDayBtn = UI.Btn(top, "סיום יום", () => App.I.EndDayAsk(), Theme.Orange, Theme.TextDark, P(26, 25), "clock"); endDayBtn.Size(P(176, 164), topH - 12);
            eventTxt = UI.Txt(top, "", P(22, 20), Theme.Gold, TextAlignmentOptions.Right, true, "event", true, true); eventTxt.Flex(1); eventTxt.Size(-1, topH - 20);
            if (!UI.Phone) { var title = UI.Txt(top, "המעבדה", 38, Theme.Text, TextAlignmentOptions.Left, true, "title", true, true); title.Size(190, topH - 16); }
            var menuB = UI.IconBtn(top, "menu", () => UIRoot.I.Open(App.I.Pause), topH - 12, Theme.Panel2, Theme.Text); menuB.name = "menu";

            // ---- build assistant (top left)
            float colW = P(430, 372);
            assist = UI.Img(root, Theme.Panel, "round16", "assistant").rectTransform;
            assist.anchorMin = assist.anchorMax = new Vector2(0, 1); assist.pivot = new Vector2(0, 1); assist.anchoredPosition = new Vector2(pad, -topH - 10); assist.sizeDelta = new Vector2(colW, 100);
            assist.GetComponent<Image>().raycastTarget = true;
            var av = UI.VList(assist, 6, 0, TextAnchor.UpperRight); av.padding = new RectOffset(16, 16, 12, 12);
            assist.Hug();
            var ah = UI.Row(assist, 34, 8);
            UI.Icon(ah, "wrench", Theme.Teal, 26);
            UI.Txt(ah, "עוזר ההרכבה", P(22, 21), Theme.Teal, TextAlignmentOptions.Right, true, "head", true, true).Flex(1).Size(-1, 30);
            UI.IconBtn(ah, "minus", () => { App.I.Settings.assistant = false; App.I.SaveSettings(); RefreshAssist(); }, 34, new Color(1, 1, 1, .08f), Theme.Muted, "circle").name = "hide";
            stepTitle = UI.Para(assist, "", P(27, 25), Theme.Text, TextAlignmentOptions.TopRight, true);
            stepText = UI.Para(assist, "", P(24, 22), Theme.Text, TextAlignmentOptions.TopRight);
            stepWhat = UI.Para(assist, "", P(20, 19), Theme.Muted, TextAlignmentOptions.TopRight);
            var ar = UI.Row(assist, P(48, 54), 8, TextAnchor.MiddleRight);
            showBtn = UI.Btn(ar, "הראה לי", () => FocusStep(true), Theme.Teal, Theme.TextDark, P(22, 22), "zoom"); showBtn.Size(P(170, 170), P(46, 52));
            undoBtn = UI.Btn(ar, "בטל פעולה", () => W.Undo(), Theme.Panel3, Theme.Text, P(22, 22), "back"); undoBtn.Size(P(180, 176), P(46, 52));
            // collapsed assistant: one small button that brings it back
            assistMini = (RectTransform)UI.Btn(root, "עוזר ההרכבה", () => { App.I.Settings.assistant = true; App.I.SaveSettings(); RefreshAssist(); }, Theme.Panel, Theme.Teal, P(22, 22), "wrench").transform;
            assistMini.anchorMin = assistMini.anchorMax = new Vector2(0, 1); assistMini.pivot = new Vector2(0, 1); assistMini.anchoredPosition = new Vector2(pad, -topH - 10); assistMini.sizeDelta = new Vector2(P(230, 220), P(50, 56));
            assistMini.name = "assistant_show";

            // ---- job card (top right)
            jobCard = UI.Img(root, Theme.Panel, "round16", "job").rectTransform;
            jobCard.anchorMin = jobCard.anchorMax = new Vector2(1, 1); jobCard.pivot = new Vector2(1, 1); jobCard.anchoredPosition = new Vector2(-pad, -topH - 10); jobCard.sizeDelta = new Vector2(P(400, 350), 100);
            jobCard.GetComponent<Image>().raycastTarget = true;
            var jv = UI.VList(jobCard, 6, 0, TextAnchor.UpperRight); jv.padding = new RectOffset(16, 16, 12, 14);
            jobCard.Hug();
            var jh = UI.Row(jobCard, 36, 8);
            jobTitle = UI.Txt(jh, "", P(26, 24), Theme.Teal, TextAlignmentOptions.Right, true, "title", true, true); jobTitle.Flex(1); jobTitle.Size(-1, 34);
            UI.IconBtn(jh, "next", () => { jobOpen = !jobOpen; UpdateDevice(); }, 34, new Color(1, 1, 1, .08f), Theme.Muted, "circle").name = "fold";
            jobBody = UI.Rect("body", jobCard); UI.VList(jobBody, 6, 0, TextAnchor.UpperRight);
            jobQuote = UI.Para(jobBody, "", P(21, 20), Theme.Muted, TextAlignmentOptions.TopRight);
            faultList = UI.Rect("faults", jobBody); UI.VList(faultList, 4, 0, TextAnchor.UpperRight);
            jobPay = UI.Para(jobBody, "", P(21, 20), Theme.Muted, TextAlignmentOptions.TopRight);
            returnBtn = UI.Btn(jobCard, "החזר ללקוח", () => App.I.ReturnJob(), Theme.Teal, Theme.TextDark, P(26, 25), "check"); returnBtn.Size(-1, P(58, 60));

            // ---- bottom bars
            float botY = 10, d = P(74, 66);
            actionBar = UI.Rect("actions", root); actionBar.anchorMin = actionBar.anchorMax = Vector2.zero; actionBar.pivot = Vector2.zero; actionBar.anchoredPosition = new Vector2(pad, botY);
            var ab = UI.HList(actionBar, 2, 0, TextAnchor.LowerLeft); ab.reverseArrangement = false; actionBar.Hug(true, true);
            powerBtn = UI.Round(actionBar, "power", "הפעלה", () => W.TogglePower(), d); powerDisc = powerBtn.GetComponent<Image>();
            diagBtn = UI.Round(actionBar, "monitor", "בדיקות", () => UIRoot.I.Open(App.I.Diag), d);
            flipBtn = UI.Round(actionBar, "flip", "היפוך", () => W.Flip(), d);

            navBar = UI.Rect("nav", root); navBar.anchorMin = navBar.anchorMax = new Vector2(1, 0); navBar.pivot = new Vector2(1, 0); navBar.anchoredPosition = new Vector2(-pad, botY);
            UI.HList(navBar, 2, 0, TextAnchor.LowerRight); navBar.Hug(true, true);
            UI.Round(navBar, "box", "מלאי", () => UIRoot.I.Open(App.I.Inventory), d);
            var ph = UI.Round(navBar, "phone", "הזמנות", () => UIRoot.I.Open(App.I.Phone), d);
            phoneBadge = UI.Img(ph.transform, Theme.Orange, "circle", "badge"); phoneBadge.rectTransform.At(new Vector2(1, 1), new Vector2(2, 2), new Vector2(24, 24), new Vector2(1, 1));
            UI.Round(navBar, "cart", "חנות", () => UIRoot.I.Open(App.I.Shop), d);
            var up = UI.Round(navBar, "upgrade", "שדרוגים", () => UIRoot.I.Open(App.I.Upgrades), d);
            upBadge = UI.Img(up.transform, Theme.Green, "circle", "badge"); upBadge.rectTransform.At(new Vector2(1, 1), new Vector2(2, 2), new Vector2(24, 24), new Vector2(1, 1));
            deliveries = UI.Txt(root, "", 20, Theme.Orange, TextAlignmentOptions.Right, true, "deliveries", false, true);
            deliveries.rectTransform.At(new Vector2(1, 0), new Vector2(-pad - 4, botY + d + 34), new Vector2(360, 28), new Vector2(1, 0));
            deliveries.outlineWidth = .22f; deliveries.outlineColor = new Color32(6, 12, 22, 230);

            // tools: a strip in the bottom centre, always visible
            toolBar = UI.Img(root, new Color(.05f, .09f, .16f, .9f), "round16", "tools").rectTransform;
            toolBar.anchorMin = toolBar.anchorMax = new Vector2(.5f, 0); toolBar.pivot = new Vector2(.5f, 0); toolBar.anchoredPosition = new Vector2(0, botY + 6);
            var tb = UI.HList(toolBar, 6, 0, TextAnchor.MiddleCenter); tb.padding = new RectOffset(8, 8, 8, 8); tb.reverseArrangement = true; toolBar.Hug(true, true);
            toolName = UI.Txt(root, "", P(24, 22), Theme.Text, TextAlignmentOptions.Center, true, "toolname", false, true);
            toolName.rectTransform.At(new Vector2(.5f, 0), new Vector2(0, botY + P(86, 80)), new Vector2(P(680, 600), 34), new Vector2(.5f, 0));
            toolName.outlineWidth = .22f; toolName.outlineColor = new Color32(6, 12, 22, 230);

            // ---- bench switch (above the device actions)
            benchBar = UI.Rect("benches", root); benchBar.anchorMin = benchBar.anchorMax = Vector2.zero; benchBar.pivot = Vector2.zero; benchBar.anchoredPosition = new Vector2(pad, botY + d + 44);
            var bb = UI.HList(benchBar, 8, 0, TextAnchor.MiddleLeft); bb.reverseArrangement = false; benchBar.Hug(true, true);

            // ---- hold progress
            holdBar = UI.Img(root, new Color(0, 0, 0, .65f), "pill", "hold").rectTransform.At(new Vector2(.5f, .5f), new Vector2(0, -130), new Vector2(360, 26));
            holdFill = UI.Img(holdBar, Theme.Orange, "pill", "fill"); holdFill.rectTransform.Fill(4);
            holdFill.type = Image.Type.Filled; holdFill.fillMethod = Image.FillMethod.Horizontal; holdFill.fillOrigin = 1;
            holdTxt = UI.Txt(holdBar, "", 22, Theme.Text, TextAlignmentOptions.Center, true, "holdtxt", false, true); holdTxt.rectTransform.At(new Vector2(.5f, 1), new Vector2(0, 26), new Vector2(500, 34), new Vector2(.5f, 0));
            holdTxt.outlineWidth = .22f; holdTxt.outlineColor = new Color32(6, 12, 22, 230);
            holdBar.gameObject.SetActive(false);
            BuildTools();
        }

        static readonly (Tool t, string icon, string name, string need)[] tools =
        {
            (Tool.Hand, "hand", "יד ומברג", null), (Tool.Air, "air", "ניקוי אבק", null), (Tool.Paste, "paste", "משחה תרמית", null), (Tool.Cleaner, "trash", "ניקוי משחה", null),
            (Tool.Heat, "heat", "אקדח חום", "heatgun"), (Tool.Solder, "solder", "מלחם", null), (Tool.Meter, "meter", "מולטימטר", "meter"), (Tool.Thermal, "camera", "מצלמה תרמית", "thermal"), (Tool.Scope, "zoom", "מיקרוסקופ", "magnifier")
        };

        public void BuildTools()
        {
            UI.Clear(toolBar); toolBtns.Clear();
            float s = P(62, 58);
            for (int i = 0; i < tools.Length; i++)
            {
                var (t, icon, name, need) = tools[i];
                bool locked = need != null && !(C?.Has(need) ?? false);
                bool sel = W.tool == t;
                int idx = i;
                var b = UI.IconBtn(toolBar, locked ? "lock" : icon, () => SelectTool(idx), s, sel ? Theme.Teal : Theme.Panel2, sel ? Theme.TextDark : locked ? Theme.Muted : Theme.Text);
                b.name = "tool_" + t;
                b.gameObject.AddComponent<Hint>().text = locked ? name + " (נעול)" : name + (UI.Phone ? "" : $" [{i + 1}]");
                toolBtns.Add((b, t, need));
            }
        }

        public void SelectTool(int i)
        {
            if (i < 0 || i >= tools.Length || C == null) return;
            var (t, icon, name, need) = tools[i];
            bool locked = need != null && !C.Has(need);
            if (locked) { App.I.Toast(need == "heatgun" ? "אקדח החום נפתח ברמה 7, יחד עם הטלפונים" : "הכלי הזה נמכר במסך השדרוגים"); Sound.Play("deny"); return; }
            W.tool = t; if (W.holding != null) W.Hold(null);
            Sound.Play("tool"); BuildTools();
        }

        void BuildBenches()
        {
            UI.Clear(benchBar);
            int n = C.BenchCount; if (n < 2) return;
            for (int i = 0; i < n; i++)
            {
                int k = i; bool sel = W.bench == i; bool has = !string.IsNullOrEmpty(C.S.bench[i]) && C.Device(C.S.bench[i]) != null;
                var b = UI.Btn(benchBar, "שולחן " + (i + 1) + (has ? "" : " (ריק)"), () => { W.FocusBench(k); Refresh(); }, sel ? Theme.Teal : Theme.Panel2, sel ? Theme.TextDark : Theme.Text, P(22, 22), "bench");
                b.Size(P(has ? 150 : 190, has ? 150 : 186), P(48, 54)); b.name = "bench" + i;
            }
        }

        public void Show(bool on) { root.gameObject.SetActive(on); if (on) Refresh(); else UIRoot.I.Tip(null, default); }

        public void Refresh()
        {
            if (C == null) return;
            var s = C.S;
            money.text = C.Free ? "ללא הגבלה" : UI.Money(s.money);
            levelTxt.text = s.free ? "הרכבה חופשית" : $"רמה {s.level}";
            xpFill.fillAmount = s.free || s.level >= Career.MaxLevel ? 1 : s.xp / (float)Career.XpFor(s.level);
            dayTxt.text = $"יום {s.day}";
            dayTxt.transform.parent.gameObject.SetActive(!C.Free);
            int pend = s.deliveries.Count;
            deliveries.text = pend > 0 ? (pend == 1 ? "חלק אחד בדרך, יגיע מחר" : $"{pend} חלקים בדרך, יגיעו מחר") : "";
            phoneBadge.gameObject.SetActive(!C.Free && s.jobs.Any(j => j.status == "offered" && j.unread));
            upBadge.gameObject.SetActive(!C.Free && Catalog.Upgrades.Any(u => !C.Has(u.id) && u.level <= s.level && u.price <= s.money));
            endDayBtn.gameObject.SetActive(!C.Free);
            eventTxt.text = "";
            BuildBenches();
            UpdateDevice();
            hintT = 0;
        }

        void RefreshAssist()
        {
            bool inPlay = C != null && UIRoot.I.stack.Count == 0;
            bool on = App.I.Settings.assistant && Step != null && inPlay;
            if (assist.gameObject.activeSelf != on) assist.gameObject.SetActive(on);
            bool mini = !App.I.Settings.assistant && inPlay;
            if (assistMini.gameObject.activeSelf != mini) assistMini.gameObject.SetActive(mini);
            if (!on) return;
            string title = Step.title ?? "";
            if (stepTitle.OriginalText != title) stepTitle.text = title;
            stepTitle.gameObject.SetActive(title != "");
            if (stepText.OriginalText != Step.text) { stepText.text = Step.text; Tween.Run(Tween.Anim(.25f, t => { if (assist) assist.localScale = Vector3.one * Mathf.Lerp(1.03f, 1, t); })); }
            string what = Step.what ?? "";
            if (stepWhat.OriginalText != what) stepWhat.text = what;
            stepWhat.gameObject.SetActive(what != "");
            bool target = W.View && W.View.Target(Step);
            showBtn.gameObject.SetActive(target);
            bool undo = W.CanUndo;
            undoBtn.gameObject.SetActive(undo);
            showBtn.transform.parent.gameObject.SetActive(target || undo);
        }

        void UpdateDevice()
        {
            bool has = W.View;
            actionBar.gameObject.SetActive(has);
            if (has)
            {
                var d = W.Dev;
                flipBtn.transform.parent.gameObject.SetActive(d.D.flips);
                powerDisc.color = W.View.Powered ? Theme.GreenDark : Theme.Panel2;
            }
            var job = W.JobNow;
            bool show = has && (job != null || C.Free);
            jobCard.gameObject.SetActive(show && UIRoot.I.stack.Count == 0);
            if (!show) return;
            jobBody.gameObject.SetActive(jobOpen);
            if (C.Free && job == null)
            {
                jobTitle.text = "הרכבה חופשית";
                jobQuote.text = "כל החלקים זמינים במלאי בחינם. בנה מחשב, הדלק אותו והרץ מבחן ביצועים.";
                SetFaults(new List<(string, bool)> { ($"ציון אחרון: {(App.I.LastBench > 0 ? App.I.LastBench.ToString("N0") : "עוד לא נמדד")}", App.I.LastBench > 0) });
                jobPay.text = "";
                jobPay.gameObject.SetActive(false);
                returnBtn.GetComponentInChildren<RTLTextMeshPro>().text = "מכשיר אחר";
                returnBtn.GetComponent<Image>().color = Theme.Teal;
                return;
            }
            jobPay.gameObject.SetActive(true);
            jobTitle.text = $"{job.customer} · {W.Dev.D.name}";
            jobQuote.text = "\"" + job.title + "\"";
            var lines = new List<(string, bool)>();
            foreach (var f in job.faults)
            {
                bool done = Rules.FaultFixed(W.Dev, f);
                var p = f.Split(':');
                bool hidden = !done && !job.tutorial && !Jobs.IsClear(job) && p[0] is "broken" or "cable" or "seat" && !job.seen.Contains(f) && !job.seen.Contains(p.Length > 1 ? p[1] : f);
                string name = hidden ? "לאבחן את התקלה" : p[0] switch
                {
                    "broken" => "להחליף: " + W.Dev.D.Slot(p[1]).label,
                    "cable" => "לחבר: " + W.Dev.D.Cable(p[1]).label,
                    "seat" => "לקבע במקום: " + W.Dev.D.Slot(p[1]).label,
                    "paste" => "משחה תרמית חדשה",
                    _ => Rules.FaultName(f)
                };
                lines.Add((name, done));
            }
            if (job.budget > 0) lines.Add(($"תקציב כולל: {UI.Money(job.budget)}", true));
            SetFaults(lines);
            int left = job.dayAccepted + job.deadline - C.S.day;
            string when = left > 0 ? (left == 1 ? "עד מחר" : $"עוד {left} ימים") : left == 0 ? "היום!" : "באיחור";
            jobPay.text = $"תשלום: {UI.Money(job.pay)} · {when}" + (job.rush ? " · דחוף" : "") + (job.vip ? " · VIP" : "");
            jobPay.color = left < 0 ? Theme.Red : left == 0 ? Theme.Orange : Theme.Muted;
            var why = Rules.NotClosed(W.Dev);
            bool all = job.faults.All(f => Rules.FaultFixed(W.Dev, f));
            returnBtn.GetComponentInChildren<RTLTextMeshPro>().text = "החזר ללקוח";
            returnBtn.GetComponent<Image>().color = why == null && all ? Theme.Teal : Theme.H("#4A5D7C");
        }

        readonly List<string> lastFaults = new();
        void SetFaults(List<(string text, bool done)> lines)
        {
            var key = lines.Select(l => (l.done ? "1" : "0") + l.text).ToList();
            if (key.SequenceEqual(lastFaults)) return;
            lastFaults.Clear(); lastFaults.AddRange(key);
            UI.Clear(faultList);
            foreach (var (text, done) in lines)
            {
                var r = UI.Row(faultList, -1, 8, TextAnchor.UpperRight);
                var box = UI.Img(r, done ? Theme.Green : new Color(1, 1, 1, .16f), "circle", "tick"); box.Size(22, 22);
                if (done) UI.Icon(box.transform, "check", Theme.TextDark, 14).Free().rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(14, 14));
                var t = UI.Para(r, text, P(23, 21), done ? Theme.Muted : Theme.Text, TextAlignmentOptions.TopRight, !done); t.Flex(1);
            }
        }

        /// Makes an object glow red for a moment (the thing that blocks a refused action).
        public void Flash(GameObject g) { flash = g; flashT = 1.2f; }

        /// Turns the camera to the current step's target.
        public void FocusStep(bool force)
        {
            if (Step == null || !W.View) return;
            var g = W.View.Target(Step); if (!g) { if (force) CameraRig.I.ResetView(); return; }
            var (p, n) = W.View.Facing(g);
            if (!force && CameraRig.I.Sees(p, n)) return;
            float d = Mathf.Clamp(W.Dev.D.camDist * (Step.kind is StepKind.Screw or StepKind.DoorScrew or StepKind.CoverScrew or StepKind.Cable or StepKind.Latch ? .62f : .85f), .16f, 1.2f);
            CameraRig.I.FocusOn(p, n, d);
        }

        public void Tick()
        {
            if (!root.gameObject.activeSelf || C == null) return;
            bool play = UIRoot.I.stack.Count == 0;
            // tooltip: 3D picks, or UI buttons that carry a hint
            var hov = Interact.I.hover;
            bool overBar = Input.mousePosition.y > Screen.height * .93f;   // the status bar: no part labels on top of it
            string tip = hov && play && !overBar ? Interact.Describe(hov) : Hint.Current;
            UIRoot.I.Tip(tip, Input.mousePosition);
            // highlights
            if (hov && play)
            {
                bool wide = hov.kind is PickKind.Device or PickKind.Door;   // a whole case or panel: outline only, never a tint
                DeviceView.DrawHighlight(hov.gameObject, hov.kind == PickKind.Ghost ? (hov.sub == null ? new Color(.3f, 1f, .5f) : Theme.Red) : Theme.Teal, hov.kind == PickKind.Ghost ? .35f : wide ? 0f : .1f, false, wide ? 6f : 2.5f);
            }
            if (play && Step != null && W.View && App.I.Settings.assistant && W.holding == null)
            {
                var g = W.View.Target(Step);
                if (g && (!hov || hov.gameObject != g))
                {
                    // small targets (a screw, a plug) get a bright pulse; a whole part or device only a soft rim, so it keeps its own colours
                    float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5);
                    bool big = Step.kind is StepKind.HoldTool or StepKind.Remove or StepKind.Measure or StepKind.DoorOpen or StepKind.DoorClose or StepKind.Install;
                    // "clean the whole device" has no single target: the text says it, nothing is painted
                    if (!(Step.kind == StepKind.HoldTool && Step.slot == null))
                        DeviceView.DrawHighlight(g, new Color(1f, .62f, .2f, big ? .35f + .35f * pulse : .55f + .45f * pulse), big ? 0f : .12f + .25f * pulse, false, big ? 6f : 2.5f);
                }
            }
            if (flash && flashT > 0) { flashT -= Time.unscaledDeltaTime; DeviceView.DrawHighlight(flash, new Color(1, .25f, .25f, Mathf.Clamp01(flashT)), .45f * Mathf.Abs(Mathf.Sin(flashT * 9)), true); }
            if (W.holding != null) toolName.text = "ביד: " + Interact.ShortName(W.holding.D) + (UI.Phone ? " · גע במקום ירוק" : " · לחץ על מקום ירוק · Esc מחזיר למלאי");
            else toolName.text = W.tool == Tool.Hand ? "" : tools.First(t => t.t == W.tool).name + (W.tool is Tool.Air or Tool.Heat or Tool.Solder ? " · החזק על החלק" : W.tool == Tool.Thermal ? "" : " · לחץ על החלק");
            // thermal camera overlay
            if (W.tool == Tool.Thermal && W.View && W.View.Powered) DrawThermal();
            // hold-tool progress
            float work = Workshop.I.WorkOf(hov);
            bool showHold = Interact.I.holdingTool && (W.tool is Tool.Heat or Tool.Solder) && work > 0;
            bool air = Interact.I.holdingTool && W.tool == Tool.Air;
            if (holdBar.gameObject.activeSelf != (showHold || air)) holdBar.gameObject.SetActive(showHold || air);
            if (air && W.Dev != null) { holdFill.fillAmount = 1 - W.Dev.dust; holdTxt.text = $"אבק: {Mathf.RoundToInt(W.Dev.dust * 100)}%"; }
            else if (showHold) { holdFill.fillAmount = work; holdTxt.text = W.tool == Tool.Heat ? "מחמם את הדבק..." : "מלחים..."; }
            // the next step
            hintT -= Time.unscaledDeltaTime;
            if (hintT <= 0)
            {
                hintT = .2f;
                var job = W.JobNow;
                AStep a = null;
                if (!W.View) a = new AStep { kind = StepKind.Phone, text = C.Free ? "בחר מכשיר להרכבה" : C.S.jobs.Any(j => j.status == "accepted") ? "פתח את ההזמנות ושים מכשיר על השולחן" : C.S.jobs.Any(j => j.status == "offered") ? "פתח את ההזמנות כדי לקבל עבודה חדשה" : "אין הזמנות חדשות. סיים את היום כדי שיגיעו לקוחות" }.T("מה עכשיו?");
                else if (W.Busy) a = Step;
                else if (job != null) a = Assistant.ForJob(C.S, job, W.Dev, W.lastBoot, W.poweredOnce, W.View.Powered);
                else if (C.Free) a = Assistant.ForFree(W.Dev, W.View.Powered, App.I.LastBench);
                Step = a;
                string key = a == null ? "" : a.kind + "|" + a.slot + "|" + a.id + "|" + a.index;
                if (key != lastStepKey) { lastStepKey = key; focusT = .35f; }
                RefreshAssist();
                UpdateDevice();
            }
            if (focusT > 0 && play) { focusT -= Time.unscaledDeltaTime; if (focusT <= 0 && App.I.Settings.autoFocus && App.I.Settings.assistant && W.holding == null) FocusStep(false); }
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
                    "psu" or "console_psu" => p.broken ? 25 : 45,
                    "fan" or "console_fan" => p.broken ? 70 : 30,
                    "hdmi_port" or "phone_port" or "laptop_dc" => p.broken ? 85 : 35,
                    "phone_battery" or "laptop_battery" or "pad_battery" => p.broken ? 75 : 33,
                    "mb" => p.broken ? 88 : 42,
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

    /// A short name shown as a tooltip while the mouse is over a UI control.
    public class Hint : MonoBehaviour, UnityEngine.EventSystems.IPointerEnterHandler, UnityEngine.EventSystems.IPointerExitHandler
    {
        public string text; public static string Current; static Hint owner;
        public void OnPointerEnter(UnityEngine.EventSystems.PointerEventData e) { Current = text; owner = this; }
        public void OnPointerExit(UnityEngine.EventSystems.PointerEventData e) { if (owner == this) { Current = null; owner = null; } }
        void OnDisable() { if (owner == this) { Current = null; owner = null; } }
    }
}
