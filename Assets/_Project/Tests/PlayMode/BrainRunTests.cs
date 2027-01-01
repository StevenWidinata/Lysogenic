using System.Collections;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Dev;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 30.4: breaking out through the barrier, the brain's finale.</summary>
    public sealed class BrainRunTests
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
            SaveStore.Slot = "playmode-brain-run-test";
            SaveStore.Delete();
            pad = InputSystem.AddDevice<Gamepad>();
            focusWas = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = focusWas;
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            yield return SceneReset.ToEmpty();
            Zone.AlertGain = 1f;
            FoodChest.Worth = 1;
            ImmuneTarget.Quiet = 1f;
            Lysogenic.Species.SpeciesAbilities.SkillWait = 1f;
            BodySize.Everywhere = false;
            Zone.Calming = 1f;
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItWaitsForTheCellsThenThePrunerThenTheCortex()
        {
            yield return IntoTheBrain();
            Quiet();
            BrainRun run = BrainRun.Current;
            Put(BrainPart.Hippocampus);
            Take(11);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(BrainRun.Phase.Spreading), "11 of 20 isn't enough");
            Assert.That(GoalLine.Current.Text, Does.Contain("11 of 12"));
            Take(1);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(BrainRun.Phase.WaitingForBoss));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("find-pruner"));
            Pruner.Current.Pop();
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(BrainRun.Phase.Ready));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("brain-run-ready"));
            Assert.That(OutIsClear(), Is.True, "the way out is open until it starts");
            Put(BrainPart.Cortex);
            yield return Until(() => run.State == BrainRun.Phase.Running, "it starts", 1f);
            yield return null;
            yield return new WaitForFixedUpdate();
            Assert.That(OutIsClear(), Is.False, "the barrier is shut");
            Assert.That(GoalLine.Current.Id, Is.EqualTo("barrier-round"));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator RoundTheLoopThreeTimesAndOutFollowingTheGoalLine([Values("virus", "shape-shifter", "bacterium")] string species)
        {
            yield return StartTheRun(species);
            BrainRun run = BrainRun.Current;
            var you = Swimmer().GetComponent<ImmuneTarget>();
            float took = 0f, noted = -10f, pressed = -10f;
            var trail = new System.Text.StringBuilder();
            for (; run.State == BrainRun.Phase.Running && took < 240f; took += Time.deltaTime)
            {
                SwimController swim = Swimmer();
                Vector3 at = swim.transform.position, goal = GoalLine.Current.Target.Value;
                if (took - noted > 6f) { noted = took; trail.Append($"{took:0}s {BrainRoute.Current.PartAt(at)} broken {run.Broken} spark {run.Spark:0}; "); }
                if (swim.Riding != null) Send(Vector2.zero);
                else if (NerveSignal.Of(swim.NearbyRide) != null && run.Spark < BrainRunMath.SparkSeconds - 1.5f && !run.IsOpen && took - pressed > 0.5f && !(run.Spark > 0f && BrainRoute.Current.ByTheBarrier(at)))
                {
                    pressed = took;
                    InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = 1f });
                }
                else if (NerveToCatch(at) is { } hillock) { if ((hillock - at).magnitude > 1.5f) Aim(hillock); else Send(Vector2.zero); }
                else if (run.Spark > 0f && BrainRoute.Current.ByTheBarrier(at) && !run.IsOpen) ToTheBarrier(run, at);
                else Aim(Ahead(at, goal));
                yield return null;
            }
            Send(Vector2.zero);
            Debug.Log($"[Lysogenic] The {species} broke out of the brain in {took:0.0} s, {run.Snipped} sparks snipped, {run.Mended} seams mended, popped {you.Pops}. {trail}");
            Assert.That(run.State, Is.EqualTo(BrainRun.Phase.Done), $"after {took:0} s, {run.Broken} broken, {run.Snipped} snipped, {run.Mended} mended. {trail}");
            Assert.That(run.Mended, Is.EqualTo(0), "there's time to go round");
            Assert.That(took, Is.InRange(50f, 200f));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator AGuardSnipsASparkASeamMendsAndPoppingStartsItOver()
        {
            yield return StartTheRun("virus");
            BrainRun run = BrainRun.Current;
            // Against it with no spark, nothing happens.
            Swimmer().Teleport(InFront(run, 1.2f));
            yield return new WaitForSeconds(0.3f);
            Assert.That(run.Broken, Is.EqualTo(0));

            yield return RideToTheEnd();
            float had = run.Spark;
            yield return Until(() => run.Snipped == 1, "a guard snips at it", 3f, () => Swimmer().Teleport(run.GuardAt(0)));
            Assert.That(run.Spark, Is.InRange(1f, had - BrainRunMath.SnipSeconds + 0.1f), "some of it, not all");
            yield return Until(() => run.Spark <= 0f, "more touches take it all", 6f, () => Swimmer().Teleport(run.GuardAt(0)));
            Assert.That(run.Broken, Is.EqualTo(0));

            yield return RideToTheEnd();
            Swimmer().Teleport(InFront(run, 1.2f));
            yield return Until(() => run.Broken == 1, "a seam breaks", 1f);
            Assert.That(run.Spark, Is.EqualTo(0f), "one spark, one seam");
            yield return null;
            yield return null;
            Assert.That(GoalLine.Current.Id, Is.EqualTo("barrier-round"));
            Vector3 there = BrainRoute.Current.Tube(BrainPart.PerforantPath).Path.Evaluate(0f).Position;
            Assert.That(Vector3.Distance(GoalLine.Current.Target.Value, there), Is.LessThan(1f), "back round, not through the wall");
            Assert.That(Object.FindAnyObjectByType<BrainHud>().Showing, Does.Contain("1 of 3"));

            Put(BrainPart.Hippocampus);
            Time.timeScale = 8f;
            yield return Until(() => run.Mended == 1, "it mends", BrainRunMath.MendSeconds + 5f);
            Time.timeScale = 1f;
            Assert.That(run.Broken, Is.EqualTo(0));

            var you = Swimmer().GetComponent<ImmuneTarget>();
            yield return Until(() => you.Pops > 0, "you pop", 20f, () => you.Strike(1, "a test", you.transform.position, 0f));
            yield return Until(() => run.State == BrainRun.Phase.Ready, "it waits again", 8f);
            Assert.That(run.Misses, Is.EqualTo(1));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator BreakingOutTakesTheBrainForGood()
        {
            yield return StartTheRun("virus");
            BrainRun run = BrainRun.Current;
            GameSession session = GameSession.Current;
            for (int i = 1; i <= BrainRunMath.Seams; i++)
            {
                yield return RideToTheEnd();
                Swimmer().Teleport(InFront(run, 1.2f));
                yield return Until(() => run.Broken == i, $"seam {i}", 1f);
            }
            Assert.That(run.IsOpen, Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(OutIsClear(), Is.True);
            Put(BrainPart.Sinus);
            yield return Until(() => run.State == BrainRun.Phase.Done, "done", 2f);
            Assert.That(session.IsOrganFinished(BodyAtlas.Brain), Is.True);
            Assert.That(Zone.Calming, Is.EqualTo(BrainRunMath.CalmAfter));
            yield return null;
            yield return null;
            Assert.That(Object.FindAnyObjectByType<BrainHud>().Showing, Does.Contain("yours"));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("brain-taken"));
            session.Travel("Zone_Bloodstream", "from-brain");
            yield return UntilZone(session, "Zone_Bloodstream");
            Assert.That(GoalLine.Current.Text, Does.Contain("Every organ"));
            session.Travel("Zone_Brain", "from-bloodstream");
            yield return UntilZone(session, "Zone_Brain");
            yield return new WaitForSeconds(0.5f);
            Assert.That(BrainRun.Current.State, Is.EqualTo(BrainRun.Phase.Done), "it doesn't start over");
            Assert.That(OutIsClear(), Is.True);
        }

        // ---- Playing it ----

        /// <summary>Nothing solid from the middle of the cortex into the vein.</summary>
        private static bool OutIsClear()
        {
            Vector3 from = BrainRoute.Current.Chamber(BrainPart.Cortex).transform.position, to = BrainRoute.Current.Tube(BrainPart.BridgingVein).Path.Evaluate(6f).Position;
            foreach (RaycastHit hit in Physics.RaycastAll(from, to - from, Vector3.Distance(from, to), ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.name == "Blood-Brain Barrier") return false;
            return true;
        }

        private static Vector3 InFront(BrainRun run, float off)
        {
            Vector3 cortex = BrainRoute.Current.Chamber(BrainPart.Cortex).transform.position;
            return run.BarrierAt + (cortex - run.BarrierAt).normalized * off;
        }

        private IEnumerator RideToTheEnd()
        {
            NerveSignal signal = null;
            foreach (NerveSignal s in NerveSignal.Signals) if (s.Nerve == BrainRoute.Current.Tube(BrainPart.Radiation)) signal = s;
            yield return Until(() => signal.State == NerveSignal.Phase.Resting, "it goes by", 12f);
            yield return Until(() => Swimmer().Riding == signal.Ride, "you grab it", 5f, () =>
            {
                Swimmer().Teleport(signal.Nerve.Path.Evaluate(0f).Position);
                bool press = NerveSignal.Of(Swimmer().NearbyRide) == signal && Time.frameCount % 4 == 0;
                InputSystem.QueueStateEvent(pad, new GamepadState { rightTrigger = press ? 1f : 0f });
            });
            Send(Vector2.zero);
            yield return Until(() => Swimmer().Riding == null, "it lets you go", 12f);
            yield return Until(() => BrainRun.Current.Spark > 0f, "you keep its spark", 1f);
        }

        /// <summary>Where the next nerve on the way round begins, if you're in the room it starts from and need its signal.</summary>
        private static Vector3? NerveToCatch(Vector3 at)
        {
            BrainRun run = BrainRun.Current;
            if (run.IsOpen) return null;
            BrainPart next;
            switch (BrainRoute.Current.PartAt(at))
            {
                case BrainPart.Cortex or BrainPart.BridgingVein when run.Spark <= 0f: next = BrainPart.PerforantPath; break;
                case BrainPart.Hippocampus: next = BrainPart.Fornix; break;
                case BrainPart.Thalamus: next = BrainPart.Radiation; break;
                default: return null;
            }
            return BrainRoute.Current.Tube(next).Path.Evaluate(0f).Position;
        }

        /// <summary>As a player would: stop short of the guards until there's a gap, then go for the middle.</summary>
        private void ToTheBarrier(BrainRun run, Vector3 at)
        {
            Vector3 cortex = BrainRoute.Current.Chamber(BrainPart.Cortex).transform.position, wall = run.BarrierAt, dir = (wall - cortex).normalized;
            float before = Vector3.Dot(wall - at, dir), aside = Vector3.ProjectOnPlane(wall - at, dir).magnitude;
            if (before > BrainRunMath.GuardsOff + 3.5f || aside > 1.5f && before > BrainRunMath.GuardsOff + 1.8f) { Aim(wall - dir * (BrainRunMath.GuardsOff + 3f)); return; }
            float speed = Swimmer().TopSpeed;
            // With all four of them out there's rarely a wide gap. Go anyway before the spark is gone: a touch only costs some of it.
            bool gap = true, last = run.Spark < BrainRunMath.SnipSeconds + 2.5f;
            Vector3 middle = wall - dir * BrainRunMath.GuardsOff;
            if (!last && before > BrainRunMath.GuardsOff + 1.5f)
                for (float t = Mathf.Max(0f, (before - BrainRunMath.GuardsOff - 2f) / speed); t < (before - BrainRunMath.GuardsOff + 2f) / speed + 0.4f; t += 0.05f)
                    for (int i = 0; i < BrainRunMath.GuardsFor(run.Broken); i++) gap &= Vector3.Distance(run.GuardAt(i, t), middle) > BrainRunMath.GuardReach + 0.3f;
            if (gap) Aim(wall); else Send(Vector2.zero);
        }

        private static void Quiet()
        {
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None))
                if (a is not Boss) a.gameObject.SetActive(false);
        }

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static void Put(BrainPart part) => Swimmer().Teleport(BrainRoute.Current.Chamber(part).transform.position);

        private static void Take(int cells)
        {
            foreach (HostCell c in HostCell.Cells)
            {
                if (cells == 0) return;
                if (c.InfectBySwarm()) cells--;
            }
            Assert.That(cells, Is.EqualTo(0));
        }

        private IEnumerator StartTheRun(string species)
        {
            yield return IntoTheBrain();
            if (species != "virus") PlayerSpecies.Restore(species, 0f);
            Quiet();
            Take(12);
            Put(BrainPart.Hippocampus);
            Pruner.Current.Pop();
            yield return Until(() => BrainRun.Current.State == BrainRun.Phase.Ready, "ready", 2f);
            Put(BrainPart.Cortex);
            yield return Until(() => BrainRun.Current.State == BrainRun.Phase.Running, "it starts", 5f);
        }

        private void Aim(Vector3 at)
        {
            var cam = Object.FindAnyObjectByType<Lysogenic.Cameras.ThirdPersonCamera>();
            Vector3 dir = at - Swimmer().transform.position;
            cam.RequestLook(dir);
            Send(Vector3.Angle(cam.transform.forward, dir) < 25f ? Vector2.up : Vector2.zero);
        }

        private void Send(Vector2 stick) => InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = stick });

        private RouteMap map;

        private Vector3 Ahead(Vector3 from, Vector3 to)
        {
            map ??= RouteMap.FromScene(SceneManager.GetSceneByName("Zone_Brain"));
            List<Vector3> way = map.Route(from, to);
            return way.Count == 0 ? to : RouteMap.PointAlong(way, 6f);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Assert.That(done(), Is.True, what);
        }

        private IEnumerator IntoTheBrain()
        {
            map = null;
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToBrain();
            yield return UntilZone(session, "Zone_Brain");
        }

        private static IEnumerator UntilZone(GameSession session, string zone)
        {
            yield return null;
            for (float t = 0f; (session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            yield return null;
            yield return null;
        }
    }
}
