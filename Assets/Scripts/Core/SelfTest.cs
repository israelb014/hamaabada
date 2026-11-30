using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;

namespace Hamaabada
{
    /// Command-line checks run on the real player. Results go to -captureDir as report.txt and PNG files.
    ///   -audit      every screen and flow, with a screenshot and a layout lint at each stop
    ///   -bot N      plays the career for N minutes by following the build assistant (-botfast skips animations)
    ///   -flicker N  frame-to-frame flicker on the menu and at the bench for N seconds each
    ///   -perf       frame rate at the bench in every quality tier
    ///   -strings    renders every text of the game for a glyph and RTL check
    ///   -tiertest   quality-tier detection table
    public class SelfTest : MonoBehaviour
    {
        string dir; readonly List<string> log = new(); bool fail;
        readonly List<string> errors = new();
        int shots, lintIssues, guesses, stuck;
        static string Arg(string name, string def = null) => Probe.Arg(name, def);
        static bool Has(string name) => Probe.Has(name);

        void Start()
        {
            dir = Arg("-captureDir", Application.isMobilePlatform ? Path.Combine(Application.persistentDataPath, "verification") : Path.Combine(Directory.GetCurrentDirectory(), "verification"));
            Application.logMessageReceived += (msg, stack, type) =>
            {
                if (type is LogType.Exception or LogType.Error or LogType.Assert) errors.Add(type + ": " + msg + (type == LogType.Exception ? " @ " + stack.Split('\n').FirstOrDefault() : ""));
                else if (type == LogType.Warning && (msg.Contains("was not found in the") || msg.Contains("Unicode value"))) errors.Add("GLYPH: " + msg);
            };
            if (Has("-kinds")) StartCoroutine(Run(KindsRun()));
            else if (Has("-audit")) StartCoroutine(Run(Audit()));
            else if (Has("-bot")) StartCoroutine(Run(BotRun()));
            else if (Has("-flicker")) StartCoroutine(Run(FlickerTest()));
            else if (Has("-perf")) StartCoroutine(Run(Perf()));
            else if (Has("-strings")) StartCoroutine(Run(Strings()));
            else if (Has("-tiertest")) StartCoroutine(Run(Tiers()));
        }

        void Log(string s) { log.Add(s); Debug.Log("SELFTEST " + s); }
        void Check(bool ok, string what) { Log((ok ? "PASS " : "FAIL ") + what); if (!ok) fail = true; }

        IEnumerator Run(IEnumerator body)
        {
            Directory.CreateDirectory(dir);
            if (Application.isMobilePlatform) { try { File.Delete(Path.Combine(Application.persistentDataPath, "args.txt")); } catch { } }   // one run per pushed file
            Log($"version {Application.version} platform {Application.platform} gpu {SystemInfo.graphicsDeviceName} quality {QualityTier.Current} screen {Screen.width}x{Screen.height} phoneui {UI.Phone} boot {App.BootSeconds:0.00}s");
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
            foreach (var e in errors.Distinct().Take(60)) Log("LOGERROR " + e);
            Check(errors.Count == 0, $"no errors or exceptions in the log ({errors.Count})");
            if (Sound.missing.Count > 0) Log("MISSING SOUNDS " + string.Join(",", Sound.missing));
            Log($"SUMMARY shots {shots} lint {lintIssues} guesses {guesses} stuck {stuck} errors {errors.Count}");
            Log(fail ? "RESULT FAIL" : "ALL PASS");
            File.WriteAllLines(Path.Combine(dir, "report.txt"), log);
            yield return new WaitForSeconds(.5f);
            Application.Quit(fail ? 1 : 0);
        }

        IEnumerator Shot(string name, bool lint = true)
        {
            yield return null;
            if (lint)
            {
                var issues = UIRoot.I.Lint(name);
                foreach (var i in issues) Log("LINT " + i);
                lintIssues += issues.Count;
            }
            yield return new WaitForEndOfFrame();
            if (Application.isBatchMode) yield break;
            if (Application.isMobilePlatform)
            {
                // on phones CaptureScreenshot only takes a name under the app's data folder; write the PNG ourselves
                var tex = ScreenCapture.CaptureScreenshotAsTexture();
                File.WriteAllBytes(Path.Combine(dir, name + ".png"), tex.EncodeToPNG()); Destroy(tex);
            }
            else ScreenCapture.CaptureScreenshot(Path.Combine(dir, name + ".png"));
            shots++;
            yield return null; yield return null;
        }

        IEnumerator Wait(float s) { yield return new WaitForSeconds(s); }
        IEnumerator Idle() { float t = 0; while (W.Busy && t < 6) { t += Time.deltaTime; yield return null; } yield return null; }

        // ------------------------------------------------------------ the bot: plays by following the build assistant
        Workshop W => Workshop.I;
        Career C => App.I.Career;
        public int steps; readonly Dictionary<string, int> stepCount = new();

        AStep Next()
        {
            if (!W.View) return null;
            var job = W.JobNow;
            return job != null ? Assistant.ForJob(C.S, job, W.Dev, W.lastBoot, W.poweredOnce, W.View.Powered) : C.Free ? Assistant.ForFree(W.Dev, W.View.Powered, App.I.LastBench) : null;
        }

        bool ClickTarget(AStep a)
        {
            var g = W.View.Target(a);
            if (!g) return false;
            var pick = g.GetComponent<Pick>() ?? g.GetComponentInParent<Pick>();
            if (!pick) return false;
            Interact.I.Click(pick);
            return true;
        }

