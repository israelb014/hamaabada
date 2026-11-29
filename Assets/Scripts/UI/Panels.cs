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
            var c = Frame("קריירה – בחר משבצת שמירה", new Vector2(1240, 640));
            list = UI.Rect("list", c).Place(Vector2.zero, Vector2.one, new Vector2(40, 40), new Vector2(-40, -120));
            UI.HList(list, 28, 0, TextAnchor.MiddleCenter).childForceExpandHeight = true;
        }
        public override void Refresh()
        {
            UI.Clear(list);
            for (int i = 0; i < 3; i++)
            {
                int slot = i;
                var s = Career.Peek(slot);
                var card = UI.Img(list, Theme.Card, "round32", "slot"); card.Size(360, 460);
                var v = UI.VList(card.transform, 14, 28, TextAnchor.UpperCenter);
                UI.Txt(card.transform, $"משבצת {slot + 1}", 36, Theme.TextDark, TextAlignmentOptions.Center, true).Size(-1, 50);
                if (s != null)
                {
                    UI.Txt(card.transform, $"יום {s.day} · רמה {s.level}", 30, Theme.TextDark, TextAlignmentOptions.Center).Size(-1, 44);
                    UI.Txt(card.transform, UI.Money(s.money), 34, Theme.TealDim, TextAlignmentOptions.Center, true).Size(-1, 48);
                    UI.Txt(card.transform, $"{s.jobsDone} עבודות · נשמר {s.savedAt}", 22, Theme.Muted, TextAlignmentOptions.Center).Size(-1, 60);
                    UI.Btn(card.transform, "המשך", () => { UIRoot.I.CloseAll(); App.I.StartCareer(slot, false); }, Theme.Teal, Theme.TextDark, 32, "play").Size(-1, 80);
                    UI.Btn(card.transform, "מחק", () => UIRoot.I.Confirm("למחוק את השמירה?", $"משבצת {slot + 1} תימחק לגמרי.", "מחק", () => { Career.Delete(slot); Refresh(); }), Theme.H("#E6E2DA"), Theme.Red, 26, "trash").Size(-1, 64);
                }
                else
                {
                    UI.Txt(card.transform, "משבצת ריקה", 30, Theme.Muted, TextAlignmentOptions.Center).Size(-1, 150);
                    UI.Btn(card.transform, "משחק חדש", () => { UIRoot.I.CloseAll(); App.I.StartCareer(slot, true); }, Theme.Orange, Theme.TextDark, 32, "plus").Size(-1, 80);
                }
            }
        }
    }

    // ================================================================ settings
    public class SettingsPanel : Panel
    {
        RectTransform body;
        Settings S => App.I.Settings;
        public override void Build()
        {
            var c = Frame("הגדרות", new Vector2(1100, 820));
            body = UI.Scroll(c, out var sr); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(50, 40), new Vector2(-50, -120));
        }

        RectTransform Row(string label)
        {
            var r = UI.Rect("row", body); r.Size(-1, 90);
            var h = UI.HList(r, 20, 0, TextAnchor.MiddleRight); h.childForceExpandWidth = false;
            UI.Txt(r, label, 32, Theme.Text, TextAlignmentOptions.Right, true).Size(300, 80);
            return r;
        }

        void MakeSlider(string label, float v, Action<float> set)
        {
            var r = Row(label);
            var sl = UI.Rect("slider", r).Size(560, 50);
            var s = sl.gameObject.AddComponent<UnityEngine.UI.Slider>();
            var bg = UI.Img(sl, Theme.Panel2, "pill"); bg.rectTransform.Place(new Vector2(0, .3f), new Vector2(1, .7f));
            var fa = UI.Rect("fill", sl).Place(new Vector2(0, .3f), new Vector2(1, .7f));
            var fill = UI.Img(fa, Theme.Teal, "pill"); fill.rectTransform.Fill();
            var ha = UI.Rect("handle", sl).Fill();
            var knob = UI.Img(ha, Color.white, "circle"); knob.rectTransform.sizeDelta = new Vector2(46, 46); knob.raycastTarget = true;
            s.fillRect = fill.rectTransform; s.handleRect = knob.rectTransform; s.targetGraphic = knob;
            s.direction = UnityEngine.UI.Slider.Direction.RightToLeft;
            s.value = v; s.onValueChanged.AddListener(x => { set(x); App.I.SaveSettings(); });
        }

        void Choice(string label, string[] options, int cur, Action<int> set)
        {
            var r = Row(label);
            for (int i = 0; i < options.Length; i++)
            {
                int k = i;
                UI.Btn(r, options[i], () => { set(k); App.I.SaveSettings(); Refresh(); }, k == cur ? Theme.Teal : Theme.Panel2, k == cur ? Theme.TextDark : Theme.Text, 26, null, "round16").Size(-1, 66);
            }
        }

        public override void Refresh()
        {
            UI.Clear(body);
            Choice("איכות גרפיקה", Enumerable.Range(0, QualityTier.Count).Select(QualityTier.Name).ToArray(), S.quality, q => { S.quality = q; QualityTier.Apply(q); });
            if (!Application.isMobilePlatform)
            {
                var res = new[] { (1280, 720), (1600, 900), (1920, 1080), (2560, 1440) };
                int cur = Array.FindIndex(res, x => x.Item1 == Screen.width);
                Choice("רזולוציה", res.Select(x => $"{x.Item1}×{x.Item2}").ToArray(), cur, i => { S.width = res[i].Item1; S.height = res[i].Item2; Screen.SetResolution(S.width, S.height, S.fullscreen); });
                Choice("מסך מלא", new[] { "כן", "לא" }, S.fullscreen ? 0 : 1, i => { S.fullscreen = i == 0; Screen.fullScreen = S.fullscreen; });
            }
            MakeSlider("מוזיקה", S.music, v => { S.music = v; Sound.Apply(); });
            MakeSlider("אפקטים", S.sfx, v => { S.sfx = v; Sound.Apply(); });
            MakeSlider(Application.isMobilePlatform ? "רגישות מגע" : "רגישות עכבר", S.sensitivity / 2f, v => S.sensitivity = Mathf.Max(.2f, v * 2));
            Choice("שורת רמזים", new[] { "פעילה", "כבויה" }, S.hints ? 0 : 1, i => S.hints = i == 0);
            var cr = UI.Txt(body, "גופנים: Rubik ו-Heebo (רישיון OFL). מודלים וטקסטורות: Poly Haven ו-ambientCG (CC0). צלילים: Kenney (CC0). מוזיקה: omfgdude, qubodup ו-Tsorthan Grove (CC0, OpenGameArt). כל שמות המותגים במשחק הם פרודיה.", 22, Theme.Muted, TextAlignmentOptions.TopRight);
            cr.Size(-1, 110);
        }
    }

    // ================================================================ pause
    public class PausePanel : Panel
    {
        public override void Build()
        {
            var c = Frame("תפריט", new Vector2(560, 640));
            var l = UI.Rect("list", c).Place(Vector2.zero, Vector2.one, new Vector2(60, 40), new Vector2(-60, -120));
            UI.VList(l, 18, 0, TextAnchor.UpperCenter);
            UI.Btn(l, "המשך", () => UIRoot.I.Close(this), Theme.Teal, Theme.TextDark, 32, "play").Size(-1, 84);
            UI.Btn(l, "שמירה", () => { App.I.Career?.Save(); App.I.Toast(App.I.Career.Free ? "בהרכבה חופשית אין שמירה" : "נשמר"); }, Theme.Panel2, Theme.Text, 30, "save").Size(-1, 80);
            UI.Btn(l, "הגדרות", () => UIRoot.I.Open(App.I.SettingsPanel), Theme.Panel2, Theme.Text, 30, "settings").Size(-1, 80);
            UI.Btn(l, "תפריט ראשי", () => { UIRoot.I.CloseAll(); App.I.ToMenu(); }, Theme.Panel2, Theme.Text, 30, "home").Size(-1, 80);
        }
    }

    // ================================================================ thumbnails of parts (rendered from the real models)
    public static class Thumbs
    {
        static readonly Dictionary<string, Texture2D> cache = new();
        static Camera cam; static Light light; static Transform stage;

        public static Texture2D Get(PartDef d)
        {
            if (d.model == null) return null;
            string key = d.id;
            if (cache.TryGetValue(key, out var t)) return t;
            if (!cam)
            {
                stage = new GameObject("ThumbStage").transform; stage.position = new Vector3(0, -60, 0);
                cam = new GameObject("ThumbCam").AddComponent<Camera>(); cam.transform.SetParent(stage, false);
                cam.enabled = false; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0, 0, 0, 0); cam.fieldOfView = 25; cam.nearClipPlane = .01f;
                cam.cullingMask = 1 << 30;
                light = new GameObject("ThumbLight").AddComponent<Light>(); light.type = LightType.Directional; light.transform.SetParent(stage, false);
                light.transform.rotation = Quaternion.Euler(40, 140, 0); light.intensity = 2.2f; light.cullingMask = 1 << 30; light.enabled = false; light.shadows = LightShadows.None;
            }
            var g = ModelLib.Spawn(d.model, stage);
            DeviceView.ApplySkin(g, d);
            foreach (var tr in g.GetComponentsInChildren<Transform>(true)) tr.gameObject.layer = 30;
            var b = DeviceView.BoundsOf(g.transform, stage);
            float r = b.extents.magnitude;
            var dir = Quaternion.Euler(28, -35, 0) * Vector3.back;
            if (d.type is "ssd" or "hdd" or "laptop_battery" or "ram_sodimm" or "laptop_keyboard" or "console_heatsink" or "console_fan" or "stick_module" or "phone_battery" or "phone_camera" or "phone_port" or "hdmi_port") dir = Quaternion.Euler(55, -30, 0) * Vector3.back;
            if (d.type is "laptop_ram" or "laptop_fan" or "laptop_screen" or "phone_back") dir = Quaternion.Euler(-55, -30, 0) * Vector3.back;
            cam.transform.position = stage.TransformPoint(b.center) + dir * (r / Mathf.Sin(cam.fieldOfView * .5f * Mathf.Deg2Rad)) * 1.02f;
            cam.transform.LookAt(stage.TransformPoint(b.center));
            var rt = RenderTexture.GetTemporary(256, 256, 24, RenderTextureFormat.ARGB32); rt.antiAliasing = 4;
            cam.targetTexture = rt; light.enabled = true;
            cam.Render();
            light.enabled = false;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            t = new Texture2D(256, 256, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, 256, 256), 0, 0); t.Apply();
            RenderTexture.active = prev; cam.targetTexture = null; RenderTexture.ReleaseTemporary(rt);
            UnityEngine.Object.Destroy(g);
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

    // ================================================================ shop (mockup #3)
    public class ShopPanel : Panel
    {
        RectTransform grid, cats, cartRow; string cat = "מעבדים";
        readonly Dictionary<PartDef, int> cart = new();
        RTLTextMeshPro cartTxt;
        Career C => App.I.Career;

        public override void Build()
        {
            var c = Frame("חנות חלקים", new Vector2(1640, 900));
            var catBox = UI.Img(c, Theme.Panel2, "round32", "cats"); catBox.rectTransform.Place(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-330, 120), new Vector2(-30, -120));
            cats = UI.Scroll(catBox.transform, out var csr, false, default, 10); ((RectTransform)csr.transform).Fill(14);
            grid = UI.Scroll(c, out var sr, true, new Vector2(286, 380), 18); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(30, 120), new Vector2(-350, -120));
            cartRow = UI.Img(c, Theme.Navy, "round32", "cart").rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(30, 22), new Vector2(-30, 104));
            UI.HList(cartRow, 18, 12, TextAnchor.MiddleRight);
            UI.Icon(cartRow, "cart", Theme.Teal, 50).Size(50, 50);
            cartTxt = UI.Txt(cartRow, "", 28, Theme.Text, TextAlignmentOptions.Right, true); cartTxt.Flex(1);
            UI.Btn(cartRow, "הזמנה רגילה (מחר)", () => Checkout(false), Theme.Teal, Theme.TextDark, 26, "truck", "round16").Size(330, 64);
            UI.Btn(cartRow, "משלוח אקספרס (מיד)", () => Checkout(true), Theme.Orange, Theme.TextDark, 26, "download", "round16").Size(340, 64);
            UI.Btn(cartRow, "נקה", () => { cart.Clear(); Refresh(); }, Theme.Panel2, Theme.Text, 24, "trash", "round16").Size(140, 64);
        }

        void Checkout(bool express)
        {
            if (cart.Count == 0) { App.I.Toast("העגלה ריקה"); return; }
            int total = cart.Sum(kv => kv.Key.price * kv.Value), fee = express ? Career.ExpressFee(total) : 0;
            if (!C.Free && C.S.money < total + fee) { App.I.Toast("אין מספיק כסף"); return; }
            foreach (var kv in cart.ToList()) C.Buy(kv.Key, kv.Value, express);
            Sound.Play("coin");
            App.I.Toast(express ? $"החלקים הגיעו! (אקספרס ₪{fee})" : "ההזמנה תגיע מחר בבוקר");
            cart.Clear(); C.Save(); Refresh();
        }

        public override void Refresh()
        {
            UI.Clear(cats);
            foreach (var k in Catalog.ShopCats)
            {
                string kk = k;
                bool sel = kk == cat;
                UI.Btn(cats, k, () => { cat = kk; Refresh(); }, sel ? Theme.Teal : Theme.Card, Theme.TextDark, 28, null, "pill").Size(-1, 66);
            }
            UI.Clear(grid);
            foreach (var p in Catalog.Parts.Where(x => x.shopCat == cat))
            {
                var part = p;
                bool locked = !C.Free && C.S.level < p.level || (p.fits != null && !CatUnlocked(p));
                var card = UI.Img(grid, Theme.Card, "round32", "card");
                var v = UI.VList(card.transform, 6, 16, TextAnchor.UpperCenter);
                var brand = UI.Txt(card.transform, p.name, 24, Theme.TextDark, TextAlignmentOptions.Center, true); brand.Size(-1, 62);
                var th = UI.Rect("thumbBox", card.transform); th.Size(-1, 140);
                Thumbs.Image(th, p, 140).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(140, 140));
                UI.Txt(card.transform, p.Spec, 19, Theme.Muted, TextAlignmentOptions.Center).Size(-1, 28);
                var row = UI.Rect("row", card.transform); row.Size(-1, 34);
                UI.HList(row, 8, 0, TextAnchor.MiddleCenter).childForceExpandWidth = true;
                UI.Txt(row, UI.Money(p.price), 28, Theme.TealDim, TextAlignmentOptions.Right, true).Flex();
                UI.StarRow(row, p.stars, 22).Flex();
                int inCart = cart.TryGetValue(p, out var n) ? n : 0;
                int owned = C.Free ? 0 : p.id == "paste" ? C.S.pasteUses : C.S.inventory.Count(x => x.def == p.id && x.job == null && !x.broken);
                string label = locked ? $"נפתח ברמה {Math.Max(p.level, Catalog.CategoryLevel.Min())}" : inCart > 0 ? $"בעגלה: {inCart}  (+)" : "הוסף לעגלה";
                if (locked && p.fits != null) label = $"נפתח ברמה {p.level}";
                UI.Btn(card.transform, label, () => { if (locked) return; cart[part] = inCart + 1; Sound.Play("click"); Refresh(); }, locked ? Theme.H("#C9C5BC") : Theme.TextDark, Color.white, 22, locked ? "lock" : null).Size(-1, 54);
                if (owned > 0) UI.Txt(card.transform, p.id == "paste" ? $"נשארו {owned} מריחות" : $"במלאי: {owned}", 18, Theme.Muted, TextAlignmentOptions.Center).Size(-1, 22);
            }
            int total = cart.Sum(kv => kv.Key.price * kv.Value);
            cartTxt.text = cart.Count == 0 ? (C.Free ? "הרכבה חופשית: הכול בחינם" : $"העגלה ריקה · יתרה {UI.Money(C.S.money)}") : $"{cart.Values.Sum()} פריטים · {UI.Money(total)} · אקספרס +{UI.Money(Career.ExpressFee(total))}";
        }

        bool CatUnlocked(PartDef p) => C.Free || p.level <= C.S.level;
    }

    // ================================================================ inventory (drag parts onto the device)
    public class InventoryPanel : Panel
    {
        RectTransform grid; RTLTextMeshPro cap;
        Career C => App.I.Career;
        public override bool Dim => false;

        public override void Build()
        {
            var c = Frame("מלאי חלקים", new Vector2(760, 960));
            ((RectTransform)c).At(new Vector2(0, .5f), new Vector2(20, 0), new Vector2(760, 960), new Vector2(0, .5f));
            root.Find("shadow").GetComponent<RectTransform>().At(new Vector2(0, .5f), new Vector2(-10, -6), new Vector2(820, 1020), new Vector2(0, .5f));
            cap = UI.Txt(c, "", 24, Theme.Muted, TextAlignmentOptions.Right); cap.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(40, -140), new Vector2(-44, -96));
            grid = UI.Scroll(c, out var sr, true, new Vector2(330, 250), 14); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(24, 24), new Vector2(-24, -150));
        }

        public override void Refresh()
        {
            UI.Clear(grid);
            var dev = Workshop.I.Dev;
            IEnumerable<PartInst> items;
            if (C.Free)
            {
                items = Catalog.Parts.Where(p => p.model != null && p.type != "case").Select(p => new PartInst { uid = "free_" + p.id, def = p.id });
                cap.text = "הרכבה חופשית: מלאי בלתי מוגבל. גרור חלק אל המכשיר, או לחץ 'התקן'.";
            }
            else
            {
                var own = C.S.inventory.Where(p => dev == null || p.job == null || p.job == dev.owner).ToList();
                items = own.OrderBy(p => p.job == null ? 1 : 0).ThenBy(p => p.broken ? 1 : 0).ThenBy(p => p.D.type);
                cap.text = $"{C.StockCount}/{C.Capacity} פריטים · משחה תרמית: {C.S.pasteUses} מריחות · {C.S.deliveries.Count} במשלוח";
            }
            foreach (var p in items)
            {
                var part = p; var d = p.D;
                bool fits = dev != null && dev.D.slots.Any(s => Catalog.Fits(d, s, dev.D));
                var card = UI.Img(grid, p.job != null ? Theme.H("#E4F1EE") : Theme.Card, "round32", "card"); card.raycastTarget = true;
                UI.VList(card.transform, 4, 12, TextAnchor.UpperCenter);
                var th = UI.Rect("thumbBox", card.transform); th.Size(-1, 100);
                Thumbs.Image(th, d, 100).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(100, 100));
                UI.Txt(card.transform, Interact.ShortName(d), 22, Theme.TextDark, TextAlignmentOptions.Center, true).Size(-1, 30);
                string status = p.job != null ? "של הלקוח" + (p.broken ? " · תקול" : "") : p.broken ? "<color=#E04848>תקול</color>" : p.used ? "משומש" : "חדש";
                UI.Txt(card.transform, status, 19, Theme.Muted, TextAlignmentOptions.Center).Size(-1, 24);
                var row = UI.Rect("row", card.transform); row.Size(-1, 52);
                UI.HList(row, 8, 0, TextAnchor.MiddleCenter).childForceExpandWidth = true;
                if (fits && !p.broken) UI.Btn(row, "התקן", () => { UIRoot.I.Close(this); Workshop.I.Hold(part); }, Theme.Teal, Theme.TextDark, 22, null, "round16").Flex();
                if (!C.Free && p.job == null) UI.Btn(row, $"מכור {UI.Money(C.SellPrice(p))}", () => { C.Sell(part); Refresh(); }, Theme.H("#DDD8CE"), Theme.TextDark, 20, null, "round16").Flex();
                if (fits && !p.broken) { var drag = card.gameObject.AddComponent<PartDrag>(); drag.part = part; drag.panel = this; }
            }
            if (!items.Any()) UI.Txt(grid, "המלאי ריק. קונים חלקים בחנות.", 28, Theme.Muted, TextAlignmentOptions.Center).Size(300, 100);
        }
    }

    /// Dragging an inventory card onto a highlighted slot installs the part.
    public class PartDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
    {
        public PartInst part; public InventoryPanel panel;
        RectTransform ghost;
        public void OnBeginDrag(PointerEventData e)
        {
            Workshop.I.Hold(part);
            var img = UI.Img(UIRoot.I.popups, new Color(1, 1, 1, .9f), "round16", "drag");
            ghost = img.rectTransform; ghost.sizeDelta = new Vector2(140, 140);
            Thumbs.Image(ghost, part.D, 130).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(130, 130));
            panel.group.alpha = .35f; panel.group.blocksRaycasts = false;
            OnDrag(e);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!ghost) return;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(UIRoot.I.popups, e.position, null, out var lp);
            ghost.anchorMin = ghost.anchorMax = new Vector2(.5f, .5f); ghost.anchoredPosition = lp + new Vector2(-60, 60);
            Interact.I.hover = Interact.I.Raycast(e.position);
        }
        public void OnEndDrag(PointerEventData e)
        {
            if (ghost) Destroy(ghost.gameObject);
            panel.group.alpha = 1; panel.group.blocksRaycasts = true;
            var hit = Interact.I.Raycast(e.position);
            if (hit && hit.kind == PickKind.Ghost) { Workshop.I.Install(hit.id, part); panel.Refresh(); }
            else if (hit && hit.kind == PickKind.Part) App.I.Toast("המקום תפוס: קודם מוציאים את החלק שבו");
        }
    }

    // ================================================================ phone with chats (orders)
    public class PhonePanel : Panel
    {
        RectTransform body; Job open; RTLTextMeshPro head;
        Career C => App.I.Career;
        static readonly Color[] avatars = { Theme.H("#4C9AFF"), Theme.H("#FF7A59"), Theme.H("#33C3A0"), Theme.H("#B57BFF"), Theme.H("#FFB547"), Theme.H("#F25F8F") };

        public override void Build()
        {
            var c = Frame(null, new Vector2(620, 960), Theme.H("#0B0F14"), false);
            var screen = UI.Img(c, Theme.H("#F4F2EE"), "round32", "screen"); screen.rectTransform.Fill(18);
            var bar = UI.Img(screen.transform, Theme.H("#0F7B6C"), "round32", "bar"); bar.rectTransform.Place(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -116), Vector2.zero);
            head = UI.Txt(bar.transform, "הזמנות", 36, Color.white, TextAlignmentOptions.Right, true); head.rectTransform.Fill(); head.margin = new Vector4(100, 0, 30, 0);
            var back = UI.Btn(bar.transform, null, () => { if (open != null) { open = null; Refresh(); } else UIRoot.I.Close(this); }, new Color(1, 1, 1, .15f), Color.white, 34, "back", "circle");
            ((RectTransform)back.transform).At(new Vector2(0, .5f), new Vector2(20, 0), new Vector2(68, 68), new Vector2(0, .5f));
            back.GetComponent<HorizontalLayoutGroup>().padding = new RectOffset(0, 0, 0, 0);
            body = UI.Rect("body", screen.transform).Place(Vector2.zero, Vector2.one, new Vector2(0, 0), new Vector2(0, -116));
        }

        public override void Refresh()
        {
            UI.Clear(body);
            if (open == null) List(); else Chat(open);
        }

        void List()
        {
            head.text = "הזמנות";
            var content = UI.Scroll(body, out var sr, false, default, 2); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(0, 100), Vector2.zero);
            var jobs = C.S.jobs.Where(j => j.status != "expired" && j.status != "declined").OrderBy(j => j.status == "offered" ? 0 : j.status == "accepted" ? 1 : 2).ThenByDescending(j => j.dayOffered).ToList();
            foreach (var j in jobs)
            {
                var job = j;
                var row = UI.Img(content, j.unread && j.status == "offered" ? Theme.H("#E2F3EF") : Color.white, null, "row"); row.raycastTarget = true; row.Size(-1, 120);
                row.gameObject.AddComponent<Button>().onClick.AddListener(() => { job.unread = false; open = job; Sound.Play("select", .5f); Refresh(); });
                var av = UI.Img(row.transform, avatars[j.avatar % avatars.Length], "circle"); av.rectTransform.At(new Vector2(1, .5f), new Vector2(-18, 0), new Vector2(84, 84), new Vector2(1, .5f));
                var ini = UI.Txt(av.transform, j.customer.Substring(0, 1), 40, Color.white, TextAlignmentOptions.Center, true); ini.rectTransform.Fill();
                var n = UI.Txt(row.transform, j.customer + $" · {j.city}", 28, Theme.TextDark, TextAlignmentOptions.Right, true); n.rectTransform.Place(new Vector2(0, .5f), new Vector2(1, 1), new Vector2(150, 0), new Vector2(-120, -12));
                var last = j.chat.Count > 0 ? j.chat[^1].text : "";
                if (last.Length > 34) last = last.Substring(0, 34).TrimEnd() + "…";
                var m = UI.Txt(row.transform, last, 22, Theme.Muted, TextAlignmentOptions.Right); m.rectTransform.Place(new Vector2(0, 0), new Vector2(1, .5f), new Vector2(30, 12), new Vector2(-120, 0)); m.textWrappingMode = TextWrappingModes.NoWrap;
                string tag = j.status switch { "offered" => "חדש", "accepted" => "בעבודה", _ => UI.Stars(j.stars) };
                var tg = UI.Txt(row.transform, tag, 22, j.status == "offered" ? Theme.TealDim : j.status == "accepted" ? Theme.Orange : Theme.Gold, TextAlignmentOptions.Left, true);
                tg.rectTransform.Place(new Vector2(0, .5f), new Vector2(.3f, 1), new Vector2(24, 0), new Vector2(0, -14));
                var line = UI.Img(row.transform, Theme.H("#E3E0DA"), null, "sep"); line.rectTransform.Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 0), new Vector2(-20, 2));
            }
            if (jobs.Count == 0) UI.Txt(content, "אין הודעות. מחר יגיעו לקוחות חדשים.", 28, Theme.Muted, TextAlignmentOptions.Center).Size(-1, 200);
            var foot = UI.Rect("foot", body).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 14), new Vector2(-20, 90));
            UI.HList(foot, 14, 0, TextAnchor.MiddleCenter).childForceExpandWidth = true;
            UI.Btn(foot, $"סיום יום {C.S.day}", () => App.I.EndDayAsk(), Theme.Orange, Theme.TextDark, 28, "clock", "round16").Flex();
        }

        void Chat(Job j)
        {
            head.text = j.customer;
            var content = UI.Scroll(body, out var sr, false, default, 12); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(0, 110), Vector2.zero);
            content.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(20, 20, 20, 20);
            foreach (var line in j.chat)
            {
                var wrap = UI.Rect("msg", content); var h = UI.HList(wrap, 0, 0, line.me ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight); h.childForceExpandWidth = false;
                var bub = UI.Img(wrap, line.me ? Theme.H("#D7F5C9") : Color.white, "round16", "bubble");
                var t = UI.Txt(bub.transform, line.text, 26, Theme.TextDark, TextAlignmentOptions.Right);
                t.rectTransform.Fill(16);
                float w = Mathf.Min(430, t.preferredWidth + 40);
                t.rectTransform.sizeDelta = new Vector2(w - 32, 0);
                float hgt = t.GetPreferredValues(line.text, w - 32, 0).y + 34;
                bub.Size(w, hgt); wrap.Size(-1, hgt);
            }
            if (j.status == "done" && !string.IsNullOrEmpty(j.result)) UI.Txt(content, $"{UI.Stars(j.stars)}  {UI.Money(j.paid)}\n{j.result}", 22, Theme.Muted, TextAlignmentOptions.Center).Size(-1, 120);
            var foot = UI.Rect("foot", body).Place(new Vector2(0, 0), new Vector2(1, 0), new Vector2(20, 14), new Vector2(-20, 96));
            UI.HList(foot, 14, 0, TextAnchor.MiddleCenter).childForceExpandWidth = true;
            if (j.status == "offered")
            {
                UI.Btn(foot, "קבל עבודה", () => { if (C.Accept(j)) { Sound.Play("coin"); App.I.OnAccepted(j); Refresh(); } }, Theme.Teal, Theme.TextDark, 28, "check", "round16").Flex();
                UI.Btn(foot, "דחה", () => { C.Decline(j); open = null; Refresh(); }, Theme.H("#E6E2DA"), Theme.TextDark, 26, "close", "round16").Flex();
            }
            else if (j.status == "accepted")
            {
                var d = C.Device(j.device);
                bool onBench = C.S.bench.Contains(j.device);
                UI.Btn(foot, onBench ? "כבר על השולחן" : "שים על השולחן", () => { App.I.PutOnBench(d); UIRoot.I.Close(this); }, Theme.Teal, Theme.TextDark, 26, "bench", "round16").Flex();
            }
        }
    }

    // ================================================================ lab upgrades
    public class UpgradesPanel : Panel
    {
        RectTransform grid; Career C => App.I.Career;
        public override void Build()
        {
            var c = Frame("שדרוגים למעבדה", new Vector2(1400, 860));
            grid = UI.Scroll(c, out var sr, true, new Vector2(400, 300), 20); ((RectTransform)sr.transform).Place(Vector2.zero, Vector2.one, new Vector2(30, 30), new Vector2(-30, -120));
        }
        public override void Refresh()
        {
            UI.Clear(grid);
            foreach (var u in Catalog.Upgrades)
            {
                var up = u; bool own = C.Has(u.id); bool locked = C.S.level < u.level && !C.Free;
                var card = UI.Img(grid, own ? Theme.H("#DFF3EE") : Theme.Card, "round32", "card");
                UI.VList(card.transform, 8, 20, TextAnchor.UpperCenter);
                var top = UI.Rect("top", card.transform); top.Size(-1, 70); UI.HList(top, 14, 0, TextAnchor.MiddleRight);
                var ic = UI.Img(top, Theme.Navy, "circle"); ic.Size(66, 66); UI.Icon(ic.transform, u.icon, Theme.Teal, 40).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(40, 40));
                UI.Txt(top, u.name, 28, Theme.TextDark, TextAlignmentOptions.Right, true).Flex();
                UI.Txt(card.transform, u.desc, 22, Theme.Muted, TextAlignmentOptions.TopRight).Size(-1, 70);
                string label = own ? "נרכש" : locked ? $"נפתח ברמה {u.level}" : $"קנה ב-{UI.Money(u.price)}";
                UI.Btn(card.transform, label, () => { if (!own && C.BuyUpgrade(up)) { Sound.Play("coin"); App.I.Lab.Apply(); App.I.Hud.BuildTools(); Refresh(); } }, own ? Theme.Green : locked ? Theme.H("#C9C5BC") : Theme.TextDark, own ? Theme.TextDark : Color.white, 26, locked ? "lock" : null, "round16").Size(-1, 66);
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
            var c = Frame("העבודה הוחזרה ללקוח", new Vector2(900, 640), Theme.Card);
            var l = UI.Rect("list", c).Place(Vector2.zero, Vector2.one, new Vector2(50, 40), new Vector2(-50, -120)); UI.VList(l, 14, 0, TextAnchor.UpperCenter);
            UI.Txt(l, j.customer, 32, Theme.TextDark, TextAlignmentOptions.Center, true).Size(-1, 46);
            var sr = UI.StarRow(l, o.stars, 76); sr.Size(-1, 90);
            Tween.Run(Tween.Anim(.8f, t => { if (sr) sr.localScale = Vector3.one * Mathf.LerpUnclamped(.4f, 1, Tween.Back(t)); }));
            UI.Txt(l, $"{UI.Money(o.pay)}   ·   +{o.xp} XP", 40, Theme.TealDim, TextAlignmentOptions.Center, true).Size(-1, 56);
            UI.Txt(l, string.Join("\n", o.notes), 26, Theme.TextDark, TextAlignmentOptions.Top).Size(-1, 150);
            UI.Btn(l, "המשך", () => UIRoot.I.Close(this), Theme.Teal, Theme.TextDark, 32).Size(-1, 80);
        }
    }

    public class InfoPanel : Panel
    {
        readonly string title, text, icon;
        public InfoPanel(string title, string text, string icon = "star") { this.title = title; this.text = text; this.icon = icon; }
        public override void Build()
        {
            var c = Frame(null, new Vector2(820, 560), Theme.Panel);
            var l = UI.Rect("list", c).Place(Vector2.zero, Vector2.one, new Vector2(50, 40), new Vector2(-50, -40)); UI.VList(l, 16, 0, TextAnchor.UpperCenter);
            var ring = UI.Img(l, Theme.Navy, "circle"); ring.Size(150, 150);
            UI.Img(ring.transform, Theme.Teal, "ring").rectTransform.Fill();
            UI.Icon(ring.transform, icon, Theme.Gold, 80).rectTransform.At(new Vector2(.5f, .5f), Vector2.zero, new Vector2(80, 80));
            UI.Txt(l, title, 52, Theme.Text, TextAlignmentOptions.Center, true).Size(-1, 70);
            UI.Txt(l, text, 28, Theme.Muted, TextAlignmentOptions.Top).Size(-1, 110);
            UI.Btn(l, "מעולה", () => UIRoot.I.Close(this), Theme.Teal, Theme.TextDark, 30).Size(-1, 76);
        }
    }

    /// Free build: choose which device to put on the bench.
    public class FreeDevicePanel : Panel
    {
        public override void Build()
        {
            var c = Frame("בחר מכשיר להרכבה", new Vector2(1200, 560));
            var row = UI.Rect("row", c).Place(Vector2.zero, Vector2.one, new Vector2(40, 40), new Vector2(-40, -120)); UI.HList(row, 20, 0, TextAnchor.MiddleCenter).childForceExpandHeight = true;
            foreach (var (id, name, icon, empty) in new[] { ("pc", "מארז ריק", "chip", true), ("pc", "מחשב מוכן", "monitor", false), ("laptop", "מחשב נייד", "monitor", false), ("pb5", "PlayBox 5", "box", false), ("galaxi", "טלפון", "phone", false) })
            {
                var b = UI.Btn(row, name, () => { UIRoot.I.Close(this); App.I.FreeDevice(id, empty); }, Theme.Card, Theme.TextDark, 28, icon, "round32");
                b.Size(200, 300);
                var h = b.GetComponent<HorizontalLayoutGroup>(); UnityEngine.Object.DestroyImmediate(h);
                UI.VList(b.transform, 20, 20, TextAnchor.MiddleCenter);
            }
        }
    }
}
