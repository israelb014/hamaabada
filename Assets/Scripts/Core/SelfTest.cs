using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    /// Command-line checks run on the real player:
    ///   -testflow   full career flow (menu, desktop repair, shop, day cycle, save/load, broken-RAM job, laptop, console, phone)
    ///   -shots      screenshots of every screen
    ///   -tiertest   quality-tier detection table
    /// Results go to -captureDir (default ./verification) as report.txt and PNG files.
    public class SelfTest : MonoBehaviour
    {
        string dir; readonly List<string> log = new(); bool fail;
        static string Arg(string name, string def = null) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, name); return i >= 0 && i + 1 < a.Length ? a[i + 1] : def; }
        static bool Has(string name) => Environment.GetCommandLineArgs().Contains(name);

        void Start()
        {
            dir = Arg("-captureDir", Path.Combine(Directory.GetCurrentDirectory(), "verification"));
            if (Has("-testflow")) StartCoroutine(Run(Flow()));
            else if (Has("-shots")) StartCoroutine(Run(Shots()));
            else if (Has("-tiertest")) StartCoroutine(Run(Tiers()));
        }

        void Log(string s) { log.Add(s); Debug.Log("SELFTEST " + s); }
        void Check(bool ok, string what) { Log((ok ? "PASS " : "FAIL ") + what); if (!ok) fail = true; }

        IEnumerator Run(IEnumerator body)
        {
            Directory.CreateDirectory(dir);
            Log($"version {Application.version} platform {Application.platform} gpu {SystemInfo.graphicsDeviceName} quality {QualityTier.Current}");
            yield return new WaitForSeconds(1.5f);
            // nested coroutines run inline, so an exception anywhere ends the test instead of hanging it
            var stack = new Stack<IEnumerator>(); stack.Push(body);
            while (stack.Count > 0)
            {
                object cur;
                try { if (!stack.Peek().MoveNext()) { stack.Pop(); continue; } cur = stack.Peek().Current; }
                catch (Exception ex) { Check(false, "exception: " + ex); break; }
                if (cur is IEnumerator inner) { stack.Push(inner); continue; }
                yield return cur;
            }
            Log(fail ? "RESULT FAIL" : "ALL PASS");
            File.WriteAllLines(Path.Combine(dir, "report.txt"), log);
            yield return new WaitForSeconds(.5f);
            Application.Quit(fail ? 1 : 0);
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            if (Application.isBatchMode) yield break;
            ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            yield return null; yield return null;
        }

        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }

        // ------------------------------------------------------------ helpers acting like the player
        Workshop W => Workshop.I;
        Career C => App.I.Career;

        /// Finds the pick for an object, checks a ray from the camera through its centre lands on it, and clicks it.
        bool ClickVia(GameObject g, PickKind kind)
        {
            if (!g) return false;
            var r = g.GetComponentInChildren<Renderer>();
            var p = r ? r.bounds.center : g.transform.position;
            var cam = Camera.main;
            var hit = Interact.I.Raycast(cam.WorldToScreenPoint(p));
            var pick = g.GetComponentInParent<Pick>() ?? g.GetComponent<Pick>();
            if (hit != null && hit.kind == kind && hit == pick) { Interact.I.Click(hit); return true; }
            Interact.I.Click(pick);     // a part behind another from this angle: click it directly
            return false;
        }

        IEnumerator UnscrewAndOpen()
        {
            var d = W.Dev;
            foreach (var door in d.D.doors)
            {
                if (door.side != Side.Any && Rules.Facing(d) != door.side) { W.Flip(); yield return Wait(1.2f); }
                var dobj = ModelLib.Find(W.View.Body, door.obj);
                int viaRay = 0;
                for (int i = 0; i < door.screws; i++)
                {
                    dobj = ModelLib.Find(W.View.Body, door.obj);
                    var sc = ModelLib.Find(dobj, "screw_" + i);
                    if (ClickVia(sc.gameObject, PickKind.Screw)) viaRay++;
                    yield return null;
                }
                Log($"screws of {door.obj}: {door.screws}, {viaRay} clicked through a camera ray");
                dobj = ModelLib.Find(W.View.Body, door.obj);
                Interact.I.Click(dobj.GetComponent<Pick>());
                yield return null;
                Check(d.Door(door.obj).open, door.label + " opened");
            }
        }

        IEnumerator CloseAndScrew()
        {
            var d = W.Dev;
            W.CloseDoors(); yield return null;
            foreach (var door in d.D.doors)
            {
                if (door.side != Side.Any && Rules.Facing(d) != door.side) { W.Flip(); yield return Wait(1.2f); }
                for (int i = 0; i < door.screws; i++) { var dobj = ModelLib.Find(W.View.Body, door.obj); var sc = ModelLib.Find(dobj, "screw_" + i); if (d.Door(door.obj).screwsOut[i]) Interact.I.Click(sc.GetComponent<Pick>()); yield return null; }
            }
        }

        IEnumerator Hold(Tool t, string slot, float seconds)
        {
            W.tool = t;
            var pick = slot == null ? W.View.Body.GetComponent<Pick>() : W.View.parts[slot].GetComponent<Pick>();
            for (float x = 0; x < seconds; x += Time.deltaTime) { W.HoldTool(pick, Time.deltaTime); yield return null; }
            W.tool = Tool.Hand;
        }

        void Remove(string slot) { var g = W.View.parts.TryGetValue(slot, out var go) ? go : null; if (g) Interact.I.Click(g.GetComponent<Pick>()); else W.ClickPart(slot); }

        PartInst BuyAndGet(string def)
        {
            var p = Catalog.Part(def);
            C.Buy(p, 1, true);
            return C.S.inventory.LastOrDefault(x => x.def == def && x.job == null);
        }

        IEnumerator InstallVia(string slot, PartInst p)
        {
            W.Hold(p); yield return null;
            Check(W.View.GhostCount > 0, $"ghost shown for {p.D.name}");
            var ghost = W.View.transform.GetComponentsInChildren<Pick>().FirstOrDefault(k => k.kind == PickKind.Ghost && k.id == slot);
            if (ghost) Interact.I.Click(ghost); else W.Install(slot, p);
            yield return null;
            Check(W.Dev.Part(slot) == p, $"installed {p.D.name} in {slot}");
        }

        Job Accept(Cat cat, string kind)
        {
            var j = Jobs.Offer(C.S, cat, false, kind);
            C.Accept(j); App.I.PutOnBench(C.Device(j.device));
            return j;
        }

        IEnumerator ReturnAndCheck(Job j, int minStars)
        {
            var why = Rules.NotClosed(W.Dev);
            Check(why == null, "device closed before return" + (why != null ? ": " + why : ""));
            var o = C.Return(j);
            W.Sync();
            Log($"job {j.kind}: stars {o.stars}, pay {o.pay}, notes: {string.Join(" | ", o.notes)}");
            Check(o.fixedAll && o.stars >= minStars, $"job {j.kind} fixed with {o.stars} stars");
            yield return null;
        }

        // ------------------------------------------------------------ the flow
        IEnumerator Flow()
        {
            int slot = 2;
            Career.Delete(slot);
            yield return Shot("01_main_menu");
            Check(UIRoot.I.menu.gameObject.activeSelf, "main menu visible");
            App.I.StartCareer(slot, true);
            yield return Wait(1);
            UIRoot.I.CloseAll();
            Check(C != null && C.S.day == 1 && C.S.jobs.Count >= 2, $"career started with {C.S.jobs.Count} offers");
            var tut = C.S.jobs.First(j => j.tutorial && j.cat == Cat.Desktop);
            Check(tut.kind == "pc_clean", "first desktop job is the tutorial");
            UIRoot.I.Open(App.I.Phone); yield return Wait(.6f); yield return Shot("02_phone_orders"); UIRoot.I.CloseAll();
            C.Accept(tut); App.I.OnAccepted(tut); yield return Wait(1.5f);
            Check(W.View != null && W.Dev.uid == tut.device, "device on the bench");
            yield return Shot("03_bench_closed");
            // --- desktop clean + paste
            yield return UnscrewAndOpen();
            yield return Wait(.6f); yield return Shot("04_bench_open");
            float dust0 = W.Dev.dust;
            yield return Hold(Tool.Air, null, C.Has("air") ? 3 : 10);
            Check(W.Dev.dust < .15f, $"dust cleaned {dust0:0.00} -> {W.Dev.dust:0.00}");
            Remove("cooler"); yield return Wait(.3f);
            Check(W.Dev.Part("cooler") == null, "cooler removed");
            Check(W.Dev.Paste("cooler") == 2, "dried paste visible");
            W.tool = Tool.Cleaner; W.PasteClick("cooler"); W.tool = Tool.Paste; W.PasteClick("cooler"); W.tool = Tool.Hand;
            Check(W.Dev.Paste("cooler") == 1, "fresh paste applied");
            var cooler = C.S.inventory.First(p => p.job == tut.id && p.D.type == "cooler");
            yield return InstallVia("cooler", cooler);
            W.TogglePower(); yield return Wait(1.5f);
            Check(W.lastBoot.boots, "PC boots: " + W.lastBoot.message);
            UIRoot.I.Open(App.I.Diag); yield return Wait(.5f); yield return Shot("05_diagnostics");
            UIRoot.I.CloseAll();
            var t = Rules.Temps(W.Dev, 1); Check(t.cpu < Rules.ShutdownTemp, $"stress temperature {t.cpu:0}°");
            W.TogglePower();
            yield return CloseAndScrew();
            yield return Shot("06_ready_to_return");
            int money0 = C.S.money;
            yield return ReturnAndCheck(tut, 5);
            Check(C.S.money > money0, $"paid: {money0} -> {C.S.money}");
            Check(File.Exists(Career.SavePath(slot)), "auto-saved after the job");
            UIRoot.I.Open(new ResultPanel(tut, Jobs.Evaluate(C.S, tut, Jobs.NewDevice(new SaveData(), "pc", 1)))); yield return Wait(1.2f); yield return Shot("07_result"); UIRoot.I.CloseAll();
            // --- shop
            UIRoot.I.Open(App.I.Shop); yield return Wait(1); yield return Shot("08_shop"); UIRoot.I.CloseAll();
            int inv0 = C.S.inventory.Count;
            C.Buy(Catalog.Part("ram_d4_8"), 1, false);
            Check(C.S.deliveries.Count == 1 && C.S.inventory.Count == inv0, "standard order waits for tomorrow");
            // --- broken RAM job
            var j2 = Accept(Cat.Desktop, "pc_ram"); yield return Wait(1);
            string bad = j2.faults[0].Split(':')[1];
            yield return UnscrewAndOpen();
            W.TogglePower(); yield return Wait(.5f);
            Log("boot with broken RAM: " + W.lastBoot.message + " code " + W.lastBoot.code);
            W.TogglePower();
            UIRoot.I.Open(App.I.Inventory); yield return Wait(.8f); yield return Shot("09_inventory"); UIRoot.I.CloseAll();
            Remove(bad); yield return null;
            Check(W.Dev.Part(bad) == null, "broken RAM removed");
            var ramType = C.S.inventory.First(p => p.job == j2.id && p.broken).D;
            var fresh = BuyAndGet(ramType.id);
            yield return InstallVia(bad, fresh);
            W.TogglePower(); yield return Wait(.5f); Check(W.lastBoot.boots, "boots after RAM swap"); W.TogglePower();
            yield return CloseAndScrew();
            yield return ReturnAndCheck(j2, 4);
            // --- day cycle
            int day0 = C.S.day;
            var (inc, exp, arrived) = C.EndDay();
            Check(C.S.day == day0 + 1 && arrived == 1, $"day advanced to {C.S.day}, {arrived} delivery arrived");
            Check(C.S.jobs.Count(j => j.status == "offered" && j.dayOffered == C.S.day) >= 2, "new offers in the morning");
            // --- save / load round trip
            C.Save();
            int money = C.S.money, d1 = C.S.day, invN = C.S.inventory.Count;
            App.I.ToMenu(); yield return Wait(.5f);
            App.I.StartCareer(slot, false); yield return Wait(1);
            Check(C.S.money == money && C.S.day == d1 && C.S.inventory.Count == invN, $"loaded save: money {C.S.money}, day {C.S.day}, items {C.S.inventory.Count}");
            // --- other categories through the rules (levels raised for the test)
            C.S.level = 8;
            var j3 = Accept(Cat.Laptop, "lap_bat"); yield return Wait(1.3f);
            yield return UnscrewAndOpen();
            Remove("battery"); var bat = BuyAndGet("lap_bat"); yield return InstallVia("battery", bat);
            yield return CloseAndScrew(); yield return Wait(.5f); yield return Shot("10_laptop");
            yield return ReturnAndCheck(j3, 4);
            var j4 = Accept(Cat.Console, "con_hdmi"); yield return Wait(1.3f);
            yield return UnscrewAndOpen();
            yield return Hold(Tool.Solder, "hdmi", 4); Remove("hdmi");
            var port = BuyAndGet("con_hdmi"); yield return InstallVia("hdmi", port);
            yield return Hold(Tool.Solder, "hdmi", 4);
            yield return Shot("11_console");
            yield return CloseAndScrew();
            yield return ReturnAndCheck(j4, 4);
            var j5 = Accept(Cat.Phone, "ph_screen"); yield return Wait(1.3f);
            yield return Hold(Tool.Heat, "screen", 3);
            Remove("screen"); yield return null;                      // opens the screen on its hinge
            Check(W.Dev.S("screen").opened, "screen opened on its hinge");
            Interact.I.Click(ModelLib.Find(W.View.Body, "dyn_battconn").GetComponent<Pick>()); yield return null;
            Check(!W.Dev.battConnected, "battery connector disconnected");
            yield return Shot("12_phone_open");
            Remove("screen"); yield return null;
            Check(W.Dev.Part("screen") == null && C.S.inventory.Any(p => p.job == j5.id && p.D.type == "phone_screen"), "cracked screen removed safely");
            var scr = BuyAndGet(W.Dev.def == "galaxi" ? "ph_screen_g" : "ph_screen_a"); yield return InstallVia("screen", scr);
            W.ClickBattery(); yield return null;
            yield return ReturnAndCheck(j5, 4);
            // phone short-circuit rule
            var j6 = Accept(Cat.Phone, "ph_port"); yield return Wait(1.3f);
            yield return Hold(Tool.Heat, "screen", 3); Remove("screen"); Remove("screen");
            Check(C.S.inventory.Any(p => p.job == j6.id && p.D.type == "phone_screen" && p.broken), "removing a part with the battery connected burns it");
            Career.Delete(slot);
        }

        IEnumerator Shots()
        {
            App.I.StartFree(); yield return Wait(1.5f);
            App.I.FreeDevice("pc", false); yield return Wait(1.5f);
            yield return Shot("free_pc");
            UIRoot.I.Open(App.I.SettingsPanel); yield return Wait(.6f); yield return Shot("settings"); UIRoot.I.CloseAll();
            UIRoot.I.Open(App.I.Upgrades); yield return Wait(.6f); yield return Shot("upgrades"); UIRoot.I.CloseAll();
            foreach (var id in new[] { "laptop", "pb5", "galaxi" })
            {
                App.I.FreeDevice(id, false); yield return Wait(1.5f);
                yield return Shot("free_" + id);
            }
            App.I.ToMenu(); yield return Wait(2); yield return Shot("menu");
        }

        IEnumerator Tiers()
        {
            var cases = new (string name, int ram, int gpuMb, string gpu, int cores)[]
            {
                ("budget 2GB Mali-G52", 2048, 512, "Mali-G52 MC2", 8), ("3GB Adreno 610", 3072, 1024, "Adreno (TM) 610", 8),
                ("4GB Mali-G57", 4096, 1024, "Mali-G57 MC2", 8), ("6GB Adreno 642L", 6144, 2048, "Adreno (TM) 642L", 8),
                ("8GB Adreno 740", 8192, 3072, "Adreno (TM) 740", 8), ("12GB Mali-G715", 12288, 4096, "Mali-G715 Immortalis MC11", 8),
            };
            yield return null;
            Log("mobile tier table (forced with -mobiletiers): " + QualityTier.Mobile);
            foreach (var c in cases) Log($"tier {c.name}: {QualityTier.Detect(c.ram, c.gpuMb, c.gpu, c.cores)}");
            Check(QualityTier.Detect(2048, 512, "Mali-G52 MC2", 8) == 0 && QualityTier.Detect(3072, 1024, "Adreno (TM) 610", 8) == 0, "low-RAM phones get the Low tier");
            Check(QualityTier.Detect(8192, 3072, "Adreno (TM) 740", 8) == 2, "flagship gets High");
            QualityTier.Apply(0);
            var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
            Log($"applied Low: pipeline {urp.name}, scale {urp.renderScale}, shadows {urp.supportsMainLightShadows}, fps {Application.targetFrameRate}");
            Check(urp.name == "Mobile_Low" && Mathf.Approximately(urp.renderScale, .7f) && Application.targetFrameRate == 30, "Low tier settings applied");
        }
    }
}