        /// The part the bot takes for a slot: the customer's own working part first, then stock that satisfies the job.
        PartInst Choose(SlotDef s, Job j, bool buy)
        {
            var d = W.Dev;
            int needPerf = 0, needPsu = 0, needGb = 0; bool rgb = false;
            if (j != null)
                foreach (var f in j.faults)
                {
                    var p = f.Split(':');
                    if (p[0] == s.type && p[0] is "gpu" or "cpu" && p.Length > 1) needPerf = int.Parse(p[1]);
                    if (p[0] == "psu" && s.type == "psu") needPsu = Rules.Watts(d);
                    if (p[0] == "ram" && s.type is "ram" or "laptop_ram") needGb = Mathf.Max(8, (int.Parse(p[1]) - Rules.RamGb(d) + 1) / Mathf.Max(1, d.D.slots.Count(x => x.type == s.type && d.Part(x.id) == null)));
                    if (p[0] == "storage" && Rules.IsStorage(s.type)) needGb = int.Parse(p[1]) - Rules.StorageGb(d);
                    if (p[0] == "rgb" && s.type == "fan") rgb = true;
                    if (p[0] == "bench")
                    {
                        // a build to a benchmark target: a processor for about a third of the score, the graphics card for the rest
                        int target = int.Parse(p[1]);
                        if (s.type == "cpu") needPerf = Mathf.Max(needPerf, target / 200);
                        if (s.type == "gpu") needPerf = Mathf.Max(needPerf, Mathf.CeilToInt((target * 1.02f - (d.Part("cpu")?.D.perf ?? 50) * 55 - Mathf.Max(16, Rules.RamGb(d)) * 18 - 500) / 115f));
                        if (s.type == "ram") needGb = Mathf.Max(needGb, 8);
                    }
                }
            if (s.type == "psu") needPsu = Mathf.Max(needPsu, Rules.Watts(d) - (d.Part("psu")?.D.watts ?? 0));
            // replacing a broken part: the same socket, memory type and at least the same size, as a technician would
            var old = C.S.inventory.FirstOrDefault(p => p.job == d.owner && p.broken && p.D.type == s.type)?.D;
            bool Like(PartDef p) => old == null || ((old.socket == null || p.socket == old.socket || p.socket == "ANY") && (old.ramType == null || p.ramType == old.ramType) && p.gb >= old.gb && p.psu >= old.psu && p.perf >= old.perf * .8f);
            int needCool = 0;
            if (j != null && s.type == "cooler") foreach (var f in j.faults) if (f.StartsWith("temp:")) needCool = Rules.CoolNeeded(d, int.Parse(f.Substring(5)));
            bool Ok(PartDef p) => p.cool >= needCool && Like(p) && Rules.Compatible(d, s, p, out _) && p.perf >= needPerf && (p.type != "psu" || p.psu >= needPsu) && p.gb >= needGb && (!rgb || p.rgb)
                && (p.type != "cooler" || p.cool >= (d.Part("cpu")?.D.watts ?? 0) * .85f);
            if (C.Free)
            {
                var def = Catalog.Parts.Where(p => p.model != null && Ok(p)).OrderBy(p => p.price).FirstOrDefault();
                return def == null ? null : new PartInst { uid = "p" + (C.S.nextId++), def = def.id };
            }
            var own = C.S.inventory.Where(p => !p.broken && (p.job == null || p.job == d.owner) && Ok(p.D)).OrderBy(p => p.job != null ? 0 : 1).ThenBy(p => p.D.price).FirstOrDefault();
            if (own != null || !buy) return own;
            var pick = Catalog.Parts.Where(p => p.model != null && !C.Locked(p) && Ok(p)).OrderBy(p => p.price).FirstOrDefault();
            if (pick == null) { Log($"BOT no part in the shop for {s.id} (perf {needPerf} psu {needPsu} gb {needGb})"); return null; }
            if (C.S.money < C.Price(pick) + C.ExpressFee(C.Price(pick))) { Log($"BOT cannot afford {pick.name} ({C.S.money})"); return null; }
            C.Buy(pick, 1, true);
            return C.S.inventory.LastOrDefault(p => p.def == pick.id && p.job == null);
        }

        /// Performs one assistant step the way a player would. Returns false when it cannot.
        IEnumerator Do(AStep a, Action<bool> result)
        {
            bool ok = true;
            var job = W.JobNow;
            switch (a.kind)
            {
                case StepKind.Flip: W.Flip(); { float t = 0; while (W.View.Flipping && t < 4) { t += Time.deltaTime; yield return null; } } break;
                case StepKind.DoorScrew: case StepKind.Screw: case StepKind.CoverScrew: case StepKind.DoorOpen: case StepKind.DoorClose: case StepKind.Latch: case StepKind.Cover: case StepKind.Cable: case StepKind.Remove:
                    ok = ClickTarget(a); break;
                case StepKind.Install: case StepKind.Shop:
                {
                    var s = W.Dev.D.Slot(a.slot);
                    var p = Choose(s, job, true);
                    if (p == null) { ok = false; break; }
                    W.Hold(p); yield return null;
                    var ghost = W.View.Ghost(a.slot);
                    if (ghost && ghost.GetComponent<Pick>().sub == null) Interact.I.Click(ghost.GetComponent<Pick>());
                    else { Log($"BOT no valid ghost for {a.slot}: {(ghost ? ghost.GetComponent<Pick>().sub : W.View.FirstRefusal)}"); W.Hold(null); ok = false; }
                    break;
                }
                case StepKind.PasteClean: W.tool = Tool.Cleaner; W.PasteClick(a.slot); W.tool = Tool.Hand; break;
                case StepKind.PasteApply:
                    if (!C.Free && C.S.pasteUses <= 0) C.Buy(Catalog.Part("paste"), 1, true);
                    W.tool = Tool.Paste; W.PasteClick(a.slot); W.tool = Tool.Hand; break;
                case StepKind.HoldTool:
                {
                    W.tool = a.tool;
                    var g = W.View.Target(a); var pick = g ? g.GetComponent<Pick>() ?? g.GetComponentInParent<Pick>() : W.View.Body.GetComponent<Pick>();
                    string key = Key(a); float t = 0;
                    while (t < 14) { W.HoldTool(pick, W.Fast ? .25f : Time.deltaTime, g ? g.transform.position : W.View.Center); t += Time.deltaTime; yield return null; var n = Next(); if (n == null || Key(n) != key) break; pick = W.View.Target(a)?.GetComponentInParent<Pick>() ?? pick; if (!pick) break; }
                    W.tool = Tool.Hand; break;
                }
                case StepKind.Power: case StepKind.PowerOff: W.TogglePower(); yield return Wait(W.Fast ? .05f : .4f); break;
                case StepKind.Diag:
                {
                    UIRoot.I.Open(App.I.Diag); yield return null;
                    ok = App.I.Diag.Launch(a.app);
                    if (a.app == "oc") { int want = 10; foreach (var f in W.JobNow?.faults ?? new List<string>()) if (f.StartsWith("oc:")) want = int.Parse(f.Substring(3)); if (W.Dev.ocCpu < want) W.Dev.ocCpu = want; else ok = false; }
                    float t = 0; while (App.I.Diag.Running && t < 20) { t += Time.deltaTime; if (W.Fast) Time.timeScale = 8; yield return null; }
                    Time.timeScale = 1;
                    UIRoot.I.CloseAll(); yield return null;
                    break;
                }
                case StepKind.Measure:
                {
                    var g = W.View.Target(a); var pick = g ? g.GetComponentInParent<Pick>() : null;
                    if (a.tool == Tool.Meter && pick) { W.tool = Tool.Meter; W.Measure(pick); W.tool = Tool.Hand; }
                    else if (a.tool == Tool.Scope && pick) { W.tool = Tool.Scope; W.Scope(pick); W.tool = Tool.Hand; }
                    else if (a.tool == Tool.Thermal) { W.tool = Tool.Thermal; if (!W.View.Powered) W.TogglePower(); yield return Wait(.3f); App.I.Hud.Tick(); W.tool = Tool.Hand; }
                    else ok = false;
                    break;
                }
                case StepKind.Info:
                {
                    // nothing to click: the player would reason it out (or guess). The bot buys the tool that helps, else guesses.
                    var hidden = job?.faults.FirstOrDefault(f => !Rules.FaultFixed(W.Dev, f) && !job.seen.Contains(f) && !job.seen.Contains(f.Split(':').Last()));
                    if (hidden == null) { ok = false; break; }
                    string want = !W.lastBoot?.powers ?? false ? "meter" : "post";
                    var up = Catalog.Upgrades.FirstOrDefault(u => u.id == want);
                    if (up != null && !C.Has(want) && C.S.level >= up.level && C.S.money >= up.price + 300) { C.BuyUpgrade(up); App.I.Hud.BuildTools(); break; }
                    if (C.Has("post") && W.lastBoot != null && Jobs.PostSlot.TryGetValue(W.lastBoot.code, out var ps) && !job.seen.Contains(ps)) { W.See(ps); break; }
                    guesses++; W.See(hidden.StartsWith("broken") ? hidden.Split(':')[1] : hidden);
                    break;
                }
                case StepKind.Return: ok = false; break;
                default: ok = false; break;
            }
            yield return Idle();
            result(ok);
        }

