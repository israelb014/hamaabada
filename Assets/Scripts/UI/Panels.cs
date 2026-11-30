using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using RTLTMPro;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Hamaabada
{
    // ================================================================ save slots
    public class SlotsPanel : Panel
    {
        RectTransform list;
        public override void Build()
        {
            var b = Frame("קריירה: בחר משבצת שמירה", new Vector2(1240, 640));
            list = UI.Rect("list", b).Fill();
            var h = UI.HList(list, 22, 0, TextAnchor.MiddleCenter); h.childForceExpandHeight = true; h.childForceExpandWidth = true;
        }
        public override void Refresh()
        {
            UI.Clear(list);
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var s = Career.Peek(slot);
                var card = UI.Img(list, Color.white, "round16", "slot"); card.Flex(1, 1);
                var v = UI.VList(card.transform, 10, 0, TextAnchor.UpperCenter); v.padding = new RectOffset(22, 22, 22, 22);
                UI.Txt(card.transform, $"משבצת {slot + 1}", 34, Theme.TextDark, TextAlignmentOptions.Center, true, "t", true, true).Size(-1, 46);
                if (s != null)
                {
                    UI.Txt(card.transform, $"יום {s.day} · רמה {s.level}", 28, Theme.TextDark, TextAlignmentOptions.Center, false, "t", true, true).Size(-1, 40);
                    UI.Txt(card.transform, UI.Money(s.money), 34, Theme.TealDim, TextAlignmentOptions.Center, true, "t", true, true).Size(-1, 46);
                    UI.Txt(card.transform, $"{s.jobsDone} עבודות\nנשמר {s.savedAt}", 21, Theme.MutedDark, TextAlignmentOptions.Center).Size(-1, 60);
                    UI.Rect("gap", card.transform).Flex(-1, 1);
                    UI.Btn(card.transform, "המשך", () => { UIRoot.I.CloseAll(); App.I.StartCareer(slot, false); }, Theme.Teal, Theme.TextDark, 30, "play").Size(-1, 76);
                    UI.Btn(card.transform, "מחק", () => UIRoot.I.Confirm("למחוק את השמירה?", $"משבצת {slot + 1} תימחק לגמרי.", "מחק", () => { Career.Delete(slot); Refresh(); }), Theme.Soft, Theme.RedDark, 24, "trash").Size(-1, 60);
                }
                else
                {
                    UI.Txt(card.transform, "משבצת ריקה", 28, Theme.MutedDark, TextAlignmentOptions.Center).Size(-1, 90);
                    UI.Rect("gap", card.transform).Flex(-1, 1);
                    UI.Btn(card.transform, "משחק חדש", () => { UIRoot.I.CloseAll(); App.I.StartCareer(slot, true); }, Theme.Orange, Theme.TextDark, 30, "plus").Size(-1, 76);
                }
            }
        }
    }

    // ================================================================ settings
    public class SettingsPanel : Panel
    {
        RectTransform list;
        Settings S => App.I.Settings;
        public override void Build()
        {
            var b = Frame("הגדרות", new Vector2(1120, 900));
            list = UI.Scroll(b, out var sr, false, default, 10); ((RectTransform)sr.transform).Fill();
        }

        RectTransform Row(string label)
        {
            var r = UI.Row(list, UI.Phone ? 76 : 68, 14);
            UI.Txt(r, label, 28, Theme.TextDark, TextAlignmentOptions.Right, true, "label", true, true).Size(UI.Phone ? 250 : 270, 44);
            return r;
        }

        void Slide(string label, float v, Action<float> set, bool save = true)
        {
            var r = Row(label);
            UI.MakeSlider(r, v, x => { set(x); if (save) App.I.SaveSettings(); });
        }

        void Choice(string label, string[] options, int cur, Action<int> set)
        {
            var r = Row(label);
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                UI.Tab(r, options[i], k == cur, () => { set(k); App.I.SaveSettings(); Refresh(); }, 24, null, true).Flex(1).Size(-1, UI.Phone ? 62 : 54);
            }
        }

        void Header(string t) { var h = UI.Txt(list, t, 24, Theme.TealDim, TextAlignmentOptions.Right, true, "header", false, true); h.Size(-1, 40); }

        public override void Refresh()
        {
            UI.Clear(list);
            Header("תצוגה");
            Slide("בהירות", S.brightness, v => { S.brightness = v; App.I.ApplyBrightness(); });
            Choice("איכות גרפיקה", Enumerable.Range(0, QualityTier.Count).Select(QualityTier.Name).ToArray(), S.quality, q => { S.quality = q; QualityTier.Apply(q); App.I.ApplyBrightness(); });
            if (!Application.isMobilePlatform)
            {
                var res = new[] { (1280, 720), (1600, 900), (1920, 1080), (2560, 1440), (3440, 1440) };
                int cur = Array.FindIndex(res, x => x.Item1 == Screen.width && x.Item2 == Screen.height);
                Choice("רזולוציה", res.Select(x => $"{x.Item1}×{x.Item2}").ToArray(), cur, i => { S.width = res[i].Item1; S.height = res[i].Item2; Screen.SetResolution(S.width, S.height, S.fullscreen); });
                Choice("מסך מלא", new[] { "כן", "לא" }, S.fullscreen ? 0 : 1, i => { S.fullscreen = i == 0; Screen.fullScreen = S.fullscreen; });
            }
            Header("קול");
            Slide("מוזיקה", S.music, v => { S.music = v; Sound.Apply(); });
            Slide("אפקטים", S.sfx, v => { S.sfx = v; Sound.Apply(); });
            Slide("רעשי רקע", S.ambience, v => { S.ambience = v; Sound.Apply(); });
            Header("שליטה ועזרה");
            Slide(Application.isMobilePlatform ? "רגישות מגע" : "רגישות עכבר", S.sensitivity / 2f, v => S.sensitivity = Mathf.Max(.2f, v * 2));
            Choice("עוזר ההרכבה", new[] { "מוצג", "מוסתר" }, S.assistant ? 0 : 1, i => S.assistant = i == 0);
            Choice("מצלמה אוטומטית", new[] { "פונה אל השלב הבא", "ידנית בלבד" }, S.autoFocus ? 0 : 1, i => S.autoFocus = i == 0);
            Choice("טיפים קופצים", new[] { "פעילים", "כבויים" }, S.hints ? 0 : 1, i => S.hints = i == 0);
            Choice("היפוך ציר אנכי", new[] { "רגיל", "הפוך" }, S.invertY ? 1 : 0, i => S.invertY = i == 1);
            if (UI.Phone) Choice("רטט", new[] { "פעיל", "כבוי" }, S.haptics ? 0 : 1, i => S.haptics = i == 0);
            if (!UI.Phone) UI.Para(list, "עכבר: לחיצה שמאלית פועלת על חלק · גרירה מסובבת · גלגלת מקרבת · לחצן אמצעי מזיז · לחיצה כפולה מתמקדת.\nמקלדת: רווח מראה את השלב הבא · R מאפס מצלמה · F הופך מכשיר · 1 עד 8 בוחרים כלי · Ctrl+Z מבטל פעולה · Esc חוזר.", 21, Theme.MutedDark);
            Header("קרדיטים");
            UI.Para(list, "גופנים: Rubik, Heebo ו-DejaVu Sans, ברישיון פתוח. מודלים וטקסטורות: Poly Haven ו-ambientCG, ברישיון CC0. צלילים: Kenney, ברישיון CC0, וצלילים שנוצרו בקוד. מוזיקה: omfgdude, qubodup ו-Tsorthan Grove, מהאתר OpenGameArt. כל שמות המותגים במשחק הם פרודיה.", 20, Theme.MutedDark);
        }
    }

    // ================================================================ pause
    public class PausePanel : Panel
    {
        public override void Build()
        {
            var b = Frame("תפריט", new Vector2(560, App.I.Career != null && !App.I.Career.Free ? 690 : 600));
            UI.VList(b, 14, 0, TextAnchor.UpperCenter);
            float h = UI.Phone ? 80 : 76;
            UI.Btn(b, "המשך", () => UIRoot.I.Close(this), Theme.Teal, Theme.TextDark, 30, "play").Size(-1, h);
            if (App.I.Career != null && !App.I.Career.Free) UI.Btn(b, "התקדמות והישגים", () => UIRoot.I.Open(new ProgressPanel()), Color.white, Theme.TextDark, 28, "chart").Size(-1, h);
            UI.Btn(b, "שמירה", () => { App.I.Career?.Save(); App.I.Toast(App.I.Career.Free ? "בהרכבה חופשית אין שמירה" : "המשחק נשמר"); }, Color.white, Theme.TextDark, 28, "save").Size(-1, h);
            UI.Btn(b, "הגדרות", () => UIRoot.I.Open(App.I.SettingsPanel), Color.white, Theme.TextDark, 28, "settings").Size(-1, h);
            UI.Btn(b, "תפריט ראשי", () => { UIRoot.I.CloseAll(); UIRoot.I.FadeThrough(() => App.I.ToMenu()); }, Color.white, Theme.TextDark, 28, "home").Size(-1, h);
        }
    }

    // ================================================================ thumbnails of parts (rendered from the real models)
    public static class Thumbs
    {
        static readonly Dictionary<string, Texture2D> cache = new();
        static Camera cam; static Light light, fill; static Transform stage;

        public static Texture2D Get(PartDef d)
        {
            if (d.model == null) return null;
            string key = d.id;
            if (cache.TryGetValue(key, out var t) && t) return t;
            if (!cam)
            {
                stage = new GameObject("ThumbStage").transform; stage.position = new Vector3(0, -60, 0);
                cam = new GameObject("ThumbCam").AddComponent<Camera>(); cam.transform.SetParent(stage, false);
                cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.fieldOfView = 25; cam.nearClipPlane = .01f;
                cam.cullingMask = 1 << 30;
                var cd = cam.gameObject.AddComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>(); cd.renderPostProcessing = false; cd.renderShadows = false;
                light = new GameObject("ThumbLight").AddComponent<Light>(); light.type = LightType.Directional; light.transform.SetParent(stage, false);
                light.transform.rotation = Quaternion.Euler(40, 140, 0); light.intensity = 1.6f; light.cullingMask = 1 << 30; light.enabled = false; light.shadows = LightShadows.None;
                fill = new GameObject("ThumbFill").AddComponent<Light>(); fill.type = LightType.Directional; fill.transform.SetParent(stage, false);
                fill.transform.rotation = Quaternion.Euler(20, -60, 0); fill.intensity = .7f; fill.cullingMask = 1 << 30; fill.enabled = false; fill.shadows = LightShadows.None;
            }
            var g = ModelLib.Spawn(d.model, stage);
            DeviceView.ApplySkin(g, d);
            foreach (var tr in g.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 30;
            var b = DeviceView.BoundsOf(g.transform, stage);
            float r = b.extents.magnitude;
            var dir = Quaternion.Euler(28, -35, 0) * Vector3.back;
            if (d.type is "ssd" or "hdd" or "laptop_battery" or "laptop_keyboard" or "console_heatsink" or "console_fan" or "stick_module" or "phone_battery" or "phone_camera" or "phone_port" or "hdmi_port" or "phone_shield") dir = Quaternion.Euler(55, -30, 0) * Vector3.back;
            if (d.type is "laptop_ram" or "laptop_fan" or "laptop_screen" or "phone_back") dir = Quaternion.Euler(-55, -30, 0) * Vector3.back;
            cam.transform.position = stage.TransformPoint(b.center) + dir * (r / Mathf.Sin(cam.fieldOfView * .5f * Mathf.Deg2Rad)) * 1.02f;
            cam.transform.LookAt(stage.TransformPoint(b.center));
            // rendered at double size without MSAA and scaled down: reading back a multisampled target fails on some phones
            var big = RenderTexture.GetTemporary(512, 512, 24, RenderTextureFormat.ARGB32); big.antiAliasing = 1;
            var rt = RenderTexture.GetTemporary(256, 256, 0, RenderTextureFormat.ARGB32);
            cam.targetTexture = big; light.enabled = fill.enabled = true;
            cam.Render();
            light.enabled = fill.enabled = false;
            Graphics.Blit(big, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            t = new Texture2D(256, 256, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); t.Apply();
            RenderTexture.active = prev; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt); RenderTexture.ReleaseTemporary(big);
            g.SetActive(false); UnityEngine.Object.Destroy(g);
            cache[key] = t;
            return t;
        }

        public static RawImage Image(Transform parent, PartDef d, float size)
        {
            var r = UI.Rect("thumb", parent);
            var ri = r.gameObject.AddComponent<RawImage>(); ri.raycastTarget = false;
            ri.texture = d.model == null ? UI.S("paste").texture : Get(d);
            if (d.model == null) ri.color = Theme.TextDark;
            r.sizeDelta = new Vector2(size, size);
            return ri;
        }
    }

    // ================================================================ searching, filtering and sorting parts (shop and inventory)
    public class PartFilter
    {
        public string query = "", cat, sub; public int tier, price, sort; public bool fitsOnly;
        public static readonly string[] Sorts = { "מיון: לפי סוג", "מיון: מהזול ליקר", "מיון: מהיקר לזול", "מיון: לפי דירוג" };
        public static readonly string[] Tiers = { "כל הדרגות", "בסיסי", "בינוני", "מתקדם", "עילית" };
        public static readonly string[] Prices = { "כל מחיר", "עד ₪300", "₪300 עד ₪1,000", "מעל ₪1,000" };

        static string Norm(string s) => (s ?? "").ToLowerInvariant().Replace("-", " ").Replace("\"", "").Trim();

        /// Free-text match on the name (Hebrew or the parody brand in English), the type name, the spec line and the sub-category.
        public static bool Matches(PartDef p, string q)
        {
            q = Norm(q); if (q == "") return true;
            string hay = Norm(p.name + " " + Catalog.TypeName(p.type) + " " + p.Spec + " " + p.sub + " " + p.shopCat + " " + p.socket + " " + p.ramType + " " + p.form + " " + Interact.ShortName(p));
            return q.Split(' ').All(w => w == "" || hay.Contains(w));
        }

        public bool Pass(PartDef p, DeviceState dev)
        {
            if (!Matches(p, query)) return false;
            if (query == "" && cat != null && p.shopCat != cat) return false;
            if (sub != null && p.sub != sub) return false;
            if (tier > 0 && p.tier != tier) return false;
            if (price == 1 && p.price > 300) return false;
            if (price == 2 && (p.price <= 300 || p.price > 1000)) return false;
            if (price == 3 && p.price <= 1000) return false;
            if (fitsOnly && dev != null && Fit(p, dev).state != 1) return false;
            return true;
        }

        public IEnumerable<PartDef> Order(IEnumerable<PartDef> list) => sort switch
        {
            1 => list.OrderBy(p => p.price), 2 => list.OrderByDescending(p => p.price), 3 => list.OrderByDescending(p => p.stars).ThenBy(p => p.price),
            _ => list.OrderBy(p => Array.IndexOf(Catalog.ShopCats, p.shopCat)).ThenBy(p => p.type).ThenBy(p => p.sub).ThenBy(p => p.price)
        };

        /// Does the part fit the device on the bench: 1 fits, 0 not relevant to this device, -1 does not fit (with the reason).
        public static (int state, string why) Fit(PartDef p, DeviceState d)
        {
            if (d == null || p.type == "paste") return (0, null);
            var slots = d.D.slots.Where(s => s.type == p.type).ToList();
            if (slots.Count == 0) return (0, "לא שייך ל" + d.D.name);
            string reason = null;
            foreach (var s in slots) { if (Rules.Compatible(d, s, p, out var why)) return (1, null); reason ??= why; }
            return (-1, reason);
        }

        public static void FitChip(Transform parent, PartDef p, DeviceState d)
        {
            var (state, why) = Fit(p, d);
            if (d == null) return;
            if (state == 1) UI.Chip(parent, "מתאים למכשיר", Theme.H("#CFF1DD"), Theme.GreenDark, 17);
            else if (state == -1) UI.Chip(parent, "לא מתאים למכשיר", Theme.H("#FBD9DB"), Theme.RedDark, 17);
            else UI.Chip(parent, why ?? "", Theme.H("#E4E1DA"), Theme.MutedDark, 16);
        }

        /// The row of filter pills under the search box. Sub-categories come from the parts that are listed.
        public void BuildBar(RectTransform bar, IEnumerable<PartDef> pool, DeviceState dev, Action changed)
        {
            UI.Clear(bar);
            float h = UI.Phone ? 54 : 46;
            Button Cycle(string label, bool active, Action a) { var b = UI.Tab(bar, label, active, () => { a(); changed(); }, 20, null, true); b.Size(-1, h); b.Hug(true, false); return b; }
            Cycle(Sorts[sort], sort != 0, () => sort = (sort + 1) % Sorts.Length).name = "sort";
            var subs = pool.Where(p => query != "" || cat == null || p.shopCat == cat).Select(p => p.sub).Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
            if (sub != null && !subs.Contains(sub)) sub = null;
            if (subs.Count > 1 && subs.Count <= 6)
                foreach (var s in subs) { string ss = s; Cycle(s, sub == ss, () => sub = sub == ss ? null : ss).name = "sub_" + s; }
            Cycle(tier == 0 ? "דרגה: הכול" : "דרגה: " + Tiers[tier], tier != 0, () => tier = (tier + 1) % Tiers.Length).name = "tier";
            Cycle(price == 0 ? "מחיר: הכול" : Prices[price], price != 0, () => price = (price + 1) % Prices.Length).name = "price";
            if (dev != null) Cycle("רק מה שמתאים למכשיר", fitsOnly, () => fitsOnly = !fitsOnly).name = "fits";
            if (sub != null || tier != 0 || price != 0 || fitsOnly || sort != 0) Cycle("נקה סינון", false, () => { sub = null; tier = price = sort = 0; fitsOnly = false; }).name = "reset";
        }
    }

    // ================================================================ shop
    public class ShopPanel : Panel
    {
        RectTransform grid, cats, bar; ScrollRect gridScroll;
        public readonly PartFilter F = new() { cat = "מעבדים" };
        public TMP_InputField search;
        readonly Dictionary<PartDef, int> cart = new();
        RTLTextMeshPro cartTxt, countTxt;
        Career C => App.I.Career;

        public override void Build()
        {
            var b = Frame("חנות חלקים", new Vector2(1760, 980));
            float catW = UI.Phone ? 250 : 290, cartH = UI.Phone ? 84 : 78;
            var catBox = UI.Img(b, Theme.H("#E2DED5"), "round16", "cats"); catBox.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-catW, cartH + 12), Vector2.zero);
            cats = UI.Scroll(catBox.transform, out var csr, false, default, 8); ((RectTransform)csr.transform).Fill(10);
            var main = UI.Rect("main", b).Place(Vector2.zero, Vector2.one, new Vector2(0, cartH + 12), new Vector2(-catW - 14, 0));
            UI.VList(main, 10, 0, TextAnchor.UpperRight);
            var top = UI.Row(main, UI.Phone ? 60 : 52, 12);
            search = UI.Search(top, "חיפוש: שם חלק, מותג או סוג (למשל RTZ, זיכרון, AM5)", q => { F.query = q; RefreshList(); });
            search.Flex(1);
            countTxt = UI.Txt(top, "", 22, Theme.MutedDark, TextAlignmentOptions.Left, false, "count", true, true); countTxt.Size(150, 40);
            var barScroll = UI.Rect("filters", main); barScroll.Size(-1, UI.Phone ? 58 : 50);
            var bsr = barScroll.gameObject.AddComponent<ScrollRect>(); bsr.vertical = false; bsr.movementType = ScrollRect.MovementType.Clamped;
            var bvp = UI.Rect("viewport", barScroll).Fill(); bvp.gameObject.AddComponent<RectMask2D>(); bvp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .001f);
            bar = UI.Rect("bar", bvp); bar.anchorMin = new Vector2(1, 0); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(1, .5f); bar.sizeDelta = Vector2.zero;
            UI.HList(bar, 8, 0, TextAnchor.MiddleRight); bar.Hug(true, false);
            bsr.viewport = bvp; bsr.content = bar;
            grid = UI.Scroll(main, out gridScroll, true, new Vector2(UI.Phone ? 290 : 300, UI.Phone ? 410 : 424), 14); ((RectTransform)gridScroll.transform).Flex(1, 1);
            var cartRow = UI.Img(b, Theme.Navy, "round16", "cart").rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, cartH));
            var ch = UI.HList(cartRow, 12, 0, TextAnchor.MiddleRight); ch.padding = new RectOffset(14, 14, 8, 8);
            UI.Icon(cartRow, "cart", Theme.Teal, 40);
            cartTxt = UI.Txt(cartRow, "", 25, Theme.Text, TextAlignmentOptions.Right, true, "carttxt", true, true); cartTxt.Flex(1); cartTxt.Size(-1, cartH - 20);
            float bh = cartH - 16;
            UI.Btn(cartRow, "הזמנה רגילה (מגיע מחר)", () => Checkout(false), Theme.Teal, Theme.TextDark, 23, "truck").Size(UI.Phone ? 300 : 330, bh);
            UI.Btn(cartRow, "אקספרס (מגיע מיד)", () => Checkout(true), Theme.Orange, Theme.TextDark, 23, "download").Size(UI.Phone ? 260 : 290, bh);
            UI.Btn(cartRow, "רוקן", () => { cart.Clear(); Refresh(); }, Theme.Panel3, Theme.Text, 22, "trash").Size(130, bh);
        }

        public void Checkout(bool express)
        {
            if (cart.Count == 0) { App.I.Toast("העגלה ריקה"); return; }
            int total = cart.Sum(kv => C.Price(kv.Key) * kv.Value), fee = express ? C.ExpressFee(total) : 0;
            if (!C.Free && C.S.money < total + fee) { App.I.Toast($"אין מספיק כסף: חסרים {UI.Money(total + fee - C.S.money)}"); Sound.Play("deny"); return; }
            int need = cart.Where(kv => kv.Key.id != "paste").Sum(kv => kv.Value);
            if (!C.Free && C.StockCount + need > C.Capacity) { App.I.Toast("אין מקום במלאי. מכור חלקים ישנים או קנה מדפים"); Sound.Play("deny"); return; }
            if (!C.Free) { C.S.money -= fee; C.S.todayExpense += fee; }
            foreach (var kv in cart.ToList()) C.Buy(kv.Key, kv.Value, express, false);
            Sound.Play("coin");
            App.I.Toast(express || C.Free ? (C.Free ? "החלקים במלאי" : $"החלקים הגיעו! דמי אקספרס: {UI.Money(fee)}") : "ההזמנה תגיע מחר בבוקר");
            cart.Clear(); C.Save(); Refresh(); App.I.Hud.Refresh();
        }

        public void AddToCart(PartDef p) { cart[p] = (cart.TryGetValue(p, out var n) ? n : 0) + 1; }

        public override void Refresh()
        {
            UI.Clear(cats);
            foreach (var k in Catalog.ShopCats)
            {
                string kk = k;
                if (!Catalog.Parts.Any(p => p.shopCat == kk)) continue;
                bool sel = kk == F.cat && F.query == "";
                int n = Catalog.Parts.Count(p => p.shopCat == kk);
                var b = UI.Tab(cats, $"{k} ({n})", sel, () => { F.cat = kk; F.sub = null; if (search.text != "") search.text = ""; Refresh(); }, 24, null, true); b.Size(-1, UI.Phone ? 60 : 54); b.name = "cat_" + k;
            }
            RefreshList();
        }

        public int Shown;
        void RefreshList()
        {
            var dev = Workshop.I.Dev;
            F.BuildBar(bar, Catalog.Parts, dev, RefreshList);
            UI.Clear(grid);
            var list = F.Order(Catalog.Parts.Where(p => F.Pass(p, dev))).ToList();
            Shown = list.Count;
            countTxt.text = list.Count == 1 ? "חלק אחד" : $"{list.Count} חלקים";
            foreach (var p in list) Card(p, dev);
            if (list.Count == 0) UI.Txt(grid, "לא נמצאו חלקים. נסה חיפוש אחר או נקה את הסינון.", 26, Theme.MutedDark, TextAlignmentOptions.Center);
            int total = cart.Sum(kv => C.Price(kv.Key) * kv.Value);
            cartTxt.text = cart.Count == 0 ? (C.Free ? "הרכבה חופשית: הכול בחינם" : $"העגלה ריקה · בקופה {UI.Money(C.S.money)}") : C.Free ? $"{cart.Values.Sum()} פריטים בעגלה" : $"{cart.Values.Sum()} פריטים · {UI.Money(total)} · אקספרס +{UI.Money(C.ExpressFee(total))}";
            gridScroll.verticalNormalizedPosition = 1;
        }

        void Card(PartDef p, DeviceState dev)
        {
            var part = p;
            bool locked = C.Locked(p);
            var card = UI.Img(grid, Color.white, "round16", "card_" + p.id);
            var v = UI.VList(card.transform, 4, 0, TextAnchor.UpperCenter); v.padding = new RectOffset(12, 12, 10, 12);
            UI.Txt(card.transform, p.name, 22, Theme.TextDark, TextAlignmentOptions.Center, true, "name").Size(-1, 52);
            var th = UI.Rect("thumbBox", card.transform); th.Size(-1, 122);
            Thumbs.Image(th, p, 122).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(122, 122));
            UI.Txt(card.transform, p.Spec, 19, Theme.MutedDark, TextAlignmentOptions.Center, false, "spec", true, true).Size(-1, 26);
            var chips = UI.Row(card.transform, 30, 6, TextAnchor.MiddleCenter);
            PartFilter.FitChip(chips, p, dev);
            var (fs, fwhy) = PartFilter.Fit(p, dev);
            UI.Txt(card.transform, fs == -1 ? fwhy : "", UI.Phone ? 18 : 16, Theme.RedDark, TextAlignmentOptions.Center, false, "why").Size(-1, UI.Phone ? 40 : 34);
            var row = UI.Row(card.transform, 34, 8, TextAnchor.MiddleCenter); row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            UI.Txt(row, UI.Money(C.Price(p)), 27, Theme.TealDim, TextAlignmentOptions.Right, true, "price", true, true).Flex();
            UI.StarRow(row, p.stars, 20);
            int inCart = cart.TryGetValue(p, out var n) ? n : 0;
            int owned = C.Free ? 0 : p.id == "paste" ? C.S.pasteUses : C.S.inventory.Count(x => x.def == p.id && x.job == null && !x.broken);
            UI.Txt(card.transform, owned > 0 ? (p.id == "paste" ? $"נשארו {owned} מריחות" : $"במלאי: {owned}") : PartFilter.Tiers[Mathf.Clamp(p.tier, 1, 4)], 18, Theme.MutedDark, TextAlignmentOptions.Center, false, "owned", true, true).Size(-1, 22);
            string label = locked ? $"נפתח ברמה {p.level}" : inCart > 0 ? $"בעגלה: {inCart} · הוסף עוד" : "הוסף לעגלה";
            var b = UI.Btn(card.transform, label, () => { if (locked) { Sound.Play("deny"); return; } AddToCart(part); Sound.Play("click"); RefreshKeepScroll(); }, locked ? Theme.H("#C9C5BC") : inCart > 0 ? Theme.TealDim : Theme.TextDark, Color.white, 21, locked ? "lock" : null);
            b.Size(-1, UI.Phone ? 56 : 50); b.name = "add";
        }

        void RefreshKeepScroll() { float y = gridScroll.verticalNormalizedPosition; RefreshList(); Canvas.ForceUpdateCanvases(); gridScroll.verticalNormalizedPosition = y; }
    }

    // ================================================================ inventory (docked on the left so the device stays in view)
    public class InventoryPanel : Panel
    {
        RectTransform grid, bar, tabs; RTLTextMeshPro cap; ScrollRect scroll;
        public readonly PartFilter F = new();
        public TMP_InputField search;
        public int mode;   // 0: for this device, 1: everything
        public int Shown;
        Career C => App.I.Career;
        public override bool Dim => false;

        public override void Build()
        {
            var b = Frame("מלאי חלקים", new Vector2(UI.Phone ? 640 : 720, 2000), null, true, new Vector2(0, .5f));
            UI.VList(b, 8, 0, TextAnchor.UpperRight);
            cap = UI.Txt(b, "", 21, Theme.MutedDark, TextAlignmentOptions.Right, false, "cap", true, true); cap.Size(-1, 30);
            tabs = UI.Row(b, UI.Phone ? 58 : 50, 8);
            search = UI.Search(b, "חיפוש במלאי", q => { F.query = q; RefreshList(); });
            var barScroll = UI.Rect("filters", b); barScroll.Size(-1, UI.Phone ? 58 : 50);
            var bsr = barScroll.gameObject.AddComponent<ScrollRect>(); bsr.vertical = false; bsr.movementType = ScrollRect.MovementType.Clamped;
            var bvp = UI.Rect("viewport", barScroll).Fill(); bvp.gameObject.AddComponent<RectMask2D>(); bvp.gameObject.AddComponent<Image>().color = new Color(0, 0, 0, .001f);
            bar = UI.Rect("bar", bvp); bar.anchorMin = new Vector2(1, 0); bar.anchorMax = new Vector2(1, 1); bar.pivot = new Vector2(1, .5f); bar.sizeDelta = Vector2.zero;
            UI.HList(bar, 8, 0, TextAnchor.MiddleRight); bar.Hug(true, false);
            bsr.viewport = bvp; bsr.content = bar;
            grid = UI.Scroll(b, out scroll, true, new Vector2(UI.Phone ? 280 : 310, 270), 12); ((RectTransform)scroll.transform).Flex(1, 1);
        }

        public override void Refresh()
        {
            UI.Clear(tabs);
            var dev = Workshop.I.Dev;
            if (dev == null) mode = 1;
            UI.Tab(tabs, "למכשיר שעל השולחן", mode == 0, () => { mode = 0; Refresh(); }, 22, null, true).Flex(1).name = "tab_device";
            UI.Tab(tabs, "כל המלאי", mode == 1, () => { mode = 1; Refresh(); }, 22, null, true).Flex(1).name = "tab_all";
            RefreshList();
        }

        void RefreshList()
        {
            UI.Clear(grid);
            var dev = Workshop.I.Dev;
            List<PartInst> items;
            if (C.Free)
            {
                items = Catalog.Parts.Where(p => p.model != null && p.type != "case").Select(p => new PartInst { uid = "free_" + p.id, def = p.id }).ToList();
                cap.text = "הרכבה חופשית: מלאי בלתי מוגבל";
            }
            else
            {
                items = C.S.inventory.Where(p => dev == null || p.job == null || p.job == dev.owner).ToList();
                cap.text = $"{C.StockCount} מתוך {C.Capacity} מקומות · משחה תרמית: {C.S.pasteUses} מריחות" + (C.S.deliveries.Count > 0 ? $" · {C.S.deliveries.Count} בדרך" : "");
            }
            F.BuildBar(bar, items.Select(i => i.D).Distinct(), mode == 0 ? null : dev, RefreshList);
            var byDef = items.GroupBy(i => i.D).ToDictionary(g => g.Key, g => g.ToList());
            IEnumerable<PartDef> defs = byDef.Keys.Where(p => F.Pass(p, dev));
            if (mode == 0 && dev != null) defs = defs.Where(p => dev.D.slots.Any(s => s.type == p.type));
            var ordered = F.Order(defs).ToList();
            // parts that came out of this device first, then what fits
            if (F.sort == 0) ordered = ordered.OrderBy(p => byDef[p].Any(i => i.job != null) ? 0 : PartFilter.Fit(p, dev).state == 1 ? 1 : 2).ToList();
            Shown = 0;
            foreach (var d in ordered)
                foreach (var grp in byDef[d].GroupBy(i => (i.job != null, i.broken, i.used)).OrderBy(g => g.Key.Item2))
                { Card(grp.First(), grp.Count(), dev); Shown++; }
            if (Shown == 0) UI.Txt(grid, items.Count == 0 ? "המלאי ריק. קונים חלקים בחנות." : mode == 0 ? "אין במלאי חלקים למכשיר הזה. נסה 'כל המלאי' או קנה בחנות." : "לא נמצאו חלקים. נקה את החיפוש או את הסינון.", 24, Theme.MutedDark, TextAlignmentOptions.Center);
        }

        void Card(PartInst p, int count, DeviceState dev)
        {
            var part = p; var d = p.D;
            var (fit, why) = PartFilter.Fit(d, dev);
            bool usable = fit == 1 && !p.broken;
            var card = UI.Img(grid, p.job != null ? Theme.H("#DDF2EE") : Color.white, "round16", "card_" + d.id); card.raycastTarget = true;
            var v = UI.VList(card.transform, 3, 0, TextAnchor.UpperCenter); v.padding = new RectOffset(10, 10, 8, 10);
            var th = UI.Rect("thumbBox", card.transform); th.Size(-1, 84);
            Thumbs.Image(th, d, 84).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(84, 84));
            if (count > 1) { var n = UI.Chip(th, "×" + count, Theme.TextDark, Color.white, 18); n.Free().rectTransform.At(new Vector2(0, 1), new Vector2(2, -2), new Vector2(54, 28), new Vector2(0, 1)); }
            UI.Txt(card.transform, Interact.ShortName(d), 21, Theme.TextDark, TextAlignmentOptions.Center, true, "name", true, true).Size(-1, 28);
            UI.Txt(card.transform, d.Spec, 17, Theme.MutedDark, TextAlignmentOptions.Center, false, "spec", true, true).Size(-1, 22);
            string status = p.job != null ? (p.broken ? "של הלקוח · תקול" : "של הלקוח · תקין") : p.broken ? "תקול" : p.used ? "משומש · תקין" : "חדש";
            var chips = UI.Row(card.transform, 26, 6, TextAnchor.MiddleCenter);
            UI.Chip(chips, status, p.broken ? Theme.H("#FBD9DB") : p.job != null ? Theme.H("#CDEBE6") : Theme.H("#E4E1DA"), p.broken ? Theme.RedDark : Theme.TextDark, 16);
            var why2 = UI.Txt(card.transform, dev == null ? "" : fit == 1 ? "מתאים למכשיר" : fit == -1 ? "לא מתאים: " + why : why, 16, fit == 1 ? Theme.GreenDark : fit == -1 ? Theme.RedDark : Theme.MutedDark, TextAlignmentOptions.Center, false, "fit", true, true); why2.Size(-1, 22);
            var row = UI.Row(card.transform, UI.Phone ? 52 : 46, 6, TextAnchor.MiddleCenter); row.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = true;
            if (usable) UI.Btn(row, "קח ביד", () => Take(part), Theme.Teal, Theme.TextDark, 20, "hand").Flex().name = "take";
            if (!C.Free && p.job == null) UI.Btn(row, $"מכור {UI.Money(C.SellPrice(p))}", () => { C.Sell(part); Sound.Play("coin"); RefreshList(); }, Theme.Soft, Theme.TextDark, 18).Flex().name = "sell";
            if (usable) { var drag = card.gameObject.AddComponent<PartDrag>(); drag.part = part; drag.panel = this; }
        }

        public void Take(PartInst p)
        {
            // free build: the endless stock hands out a fresh part each time
            var real = C.Free ? new PartInst { uid = "p" + (C.S.nextId++), def = p.def } : p;
            UIRoot.I.Close(this); Workshop.I.tool = Tool.Hand; App.I.Hud.BuildTools(); Workshop.I.Hold(real);
        }
    }

    /// Dragging an inventory card onto a green slot installs the part.
    public class PartDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IInitializePotentialDragHandler
    {
        public PartInst part; public InventoryPanel panel;
        RectTransform ghost; PartInst real;
        public void OnInitializePotentialDrag(PointerEventData e) { e.useDragThreshold = true; }
        public void OnBeginDrag(PointerEventData e)
        {
            var C = App.I.Career;
            real = C.Free ? new PartInst { uid = "p" + (C.S.nextId++), def = part.def } : part;
            Workshop.I.tool = Tool.Hand;
            Workshop.I.Hold(real);
            var img = UI.Img(UIRoot.I.popups, new Color(1, 1, 1, .92f), "round16", "drag");
            ghost = img.rectTransform; ghost.sizeDelta = new Vector2(120, 120);
            Thumbs.Image(ghost, part.D, 110).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(110, 110));
            panel.group.alpha = .25f; panel.group.blocksRaycasts = false;
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!ghost) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(UIRoot.I.popups, e.position, null, out var lp);
            ghost.anchorMin = ghost.anchorMax = new Vector2(.5f, .5f); ghost.anchoredPosition = lp + new Vector2(-50, 50);
            var hit = Interact.I.Raycast(e.position);
            Interact.I.hover = hit;
            bool over = hit && hit.kind == PickKind.Ghost;
            ghost.localScale = Vector3.one * (over ? .7f : 1);
            ghost.GetComponent<Image>().color = over ? (hit.sub == null ? new Color(.7f, 1f, .8f, .95f) : new Color(1f, .75f, .75f, .95f)) : new Color(1, 1, 1, .92f);
            if (hit && hit.kind == PickKind.Ghost) DeviceView.DrawHighlight(hit.gameObject, hit.sub == null ? new Color(.3f, 1f, .5f) : Theme.Red, .4f);
            UIRoot.I.Tip(over ? (hit.sub ?? "שחרר כדי להתקין כאן") : null, e.position);
        }
        public void OnEndDrag(PointerEventData e)
        {
            if (ghost) Destroy(ghost.gameObject);
            panel.group.alpha = 1; panel.group.blocksRaycasts = true;
            UIRoot.I.Tip(null, default);
            var hit = Interact.I.Raycast(e.position);
            if (hit && hit.kind == PickKind.Ghost && hit.sub == null) { UIRoot.I.Close(panel); Workshop.I.Install(hit.id, real); }
            else if (hit && hit.kind == PickKind.Ghost) { App.I.Toast(hit.sub, 3); Sound.Play("deny"); Workshop.I.Hold(null); }
            else
            {
                // dropped elsewhere: keep it in the hand and close the panel so the slots can be clicked
                if (Workshop.I.View && Workshop.I.View.GhostCount > 0) { UIRoot.I.Close(panel); App.I.Toast("החלק ביד: לחץ על מקום ירוק כדי להתקין", 2.2f); }
                else Workshop.I.Hold(null);
            }
        }
    }

    // ================================================================ phone with chats (orders)
    public class PhonePanel : Panel
    {
        RectTransform screenBody; Job open; RTLTextMeshPro head;
        Career C => App.I.Career;
        static readonly Color[] avatars = { Theme.H("#4C9AFF"), Theme.H("#FF7A59"), Theme.H("#33C3A0"), Theme.H("#B57BFF"), Theme.H("#FFB547"), Theme.H("#F25F8F") };

        public override void Build()
        {
            Frame(null, new Vector2(620, 980), Theme.H("#0B0F14"), false);
            body.Place(Vector2.zero, Vector2.one, new Vector2(14, 14), new Vector2(-14, -14));
            var screen = UI.Img(body, Theme.H("#F4F2EE"), "round16", "screen"); screen.rectTransform.Fill();
            float bh = 96;
            var bar = UI.Img(screen.transform, Theme.H("#0F7B6C"), "round16", "bar"); bar.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -bh), Vector2.zero);
            head = UI.Txt(bar.transform, "הזמנות", 34, Color.white, TextAlignmentOptions.Right, true, "head", true, true); head.rectTransform.Place(Vector2.zero, Vector2.one, new Vector2(96, 10), new Vector2(-24, -10));
            var back = UI.IconBtn(bar.transform, "back", () => { if (open != null) { open = null; Refresh(); } else UIRoot.I.Close(this); }, 64, new Color(1, 1, 1, .18f), Color.white, "circle");
            ((RectTransform)back.transform).At(new Vector2(0, .5f), new Vector2(16, 0), new Vector2(64, 64), new Vector2(0, .5f)); back.name = "back";
            screenBody = UI.Rect("body", screen.transform).Place(Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -bh));
        }

        public override void Refresh()
        {
            UI.Clear(screenBody);
            if (open != null && !C.S.jobs.Contains(open)) open = null;
            if (open == null) List(); else Chat(open);
        }

        public void OpenJob(Job j) { open = j; if (IsOpen) Refresh(); }

        void List()
        {
            head.text = "הזמנות";
            float fh = UI.Phone ? 84 : 78;
            var content = UI.Scroll(screenBody, out var sr, false, default, 0); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(0, fh + 16), Vector2.zero);
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            var jobs = C.S.jobs.Where(j => j.status != "expired" && j.status != "declined").OrderBy(j => j.status == "offered" ? 0 : j.status == "accepted" ? 1 : 2).ThenByDescending(j => j.dayOffered).ToList();
            foreach (var j in jobs)
            {
                var job = j;
                var row = UI.Img(content, j.unread && j.status == "offered" ? Theme.H("#E2F3EF") : Color.white, null, "row_" + j.id); row.raycastTarget = true; row.Size(-1, 112);
                row.gameObject.AddComponent<Button>().onClick.AddListener(() => { job.unread = false; open = job; Sound.Play("select", .5f); Refresh(); App.I.Hud.Refresh(); });
                var h = UI.HList(row.transform, 14, 0, TextAnchor.MiddleRight); h.padding = new RectOffset(16, 16, 10, 10);
                var av = UI.Img(row.transform, avatars[j.avatar % avatars.Length], "circle"); av.Size(76, 76);
                UI.Txt(av.transform, j.customer.Substring(0, 1), 38, Color.white, TextAlignmentOptions.Center, true, "ini", false, true).rectTransform.Fill();
                var col = UI.Col(row.transform, -1, 2); col.Flex(1);
                UI.Txt(col, $"{j.customer} · {j.city}", 26, Theme.TextDark, TextAlignmentOptions.Right, true, "name", true, true).Size(-1, 34);
                var last = j.status == "offered" ? j.title : j.chat.Count > 0 ? j.chat[^1].text : "";
                UI.Txt(col, last, 21, Theme.MutedDark, TextAlignmentOptions.Right, false, "preview", false, true).Size(-1, 30);
                // one tag per row: a special order shows what makes it special until it is done
                string tag = j.status switch { "offered" => "חדש", "accepted" => "בעבודה", _ => $"{j.stars}/5" };
                Color tagBg = j.status == "offered" ? Theme.Teal : j.status == "accepted" ? Theme.Orange : Theme.Gold, tagFg = Theme.TextDark;
                if (j.status != "done")
                {
                    if (j.vip) { tag = "VIP"; tagBg = Theme.Gold; }
                    else if (j.rush) { tag = "דחוף"; tagBg = Theme.RedDark; tagFg = Color.white; }
                    else if (j.eventId == "month") { tag = "עסקי"; tagBg = Theme.Navy; tagFg = Color.white; }
                }
                UI.Chip(row.transform, tag, tagBg, tagFg, 19).name = "chip_" + (j.vip ? "vip" : j.rush ? "rush" : j.eventId == "month" ? "month" : "state");
                var line = UI.Img(row.transform, Theme.H("#E3E0DA"), null, "sep"); line.Free(); line.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 0), new Vector2(-16, 2));
            }
            if (jobs.Count == 0) UI.Txt(content, "אין הודעות. מחר יגיעו לקוחות חדשים.", 26, Theme.MutedDark, TextAlignmentOptions.Center).Size(-1, 200);
            var foot = UI.Rect("foot", screenBody).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 12), new Vector2(-16, fh + 12));
            UI.HList(foot, 12, 0, TextAnchor.MiddleCenter).childForceExpandWidth = true;
            UI.Btn(foot, $"סיום יום {C.S.day}", () => App.I.EndDayAsk(), Theme.Orange, Theme.TextDark, 26, "clock").Flex().Size(-1, fh);
        }

        void Chat(Job j)
        {
            head.text = j.customer;
            float fh = UI.Phone ? 84 : 78;
            var content = UI.Scroll(screenBody, out var sr, false, default, 10); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(0, fh + 24), Vector2.zero);
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(16, 16, 16, 16);
            float maxW = card.rect.width - 150;
            // who is writing: the customer's card with what is known about them
            var who = Jobs.CustomerById(j.customerId);
            if (who != null)
            {
                var memo = C.S.customers.FirstOrDefault(m => m.id == who.id);
                var info = UI.Img(content, Theme.H("#E9E6DF"), "round16", "customer"); var iv = UI.VList(info.transform, 2, 0, TextAnchor.UpperRight); iv.padding = new RectOffset(16, 16, 10, 10);
                string history = memo == null || memo.jobs == 0 ? "פנייה ראשונה" : memo.jobs == 1 ? $"עבודה אחת עד היום · {memo.starsSum} כוכבים" : $"{memo.jobs} עבודות עד היום · ממוצע {memo.starsSum / (float)memo.jobs:0.0} כוכבים";
                UI.Txt(info.transform, $"{Jobs.TraitName(who.trait)} · {history}", 20, Theme.TealDim, TextAlignmentOptions.Right, true, "trait", true, true).Size(-1, 28);
                UI.Para(info.transform, who.about, 20, Theme.MutedDark);
            }
            foreach (var line in j.chat)
            {
                var wrap = UI.Row(content, -1, 0, line.me ? TextAnchor.UpperLeft : TextAnchor.UpperRight);
                var bub = UI.Img(wrap, line.me ? Theme.H("#D7F5C9") : Color.white, "round16", "bubble");
                var bv = UI.VList(bub.transform, 0, 0); bv.padding = new RectOffset(16, 16, 10, 10);
                var t = UI.Para(bub.transform, line.text, 24, Theme.TextDark);
                float w = Mathf.Min(maxW, t.GetPreferredValues(line.text, maxW, 0).x + 2);
                t.Size(w, -1); bub.Size(w + 32, -1);
            }
            if (j.status == "done" && !string.IsNullOrEmpty(j.result))
            {
                var res = UI.Img(content, Theme.H("#E9E6DF"), "round16", "result"); UI.VList(res.transform, 4, 12, TextAnchor.UpperCenter);
                UI.StarRow(res.transform, j.stars, 30).Size(-1, 34);
                UI.Para(res.transform, $"שולם {UI.Money(j.paid)}\n{j.result}", 21, Theme.MutedDark, TextAlignmentOptions.Top);
            }
            var foot = UI.Rect("foot", screenBody).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(16, 12), new Vector2(-16, fh + 12));
            UI.HList(foot, 12, 0, TextAnchor.MiddleCenter).childForceExpandWidth = true;
            if (j.status == "offered")
            {
                UI.Btn(foot, "קבל עבודה", () => { if (C.Accept(j)) { Sound.Play("coin"); App.I.OnAccepted(j); UIRoot.I.Close(this); open = null; } }, Theme.Teal, Theme.TextDark, 26, "check").Flex().Size(-1, fh);
                UI.Btn(foot, "דחה", () => { C.Decline(j); open = null; Refresh(); App.I.Hud.Refresh(); }, Theme.Soft, Theme.TextDark, 24, "close").Flex().Size(-1, fh);
            }
            else if (j.status == "accepted")
            {
                var d = C.Device(j.device);
                bool onBench = C.S.bench.Contains(j.device);
                UI.Btn(foot, onBench ? "עבור למכשיר" : "שים על השולחן", () => { if (onBench) Workshop.I.FocusBench(Array.IndexOf(C.S.bench, j.device), true); else App.I.PutOnBench(d); UIRoot.I.Close(this); }, Theme.Teal, Theme.TextDark, 26, "bench").Flex().Size(-1, fh);
            }
            Canvas.ForceUpdateCanvases(); sr.verticalNormalizedPosition = 0;
        }
    }

    // ================================================================ lab upgrades
    public class UpgradesPanel : Panel
    {
        RectTransform grid, tabs; Career C => App.I.Career;
        public string group = "כלים";
        public override void Build()
        {
            var b = Frame("שדרוגים למעבדה", new Vector2(1400, 880));
            UI.VList(b, 12, 0, TextAnchor.UpperCenter);
            tabs = UI.Row(b, UI.Phone ? 62 : 54, 10);
            grid = UI.Scroll(b, out var sr, true, new Vector2(400, 250), 16); sr.Flex(-1, 1);
        }
        public override void Refresh()
        {
            UI.Clear(tabs);
            foreach (var g in new[] { "כלים", "מעבדה", "עיצוב" })
            {
                string gg = g; int own = Catalog.Upgrades.Count(u => u.group == g && C.Has(u.id)), all = Catalog.Upgrades.Count(u => u.group == g);
                var t = UI.Tab(tabs, $"{g} ({own}/{all})", group == g, () => { group = gg; Refresh(); }, 24, null, true); t.Flex(1).Size(-1, UI.Phone ? 62 : 54); t.name = "group_" + (g == "כלים" ? "tools" : g == "מעבדה" ? "lab" : "decor");
            }
            UI.Clear(grid);
            foreach (var u in Catalog.Upgrades.Where(u => u.group == group).OrderBy(u => u.level))
            {
                var up = u; bool own = C.Has(u.id); bool locked = C.S.level < u.level && !C.Free;
                var card = UI.Img(grid, own ? Theme.H("#DDF2EE") : Color.white, "round16", "card_" + u.id);
                var v = UI.VList(card.transform, 6, 0, TextAnchor.UpperCenter); v.padding = new RectOffset(16, 16, 14, 14);
                var top = UI.Row(card.transform, 64, 12);
                var ic = UI.Img(top, Theme.Navy, "circle"); ic.Size(60, 60); UI.Icon(ic.transform, u.icon, Theme.Teal, 34).Free().rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34));
                UI.Txt(top, u.name, 26, Theme.TextDark, TextAlignmentOptions.Right, true, "name").Flex().Size(-1, 60);
                UI.Txt(card.transform, u.desc, 21, Theme.MutedDark, TextAlignmentOptions.TopRight).Flex(-1, 1);
                string label = own ? "נרכש" : locked ? $"נפתח ברמה {u.level}" : $"קנה ב-{UI.Money(u.price)}";
                var b = UI.Btn(card.transform, label, () => { if (!own && !locked && C.BuyUpgrade(up)) { Sound.Play("coin"); App.I.Lab.Apply(); App.I.Hud.BuildTools(); App.I.Hud.Refresh(); Refresh(); } }, own ? Theme.Green : locked ? Theme.H("#C9C5BC") : Theme.TextDark, own || locked ? Theme.TextDark : Color.white, 24, own ? "check" : locked ? "lock" : null);
                b.Size(-1, UI.Phone ? 60 : 54); b.name = "buy";
            }
        }
    }

    // ================================================================ progress: achievements, statistics, level map
    public class ProgressPanel : Panel
    {
        RectTransform tabs, body; public int tab; Career C => App.I.Career;
        public override void Build()
        {
            var b = Frame("התקדמות", new Vector2(1400, 880));
            UI.VList(b, 12, 0, TextAnchor.UpperCenter);
            tabs = UI.Row(b, UI.Phone ? 62 : 54, 10);
            body = UI.Rect("body", b); body.Flex(-1, 1);
        }
        public override void Refresh()
        {
            UI.Clear(tabs); UI.Clear(body);
            int done = Achievements.All.Count(a => C.S.achievements.Contains(a.id));
            string[] names = { $"הישגים ({done}/{Achievements.All.Count})", "סטטיסטיקות", $"רמות ({C.S.level}/{Career.MaxLevel})" };
            for (int i = 0; i < 3; i++) { int k = i; var t = UI.Tab(tabs, names[i], tab == i, () => { tab = k; Refresh(); }, 24, null, true); t.Flex(1).Size(-1, UI.Phone ? 62 : 54); t.name = "tab" + i; }
            if (tab == 0) BuildAchievements(); else if (tab == 1) BuildStats(); else BuildLevels();
        }

        void BuildAchievements()
        {
            var grid = UI.Scroll(body, out var sr, true, new Vector2(430, 150), 14); ((RectTransform)sr.transform).Fill();
            foreach (var a in Achievements.All.OrderBy(a => C.S.achievements.Contains(a.id) ? 0 : 1))
            {
                bool got = C.S.achievements.Contains(a.id); var (cur, goal) = a.progress(C.S);
                var card = UI.Img(grid, got ? Theme.H("#DDF2EE") : Color.white, "round16", "ach_" + a.id);
                var h = UI.HList(card.transform, 14, 0, TextAnchor.MiddleRight); h.padding = new RectOffset(16, 16, 12, 12); h.childForceExpandHeight = true;
                var ic = UI.Img(card.transform, got ? Theme.Navy : Theme.H("#C9C5BC"), "circle"); ic.Size(64, 64); ic.preserveAspect = true;
                UI.Icon(ic.transform, got ? a.icon : "lock", got ? Theme.Gold : Color.white, 34).Free().rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(34, 34));
                var col = UI.Col(card.transform, -1, 4); col.Flex(1);
                UI.Txt(col, a.name, 24, Theme.TextDark, TextAlignmentOptions.Right, true, "name", true, true).Size(-1, 32);
                UI.Txt(col, a.desc, 19, Theme.MutedDark, TextAlignmentOptions.TopRight, false, "desc", true).Size(-1, 46);
                var row = UI.Row(col, 22, 10);
                UI.Txt(row, got ? "הושג" : $"{cur:N0}/{goal:N0}", 18, got ? Theme.TealDim : Theme.MutedDark, TextAlignmentOptions.Right, true, "count", true, true).Size(110, 22);
                var fill = UI.Bar(row, Theme.H("#D8D4CB"), got ? Theme.Teal : Theme.Orange, 10); fill.transform.parent.GetComponent<Image>().Flex(1);
                fill.fillAmount = got ? 1 : goal > 0 ? Mathf.Clamp01(cur / (float)goal) : 0;
            }
        }

        void BuildStats()
        {
            var S = C.S;
            var list = UI.Scroll(body, out var sr, true, new Vector2(660, 62), 10); ((RectTransform)sr.transform).Fill();
            void Line(string label, string value)
            {
                var card = UI.Img(list, Color.white, "round16", "stat");
                var h = UI.HList(card.transform, 12, 0, TextAnchor.MiddleRight); h.padding = new RectOffset(20, 20, 6, 6); h.childForceExpandHeight = true;
                UI.Txt(card.transform, label, 23, Theme.TextDark, TextAlignmentOptions.Right, false, "label", true, true).Flex(1);
                UI.Txt(card.transform, value, 25, Theme.TealDim, TextAlignmentOptions.Left, true, "value", true, true).Size(230, -1);
            }
            int min = Mathf.RoundToInt(S.played / 60f);
            Line("ימים במעבדה", S.day.ToString("N0"));
            Line("זמן משחק", min >= 60 ? $"{min / 60} שעות ו-{min % 60} דקות" : $"{min} דקות");
            Line("עבודות שהושלמו", S.jobsDone.ToString("N0"));
            Line("דירוג ממוצע", S.jobsDone > 0 ? $"{S.starsSum / (float)S.jobsDone:0.0} כוכבים" : "אין עדיין");
            Line("עבודות מושלמות", S.Stat("perfect").ToString("N0"));
            Line("רצף מושלם הכי ארוך", S.Stat("streak").ToString("N0"));
            Line("סך כל ההכנסות", UI.Money(S.Stat("earned")));
            Line("סך כל ההוצאות", UI.Money(S.Stat("spent")));
            Line("שיא הכסף בקופה", UI.Money(S.Stat("max_money")));
            Line("טיפים שהתקבלו", $"{S.Stat("tips"):N0} ({UI.Money(S.Stat("tip_money"))})");
            Line("מחשבים נייחים", S.Stat("jobs_Desktop").ToString("N0"));
            Line("מחשבים ניידים", S.Stat("jobs_Laptop").ToString("N0"));
            Line("קונסולות", S.Stat("jobs_Console").ToString("N0"));
            Line("בקרים", S.Stat("jobs_Controller").ToString("N0"));
            Line("טלפונים", S.Stat("jobs_Phone").ToString("N0"));
            Line("סוגי עבודות שונים", $"{S.stats.Count(x => x.key.StartsWith("kind_"))}/{Jobs.Kinds.Count}");
            Line("מחשבים שהורכבו ללקוחות", S.Stat("builds").ToString("N0"));
            Line("תקלות נסתרות שאותרו", S.Stat("diagnosed").ToString("N0"));
            Line("ברגים שהוברגו ושוחררו", S.Stat("screws").ToString("N0"));
            Line("חלקים שהותקנו", S.Stat("installed").ToString("N0"));
            Line("חלקים שנקנו", S.Stat("bought").ToString("N0"));
            Line("חלקים שנמכרו", S.Stat("sold").ToString("N0"));
            Line("מדידות ובדיקות", S.Stat("measured").ToString("N0"));
            Line("לקוחות שונים", $"{S.customers.Count}/{Jobs.Customers.Count}");
            Line("לקוחות קבועים", S.customers.Count(c => c.jobs >= 3).ToString("N0"));
            Line("עבודות דחופות בזמן", S.Stat("rush").ToString("N0"));
            Line("העבודה המהירה ביותר", S.Stat("fastest") > 0 ? $"{S.Stat("fastest") / 60}:{S.Stat("fastest") % 60:00} דקות" : "אין עדיין");
            Line("קצרים חשמליים", S.Stat("shorts").ToString("N0"));
        }

        void BuildLevels()
        {
            var list = UI.Scroll(body, out var sr, false, default, 10); ((RectTransform)sr.transform).Fill();
            for (int lvl = 1; lvl <= Career.MaxLevel; lvl++)
            {
                bool reached = C.S.level >= lvl, next = C.S.level + 1 == lvl;
                var what = Career.Unlocks(lvl);
                if (lvl == 1) what.Insert(0, "מחשבים נייחים, מדחס אוויר ועשר העבודות הראשונות");
                var card = UI.Img(list, reached ? Theme.H("#DDF2EE") : Color.white, "round16", "level_" + lvl);
                var h = UI.HList(card.transform, 16, 0, TextAnchor.MiddleRight); h.padding = new RectOffset(18, 18, 10, 10); h.childForceExpandHeight = true;
                var ic = UI.Img(card.transform, reached ? Theme.Teal : next ? Theme.Orange : Theme.H("#C9C5BC"), "circle"); ic.Size(58, 58); ic.preserveAspect = true;
                UI.Txt(ic.transform, lvl.ToString(), 26, reached || next ? Theme.TextDark : Color.white, TextAlignmentOptions.Center, true, "n", true, true).Free().rectTransform.Fill();
                UI.Txt(card.transform, what.Count > 0 ? string.Join(" · ", what) : "עוד ניסיון ותשלום גבוה יותר על כל עבודה", 21, reached ? Theme.TextDark : Theme.MutedDark, TextAlignmentOptions.Right, false, "what", true).Flex(1);
                if (next) UI.Txt(card.transform, $"עוד {Mathf.Max(0, Career.XpFor(C.S.level) - C.S.xp):N0} נק'", 20, Theme.Orange, TextAlignmentOptions.Left, true, "left", true, true).Size(150, -1);
                card.Size(-1, UI.Phone ? 92 : 84);
            }
        }
    }

    // ================================================================ job result, level up, day end
    public class ResultPanel : Panel
    {
        readonly Jobs.Outcome o; readonly Job j;
        public ResultPanel(Job j, Jobs.Outcome o) { this.j = j; this.o = o; }
        public override void Build()
        {
            var b = Frame("העבודה הוחזרה ללקוח", new Vector2(900, 640), Theme.Card);
            UI.VList(b, 10, 0, TextAnchor.UpperCenter);
            UI.Txt(b, j.customer, 30, Theme.TextDark, TextAlignmentOptions.Center, true, "who", true, true).Size(-1, 42);
            var sr = UI.StarRow(b, o.stars, 70); sr.Size(-1, 80);
            Tween.Run(Tween.Anim(.8f, t => { if (sr) sr.localScale = Vector3.one * Mathf.LerpUnclamped(.4f, 1, Tween.Back(t)); }));
            UI.Txt(b, $"{UI.Money(o.pay + o.tip)}   ·   +{o.xp} נקודות ניסיון", 36, Theme.TealDim, TextAlignmentOptions.Center, true, "pay", true, true).Size(-1, 52);
            UI.Txt(b, string.Join("\n", o.notes), 25, Theme.TextDark, TextAlignmentOptions.Top).Flex(-1, 1);
            UI.Btn(b, "המשך", () => UIRoot.I.Close(this), Theme.Teal, Theme.TextDark, 30).Size(-1, UI.Phone ? 80 : 74);
        }
    }

    public class InfoPanel : Panel
    {
        readonly string title, text, icon, button;
        public RTLTextMeshPro textLabel;
        public InfoPanel(string title, string text, string icon = "star", string button = "מעולה") { this.title = title; this.text = text; this.icon = icon; this.button = button; }
        public override void Build()
        {
            var b = Frame(null, new Vector2(840, 600), Theme.Card, false);
            UI.VList(b, 12, 0, TextAnchor.UpperCenter);
            var ring = UI.Img(b, Theme.Navy, "circle"); ring.Size(120, 120); ring.preserveAspect = true;
            var holder = ring.rectTransform; var le = ring.GetComponent<LayoutElement>(); le.flexibleWidth = 0;
            b.GetComponent<VerticalLayoutGroup>().childForceExpandWidth = false; b.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            UI.Img(ring.transform, Theme.Teal, "ring").rectTransform.Fill();
            UI.Icon(ring.transform, icon, Theme.Gold, 64).Free().rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(64, 64));
            UI.Txt(b, title, 46, Theme.TextDark, TextAlignmentOptions.Center, true, "title", true, true).Size(760, 64);
            textLabel = UI.Txt(b, text, 27, Theme.TextDark, TextAlignmentOptions.Top); textLabel.Size(760, -1); textLabel.Flex(-1, 1);
            if (button != null) UI.Btn(b, button, () => UIRoot.I.Close(this), Theme.Teal, Theme.TextDark, 30).Size(420, UI.Phone ? 78 : 72);
        }
    }

    /// Free build: choose which device to put on the bench.
    public class FreeDevicePanel : Panel
    {
        public override void Build()
        {
            var b = Frame("בחר מכשיר להרכבה", new Vector2(1300, 380));
            var h = UI.HList(b, 16, 0, TextAnchor.MiddleCenter); h.childForceExpandHeight = true; h.childForceExpandWidth = true;
            foreach (var (id, name, icon, empty) in new[] { ("pc", "מארז ריק", "chip", true), ("pc", "מחשב מוכן", "monitor", false), ("laptop", "מחשב נייד", "monitor", false), ("pb5", "PlayBox 5", "box", false), ("xs", "XStation", "box", false), ("pad", "בקר משחק", "box", false), ("galaxi", "Galaxi S23", "phone", false), ("aphone", "aPhone 14", "phone", false) })
            {
                var card = UI.Img(b, Color.white, "round16", "dev_" + id + (empty ? "_empty" : "")); card.raycastTarget = true; card.Flex(1, 1);
                var btn = card.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; card.gameObject.AddComponent<Press>();
                btn.onClick.AddListener(() => { Sound.Play("select", .6f); UIRoot.I.Close(this); App.I.FreeDevice(id, empty); });
                var v = UI.VList(card.transform, 14, 0, TextAnchor.MiddleCenter); v.padding = new RectOffset(8, 8, 16, 16); v.childForceExpandWidth = false;
                UI.Icon(card.transform, icon, Theme.TealDim, 64);
                UI.Txt(card.transform, name, 24, Theme.TextDark, TextAlignmentOptions.Center, true, "name").Size(126, 64);
            }
        }
    }
}
