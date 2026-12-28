using System.Collections;
using System.Collections.Generic;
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
    /// <summary>
    /// Phase 27.5, the gut's finale: it waits for the cells and the Gardener, starts in the cecum, can be done by every
    /// species following the goal line, carries on after running out of time, and stays won.
    /// </summary>
    public sealed class GutRunTests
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
            SaveStore.Slot = "playmode-gut-run-test";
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
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItWaitsForTheCellsThenTheGardenerThenTheCecum()
        {
            yield return IntoTheGut();
            GutRun run = GutRun.Current;
            Put(GutPart.Duodenum);
            Take(13);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(GutRun.Phase.Spreading), "13 of 23 isn't enough");
            Assert.That(GoalLine.Current.Text, Does.Contain("13 of 14"));
            Take(1);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(GutRun.Phase.WaitingForBoss));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("find-gardener"));
            Gardener.Current.Pop();
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(GutRun.Phase.Ready));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("gut-run-ready"));
            yield return new WaitForSeconds(1f);
            Assert.That(run.State, Is.EqualTo(GutRun.Phase.Ready), "for as long as you like");
            Put(GutPart.Cecum);
            yield return Until(() => run.State == GutRun.Phase.Running, "it starts", 1f);
            Assert.That(PhagePack.Current.Following + PhagePack.Current.Eating, Is.GreaterThanOrEqualTo(1), "the phages are with you");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AllFivePatchesFollowingTheGoalLine([Values("virus", "shape-shifter", "bacterium")] string species)
        {
            yield return StartTheRun(species);
            GutRun run = GutRun.Current;
            var you = Swimmer().GetComponent<ImmuneTarget>();
            float took = 0f, least = 99f;
            for (; run.State == GutRun.Phase.Running && took < 180f; took += Time.deltaTime)
            {
                Assert.That(GoalLine.Current.Target.HasValue, Is.True);
                Vector3 at = Swimmer().transform.position;
                // Wait a little way off a patch while the phages are at it.
                bool there = run.Next != null && Vector3.Distance(at, run.Next.transform.position) < 7f;
                if (there) Send(Vector2.zero); else Aim(Ahead(at, GoalLine.Current.Target.Value));
                least = Mathf.Min(least, run.SecondsLeft);
                yield return null;
            }
            Send(Vector2.zero);
            Debug.Log($"[Lysogenic] The {species} turned the gut in {took:0.0} s, with never less than {least:0.0} s left, popped {you.Pops} times.");
            Assert.That(run.State, Is.EqualTo(GutRun.Phase.Done), $"after {took:0} s, {run.Won} won, {least:0.0} s at the least");
            Assert.That(least, Is.InRange(3f, 32f), "a race, but a fair one");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator RunningOutOfTimeCostsOnePatchAndItGoesOn()
        {
            yield return StartTheRun("virus");
            GutRun run = GutRun.Current;
            GutCrowd first = run.Next;
            Vector3 near = first.transform.position + first.transform.up * 7f, away = GutRoute.Current.Chamber(GutPart.Ileum).transform.position;
            yield return Until(() => run.Won == 1, "one won", 20f, () => Swimmer().Teleport(near));
            Assert.That(run.Next, Is.Not.EqualTo(first));
            Time.timeScale = 4f;
            yield return Until(() => run.State == GutRun.Phase.Ready, "time's up", 70f, () => Swimmer().Teleport(away));
            Time.timeScale = 1f;
            Assert.That(run.Misses, Is.EqualTo(1));
            Assert.That(run.Won, Is.EqualTo(0));
            Assert.That(run.Next, Is.EqualTo(first), "they took it back");
            Assert.That(first.Holds, Is.EqualTo(GutCrowd.Side.Locals));
            yield return null;
            yield return null;
            Assert.That(GoalLine.Current.Id, Is.EqualTo("gut-run-again"));
            Assert.That(GameSession.Current.IsOrganFinished(BodyAtlas.Intestines), Is.False);
            yield return Until(() => run.State == GutRun.Phase.Running, "and it goes on", 2f, () => Swimmer().Teleport(near));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator OnceTheyAreTurnedTheGutIsYoursAndYoureHarderToNotice()
        {
            yield return StartTheRun("virus");
            GutRun run = GutRun.Current;
            GameSession session = GameSession.Current;
            foreach (GutCrowd c in GutCrowd.All) c.SetTurned();
            yield return Until(() => run.State == GutRun.Phase.Done, "all of them", 1f);
            yield return null;
            Assert.That(session.IsOrganFinished(BodyAtlas.Intestines), Is.True);
            yield return null;
            Assert.That(Object.FindAnyObjectByType<GutHud>().Showing, Does.Contain("yours"));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("gut-taken"));
            session.Travel("Zone_Bloodstream", "from-intestines");
            yield return UntilZone(session, "Zone_Bloodstream");
            Assert.That(ImmuneTarget.Quiet, Is.EqualTo(GutRunMath.VisibilityAfter), "in the other zones too");
            Assert.That(GoalLine.Current.Id, Is.EqualTo("grow"), "the liver is next, and it asks for more");
            session.Travel("Zone_Intestines", "from-bloodstream");
            yield return UntilZone(session, "Zone_Intestines");
            yield return new WaitForSeconds(0.5f);
            Assert.That(GutRun.Current.State, Is.EqualTo(GutRun.Phase.Done), "it doesn't start over");
        }

        // ---- Playing it ----

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static void Put(GutPart part) => Swimmer().Teleport(GutRoute.Current.Chamber(part).transform.position);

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
            yield return IntoTheGut();
            if (species != "virus") PlayerSpecies.Restore(species, 0f);
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None))
                if (a is not Boss) a.gameObject.SetActive(false);
            Take(14);
            Gardener.Current.Pop();
            yield return Until(() => GutRun.Current.State == GutRun.Phase.Ready, "ready", 2f);
            Put(GutPart.Cecum);
            yield return Until(() => GutRun.Current.State == GutRun.Phase.Running, "it starts", 5f);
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
            map ??= RouteMap.FromScene(SceneManager.GetSceneByName("Zone_Intestines"));
            List<Vector3> way = map.Route(from, to);
            return way.Count == 0 ? to : RouteMap.PointAlong(way, 6f);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Assert.That(done(), Is.True, what);
        }

        private IEnumerator IntoTheGut()
        {
            map = null;
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToIntestines();
            yield return UntilZone(session, "Zone_Intestines");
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