        static string Key(AStep a) => a.kind + "|" + a.slot + "|" + a.id + "|" + a.index + "|" + a.app;

        /// Works the device on the bench until the assistant says it is ready (or the bot gives up).
        readonly Queue<string> trace = new();
        IEnumerator WorkDevice(Action<bool> done, int maxSteps = 600)
        {
            trace.Clear();
            string last = null; int same = 0;
            for (int i = 0; i < maxSteps; i++)
            {
                var a = Next();
                if (a == null) { done(false); yield break; }
                if (a.kind == StepKind.Return) { done(true); yield break; }
                string key = Key(a);
                trace.Enqueue(key); if (trace.Count > 14) trace.Dequeue();
                same = key == last ? same + 1 : 0; last = key;
                if (same > 6) { stuck++; Log($"BOT STUCK on {key}: {a.text} (job {W.JobNow?.kind}, device {W.Dev.def}) last toast: {UIRoot.I.LastToast}"); done(false); yield break; }
                bool ok = false;
                UIRoot.I.LastToast = null;
                yield return Do(a, r => ok = r);
                if (verbose) Log($"STEP {key} ok {ok} toast {UIRoot.I.LastToast}");
                steps++; stepCount[a.kind.ToString()] = stepCount.TryGetValue(a.kind.ToString(), out var n) ? n + 1 : 1;
                if (!ok && a.kind != StepKind.Info) { same += 2; }
            }
            stuck++; Log($"BOT gave up after {maxSteps} steps (job {W.JobNow?.kind}); last steps: {string.Join(" > ", trace)}"); done(false);
        }

        IEnumerator DoJob(Job j, Action<Jobs.Outcome> done)
        {
            if (j.status == "offered") { if (!C.Accept(j)) { done(null); yield break; } App.I.OnAccepted(j); }
            UIRoot.I.CloseAll();
            if (!C.S.bench.Contains(j.device)) App.I.PutOnBench(C.Device(j.device));
            else W.FocusBench(Array.IndexOf(C.S.bench, j.device), true);
            yield return Wait(W.Fast ? .05f : .3f);
            bool ready = false; float t0 = Time.realtimeSinceStartup; int s0 = steps;
            yield return WorkDevice(r => ready = r);
            if (W.View && W.View.Powered) W.TogglePower();
            var why = W.Dev != null ? Rules.NotClosed(W.Dev) : "no device";
            if (!ready || why != null) Log($"BOT job {j.kind} not ready: {why} faults {string.Join(",", j.faults)}");
            var o = C.Return(j);
            W.Sync(); W.FocusBench(W.bench, true); App.I.Hud.Refresh();
            Log($"JOB {j.kind} cat {j.cat} day {C.S.day} lvl {C.S.level} stars {o.stars} pay {o.pay} steps {steps - s0} sec {Time.realtimeSinceStartup - t0:0.0} money {C.S.money} fixed {o.fixedAll} notes {string.Join(" | ", o.notes)}");
            done(o);
        }

        IEnumerator BotRun()
        {
            float minutes = float.Parse(Arg("-bot", "30"), System.Globalization.CultureInfo.InvariantCulture);
            W.Fast = Has("-botfast");
            int slot = 2; Career.Delete(slot);
            App.I.StartCareer(slot, true); yield return Wait(1); UIRoot.I.CloseAll();
            float t0 = Time.realtimeSinceStartup; int jobs = 0, good = 0, days = 0;
            var perKind = new Dictionary<string, (int n, int stars)>();
            while (Time.realtimeSinceStartup - t0 < minutes * 60)
            {
                var j = C.S.jobs.FirstOrDefault(x => x.status == "accepted") ?? C.S.jobs.Where(x => x.status == "offered").OrderByDescending(x => x.tutorial).ThenBy(x => x.pay > C.S.money * 3 ? 1 : 0).FirstOrDefault();
                if (j == null)
                {
                    var (inc, exp, arrived) = C.EndDay(); days++; W.Sync(); UIRoot.I.CloseAll();
                    Log($"DAY {C.S.day} money {C.S.money} level {C.S.level} xp {C.S.xp} income {inc} expense {exp} jobs {jobs}");
                    // spend on the cheapest useful upgrade now and then, keeping enough cash for the parts of the next jobs, like a careful player would
                    var up = Catalog.Upgrades.Where(u => !C.Has(u.id) && u.level <= C.S.level && u.price <= C.S.money - 2500).OrderBy(u => u.price).FirstOrDefault();
                    if (up != null) { C.BuyUpgrade(up); App.I.Lab.Apply(); App.I.Hud.BuildTools(); Log("BOT bought " + up.id); }
                    yield return Wait(.1f); continue;
                }
                // keep shelf space: sell used leftovers when the stock is nearly full, as a player would
                while (C.StockCount > C.Capacity - 4) { var old = C.S.inventory.Where(p => p.job == null).OrderBy(p => p.used ? 0 : 1).ThenBy(p => p.D.price).First(); C.Sell(old); }
                Jobs.Outcome o = null;
                yield return DoJob(j, r => o = r);
                UIRoot.I.CloseAll();
                if (o == null) { j.status = "declined"; continue; }
                jobs++; if (o.stars >= 4) good++;
                var pk = perKind.TryGetValue(j.kind, out var v) ? v : (0, 0); perKind[j.kind] = (pk.Item1 + 1, pk.Item2 + o.stars);
                if (jobs % 10 == 0) yield return Shot($"bot_{jobs:000}", false);
            }
            float min = (Time.realtimeSinceStartup - t0) / 60f;
            Log($"BOT played {min:0.0} minutes: {jobs} jobs, {good} with 4+ stars, {days} days, level {C.S.level}, money {C.S.money}, steps {steps}, guesses {guesses}, stuck {stuck}");
            Log("BOT steps by kind: " + string.Join(", ", stepCount.OrderByDescending(k => k.Value).Select(k => k.Key + " " + k.Value)));
            Log("BOT kinds: " + string.Join(", ", perKind.OrderBy(k => k.Key).Select(k => $"{k.Key} x{k.Value.n} avg {k.Value.stars / (float)k.Value.n:0.0}")));
            Check(jobs > 0 && stuck == 0, $"bot never got stuck ({stuck})");
            Check(good >= jobs * .9f, $"bot finished {good}/{jobs} jobs with 4+ stars");
            Career.Delete(slot);
        }

