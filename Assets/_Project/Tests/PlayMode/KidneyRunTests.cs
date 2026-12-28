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
    /// <summary>Phase 29.4: the filtration chase, the kidneys' finale.</summary>
    public sealed class KidneyRunTests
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
            SaveStore.Slot = "playmode-kidney-run-test";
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
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItWaitsForTheCellsThenTheSifterThenTheGlomerulus()
        {
            yield return IntoTheKidneys();
            KidneyRun run = KidneyRun.Current;
            Assert.That(SizeFilter.Filters.Count, Is.EqualTo(4), "the chase's own filters are away");
            Put(KidneyPart.RenalVein);
            Take(10);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(KidneyRun.Phase.Spreading), "10 of 18 isn't enough");
            Assert.That(GoalLine.Current.Text, Does.Contain("10 of 11"));
            Take(1);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(KidneyRun.Phase.WaitingForBoss));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("find-sifter"));
            Sifter.Current.Pop();
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(KidneyRun.Phase.Ready));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("kidney-run-ready"));
            yield return new WaitForSeconds(1f);
            Assert.That(run.State, Is.EqualTo(KidneyRun.Phase.Ready), "for as long as you like");
            Put(KidneyPart.Glomerulus);
            yield return Until(() => run.State == KidneyRun.Phase.Running, "it starts", 1f);
            Assert.That(run.Gap, Is.GreaterThan(8f), "with a head start");
            Assert.That(SizeFilter.Filters.Count, Is.EqualTo(6));
            yield return null;
            Assert.That(GoalLine.Current.Id, Is.EqualTo("kidney-run"));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AheadOfTheFloodFollowingTheGoalLine([Values("virus", "shape-shifter", "bacterium")] string species)
        {
            yield return StartTheRun(species);
            KidneyRun run = KidneyRun.Current;
            var you = Swimmer().GetComponent<ImmuneTarget>();
            float took = 0f, least = 99f, pressed = -10f, noted = -10f;
            int presses = 0;
            var trail = new System.Text.StringBuilder();
            for (; run.State == KidneyRun.Phase.Running && took < 150f; took += Time.deltaTime)
            {
                Vector3 at = Swimmer().transform.position;
                Aim(Ahead(at, GoalLine.Current.Target.Value));
                // It takes a moment to read each filter, as you would.
                SizeFilter filter = SizeFilter.Blocking(at);
                if (filter != null && Ahead(at, GoalLine.Current.Target.Value) is var next && Vector3.Dot(next - at, filter.transform.position - at) > 0f && took - pressed > 0.6f)
                {
                    pressed = took;
                    presses++;
                    InputSystem.QueueStateEvent(pad, new GamepadState(UnityEngine.InputSystem.LowLevel.GamepadButton.DpadUp) { leftStick = Vector2.up });
                }
                least = Mathf.Min(least, run.Gap);
                bool slow = took > 1.5f && Swimmer().Velocity.magnitude < 3f;
                if (took - noted > (slow ? 0.5f : 4f)) { noted = took; trail.Append($"{took:0.0}s {KidneyRoute.Current.PartAt(at)} {BodySize.Now} gap {run.Gap:0}{(slow ? $" SLOW at {at}, struck by {you.LastStruckBy}, {you.Stuck} stuck" : "")}; "); }
                yield return null;
            }
            Send(Vector2.zero);
            Debug.Log($"[Lysogenic] The {species} outswam the flood in {took:0.0} s with never less than {least:0} m, {presses} changes, caught {run.Caught} times, popped {you.Pops}. {trail}");
            Assert.That(run.State, Is.EqualTo(KidneyRun.Phase.Done), $"after {took:0} s, caught {run.Caught}. {trail}");
            Assert.That(run.Caught, Is.EqualTo(0), "swimming on and changing in time is enough");
            Assert.That(least, Is.InRange(2f, 13f), "a chase, but a fair one");
            Assert.That(presses, Is.EqualTo(5), "small, big, small, big, small");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ItWashesYouBackOneChamberForAPlateAndPoppingStartsItOver()
        {
            yield return StartTheRun("virus");
            KidneyRun run = KidneyRun.Current;
            var plates = Swimmer().GetComponent<ShellPlates>();
            yield return new WaitForSeconds(1f);
            Vector3 spot = KidneyRoute.Current.Tube(KidneyPart.DescendingLimb).Path.Evaluate(12f).Position;
            int full = plates.Current;
            Swimmer().Teleport(spot);
            yield return Until(() => run.Caught == 1, "it catches you", 25f, () => { if (run.Caught == 0) Swimmer().Teleport(spot); });
            Assert.That(plates.Current, Is.EqualTo(full - 1));
            Assert.That(plates.LastHitBy, Is.EqualTo(KidneyRun.FloodSource));
            Assert.That(run.State, Is.EqualTo(KidneyRun.Phase.Running), "it goes on");
            yield return null;
            Assert.That(KidneyRoute.Current.PartAt(Swimmer().transform.position), Is.EqualTo(KidneyPart.Capsule), "back in the last chamber");
            yield return null;
            Assert.That(run.Gap, Is.GreaterThan(8f), "with a new head start");

            var you = Swimmer().GetComponent<ImmuneTarget>();
            bool hit = false;
            yield return Until(() => hit, "a hit lands once you're not safe any more", 5f, () => hit = hit || you.Strike(99, "Test", spot, 0f));
            yield return Until(() => run.State == KidneyRun.Phase.Ready, "popped: it waits at the start", 5f);
            Assert.That(run.Misses, Is.EqualTo(1));
            Assert.That(SizeFilter.Filters.Count, Is.EqualTo(4));
            Put(KidneyPart.Glomerulus);
            yield return new WaitForSeconds(KidneyRunMath.Breather - 2f);
            Assert.That(run.State, Is.EqualTo(KidneyRun.Phase.Ready), "a moment to get your breath back");
            yield return Until(() => run.State == KidneyRun.Phase.Running, "then it comes again", 3f);
            Assert.That(GameSession.Current.IsOrganFinished(BodyAtlas.Kidneys), Is.False);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator YouHearTheKidneysAndTheFloodComingCloser()
        {
            yield return StartTheRun("virus");
            KidneyRun run = KidneyRun.Current;
            var sounds = Object.FindAnyObjectByType<HeartbeatSound>();
            Assert.That(sounds.Where, Is.EqualTo(HeartbeatSound.Place.Kidneys));
            Assert.That(HeartMusic.Current.Theme, Is.EqualTo(MusicScore.Theme.Kidneys));
            Assert.That(BodySoundMath.Flood(3f), Is.GreaterThan(BodySoundMath.Flood(12f)).And.LessThan(0.8f));
            yield return Until(() => sounds.Flood.volume > 0.1f, "you hear it from the start", 2f);
            float first = sounds.Flood.volume;
            // Not moving: it comes.
            yield return Until(() => run.Gap < 5f, "it comes", 10f);
            Assert.That(sounds.Flood.volume, Is.GreaterThan(first + 0.1f), "louder as it comes");
            Assert.That(sounds.Bed.clip.name, Is.EqualTo("kidney_bed_loop"));
            Put(KidneyPart.RenalVein);
            yield return Until(() => run.State == KidneyRun.Phase.Done, "done", 2f);
            yield return Until(() => sounds.Flood.volume < 0.01f, "and then it's gone", 2f);
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator LettingItGoByWhileHeldStartsItOverForFree()
        {
            yield return StartTheRun("virus");
            KidneyRun run = KidneyRun.Current;
            var plates = Swimmer().GetComponent<ShellPlates>();
            int full = plates.Current;
            // Out of the first chamber, or it would start again at once.
            Vector3 spot = KidneyRoute.Current.Tube(KidneyPart.DescendingLimb).Path.Evaluate(12f).Position;
            var cell = new GameObject("Holds you").transform;
            cell.position = spot;
            Swimmer().Teleport(spot);
            Swimmer().HoldAt(cell);
            yield return Until(() => run.State == KidneyRun.Phase.Ready, "it went by", 25f);
            Assert.That((run.Misses, run.Caught, plates.Current), Is.EqualTo((1, 0, full)));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator BackInTheBloodTheKidneysAreYoursAndYouCanChangeSizeAnywhere()
        {
            yield return StartTheRun("virus");
            GameSession session = GameSession.Current;
            Put(KidneyPart.RenalVein);
            yield return Until(() => KidneyRun.Current.State == KidneyRun.Phase.Done, "done", 2f);
            Assert.That(session.IsOrganFinished(BodyAtlas.Kidneys), Is.True);
            yield return null;
            yield return null;
            Assert.That(Object.FindAnyObjectByType<KidneyHud>().Showing, Does.Contain("yours"));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("kidneys-taken"));
            session.Travel("Zone_Bloodstream", "from-kidneys");
            yield return UntilZone(session, "Zone_Bloodstream");
            Assert.That(BodySize.Now, Is.EqualTo(Size.Usual));
            Assert.That(BodySize.Change(), Is.True, "in the other zones too");
            Assert.That(GoalLine.Current.Text, Does.Contain("brain"));
            session.Travel("Zone_Kidneys", "from-bloodstream");
            yield return UntilZone(session, "Zone_Kidneys");
            yield return new WaitForSeconds(0.5f);
            Assert.That(KidneyRun.Current.State, Is.EqualTo(KidneyRun.Phase.Done), "it doesn't start over");
        }

        // ---- Playing it ----

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static void Put(KidneyPart part) => Swimmer().Teleport(KidneyRoute.Current.Chamber(part).transform.position);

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
            yield return IntoTheKidneys();
            if (species != "virus") PlayerSpecies.Restore(species, 0f);
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None))
                if (a is not Boss) a.gameObject.SetActive(false);
            Take(11);
            Put(KidneyPart.RenalVein);
            Sifter.Current.Pop();
            yield return Until(() => KidneyRun.Current.State == KidneyRun.Phase.Ready, "ready", 2f);
            Put(KidneyPart.Glomerulus);
            yield return Until(() => KidneyRun.Current.State == KidneyRun.Phase.Running, "it starts", 5f);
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
            map ??= RouteMap.FromScene(SceneManager.GetSceneByName("Zone_Kidneys"));
            List<Vector3> way = map.Route(from, to);
            return way.Count == 0 ? to : RouteMap.PointAlong(way, 6f);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Assert.That(done(), Is.True, what);
        }

        private IEnumerator IntoTheKidneys()
        {
            map = null;
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToKidneys();
            yield return UntilZone(session, "Zone_Kidneys");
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
