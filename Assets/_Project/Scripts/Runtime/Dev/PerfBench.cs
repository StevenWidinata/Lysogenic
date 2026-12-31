using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Lysogenic.Combat;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Phase 20.6's framerate check. Add <c>?bench</c> to the page's address and the game plays itself: a new game,
    /// a tour of the lungs, a busy moment (cells bursting, immune cells popping, you being hit), the cough, a full
    /// swarm, the dust keeper's last stage, then tours of the bloodstream and the later organs (only those with
    /// <c>?bench&amp;organs=only</c>). Each part's frame times go to the console as one <c>[Bench]</c> line, which the test script
    /// reads. Nothing here runs in a normal game.
    /// </summary>
    public sealed class PerfBench : MonoBehaviour
    {
        /// <summary>One part's frame times, summed up.</summary>
        public readonly struct Result
        {
            public readonly string Name;
            public readonly int Frames;
            public readonly float AverageFps, MedianMs, P95Ms, P99Ms, WorstMs;
            public readonly int SlowFrames;

            public Result(string name, List<float> ms)
            {
                Name = name;
                Frames = ms.Count;
                if (ms.Count == 0)
                {
                    AverageFps = MedianMs = P95Ms = P99Ms = WorstMs = 0f;
                    SlowFrames = 0;
                    return;
                }
                var sorted = new List<float>(ms);
                sorted.Sort();
                float total = 0f;
                foreach (float m in ms) total += m;
                AverageFps = 1000f * ms.Count / Mathf.Max(1e-3f, total);
                MedianMs = At(sorted, 0.5f);
                P95Ms = At(sorted, 0.95f);
                P99Ms = At(sorted, 0.99f);
                WorstMs = sorted[^1];
                // Slower than 30 fps.
                SlowFrames = ms.Count(m => m > 1000f / 30f + 0.5f);
            }

            private static float At(List<float> sorted, float q) => sorted[Mathf.Clamp(Mathf.CeilToInt(q * sorted.Count) - 1, 0, sorted.Count - 1)];

            public override string ToString() =>
                $"[Bench] {Name}: {Frames} frames, avg {AverageFps:0.0} fps, median {MedianMs:0.0} ms, p95 {P95Ms:0.0} ms, " +
                $"p99 {P99Ms:0.0} ms (1% low {1000f / Mathf.Max(0.01f, P99Ms):0} fps), worst {WorstMs:0.0} ms, {SlowFrames} under 30 fps";
        }

        private readonly List<float> frames = new();
        private bool recording;
        private string part = "", lastThing = "";
        private float partTime;
        private string knobs = "";

        // ---- Switches for finding what costs the most: &scale=0.7 &hdr=0 &shadows=0 &post=0 &dof=0 &bloom=0 ----
        // &quality=fast|balanced|sharp runs one of the settings' presets, &sound=0 plays no effects or music (Phase 23.3).

        private bool Off(string knob) => knobs.Contains(knob + "=0");

        /// <summary>What <c>&amp;name=</c> was given in the page's address, or null.</summary>
        private string Knob(string name) => ReadKnob(knobs, name);

        public static string ReadKnob(string query, string name)
        {
            foreach (string part in query.Split('&'))
                if (part.StartsWith(name + "=", System.StringComparison.Ordinal)) return part.Substring(name.Length + 1);
            return null;
        }

        // &organs=only skips the lungs and the bloodstream.

        private void ApplyPipelineKnobs()
        {
            foreach (Core.GraphicsQuality q in System.Enum.GetValues(typeof(Core.GraphicsQuality)))
                if (knobs.Contains("quality=" + q.ToString().ToLowerInvariant())) Core.WebQuality.Try(q);
            if (Off("sound")) Audio.AudioMix.Silence();
            // &adapt=0, a set scale and comparing switches all keep the resolution where it is.
            Core.WebQuality.Adapts = !Off("adapt") && Knob("scale") == null && Knob("ab") == null;
            if (GraphicsSettings.currentRenderPipeline is not UniversalRenderPipelineAsset urp) return;
            int i = knobs.IndexOf("scale=", System.StringComparison.Ordinal);
            if (i >= 0 && float.TryParse(knobs.Substring(i + 6).Split('&')[0], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float scale)) urp.renderScale = scale;
            if (Off("hdr")) urp.supportsHDR = false;
            if (Off("shadows")) urp.shadowDistance = 0f;
            Debug.Log($"[Bench] pipeline: scale {urp.renderScale:0.00}, hdr {urp.supportsHDR}, shadows to {urp.shadowDistance:0} m, knobs '{knobs}'");
        }

        private void ApplySceneKnobs()
        {
            if (Off("post") && Camera.main != null) Camera.main.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            if (!Off("dof") && !Off("bloom")) return;
            foreach (Volume v in FindObjectsByType<Volume>(FindObjectsSortMode.None))
            {
                VolumeProfile p = v.sharedProfile;
                if (p == null) continue;
                if (Off("dof") && p.TryGet(out DepthOfField dof)) dof.active = false;
                if (Off("bloom") && p.TryGet(out Bloom bloom)) bloom.active = false;
            }
        }

        public static readonly List<Result> Results = new();
        public static bool Done { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Results.Clear();
            Done = false;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        private static void StartIfAsked()
        {
            string url = Application.absoluteURL ?? "";
            if (!url.Contains("bench")) return;
            // ?bench&fps=60 goes back to the old 60 cap (setTimeout pacing), to compare.
            if (url.Contains("fps=60")) Application.targetFrameRate = 60;
            PerfBench b = Run();
            b.knobs = url.Contains("?") ? url.Substring(url.IndexOf('?') + 1) : "";
            b.ApplyPipelineKnobs();
        }

        /// <summary>Start the run (tests call this; the page calls it with ?bench).</summary>
        public static PerfBench Run()
        {
            var go = new GameObject("Perf Bench");
            DontDestroyOnLoad(go);
            return go.AddComponent<PerfBench>();
        }

        private void Update()
        {
            if (Time.frameCount % 20 == 0) ApplySceneKnobs();
            if (!recording) return;
            float ms = Time.unscaledDeltaTime * 1000f;
            frames.Add(ms);
            partTime += Time.unscaledDeltaTime;
            // A frame long enough to feel: say where it was, so it can be chased.
            if (ms > 50f) Debug.Log($"[Bench] hitch {ms:0} ms in {part} at {partTime:0.00} s, after {lastThing}");
        }

        private IEnumerator Start()
        {
            Results.Clear();
            Done = false;
            Debug.Log($"[Bench] start: {SystemInfo.graphicsDeviceName} | {SystemInfo.graphicsDeviceVersion} | {Screen.width}x{Screen.height} | target {Application.targetFrameRate}");
            GameSession session = null;
            for (float t = 0f; (session = GameSession.Current) == null && t < 30f; t += Time.unscaledDeltaTime) yield return null;
            if (session == null) { Finish("no game session"); yield break; }
            yield return new WaitForSecondsRealtime(1f);
            yield return Measure("title", 3f, null);

            session.NewGame();
            yield return WaitForPlay(session);
            if (session.State != GameSession.Mode.Playing) { Finish("the lungs never loaded"); yield break; }
            yield return new WaitForSecondsRealtime(1.5f);

            var swim = FindAnyObjectByType<SwimController>();
            var cam = FindAnyObjectByType<Cameras.ThirdPersonCamera>();
            if (Knob("ab") is { } switches) { yield return Compare(session, swim, cam, Knob("at") ?? "Zone_Liver", switches); yield break; }
            if (Knob("fight") != null) { yield return Fight(session, swim, cam, Knob("at")); yield break; }
            if (!knobs.Contains("organs=only"))
            {
                yield return Tour("lungs-tour", swim, cam, 7, 2.2f);
                yield return Busy(swim, cam);
                yield return Cough(cam);
                yield return Swarm(swim, cam);
                yield return Boss(swim, cam);

                session.Travel("Zone_Bloodstream", "from-lungs");
                yield return null;
                yield return WaitForPlay(session);
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Tour("bloodstream-tour", swim, cam, 7, 2.2f);
            }
            // The later organs (Phase 27.7): past every cell, so both halves of the gut are in it.
            foreach ((string zone, string name, int stops) in new[]
                     { ("Zone_Heart", "heart-tour", 7), ("Zone_Stomach", "stomach-tour", 7), ("Zone_Intestines", "gut-tour", 10), ("Zone_Liver", "liver-tour", 5), ("Zone_Kidneys", "kidneys-tour", 6), ("Zone_Brain", "brain-tour", 5) })
            {
                session.Travel(zone, "from-bloodstream");
                yield return null;
                yield return WaitForPlay(session);
                if (session.ZoneName != zone) { Finish($"{zone} never loaded"); yield break; }
                yield return new WaitForSecondsRealtime(1.5f);
                yield return Tour(name, swim, cam, stops, 2.2f);
            }
            Finish(null);
        }

        /// <summary>
        /// What one part of the picture costs (Phase 32.3): stand still in <paramref name="zone"/> and flip each switch on and
        /// off in turns, so a laptop that slows down slows both sides. Separate runs of one build differed four times over.
        /// </summary>
        private IEnumerator Compare(GameSession session, SwimController swim, Cameras.ThirdPersonCamera cam, string zone, string switches)
        {
            session.Travel(zone, "from-bloodstream");
            yield return null;
            yield return WaitForPlay(session);
            if (session.ZoneName != zone) { Finish($"{zone} never loaded"); yield break; }
            List<HostCell> cells = HostCell.Cells.Where(c => c != null && c.isActiveAndEnabled && c.Receptor != null).ToList();
            HostCell at = cells[cells.Count / 5], next = cells[2 * cells.Count / 5];
            swim.Teleport(at.ExitPoint + at.Receptor.forward * 2f);
            for (float t = 0f; t < 2.5f; t += Time.unscaledDeltaTime)
            {
                if (cam != null) cam.RequestLook(next.transform.position - swim.transform.position);
                yield return null;
            }
            string[] names = switches == "all" ? PerfSwitches.All : switches.Split(',');
            const int rounds = 4;
            var with = new float[names.Length, rounds];
            var without = new float[names.Length, rounds];
            for (int round = 0; round < rounds; round++)
            for (int i = 0; i < names.Length; i++)
            {
                // On and off swap places every round, so slowly warming up doesn't count for either.
                for (int half = 0; half < 2; half++)
                {
                    bool flip = (half == 0) == (round % 2 == 1);
                    System.Action back = flip ? PerfSwitches.Flip(names[i]) : null;
                    if (flip && back == null) { Debug.Log($"[Bench] ab {names[i]}: nothing to flip"); break; }
                    if (ImmuneTarget.Current != null) ImmuneTarget.Current.SafeFor(5f);
                    // The first frames after a change make new textures: they aren't the running cost.
                    for (int f = 0; f < 10; f++) yield return null;
                    float total = 0f;
                    int count = 0;
                    while (total < 0.5f)
                    {
                        yield return null;
                        total += Time.unscaledDeltaTime;
                        count++;
                    }
                    (flip ? without : with)[i, round] = 1000f * total / count;
                    back?.Invoke();
                }
            }
            for (int i = 0; i < names.Length; i++)
            {
                var saved = new List<float>();
                float normal = 0f;
                for (int r = 0; r < rounds; r++) { saved.Add(with[i, r] - without[i, r]); normal += with[i, r] / rounds; }
                string each = string.Join(" ", saved.Select(x => x.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)));
                saved.Sort();
                Debug.Log($"[Bench] ab {names[i]}: {normal:0.0} ms as it is, saves {(saved[1] + saved[2]) / 2f:0.0} ms (rounds {each})");
            }
            Finish(null);
        }

        private static IEnumerator WaitForPlay(GameSession session)
        {
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 30f; t += Time.unscaledDeltaTime) yield return null;
        }

        private IEnumerator Measure(string name, float seconds, System.Action each)
        {
            Begin(name);
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                each?.Invoke();
                yield return null;
            }
            recording = false;
            Report(name);
        }

        private void Begin(string name)
        {
            frames.Clear();
            part = name;
            partTime = 0f;
            lastThing = "the start";
            recording = true;
        }

        private void Report(string name)
        {
            var r = new Result(name, frames);
            Results.Add(r);
            Debug.Log(r.ToString());
        }

        /// <summary>Hop between cells spread over the zone, looking at the next one on the way.</summary>
        private IEnumerator Tour(string name, SwimController swim, Cameras.ThirdPersonCamera cam, int stops, float each)
        {
            List<HostCell> cells = HostCell.Cells.Where(c => c != null && c.isActiveAndEnabled && c.Receptor != null).ToList();
            if (swim == null || cells.Count == 0) { yield return Measure(name, stops * each, null); yield break; }
            Begin(name);
            for (int i = 0; i < stops; i++)
            {
                HostCell at = cells[i * cells.Count / stops];
                HostCell next = cells[((i + 1) * cells.Count / stops) % cells.Count];
                swim.Teleport(at.ExitPoint + at.Receptor.forward * 2f);
                lastThing = $"jumping to {at.name}";
                // The first frames after a jump load what's newly in view: those count too.
                for (float t = 0f; t < each; t += Time.unscaledDeltaTime)
                {
                    if (cam != null) cam.RequestLook(next.transform.position - swim.transform.position);
                    yield return null;
                }
            }
            recording = false;
            Report(name);
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp) Debug.Log($"[Bench] {name} ended at scale {urp.renderScale:0.00}");
        }

        /// <summary>Everything at once near you: cells bursting and raising alarms, immune cells popping, you hit.</summary>
        private IEnumerator Busy(SwimController swim, Cameras.ThirdPersonCamera cam)
        {
            Transform player = swim != null ? swim.transform : null;
            List<HostCell> near = player == null ? new List<HostCell>()
                : HostCell.Cells.Where(c => c != null && !c.IsGone).OrderBy(c => (c.transform.position - player.position).sqrMagnitude).Take(4).ToList();
            if (near.Count > 0 && swim != null) swim.Teleport(near[0].ExitPoint + near[0].Receptor.forward * 3f);
            yield return null;
            var target = player != null ? player.GetComponent<ImmuneTarget>() : null;
            Begin("lungs-busy");
            int step = 0;
            for (float t = 0f; t < 6f; t += Time.unscaledDeltaTime)
            {
                if (cam != null && near.Count > 0) cam.RequestLook(near[0].transform.position - player.position);
                // Something new every 0.6 s.
                if (t > step * 0.6f && step < 8)
                {
                    lastThing = $"busy step {step}";
                    switch (step % 4)
                    {
                        case 0:
                            HostCell c = near.FirstOrDefault(h => !h.IsGone && !h.IsTaken);
                            if (c != null && c.InfectBySwarm()) c.Burst();
                            break;
                        case 1:
                            ImmuneAgent a = ImmuneAgent.All.FirstOrDefault(x => x.CanBeHit && x is not Immune.Boss);
                            if (a != null && player != null)
                            {
                                a.Place(player.position + player.up * 2f + player.right * (step - 3), player.up);
                                a.Pop();
                            }
                            break;
                        case 2:
                            if (target != null && player != null) target.Strike(1, "Bench", player.position + player.forward, 3f);
                            break;
                    }
                    step++;
                }
                yield return null;
            }
            recording = false;
            Report("lungs-busy");
        }

        /// <summary>The cough from its warning to its last blast: the busiest the slice gets.</summary>
        private IEnumerator Cough(Cameras.ThirdPersonCamera cam)
        {
            LungsCough cough = LungsCough.Current;
            if (cough == null) yield break;
            cough.StartNow();
            Begin("cough-warning");
            for (float t = 0f; cough.State == LungsCough.Phase.Warning && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            recording = false;
            Report("cough-warning");
            Begin("cough-blasts");
            for (float t = 0f; cough.State == LungsCough.Phase.Coughing && t < 30f; t += Time.unscaledDeltaTime) yield return null;
            recording = false;
            Report("cough-blasts");
            yield return new WaitForSecondsRealtime(1f);
        }

        /// <summary>As many copies as you can have, all following you, half of them sent at a cell and called back (Phase 23.4).</summary>
        private IEnumerator Swarm(SwimController swim, Cameras.ThirdPersonCamera cam)
        {
            SwarmController swarm = SwarmController.Current;
            HostCell cell = HostCell.Cells.FirstOrDefault(c => c != null && !c.IsGone && c.Receptor != null);
            if (swarm == null || swim == null || cell == null) yield break;
            swim.Teleport(cell.ExitPoint + cell.Receptor.forward * 8f);
            swarm.Spawn(swim.transform.position, 100); // it stops at the most you can have
            yield return new WaitForSecondsRealtime(1f);
            Begin("swarm-full");
            int most = swarm.Count, step = 0;
            for (float t = 0f; t < 6f; t += Time.unscaledDeltaTime)
            {
                if (cam != null) cam.RequestLook(cell.transform.position - swim.transform.position);
                if (t > step * 1.5f)
                {
                    lastThing = $"swarm step {step}";
                    if (step % 2 == 0) swarm.SendTo(cell.ExitPoint, swarm.Count / 2);
                    else swarm.RecallAll();
                    step++;
                }
                yield return null;
            }
            recording = false;
            Report("swarm-full");
            Debug.Log($"[Bench] swarm-full had {most} copies");
        }

        /// <summary>
        /// The dust keeper's last stage with a full swarm round you: until it has slammed and drawn its big breath (or
        /// 30 s). You can't be caught, so it keeps going through its moves.
        /// </summary>
        private IEnumerator Boss(SwimController swim, Cameras.ThirdPersonCamera cam)
        {
            DustKeeper boss = DustKeeper.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            if (boss == null || you == null || swim == null || boss.IsBeaten) yield break;
            // From the middle towards it, but not on top of it.
            Vector3 off = boss.transform.position - boss.ArenaCentre;
            swim.Teleport(boss.ArenaCentre - (off.sqrMagnitude > 1f ? off.normalized : Vector3.up) * 6f);
            yield return null;
            while (boss.Stage < 3 && boss.Health > 1) boss.Weaken(1);
            Begin("boss-stage-3");
            bool slammed = false, breathed = false;
            float refill = 0f;
            for (float t = 0f; t < 30f && !(slammed && breathed && !boss.IsSlamming && !boss.IsBreathing); t += Time.unscaledDeltaTime)
            {
                you.SafeFor(1f);
                if (cam != null) cam.RequestLook(boss.transform.position - swim.transform.position);
                if (t >= refill)
                {
                    refill += 2f;
                    if (SwarmController.Current != null) SwarmController.Current.Spawn(swim.transform.position, 100);
                }
                if (boss.IsSlamming) { slammed = true; lastThing = "a slam"; }
                if (boss.IsBreathing) { breathed = true; lastThing = "a big breath"; }
                yield return null;
            }
            recording = false;
            Report("boss-stage-3");
            Debug.Log($"[Bench] boss-stage-3 slammed: {slammed}, big breath: {breathed}");
            if (SwarmController.Current != null) SwarmController.Current.Clear();
        }

        /// <summary>
        /// A group fight (Phase 33.3, <c>?bench&amp;fight=1</c>, in another organ with <c>&amp;at=Zone_Heart</c>): a macrophage and
        /// two neutrophils go through their chains at you, then you fight back with every kind of combo. Each move is a line,
        /// so the test script can take its pictures. Nothing can hurt you.
        /// </summary>
        private IEnumerator Fight(GameSession session, SwimController swim, Cameras.ThirdPersonCamera cam, string zone)
        {
            if (zone != null)
            {
                session.Travel(zone, "from-bloodstream");
                yield return null;
                yield return WaitForPlay(session);
                yield return new WaitForSecondsRealtime(1.5f);
            }
            ImmuneTarget you = ImmuneTarget.Current;
            var ram = swim.GetComponent<Combat.SpikeRam>();
            Vector3 home = swim.transform.position;
            Debug.Log($"[Bench] fight called: {FightCall.Call(home, swim.transform.forward)}");
            // &elite=1: the same fight with all of them elites (33.4).
            if (Knob("elite") != null) foreach (ImmuneAgent a in FightCall.Called) a.MakeElite(true);
            foreach (string part in new[] { "watch", "combo" })
            {
                bool fighting = part == "combo";
                float next = 0f;
                int press = 0, told = 0;
                Begin($"fight-{part}");
                var seen = new Dictionary<ImmuneAgent, ImmuneAgent.Mode>();
                for (float t = 0f; t < 18f; t += Time.unscaledDeltaTime)
                {
                    you.SafeFor(1f);
                    ImmuneAgent facing = null;
                    foreach (ImmuneAgent a in FightCall.Called)
                    {
                        if (a == null || a.IsPopped) continue;
                        if (facing == null || a.IsWarning || a.IsStriking) facing = a;
                        if (seen.TryGetValue(a, out ImmuneAgent.Mode was) && was == a.State) continue;
                        seen[a] = a.State;
                        if (a.IsWarning || a.IsStriking || a.IsRecovering)
                            Debug.Log($"[Bench] fight {part}: {a.GetType().Name}{(a is Macrophage { IsSlamming: true } ? " slam" : "")} {a.State}");
                    }
                    if (cam != null && facing != null) cam.RequestLook(facing.transform.position - swim.transform.position);
                    if (fighting && ram != null)
                    {
                        // Clicks, with every fourth or so held, so each finisher comes round.
                        if (t >= next && ram.IsReady)
                        {
                            ram.Press();
                            bool hold = press % 5 == 3;
                            if (!hold) ram.LetGo();
                            next = t + (hold ? 0.6f : 0.05f);
                            press++;
                        }
                        else if (t >= next - 0.2f) ram.LetGo();
                        if (ram.Hits != told) { told = ram.Hits; Debug.Log($"[Bench] fight combo: {told} hits, {ram.Move}"); }
                    }
                    yield return null;
                }
                recording = false;
                Report($"fight-{part}");
            }
            Finish(null);
        }

        private void Finish(string problem)
        {
            Done = true;
            var all = new StringBuilder("[Bench] done");
            if (problem != null) all.Append(": ").Append(problem);
            Debug.Log(all.ToString());
        }
    }
}