        /// Runs the listed job kinds a few times each (-kinds a,b,c -times N), for chasing one failing flow.
        IEnumerator KindsRun()
        {
            int slot = 2; Career.Delete(slot);
            App.I.StartCareer(slot, true); yield return Wait(.5f); UIRoot.I.CloseAll();
            C.S.level = Career.MaxLevel; C.S.money = 200000;
            foreach (var u in Catalog.Upgrades) if (!C.S.upgrades.Contains(u.id)) C.S.upgrades.Add(u.id);
            W.Fast = !Has("-slow"); verbose = true;
            int times = int.Parse(Arg("-times", "3"));
            foreach (var id in Arg("-kinds").Split(','))
                for (int i = 0; i < times; i++)
                {
                    var k = Jobs.Kinds.First(x => x.id == id);
                    var j = Jobs.Offer(C.S, k.cat, false, k.id);
                    Jobs.Outcome o = null; yield return DoJob(j, r => o = r); UIRoot.I.CloseAll();
                    Check(o != null && o.fixedAll && o.stars >= 4, $"kind {id} run {i}: {o?.stars} stars {(o == null ? "" : string.Join(" | ", o.notes))}");
                }
            Career.Delete(slot);
        }
        bool verbose;

        // ------------------------------------------------------------ audit: every screen and flow
        IEnumerator Audit()
        {
            int slot = 2; Career.Delete(slot);
            bool quick = Has("-quick");
            yield return Wait(1.5f);
            yield return Shot("01_main_menu");
            Check(UIRoot.I.menu.gameObject.activeSelf, "main menu visible");
            Check(App.BootSeconds < 10, $"launch to main menu in {App.BootSeconds:0.0}s");
            UIRoot.I.Open(App.I.SettingsPanel); yield return Wait(.5f); yield return Shot("02_settings"); UIRoot.I.CloseAll();
            UIRoot.I.Open(new SlotsPanel()); yield return Wait(.5f); yield return Shot("03_slots"); UIRoot.I.CloseAll();
            UIRoot.I.Back(); yield return Wait(.5f); yield return Shot("04_quit_dialog"); UIRoot.I.CloseAll();
            // ---- career start
            App.I.StartCareer(slot, true); yield return Wait(.8f);
            yield return Shot("05_welcome"); UIRoot.I.CloseAll(); yield return Wait(.4f);
            yield return Shot("06_bench_empty");
            Check(C != null && C.S.day == 1 && C.S.jobs.Count >= 2, $"career started with {C.S.jobs.Count} offers");
            UIRoot.I.Open(App.I.Phone); yield return Wait(.5f); yield return Shot("07_orders");
            var tut = C.S.jobs.First(j => j.tutorial && j.cat == Cat.Desktop);
            App.I.Phone.OpenJob(tut); yield return Wait(.4f); yield return Shot("08_order_chat"); UIRoot.I.CloseAll();
            C.Accept(tut); App.I.OnAccepted(tut); yield return Wait(1.2f); UIRoot.I.CloseAll(); yield return Wait(.5f);
            Check(W.View != null && W.Dev.uid == tut.device, "device on the bench");
            yield return Shot("09_pc_closed");
            // ---- the tutorial job step by step, with a picture at each kind of step
            var seenKinds = new HashSet<string>();
            string lastKey = null; int same = 0;
            for (int i = 0; i < 400; i++)
            {
                var a = Next(); if (a == null || a.kind == StepKind.Return) break;
                string key = Key(a); same = key == lastKey ? same + 1 : 0; lastKey = key;
                if (same > 6) { Check(false, "audit stuck on " + key + ": " + a.text); break; }
                if (seenKinds.Add(a.kind.ToString() + (a.kind == StepKind.Remove || a.kind == StepKind.Install ? a.slot : "")))
                { App.I.Hud.FocusStep(true); yield return Wait(.9f); yield return Shot($"10_step_{seenKinds.Count:00}_{a.kind}{(a.slot != null ? "_" + a.slot : "")}"); }
                bool ok = false; yield return Do(a, r => ok = r); steps++;
            }
            Check(Next()?.kind == StepKind.Return, "tutorial job reaches 'return to customer'");
            yield return Wait(.6f); yield return Shot("11_ready_to_return");
            int money0 = C.S.money;
            App.I.ReturnJob(); yield return Wait(.5f); yield return Shot("12_return_dialog"); UIRoot.I.CloseAll();
            var o = C.Return(tut); W.Sync(); App.I.Hud.Refresh();
            Check(o.fixedAll && o.stars == 5, $"tutorial job: {o.stars} stars, {string.Join(" | ", o.notes)}");
            Check(C.S.money > money0 && File.Exists(Career.SavePath(slot)), $"paid {money0} -> {C.S.money} and saved");
            UIRoot.I.Open(new ResultPanel(tut, o)); yield return Wait(1.1f); yield return Shot("13_result"); UIRoot.I.CloseAll();
            // ---- shop: categories, search (Hebrew and brand), filters, sort, compatibility
            var j2 = Jobs.Offer(C.S, Cat.Desktop, false, "pc_ramup"); C.Accept(j2); App.I.PutOnBench(C.Device(j2.device)); yield return Wait(.8f); UIRoot.I.CloseAll();
            var shop = App.I.Shop;
            UIRoot.I.Open(shop); yield return Wait(.8f); yield return Shot("14_shop");
            shop.search.text = "זיכרון"; yield return Wait(.5f); Check(shop.Shown > 0 && shop.Shown < Catalog.Parts.Count, $"Hebrew search 'זיכרון' finds {shop.Shown} parts"); yield return Shot("15_shop_search_hebrew");
            shop.search.text = "nvidra"; yield return Wait(.5f); Check(shop.Shown == Catalog.Parts.Count(p => p.name.Contains("Nvidra")), $"brand search 'nvidra' finds {shop.Shown} parts"); yield return Shot("16_shop_search_brand");
            shop.search.text = ""; shop.F.cat = "לוחות אם"; shop.F.sort = 1; shop.Refresh(); yield return Wait(.5f); yield return Shot("17_shop_sorted_compat");
            shop.F.cat = "זיכרון"; shop.F.fitsOnly = true; shop.F.sort = 0; shop.Refresh(); yield return Wait(.5f);
            Check(shop.Shown > 0 && shop.Shown < Catalog.Parts.Count(p => p.shopCat == "זיכרון"), $"'fits only' filter leaves {shop.Shown} RAM kits"); yield return Shot("18_shop_fits_only");
            shop.F.fitsOnly = false; shop.F.tier = 1; shop.F.cat = "כרטיסי מסך"; shop.Refresh(); yield return Wait(.4f); yield return Shot("19_shop_tier_filter"); shop.F.tier = 0;
            int inv0 = C.S.inventory.Count;
            C.Buy(Catalog.Part("ram_d4_8"), 1, false);
            Check(C.S.deliveries.Count == 1 && C.S.inventory.Count == inv0, "standard order waits for tomorrow");
            shop.AddToCart(Catalog.Part("fan_120")); shop.Refresh(); yield return Wait(.3f); yield return Shot("20_shop_cart"); shop.Checkout(true);
            Check(C.S.inventory.Any(p => p.def == "fan_120"), "express order arrives at once");
            UIRoot.I.CloseAll();
            // ---- inventory
            var inv = App.I.Inventory;
            UIRoot.I.Open(inv); yield return Wait(.7f); yield return Shot("21_inventory_device");
            inv.mode = 1; inv.Refresh(); yield return Wait(.4f); yield return Shot("22_inventory_all");
            inv.search.text = "מאוורר"; yield return Wait(.4f); Check(inv.Shown >= 1, $"inventory search finds {inv.Shown}"); yield return Shot("23_inventory_search"); inv.search.text = "";
            UIRoot.I.CloseAll();
            // holding a part: green and red ghosts
            var fan = C.S.inventory.First(p => p.def == "fan_120");
            bool r2 = false; yield return WorkUntil(a => a.kind is StepKind.Latch or StepKind.Remove or StepKind.Install);
            W.Hold(fan); yield return Wait(.6f); yield return Shot("24_holding_part"); W.Hold(null);
            // ---- diagnostics screen and tools
            W.TogglePower(); yield return Wait(.6f);
            UIRoot.I.Open(App.I.Diag); yield return Wait(.5f); yield return Shot("25_diagnostics");
            foreach (var app in new[] { "info", "stress", "bench" }) { App.I.Diag.Launch(app); yield return Wait(app == "info" ? .5f : 2.5f); yield return Shot("26_diag_" + app); }
            UIRoot.I.CloseAll(); if (W.View.Powered) W.TogglePower();
            App.I.Upgrades.group = "כלים"; UIRoot.I.Open(App.I.Upgrades); yield return Wait(.5f); yield return Shot("27_upgrades");
            App.I.Upgrades.group = "מעבדה"; App.I.Upgrades.Refresh(); yield return Wait(.3f); yield return Shot("27b_upgrades_lab");
            App.I.Upgrades.group = "עיצוב"; App.I.Upgrades.Refresh(); yield return Wait(.3f); yield return Shot("27c_upgrades_decor"); App.I.Upgrades.group = "כלים"; UIRoot.I.CloseAll();
            UIRoot.I.Open(App.I.Pause); yield return Wait(.5f); yield return Shot("28_pause"); UIRoot.I.CloseAll();
            var prog = new ProgressPanel(); UIRoot.I.Open(prog); yield return Wait(.5f); yield return Shot("28b_progress_achievements");
            prog.tab = 1; prog.Refresh(); yield return Wait(.3f); yield return Shot("28c_progress_stats");
            prog.tab = 2; prog.Refresh(); yield return Wait(.3f); yield return Shot("28d_progress_levels"); UIRoot.I.CloseAll();
            // undo
            var before = JsonUtility.ToJson(W.Dev);
            var st = Next(); if (st != null) { yield return Do(st, r => r2 = r); Check(JsonUtility.ToJson(W.Dev) != before || st.kind == StepKind.Info, "a step changes the device"); if (W.CanUndo) { W.Undo(); yield return null; Check(JsonUtility.ToJson(W.Dev) == before, "undo restores the device exactly"); } }
            Jobs.Outcome o2 = null; yield return DoJob(j2, r => o2 = r); UIRoot.I.CloseAll();
            Check(o2 != null && o2.fixedAll && o2.stars >= 4, $"broken RAM job: {o2?.stars} stars");
            // ---- day cycle and save / load
            int day0 = C.S.day;
            App.I.EndDayAsk(); yield return Wait(.5f); yield return Shot("29_end_day_dialog"); UIRoot.I.CloseAll();
            var (inc, exp, arrived) = C.EndDay(); W.Sync();
            Check(C.S.day == day0 + 1 && arrived == 1, $"day advanced to {C.S.day}, {arrived} delivery arrived");
            UIRoot.I.Open(new InfoPanel($"בוקר טוב! יום {C.S.day}", $"אתמול: הכנסות {UI.Money(inc)} · הוצאות {UI.Money(exp)}\nהגיע חלק אחד מהחנות. יש הודעות חדשות בהזמנות.", "clock")); yield return Wait(.5f); yield return Shot("30_morning"); UIRoot.I.CloseAll();
            C.Save();
            int money = C.S.money, d1 = C.S.day, invN = C.S.inventory.Count;
            App.I.ToMenu(); yield return Wait(.5f);
            App.I.StartCareer(slot, false); yield return Wait(.8f); UIRoot.I.CloseAll();
            Check(C.S.money == money && C.S.day == d1 && C.S.inventory.Count == invN, $"loaded save: money {C.S.money}, day {C.S.day}, items {C.S.inventory.Count}");
            // ---- a save written by 1.0.0 (no screws, one SATA cable, two-state doors) loads and stays playable
            {
                string old = "{\"version\":1,\"slot\":1,\"name\":\"old\",\"free\":false,\"day\":4,\"money\":3100,\"xp\":40,\"level\":2,\"nextId\":60,\"pasteUses\":4,\"jobsDone\":5,\"starsSum\":24," +
                    "\"inventory\":[{\"uid\":\"p50\",\"def\":\"ram_d4_8\",\"broken\":false,\"job\":\"\",\"used\":false}]," +
                    "\"devices\":[{\"uid\":\"d40\",\"def\":\"pc\",\"owner\":\"j41\",\"slots\":[{\"slot\":\"mb\",\"part\":{\"uid\":\"p41\",\"def\":\"mb_b760\",\"broken\":false,\"job\":\"\",\"used\":false},\"fastened\":true,\"opened\":false,\"work\":0}," +
                    "{\"slot\":\"cpu\",\"part\":{\"uid\":\"p42\",\"def\":\"cpu_i3\"},\"fastened\":true},{\"slot\":\"cooler\",\"part\":{\"uid\":\"p43\",\"def\":\"cool_stock\"},\"fastened\":true}," +
                    "{\"slot\":\"ram_0\",\"part\":{\"uid\":\"p44\",\"def\":\"ram_d4_8\",\"broken\":true},\"fastened\":true},{\"slot\":\"ram_2\",\"part\":{\"uid\":\"p45\",\"def\":\"ram_d4_8\"},\"fastened\":true}," +
                    "{\"slot\":\"ssd\",\"part\":{\"uid\":\"p46\",\"def\":\"ssd_500\"},\"fastened\":true},{\"slot\":\"psu\",\"part\":{\"uid\":\"p47\",\"def\":\"psu_550\"},\"fastened\":true}," +
                    "{\"slot\":\"fan_r\",\"part\":{\"uid\":\"p48\",\"def\":\"fan_120\"},\"fastened\":true},{\"slot\":\"gpu\",\"part\":{\"uid\":\"\",\"def\":\"\"},\"fastened\":true}]," +
                    "\"doors\":[{\"obj\":\"door_side\",\"open\":true,\"screwsOut\":[true,true]}],\"cables\":[\"atx\",\"cpu8\",\"sata\"],\"paste\":[{\"slot\":\"cooler\",\"state\":1}],\"dust\":0.1,\"os\":true,\"virus\":false,\"battConnected\":true,\"flipped\":false}]," +
                    "\"jobs\":[{\"id\":\"j41\",\"customer\":\"דני לוי\",\"city\":\"רמלה\",\"device\":\"d40\",\"title\":\"המחשב קורס עם מסך כחול\",\"kind\":\"pc_ram\",\"cat\":0,\"faults\":[\"broken:ram_0\"],\"original\":[\"mb=p41\",\"cpu=p42\",\"cooler=p43\",\"ram_0=p44\",\"ram_2=p45\",\"ssd=p46\",\"psu=p47\",\"fan_r=p48\"],\"chat\":[],\"seen\":[\"ram_0\"],\"pay\":300,\"xp\":50,\"dayOffered\":3,\"dayAccepted\":3,\"deadline\":2,\"status\":\"accepted\"}]," +
                    "\"upgrades\":[\"air\"],\"deliveries\":[],\"tutorials\":[\"Desktop\"],\"bench\":[\"d40\",\"\"],\"played\":600,\"savedAt\":\"29/11/2026 12:00\",\"incomeLog\":[200,300,150],\"todayIncome\":0,\"todayExpense\":0}";
                App.I.ToMenu(); yield return Wait(.3f);
                File.WriteAllText(Career.SavePath(1), old);
                App.I.StartCareer(1, false); yield return Wait(.8f); UIRoot.I.CloseAll();
                Check(C != null && C.S.day == 4 && C.S.money == 3100 && W.View != null, "a 1.0.0 save loads with its device on the bench");
                var od = W.Dev;
                Check(od.Part("gpu") == null && od.S("mb").screws.Length == 6 && od.S("mb").ScrewsOut == 0 && od.Cabled("sata_d_ssd") && od.Cabled("fp") && od.Door("door_side").screwsOut.Length == 4, "the old device gained screws, split cables and a four-screw panel");
                yield return Wait(.5f); yield return Shot("31a_loaded_1_0_0_save");
                Jobs.Outcome oo = null; yield return DoJob(C.S.jobs.First(x => x.id == "j41"), r => oo = r); UIRoot.I.CloseAll();
                Check(oo != null && oo.fixedAll && oo.stars >= 4, $"the job from the 1.0.0 save can be finished: {oo?.stars} stars");
                Career.Delete(1);
                App.I.ToMenu(); yield return Wait(.3f);
                App.I.StartCareer(slot, false); yield return Wait(.8f); UIRoot.I.CloseAll();
            }
            // settings persist
            float b0 = App.I.Settings.brightness; App.I.Settings.brightness = .8f; App.I.ApplyBrightness(); App.I.SaveSettings();
            yield return Wait(.4f); yield return Shot("31_brightness_high", false);
            App.I.Settings.brightness = .2f; App.I.ApplyBrightness(); yield return Wait(.4f); yield return Shot("32_brightness_low", false);
            var saved = JsonUtility.FromJson<Settings>(File.ReadAllText(Path.Combine(Application.persistentDataPath, "settings.json")));
            Check(Mathf.Approximately(saved.brightness, .8f), "settings are written to disk");
            App.I.Settings.brightness = b0; App.I.ApplyBrightness(); App.I.SaveSettings();
            // ---- every job kind once, with a picture of each device category open
            C.S.level = Career.MaxLevel; C.S.money = Mathf.Max(C.S.money, 200000);
            foreach (var u in Catalog.Upgrades) if (!C.S.upgrades.Contains(u.id)) C.S.upgrades.Add(u.id);
            App.I.Lab.Apply(); App.I.Hud.BuildTools(); App.I.Hud.Refresh(); yield return Wait(.3f);
            yield return Shot("33_all_upgrades_lab");
            // a look around the upgraded lab: the walls, the store racks, the coffee corner, the reception door, the third bench
            foreach (var (nm, yw, pt) in new[] { ("33b_lab_left", -95f, 12f), ("33c_lab_right", 95f, 12f), ("33d_lab_front_left", -150f, 8f), ("33e_lab_front_right", 150f, 8f) })
            { CameraRig.I.yaw = yw; CameraRig.I.pitch = pt; CameraRig.I.dist = 1.7f; yield return Wait(1.2f); yield return Shot(nm, false); }
            foreach (var (nm, ps, lk) in new[] { ("33j_room_wide", new Vector3(3.3f, 2.2f, -3.7f), new Vector3(-1.2f, 1f, 1.2f)), ("33k_reception", new Vector3(-1.2f, 1.6f, -2.2f), new Vector3(-6f, 1.1f, -2.6f)),
                ("33l_reception_inside", new Vector3(-4.6f, 1.6f, -3.6f), new Vector3(-7f, 1.1f, -1.6f)), ("33m_stock_room", new Vector3(.8f, 1.6f, -.9f), new Vector3(-1.6f, 1f, -3.8f)),
                ("33n_coffee_corner", new Vector3(.2f, 1.6f, -1.6f), new Vector3(2.4f, .6f, -3.7f)), ("33o_back_wall", new Vector3(.4f, 1.7f, -3.4f), new Vector3(.4f, 1.6f, 1.4f)), ("33p_left_wall", new Vector3(1.5f, 1.7f, -1.2f), new Vector3(-4f, 1.6f, -.6f)) })
            { CameraRig.I.tourPos = ps; CameraRig.I.tourLook = lk; yield return Wait(.5f); yield return Shot(nm, false); }
            CameraRig.I.tourPos = null;
            W.FocusBench(2, true); yield return Wait(.8f); yield return Shot("33f_bench3", false);
            CameraRig.I.yaw = -60; CameraRig.I.pitch = 10; CameraRig.I.dist = 1.7f; yield return Wait(1.2f); yield return Shot("33g_bench3_reception_door", false);
            W.FocusBench(0, true); yield return Wait(.5f);
            // special orders in the list, and the customer card in the chat
            {
                var a1 = Jobs.Offer(C.S, Cat.Desktop, false, "pc_virus"); a1.rush = true; a1.eventId = "rush";
                var a2 = Jobs.Offer(C.S, Cat.Desktop, false, "pc_clean"); a2.vip = true; a2.eventId = "vip";
                var a3 = Jobs.Offer(C.S, Cat.Desktop, false, "pc_os"); a3.eventId = "month";
                UIRoot.I.Open(App.I.Phone); yield return Wait(.5f); yield return Shot("33h_orders_events");
                App.I.Phone.OpenJob(a2); yield return Wait(.4f); yield return Shot("33i_chat_customer_card"); UIRoot.I.CloseAll();
                a1.status = a2.status = a3.status = "declined";
            }
            // the test apps that came with the new job kinds
            foreach (var (kindId, app) in new[] { ("pc_bios", "bios"), ("pc_drivers", "drivers"), ("pc_bsod", "memtest"), ("pc_hdd", "smart"), ("lap_storage", "clone"), ("lap_wifi", "network"), ("con_disc", "disc"), ("ph_speaker", "audio") })
            {
                var jj = Jobs.Offer(C.S, Jobs.Kinds.First(x => x.id == kindId).cat, false, kindId);
                C.Accept(jj); App.I.PutOnBench(C.Device(jj.device)); UIRoot.I.CloseAll(); yield return Wait(.3f);
                if (!W.View.Powered) W.TogglePower(); yield return Wait(.5f);
                UIRoot.I.Open(App.I.Diag); yield return Wait(.3f);
                bool launched = App.I.Diag.Launch(app); yield return Wait(.6f);
                yield return Shot("26_diag_" + app);
                float tt = 0; while (App.I.Diag.Running && tt < 12) { tt += Time.deltaTime; yield return null; }
                yield return Wait(.2f); yield return Shot("26_diag_" + app + "_done");
                Check(launched, $"test app {app} starts for {kindId}");
                UIRoot.I.CloseAll(); W.Fast = true;
                Jobs.Outcome oo = null; yield return DoJob(jj, r => oo = r); UIRoot.I.CloseAll(); W.Fast = false;
                Check(oo != null && oo.fixedAll && oo.stars >= 4, $"kind {kindId} after its test app: {oo?.stars} stars {(oo == null ? "" : string.Join(" | ", oo.notes))}");
            }
            var shotCat = new HashSet<string>();
            W.Fast = true;
            foreach (var k in Jobs.Kinds)
            {
                if (quick && !shotCat.Add("q" + k.cat)) continue;
                var j = Jobs.Offer(C.S, k.cat, false, k.id);
                C.Accept(j); App.I.PutOnBench(C.Device(j.device)); UIRoot.I.CloseAll(); yield return null;
                string dev = C.Device(j.device).def;
                if (shotCat.Add(dev))
                {
                    W.Fast = false; yield return Wait(.8f); yield return Shot($"34_{dev}_closed");
                    yield return WorkUntil(a => a.kind is StepKind.Remove or StepKind.Latch or StepKind.Cable or StepKind.PasteClean || (a.kind == StepKind.HoldTool && a.tool != Tool.Heat), 60);
                    CameraRig.I.ResetView(); yield return Wait(.9f); yield return Shot($"35_{dev}_open"); W.Fast = true;
                }
                Jobs.Outcome ok = null; yield return DoJob(j, r => ok = r); UIRoot.I.CloseAll();
                Check(ok != null && ok.fixedAll && ok.stars >= 4, $"kind {k.id}: {ok?.stars} stars {(ok == null ? "" : string.Join(" | ", ok.notes))}");
            }
            W.Fast = false;
            // phone short-circuit rule
            var j6 = Jobs.Offer(C.S, Cat.Phone, false, "ph_bat"); C.Accept(j6); App.I.PutOnBench(C.Device(j6.device)); UIRoot.I.CloseAll(); yield return Wait(.5f);
            yield return WorkUntil(a => a.kind == StepKind.Cable && a.id == "batt", 80);
            int fines = C.S.money;
            Interact.I.Click(W.View.connTs["lcd"].GetComponent<Pick>()); yield return Idle();
            Check(W.Dev.Part("screen").broken && C.S.money == fines - 150, "pulling a flex cable with the battery connected burns the part and costs a fine");
            yield return Wait(.4f); yield return Shot("36_phone_short_circuit");
            C.Return(j6); W.Sync();
            // ---- free build from an empty case, all the way to a benchmark
            App.I.ToMenu(); yield return Wait(.4f);
            App.I.StartFree(); yield return Wait(.8f); UIRoot.I.CloseAll(); yield return Wait(.4f);
            yield return Shot("40_free_empty_case");
            UIRoot.I.Open(App.I.Inventory); yield return Wait(.6f); yield return Shot("41_free_inventory"); UIRoot.I.CloseAll();
            var kinds2 = new HashSet<string>(); lastKey = null; same = 0;
            for (int i = 0; i < 500; i++)
            {
                var a = Next(); if (a == null || a.kind == StepKind.Info) break;
                string key = Key(a); same = key == lastKey ? same + 1 : 0; lastKey = key;
                if (same > 6) { Check(false, "free build stuck on " + key + ": " + a.text); break; }
                string tag = a.kind + (a.kind is StepKind.Install or StepKind.Latch or StepKind.Screw or StepKind.Cover or StepKind.CoverScrew ? "_" + a.slot : a.kind == StepKind.Cable ? "_" + a.id : "");
                if (kinds2.Add(tag) && !quick) { App.I.Hud.FocusStep(true); yield return Wait(.8f); yield return Shot($"42_free_{kinds2.Count:00}_{tag}"); }
                bool ok = false; yield return Do(a, r => ok = r); steps++;
            }
            Check(W.lastBoot != null && W.lastBoot.boots && App.I.LastBench > 0, $"free build boots and scores {App.I.LastBench} after {steps} steps");
            CameraRig.I.ResetView(); yield return Wait(1); yield return Shot("43_free_finished");
            App.I.ReturnJob(); yield return Wait(.5f); yield return Shot("44_free_device_picker"); UIRoot.I.CloseAll();
            foreach (var id in new[] { "laptop", "pb5", "xs", "pad", "galaxi", "aphone" }) { App.I.FreeDevice(id, false); UIRoot.I.CloseAll(); yield return Wait(1.2f); yield return Shot("45_free_" + id); }
            // ---- update dialog
            UIRoot.I.Confirm("יש גרסה חדשה. לעדכן?", $"גרסה 9.9.9 זמינה להורדה. אצלך מותקנת גרסה {Application.version}", "עדכן", null, "לא עכשיו"); yield return Wait(.5f); yield return Shot("46_update_dialog"); UIRoot.I.CloseAll();
            App.I.ToMenu(); yield return Wait(1.5f); yield return Shot("47_menu_again");
            Log($"AUDIT haptic calls {Haptics.Count}, sounds played {Sound.played.Distinct().Count()} distinct: {string.Join(",", Sound.played.Distinct().OrderBy(x => x))}");
            Career.Delete(slot);
        }

