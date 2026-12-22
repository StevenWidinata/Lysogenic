using System.Collections;
using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 22.4: a scripted first-timer. It plays the opening with a gamepad and knows only what's on the screen:
    /// the goal line and its arrow, the hint card, the prompt by the virus, the docking panel and the cells it can see.
    /// Breathed in, it has to find a cell its spike fits, scan it, dock, turn its spike until the panel says it fits,
    /// and slip out quietly; the goal line then moves on to taking the lungs.
    /// </summary>
    public sealed class FirstTimerTests
    {
        private string slotWas;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior focusWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-first-timer";
            SaveStore.Delete();
            pad = InputSystem.AddDevice<Gamepad>();
            focusWas = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            // A real player waits 40 s before the arrow; the first-timer is quicker to look lost.
            GoalLine.LostAfter = 4f;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GoalLine.LostAfter = 40f;
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = focusWas;
            Time.timeScale = 1f;
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator AFirstTimerGetsIntoTheirFirstCellFromWhatTheScreenSays()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 30f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));

            GameObject player = GameObject.FindWithTag("Player");
            var docker = player.GetComponent<DockingController>();
            var scanner = player.GetComponent<Scanner>();
            TutorialHints hints = Object.FindAnyObjectByType<TutorialHints>();
            GoalLine goal = GoalLine.Current;
            var bot = new Bot(pad, docker, scanner, hints, goal);

            // Breathed in: hands off, nothing on screen to read yet.
            while (BreathedIn.Current != null && BreathedIn.Current.Riding)
            {
                Assert.That(goal.Visible || hints.Showing != null, Is.False, "the opening breath says nothing");
                bot.Send(Vector2.zero, Vector2.zero);
                yield return null;
            }

            float start = Time.time;
            bool tookIt = false;
            while (Time.time - start < 150f)
            {
                bot.Step();
                yield return null;
                if (goal.Id == "take-lungs" && docker.State == DockingController.Phase.None && HostCell.InfectedCount >= 1)
                {
                    tookIt = true;
                    break;
                }
            }
            bot.Send(Vector2.zero, Vector2.zero);
            string story = string.Join("\n  ", bot.Seen);
            Assert.That(tookIt, Is.True, $"the first-timer never got into a cell in 150 s. What the screen said:\n  {story}");
            Assert.That(goal.Text, Is.EqualTo("Take the lungs: 1 of 14 cells."), story);
            Assert.That(bot.Seen.Exists(s => s.StartsWith("goal: Find a cell")), Is.True, "the goal told it what to look for");
            Debug.Log($"[Lysogenic] First-timer took a cell in {Time.time - start:0} s. What the screen said:\n  {story}");
        }

        /// <summary>
        /// Phase 22.5: the same first-timer, playing on for up to ten minutes. It does what the prompts tell it to: grows
        /// the spike a cell asked for, swaps to it, bursts a cell for copies, breaks out when swallowed, and takes three cells.
        /// The mutation tree is drawn with IMGUI, which a headless run doesn't draw, so its Buy button is pressed through
        /// <see cref="MutationScreen.BuySelected"/>; the browser check walks the tree with a pad.
        /// </summary>
        [UnityTest, Timeout(900000)]
        public IEnumerator AFirstTimerPlaysTheFirstTenMinutes()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 30f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));

            GameObject player = GameObject.FindWithTag("Player");
            var docker = player.GetComponent<DockingController>();
            GoalLine goal = GoalLine.Current;
            var bot = new Bot(pad, docker, player.GetComponent<Scanner>(), Object.FindAnyObjectByType<TutorialHints>(), goal)
            {
                PlaysOn = true,
                Target = player.GetComponent<Lysogenic.Immune.ImmuneTarget>(),
            };

            float start = Time.unscaledTime;
            bool done = false;
            // Four minutes without taking a cell is stuck: no need to sit out the ten.
            while (Time.unscaledTime - start < 600f && Time.unscaledTime - bot.LastProgress < 240f)
            {
                if (BreathedIn.Current != null && BreathedIn.Current.Riding) bot.Send(Vector2.zero, Vector2.zero);
                else bot.Step();
                yield return null;
                var got = System.Text.RegularExpressions.Regex.Match(goal.Text ?? "", @"Take the lungs: (\d+) of");
                if (docker.State == DockingController.Phase.None && got.Success && int.Parse(got.Groups[1].Value) >= 3
                    && bot.Grew && bot.Bursts > 0)
                {
                    done = true;
                    break;
                }
            }
            bot.Send(Vector2.zero, Vector2.zero);
            string story = string.Join("\n  ", bot.Seen);
            Debug.Log($"[Lysogenic] First-timer played {Time.unscaledTime - start:0} s, grew a spike: {bot.Grew}, bursts: {bot.Bursts}, "
                + $"swallowed: {bot.Swallowed}. What the screen said:\n  {story}");
            Assert.That(done, Is.True, $"three cells, a new spike and copies in ten minutes. What the screen said:\n  {story}");
        }

        /// <summary>Reads the screen, presses the pad.</summary>
        private sealed class Bot
        {
            public readonly List<string> Seen = new();
            private readonly Gamepad pad;
            private readonly DockingController docker;
            private readonly Scanner scanner;
            private readonly TutorialHints hints;
            private readonly GoalLine goal;
            private readonly HashSet<HostCell> notForMe = new();
            private string lastGoal, lastHint, lastPrompt;
            private bool rtWasDown, fitWas;
            private float sweep = 1f, sweepSince, lookPhase;
            private HostCell chosen;

            /// <summary>Plays on after the first cell: mutates, swaps spikes and bursts cells.</summary>
            public bool PlaysOn;
            public Lysogenic.Immune.ImmuneTarget Target;
            public bool Grew;
            public int Bursts, Swallowed;
            public float LastProgress = Time.unscaledTime;
            private ReceptorShape? askedFor, swapTo;
            private bool needsCopies, wasSwallowed, wasInside;
            private int cellsIn;
            private float insideSince, nextTap;
            private readonly float born = Time.unscaledTime;

            public Bot(Gamepad pad, DockingController docker, Scanner scanner, TutorialHints hints, GoalLine goal)
            {
                this.pad = pad;
                this.docker = docker;
                this.scanner = scanner;
                this.hints = hints;
                this.goal = goal;
            }

            private void Note(ref string last, string now, string label)
            {
                if (now == last) return;
                last = now;
                if (!string.IsNullOrEmpty(now)) Seen.Add($"{(PlaysOn ? $"{Time.unscaledTime - born:0}s " : "")}{label}: {Strip(now)}");
            }

            private static string Strip(string s) => System.Text.RegularExpressions.Regex.Replace(s, "<[^>]+>", "");

            public void Step()
            {
                Note(ref lastGoal, goal.Visible ? goal.Text : null, "goal");
                Note(ref lastHint, hints.ShowingText, "hint");
                Note(ref lastPrompt, docker.Prompt, "prompt");
                Camera cam = Camera.main;

                if (PlaysOn)
                {
                    // "Swallowed! Mash X to break out".
                    bool swallowed = Target != null && Target.IsSwallowed;
                    if (swallowed && !wasSwallowed) { Swallowed++; Did("swallowed"); }
                    wasSwallowed = swallowed;
                    if (swallowed) { Tap(GamepadButton.West, 0.12f); return; }
                    bool inside = docker.State == DockingController.Phase.Inside;
                    if (inside && !wasInside) { insideSince = LastProgress = Time.unscaledTime; cellsIn++; Did($"inside cell {cellsIn}"); }
                    // Out again, with a new spike or copies: cells it gave up on may do now.
                    if (!inside && wasInside) notForMe.Clear();
                    wasInside = inside;
                    if (inside) { InsideACell(); return; }
                    // The goal line names the spike to swap to, and where.
                    var swap = System.Text.RegularExpressions.Regex.Match(goal.Text ?? "", @"Swap to your (\w+) spike in a resting cell");
                    swapTo = swap.Success ? System.Enum.Parse<ReceptorShape>(swap.Groups[1].Value) : swapTo;
                    if (docker.IsRestingInside)
                    {
                        if (swapTo != null && docker.Spike != swapTo.Value)
                        {
                            if (Tap(GamepadButton.DpadUp, 0.5f)) Did($"swapping to a {swapTo} spike in a resting cell");
                            return;
                        }
                        swapTo = null;
                        notForMe.Clear();
                        chosen = null;
                        Tap(GamepadButton.RightTrigger, 0.5f);
                        return;
                    }
                    if (docker.IsResting) { Send(Vector2.zero, Vector2.zero); return; }
                    if (swapTo != null && (docker.Prompt ?? "").Contains("rest in the")) { Tap(GamepadButton.RightTrigger, 0.5f); return; }
                    // It can see the resting cell the goal is about: go to its door.
                    if (swapTo != null && !goal.Pointing && VisibleRest(Camera.main, out Vector3 door))
                    {
                        Vector2 look = AimAt(Camera.main, door);
                        Send(look.magnitude < 0.25f ? new Vector2(0f, 0.8f) : Vector2.zero, look);
                        return;
                    }
                }

                switch (docker.State)
                {
                    case DockingController.Phase.Docking:
                        // The panel says "It fits" or "Turn your spike": sweep until it fits, back up gently on an overshoot.
                        if (docker.Fits) { fitWas = true; Send(Vector2.zero, Vector2.zero); return; }
                        if (fitWas) { sweep = -sweep * 0.5f; fitWas = false; sweepSince = Time.time; }
                        if (Time.time - sweepSince > 4f) { sweep = Mathf.Sign(-sweep) * 0.6f; sweepSince = Time.time; }
                        Send(new Vector2(Mathf.Clamp(sweep, -0.6f, 0.6f), 0f), Vector2.zero);
                        return;
                    case DockingController.Phase.Entering:
                        Send(Vector2.zero, Vector2.zero);
                        return;
                    case DockingController.Phase.Inside:
                        // The panel offers Hide (quiet) and Burst: a first-timer slips out quietly.
                        Send(Vector2.zero, Vector2.zero, rt: true);
                        return;
                }

                string prompt = docker.Prompt ?? "";
                if (prompt.Contains("dock with"))
                {
                    sweep = 0.6f;
                    sweepSince = Time.time;
                    fitWas = false;
                    Send(Vector2.zero, Vector2.zero, rt: true);
                    return;
                }
                // A cell under the crosshair that the prompt says needs scanning first: hold the scan button on it.
                HostCell aimed = scanner.Target as HostCell;
                if (aimed != null && prompt.Contains("Scan the"))
                {
                    Send(Vector2.zero, AimAt(cam, scanner.TargetCentre) * 0.5f, lt: true);
                    return;
                }
                if (PlaysOn)
                {
                    var asks = System.Text.RegularExpressions.Regex.Match(prompt, @"Its receptor is a (\w+)");
                    if (asks.Success) askedFor = System.Enum.Parse<ReceptorShape>(asks.Groups[1].Value);
                    if (prompt.Contains("virions at once")) needsCopies = true;
                }
                // The prompt names a reason this cell won't do (another receptor, it needs copies): try another.
                if (docker.Candidate != null && prompt.Length > 0 && !prompt.Contains("Scan the")) notForMe.Add(docker.Candidate);
                if (chosen != null && (notForMe.Contains(chosen) || chosen.State != HostCell.CellState.Healthy)) chosen = null;

                // A cell it can see: swim to it, keeping it in the middle of the screen.
                chosen ??= VisibleCell(cam);
                if (chosen != null && !goal.Pointing)
                {
                    Vector2 look = AimAt(cam, chosen.transform.position);
                    bool centred = look.magnitude < 0.25f;
                    Send(centred ? new Vector2(0f, 0.8f) : Vector2.zero, look);
                    return;
                }
                // Lost: follow the arrow.
                if (goal.Pointing)
                {
                    chosen = null;
                    Vector2 look = Steer(goal.ArrowScreen);
                    bool ahead = goal.WaypointOnScreen && look.magnitude < 0.35f;
                    Send(ahead ? new Vector2(0f, 1f) : Vector2.zero, look);
                    return;
                }
                // Nothing to go on: look around slowly.
                lookPhase += Time.deltaTime;
                Send(Vector2.zero, new Vector2(0.45f, 0.35f * Mathf.Sin(lookPhase * 0.8f)));
            }

            private static bool VisibleRest(Camera cam, out Vector3 door)
            {
                door = default;
                float best = 30f;
                foreach (Lysogenic.World.RestingCell r in Lysogenic.World.RestingCell.All)
                {
                    Vector3 v = cam.WorldToViewportPoint(r.Door.position);
                    float d = Vector3.Distance(cam.transform.position, r.Door.position);
                    if (v.z <= 0f || v.x < 0.02f || v.x > 0.98f || v.y < 0.02f || v.y > 0.98f || d >= best) continue;
                    best = d;
                    door = r.Door.position;
                }
                return best < 30f;
            }

            private void Did(string what) => Seen.Add($"{Time.unscaledTime - born:0}s > {what}");

            /// <summary>The panel inside a cell: spend material on the spike a cell asked for, swap to it, then burst or hide.</summary>
            private void InsideACell()
            {
                MutationScreen tree = MutationScreen.Current;
                if (tree != null && tree.IsOpen)
                {
                    Mutation picked = MutationTree.Find(tree.Selected);
                    if (askedFor != null && !Genome.HasSpike(askedFor.Value) && picked != null && picked.Name == $"{askedFor} spike" && tree.BuySelected())
                    {
                        Grew = true;
                        Did($"grew a {picked.Name}");
                    }
                    // "B to close": the d-pad moves the ring in here.
                    Tap(GamepadButton.East, 0.4f);
                    return;
                }
                // Time to read the panel.
                if (Time.unscaledTime - insideSince < 1f) { Send(Vector2.zero, Vector2.zero); return; }
                if (askedFor != null && !Genome.HasSpike(askedFor.Value))
                {
                    Mutation wanted = new List<Mutation>(MutationTree.All).Find(m => m.Name == $"{askedFor} spike");
                    if (wanted != null && Genome.Check(wanted.Id) == Genome.Verdict.Ok) { Tap(GamepadButton.DpadDown, 0.4f); return; }
                }
                else if (askedFor != null && docker.Spike != askedFor.Value)
                {
                    if (Tap(GamepadButton.DpadUp, 0.4f)) Did($"swapping to a {askedFor} spike");
                    return;
                }
                // Quietly the first time; then a prompt asked for copies, or it tries the other choice the panel offers.
                if (needsCopies || (cellsIn > 1 && Bursts == 0))
                {
                    if (Tap(GamepadButton.North, 0.4f)) { Bursts++; needsCopies = false; Did("burst it"); }
                    return;
                }
                Tap(GamepadButton.RightTrigger, 0.4f);
            }

            /// <summary>Press a button for a frame, no more often than every <paramref name="every"/> seconds. True on the press.</summary>
            private bool Tap(GamepadButton button, float every)
            {
                if (Time.unscaledTime < nextTap) { Send(Vector2.zero, Vector2.zero); return false; }
                nextTap = Time.unscaledTime + every;
                var state = new GamepadState();
                if (button == GamepadButton.RightTrigger) state.rightTrigger = 1f;
                else state = state.WithButton(button);
                InputSystem.QueueStateEvent(pad, state);
                return true;
            }

            /// <summary>The nearest healthy cell in view, not hidden behind tissue, that it hasn't ruled out.</summary>
            private HostCell VisibleCell(Camera cam)
            {
                HostCell best = null;
                float bd = 22f;
                foreach (HostCell c in HostCell.Cells)
                {
                    if (c.State != HostCell.CellState.Healthy || c.IsJackpot || notForMe.Contains(c)) continue;
                    Vector3 v = cam.WorldToViewportPoint(c.transform.position);
                    if (v.z <= 0f || v.x < 0.05f || v.x > 0.95f || v.y < 0.05f || v.y > 0.95f) continue;
                    float d = Vector3.Distance(cam.transform.position, c.transform.position);
                    if (d >= bd) continue;
                    if (Physics.Linecast(cam.transform.position, c.transform.position, out RaycastHit hit)
                        && hit.collider.GetComponentInParent<HostCell>() != c && hit.distance < d - 1.5f) continue;
                    bd = d;
                    best = c;
                }
                return best;
            }

            /// <summary>Right stick to bring a world point to the middle of the screen.</summary>
            private static Vector2 AimAt(Camera cam, Vector3 world)
            {
                Vector3 v = cam.WorldToViewportPoint(world);
                if (v.z < 0f) return new Vector2(1f, 0f);
                return Vector2.ClampMagnitude(new Vector2((v.x - 0.5f) * 3f, (v.y - 0.5f) * 3f), 1f);
            }

            /// <summary>Right stick towards the arrow, which is drawn in GUI coordinates (y down).</summary>
            private static Vector2 Steer(Vector2 gui)
            {
                Vector2 off = new((gui.x / Screen.width - 0.5f) * 3f, (0.5f - gui.y / Screen.height) * 3f);
                return Vector2.ClampMagnitude(off, 1f);
            }

            public void Send(Vector2 move, Vector2 look, bool rt = false, bool lt = false)
            {
                // A tap: down this frame, up the next, so a held instruction doesn't count as one long press.
                bool rtDown = rt && !rtWasDown;
                rtWasDown = rtDown;
                InputSystem.QueueStateEvent(pad, new GamepadState
                {
                    leftStick = move,
                    rightStick = look,
                    rightTrigger = rtDown ? 1f : 0f,
                    leftTrigger = lt ? 1f : 0f,
                });
            }
        }
    }
}
