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
    /// Phase 26.4, the stomach's finale: it waits for the cells and the Grumbler, starts in the antrum, can be swum ahead
    /// of by every species with the food in the way, catches whoever dawdles, drains if you sit it out, and stays won.
    /// </summary>
    public sealed class StomachRunTests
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
            SaveStore.Slot = "playmode-stomach-run-test";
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
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItWaitsForTheCellsThenTheGrumblerThenTheAntrum()
        {
            yield return IntoTheStomach();
            StomachRun run = StomachRun.Current;
            Put(StomachPart.Fundus);
            Take(14);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(StomachRun.Phase.Spreading), "14 of 24 isn't enough");
            Assert.That(GoalLine.Current.Text, Does.Contain("14 of 15"));
            Take(1);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(StomachRun.Phase.WaitingForBoss));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("find-grumbler"));
            AcidTide.Current.SkipTo(AcidMath.Stage.High);
            Grumbler.Current.Pop();
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(StomachRun.Phase.Ready));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("stomach-run-ready"));
            yield return Until(() => AcidTide.Current.Level < AcidTide.Current.Low + 0.5f, "it drains, and waits", 4f);
            yield return new WaitForSeconds(1f);
            Assert.That(run.State, Is.EqualTo(StomachRun.Phase.Ready), "for as long as you like");
            Put(StomachPart.Antrum);
            yield return Until(() => run.State == StomachRun.Phase.Running, "the meal lands", 1f);
            Assert.That(run.GetComponent<StomachRunHud>().Showing ?? "", Is.EqualTo("").Or.Contain("Meal time"));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator AheadOfTheFloodAllTheWayUp([Values("virus", "shape-shifter", "bacterium")] string species)
        {
            yield return StartTheRun(species);
            StomachRun run = StomachRun.Current;
            var plates = Swimmer().GetComponent<ShellPlates>();
            var meal = Object.FindAnyObjectByType<SinkingMeal>();
            int full = plates.Current, most = 0;
            float took = 0f, closest = 99f;
            for (; run.State == StomachRun.Phase.Running && took < 60f; took += Time.deltaTime)
            {
                Assert.That(GoalLine.Current.Target.HasValue, Is.True);
                Aim(Ahead(Swimmer().transform.position, GoalLine.Current.Target.Value));
                most = Mathf.Max(most, meal.Falling);
                closest = Mathf.Min(closest, run.Gap);
                yield return null;
            }
            Send(Vector2.zero);
            Debug.Log($"[Lysogenic] The {species} got out in {took:0.0} s, the flood never nearer than {closest:0.0} m, {full - plates.Current} plates lost.");
            Assert.That(run.State, Is.EqualTo(StomachRun.Phase.Done), $"after {took:0} s, closest {closest:0.0} m");
            Assert.That(run.Misses, Is.EqualTo(0));
            Assert.That(most, Is.GreaterThan(2), "with food coming down");
            Assert.That(plates.Current, Is.EqualTo(full), "swim straight and you stay dry");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator DawdlingBurnsYouAndItStartsAgain()
        {
            yield return StartTheRun("virus");
            StomachRun run = StomachRun.Current;
            var you = Swimmer().GetComponent<ImmuneTarget>();
            int pops = you.Pops;
            yield return Until(() => AcidTide.Current.Burning, "it catches you", 25f);
            yield return Until(() => you.Pops > pops, "and doesn't let go", 25f);
            yield return Until(() => run.State == StomachRun.Phase.Ready, "back to waiting", 1f);
            Assert.That(run.Misses, Is.EqualTo(1));
            yield return Until(() => AcidTide.Current.Level < AcidTide.Current.Low + 0.5f, "drained", 6f);
            Assert.That(GameSession.Current.IsOrganFinished(BodyAtlas.Stomach), Is.False);
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator OutOfTheTopTheStomachIsYoursAndFoodPaysDouble()
        {
            yield return StartTheRun("virus");
            StomachRun run = StomachRun.Current;
            GameSession session = GameSession.Current;
            Swimmer().Teleport(StomachRoute.Current.WayOut + (StomachRoute.Current.Chamber(StomachPart.Fundus).transform.position - StomachRoute.Current.WayOut).normalized * 5f);
            yield return Until(() => run.State == StomachRun.Phase.Done, "out", 1f);
            yield return null;
            Assert.That(session.IsOrganFinished(BodyAtlas.Stomach), Is.True);
            Assert.That(run.GetComponent<StomachRunHud>().Showing, Does.Contain("yours"));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("stomach-taken"));
            Assert.That(AcidTide.Current.IsDriven, Is.False, "the acid is back on its clock");
            FoodChest fat = null;
            foreach (FoodChest c in FoodChest.All) if (c.Kind == FoodChest.Nutrient.Fat) fat = c;
            int material = Genome.Material;
            fat.Absorb(null);
            Assert.That(Genome.Material, Is.EqualTo(material + FoodChest.FatMaterial * StomachRunMath.FoodAfter));

            session.Travel("Zone_Bloodstream", "from-stomach");
            yield return UntilZone(session, "Zone_Bloodstream");
            Assert.That(FoodChest.Worth, Is.EqualTo(StomachRunMath.FoodAfter), "in the other zones too");
            session.Travel("Zone_Stomach", "from-bloodstream");
            yield return UntilZone(session, "Zone_Stomach");
            yield return new WaitForSeconds(0.5f);
            Assert.That(StomachRun.Current.State, Is.EqualTo(StomachRun.Phase.Done), "it doesn't start over");
        }

        // ---- Playing it ----

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static void Put(StomachPart part) => Swimmer().Teleport(StomachRoute.Current.Chamber(part).transform.position);

        private static void Take(int cells)
        {
            foreach (HostCell c in HostCell.Cells)
            {
                if (cells == 0) return;
                if (c.Type.loosenedByAcid && c.InfectBySwarm()) cells--;
            }
            Assert.That(cells, Is.EqualTo(0));
        }

        private IEnumerator StartTheRun(string species)
        {
            yield return IntoTheStomach();
            if (species != "virus") PlayerSpecies.Restore(species, 0f);
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None))
                if (a is not Boss) a.gameObject.SetActive(false);
            Take(15);
            Grumbler.Current.Pop();
            yield return Until(() => StomachRun.Current.State == StomachRun.Phase.Ready, "ready", 2f);
            Put(StomachPart.Antrum);
            yield return Until(() => StomachRun.Current.State == StomachRun.Phase.Running, "the meal lands", 5f);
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
            map ??= RouteMap.FromScene(SceneManager.GetSceneByName("Zone_Stomach"));
            List<Vector3> way = map.Route(from, to);
            return way.Count == 0 ? to : RouteMap.PointAlong(way, 6f);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, what);
        }

        private IEnumerator IntoTheStomach()
        {
            map = null;
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToStomach();
            yield return UntilZone(session, "Zone_Stomach");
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