        /// Follows the assistant until a step of the wanted kind comes up.
        IEnumerator WorkUntil(Func<AStep, bool> stop, int max = 120)
        {
            for (int i = 0; i < max; i++)
            {
                var a = Next(); if (a == null || a.kind == StepKind.Return || stop(a)) yield break;
                bool ok = false; yield return Do(a, r => ok = r);
                if (!ok) yield break;
            }
        }

        // ------------------------------------------------------------ flicker, performance, strings, tiers
        IEnumerator FlickerTest()
        {
            float sec = float.Parse(Arg("-flicker", "10"), System.Globalization.CultureInfo.InvariantCulture);
            yield return Wait(3);
            Probe.ApplyFx();
            yield return Wait(1);
            Probe.FlickerResult r = null;
            yield return Probe.Flicker(sec, dir, "menu", x => r = x);
            Log($"FLICKER menu fx={Arg("-fx", "-")} frames {r.frames} fps {r.fps:0} lum {r.lum:0.0} mean {r.mean:0.000} p99 {r.p99:0.00} max {r.max:0.00} at {r.worstX},{r.worstY} global {r.globalMax:0.00}");
            yield return Shot("flicker_menu", false);
            if (Has("-menuonly")) yield break;
            // at the bench: a running PC, the camera still, then orbiting slowly
            App.I.StartFree(); yield return Wait(.5f); UIRoot.I.CloseAll(); App.I.FreeDevice("pc", false); UIRoot.I.CloseAll(); yield return Wait(1.5f);
            W.TogglePower(); yield return Wait(4);
            // spinning fans are real motion, not flicker: they are stopped for the measurement (lights and RGB stay on)
            foreach (var v in W.views) if (v) v.FreezeFans = true;
            yield return Wait(.5f);
            yield return Probe.Flicker(sec, dir, "bench_still", x => r = x);
            Log($"FLICKER bench_still frames {r.frames} fps {r.fps:0} lum {r.lum:0.0} mean {r.mean:0.000} p99 {r.p99:0.00} max {r.max:0.00} at {r.worstX},{r.worstY} global {r.globalMax:0.00}");
            bool orbit = true; StartCoroutine(Orbit(() => orbit));
            yield return Probe.Flicker(sec, dir, "bench_orbit", x => r = x);
            orbit = false;
            Log($"FLICKER bench_orbit frames {r.frames} fps {r.fps:0} lum {r.lum:0.0} mean {r.mean:0.000} p99 {r.p99:0.00} max {r.max:0.00} at {r.worstX},{r.worstY} global {r.globalMax:0.00}");
            yield return Shot("flicker_bench", false);
        }

        IEnumerator Orbit(Func<bool> on) { while (on()) { CameraRig.I.Orbit(new Vector2(Mathf.Sin(Time.time * .25f) * 36 * Time.deltaTime, 0)); yield return null; } }

        IEnumerator Perf()
        {
            QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
            App.I.StartFree(); yield return Wait(.5f); UIRoot.I.CloseAll(); App.I.FreeDevice("pc", false); UIRoot.I.CloseAll(); yield return Wait(1);
            W.TogglePower();
            for (int tier = QualityTier.Count - 1; tier >= 0; tier--)
            {
                QualityTier.Apply(tier); QualitySettings.vSyncCount = 0; Application.targetFrameRate = -1;
                // -renderheight 1440 renders internally at that height (the window cannot be larger than the monitor)
                int rh = int.Parse(Arg("-renderheight", "0"));
                var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                float baseScale = urp.renderScale;
                if (rh > 0) urp.renderScale = Mathf.Min(2f, rh / (float)Screen.height * baseScale);
                yield return Wait(2);
                bool orbit = true; StartCoroutine(Orbit(() => orbit));
                int frames = 0; float t0 = Time.realtimeSinceStartup, worst = 0;
                while (Time.realtimeSinceStartup - t0 < 8) { float f0 = Time.realtimeSinceStartup; yield return null; frames++; worst = Mathf.Max(worst, Time.realtimeSinceStartup - f0); }
                orbit = false;
                float fps = frames / (Time.realtimeSinceStartup - t0);
                int iw = Mathf.RoundToInt(Screen.width * urp.renderScale), ih = Mathf.RoundToInt(Screen.height * urp.renderScale);
                Log($"PERF tier {tier} {QualityTier.Name(tier)} window {Screen.width}x{Screen.height} rendered at {iw}x{ih} avg {fps:0.0} fps worst frame {worst * 1000:0.0} ms");
                if (!QualityTier.Mobile && tier == 2) Check(fps >= 60, $"High tier rendered at {iw}x{ih}: {fps:0} fps");
                urp.renderScale = baseScale;
                yield return Shot("perf_tier" + tier, false);
            }
        }

        /// Every string of the game on screen, page after page, to look for missing glyphs and broken right-to-left order.
        IEnumerator Strings()
        {
            var all = new List<string>();
            all.AddRange(Catalog.Parts.Select(p => p.name)); all.AddRange(Catalog.Parts.Select(p => p.Spec)); all.AddRange(Catalog.Parts.Select(Interact.ShortName));
            all.AddRange(Catalog.Types.Values.Select(t => t.name + ": " + t.what));
            all.AddRange(Catalog.Upgrades.Select(u => u.name + " · " + u.desc));
            foreach (var d in Catalog.Devices.Values) { all.Add(d.name + " · " + d.brand); all.AddRange(d.slots.Select(s => s.label + (s.cover != null ? " · " + s.cover : "") + (s.latchLabel != null ? " · " + s.latchLabel : ""))); all.AddRange(d.cables.Select(c => c.label)); all.AddRange(d.doors.Select(x => x.label)); }
            foreach (var k in Jobs.Kinds) all.AddRange(k.texts);
            all.AddRange(new[] { "broken:x", "dust", "paste:x", "noos", "virus", "bios", "drivers", "clone", "ram:32", "storage:1500", "fast", "gpu:70", "cpu:70", "psu", "cable:x", "seat:x", "dual", "fans:3", "rgb:4", "temp:75", "bench:9000", "oc:10", "build" }.Select(Rules.FaultName));
            all.AddRange(new[] { "00", "C0", "C1", "C8", "CF", "d3", "b2", "b0", "A2", "E5", "PS", "A0" }.Select(c => $"POST {c}: {Jobs.PostMeaning(c)}"));
            all.AddRange(new[] { "ספק כוח: כל המתחים תקינים", "הגדרת ה-BIOS", "גוף הקירור של ה-M.2", "ל-16GB לפחות", "נמכר לגרוטאות ב-₪5", "מעבדים (6)", "שולחן 2 (ריק)", "להבריג (6 ברגים) עכשיו", "כבל המאוורר (CPU_FAN) מנותק", "מותקנת (1.0.0).", "זיכרון (16GB) ואחסון (1TB)", "אקספרס (₪40)", "מקסימום: 67° · 71°", "פוטנציומטר: 1.2 קילו-אוהם במנוחה במקום 5. יש סחיפה!", "תשלום: ₪1,250 · עוד 2 ימים", "RTZ 4070 / RX 7800 ומעלה", "32GB · DDR5 6000 · RGB", "SSD 2.5\" · 500GB", "עבר בהצלחה · מעבד עד 67 מעלות, כרטיס מסך עד 71 מעלות", "סוללה: מתח תקין, קיבולת 96%", "אבק: 45%", "הספק דורש 650W ומעלה", "כבל מאוורר המעבד, למחבר CPU_FAN", "במקום. עכשיו להבריג 6 ברגים", "העגלה ריקה · בקופה ₪2,270", "3 פריטים · ₪1,250 · אקספרס +₪190", "יום 12 · רמה 4", "X770 לא מתאים: המעבד בתושבת AM5 ולוח האם בתושבת LGA1700", "(סוגריים) [מרובעים] 50% +10%", "גרסה 1.1.0 זמינה להורדה. אצלך מותקנת גרסה 1.0.0", "Ctrl+Z מבטל פעולה · Esc חוזר" });
            all = all.Where(s => !string.IsNullOrEmpty(s)).Distinct().ToList();
            Log($"STRINGS {all.Count} distinct strings");
            UIRoot.I.menu.gameObject.SetActive(false);
            var root = UI.Img(UIRoot.I.popups, Theme.Card, null, "strings"); root.rectTransform.Fill();
            int per = 34, page = 0;
            for (int i = 0; i < all.Count; i += per)
            {
                UI.Clear(root.transform);
                var cols = UI.Rect("cols", root.transform).Fill(20); UI.HList(cols, 20, 0, TextAnchor.UpperRight).childForceExpandWidth = true;
                for (int c = 0; c < 2; c++)
                {
                    var col = UI.Col(cols, -1, 2); col.Flex(1);
                    foreach (var s in all.Skip(i + c * per / 2).Take(per / 2)) UI.Txt(col, s, 24, Theme.TextDark, TextAlignmentOptions_Right(), false, "s", true, true).Size(-1, 54);
                }
                yield return Wait(.3f); yield return Shot($"strings_{page++:00}");
            }
        }
        static TMPro.TextAlignmentOptions TextAlignmentOptions_Right() => TMPro.TextAlignmentOptions.Right;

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
            for (int t = 0; t < QualityTier.Count; t++)
            {
                QualityTier.Apply(t); App.I.ApplyBrightness(); yield return Wait(1.5f);
                var urp = (UnityEngine.Rendering.Universal.UniversalRenderPipelineAsset)QualitySettings.renderPipeline;
                Log($"applied tier {t}: pipeline {urp.name}, scale {urp.renderScale}, fps cap {Application.targetFrameRate}");
                yield return Shot("tier" + t + "_menu", false);
            }
        }
    }
}
