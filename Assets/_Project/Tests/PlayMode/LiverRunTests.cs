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
    /// Phase 28.4, the liver's finale: it waits for the cells and the Inspector, starts in the portal vein, can be done by
    /// every species following the goal line, carries on after running out of time, and stays won.
    /// </summary>
    public sealed class LiverRunTests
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
            SaveStore.Slot = "playmode-liver-run-test";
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
            Time.timeScale = 1f;
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItWaitsForTheCellsThenTheInspectorThenThePortalVein()
        {
            yield return IntoTheLiver();
            LiverRun run = LiverRun.Current;
            Put(LiverPart.CentralVein);
            Take(10);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(LiverRun.Phase.Spreading), "10 of 18 isn't enough");
            Assert.That(GoalLine.Current.Text, Does.Contain("10 of 11"));
            Take(1);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(LiverRun.Phase.WaitingForBoss));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("find-inspector"));
            Inspector.Current.Pop();
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(LiverRun.Phase.Ready));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("liver-run-ready"));
            yield return new WaitForSeconds(1f);
            Assert.That(run.State, Is.EqualTo(LiverRun.Phase.Ready), "for as long as you like");
            Put(LiverPart.PortalVein);
            yield return Until(() => run.State == LiverRun.Phase.Running, "it starts", 1f);
            Assert.That(run.Next.Wants, Is.EqualTo(FoodChest.Nutrient.Iron));
            Assert.That(Detox.Rush, Is.GreaterThan(1f), "the liver has turned on you");
            yield return new WaitForSeconds(1f);
            int beads = 0;
            foreach (Transform b in Object.FindAnyObjectByType<MedicineFlow>().Beads) if (b.gameObject.activeSelf) beads++;
            Assert.That(beads, Is.GreaterThan(0), "and the medicine is coming in");
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator AllThreeStoresFollowingTheGoalLine([Values("virus", "shape-shifter", "bacterium")] string species)
        {
            yield return StartTheRun(species);
            LiverRun run = LiverRun.Current;
            var you = Swimmer().GetComponent<ImmuneTarget>();
            float took = 0f, least = 99f, noted = -10f;
            int knocked = 0;
            var trail = new System.Text.StringBuilder();
            System.Action off = () => knocked++;
            FoodCoat.Current.CameOff += off;
            for (; run.State == LiverRun.Phase.Running && took < 180f; took += Time.deltaTime)
            {
                Vector3 at = Swimmer().transform.position;
                Vector3? goal = GoalLine.Current.Target;
                if (goal.HasValue) Aim(RoundTheMedicine(at, Ahead(at, goal.Value))); else Send(Vector2.zero);
                least = Mathf.Min(least, run.SecondsLeft);
                if (took - noted > 4f) { noted = took; trail.Append($"{took:0}s {LiverRoute.Current.PartAt(at)} wearing {FoodCoat.Worn} fed {run.Fed} left {run.SecondsLeft:0}; "); }
                yield return null;
            }
            Send(Vector2.zero);
            Debug.Log($"[Lysogenic] The {species} got the liver to clear the medicine in {took:0.0} s, with never less than {least:0.0} s left, {knocked - run.Fed} disguises lost, popped {you.Pops} times. {trail}");
            Assert.That(run.State, Is.EqualTo(LiverRun.Phase.Done), $"after {took:0} s, {run.Fed} fed, {least:0.0} s at the least. {trail}");
            Assert.That(least, Is.InRange(3f, 32f), "a race, but a fair one");
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator OnlyTheRightFoodDoesAndRunningOutOfTimeCostsOneStoreAndItGoesOn()
        {
            yield return StartTheRun("virus");
            LiverRun run = LiverRun.Current;
            EnzymeStore first = run.Next;
            yield return Dress(FoodChest.Nutrient.Sugar);
            Swimmer().Teleport(By(first));
            yield return null;
            yield return null;
            Assert.That(run.Fed, Is.EqualTo(0), "sugar is no use to it");
            yield return Dress(first.Wants);
            Swimmer().Teleport(By(first));
            yield return Until(() => run.Fed == 1, "one fed", 1f);
            Assert.That(first.Fed, Is.True);
            Assert.That(FoodCoat.Worn, Is.Null, "it kept the food");
            Assert.That(run.Next, Is.Not.EqualTo(first));
            Time.timeScale = 4f;
            Vector3 safe = LiverRoute.Current.Chamber(LiverPart.Gallbladder).transform.position;
            yield return Until(() => run.State == LiverRun.Phase.Ready, "time's up", 70f, () => Swimmer().Teleport(safe));
            Time.timeScale = 1f;
            Assert.That((run.Misses, run.Fed), Is.EqualTo((1, 0)));
            Assert.That(run.Next, Is.EqualTo(first), "it stopped working");
            Assert.That(Detox.Rush, Is.EqualTo(1f));
            yield return null;
            yield return null;
            Assert.That(GoalLine.Current.Id, Is.EqualTo("liver-run-again"));
            Assert.That(GameSession.Current.IsOrganFinished(BodyAtlas.Liver), Is.False);
            yield return Until(() => run.State == LiverRun.Phase.Running, "and it goes on", 2f, () => Swimmer().Teleport(By(first)));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ABeadKnocksYourDisguiseOffButDoesntHurt()
        {
            yield return StartTheRun("virus");
            var medicine = Object.FindAnyObjectByType<MedicineFlow>();
            yield return Dress(FoodChest.Nutrient.Iron);
            int plates = Swimmer().GetComponent<ShellPlates>().Current;
            Transform bead = medicine.Beads[0];
            yield return Until(() => FoodCoat.Worn == null, "knocked off", 2f, () => Swimmer().Teleport(bead.position));
            Assert.That(Swimmer().GetComponent<ShellPlates>().Current, Is.EqualTo(plates));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator OnceTheStoresWorkTheLiverIsYoursAndYourSkillIsReadySooner()
        {
            yield return StartTheRun("virus");
            LiverRun run = LiverRun.Current;
            GameSession session = GameSession.Current;
            while (run.State == LiverRun.Phase.Running)
            {
                yield return Dress(run.Next.Wants);
                int had = run.Fed;
                Swimmer().Teleport(By(run.Next));
                yield return Until(() => run.Fed > had || run.State == LiverRun.Phase.Done, "fed", 1f);
            }
            Assert.That(run.State, Is.EqualTo(LiverRun.Phase.Done));
            yield return null;
            Assert.That(session.IsOrganFinished(BodyAtlas.Liver), Is.True);
            yield return null;
            Assert.That(Object.FindAnyObjectByType<LiverHud>().Showing, Does.Contain("yours"));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("liver-taken"));
            session.Travel("Zone_Bloodstream", "from-liver");
            yield return UntilZone(session, "Zone_Bloodstream");
            Assert.That(Lysogenic.Species.SpeciesAbilities.SkillWait, Is.EqualTo(LiverRunMath.SkillWaitAfter), "in the other zones too");
            yield return null;
            Assert.That(GoalLine.Current.Text, Does.Contain("kidneys"));
            session.Travel("Zone_Liver", "from-bloodstream");
            yield return UntilZone(session, "Zone_Liver");
            yield return new WaitForSeconds(0.5f);
            Assert.That(LiverRun.Current.State, Is.EqualTo(LiverRun.Phase.Done), "it doesn't start over");
        }

        // ---- Playing it ----

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static void Put(LiverPart part) => Swimmer().Teleport(LiverRoute.Current.Chamber(part).transform.position);

        /// <summary>In front of a store, near enough to feed it.</summary>
        private static Vector3 By(EnzymeStore s) => s.transform.position + s.transform.up * 2.5f;

        private static IEnumerator Dress(FoodChest.Nutrient food)
        {
            yield return Until(() => FoodCoat.Worn == food, $"dressed as {food}", 25f, () =>
            {
                Vector3? at = FoodCoat.Current.Nearest(food, Swimmer().transform.position, LiverRoute.Current.Holds);
                Swimmer().Teleport(at ?? LiverRoute.Current.Chamber(LiverPart.Gallbladder).transform.position);
            });
        }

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
            yield return IntoTheLiver();
            if (species != "virus") PlayerSpecies.Restore(species, 0f);
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None))
                if (a is not Boss) a.gameObject.SetActive(false);
            Take(11);
            Inspector.Current.Pop();
            yield return Until(() => LiverRun.Current.State == LiverRun.Phase.Ready, "ready", 2f);
            Put(LiverPart.PortalVein);
            yield return Until(() => LiverRun.Current.State == LiverRun.Phase.Running, "it starts", 5f);
        }

        /// <summary>As a player would: step aside from a bead of medicine that's about to hit you, and only then (30.2).</summary>
        private static Vector3 RoundTheMedicine(Vector3 from, Vector3 to)
        {
            if (FoodCoat.Worn == null) return to;
            Vector3 going = Swimmer().GetComponent<Rigidbody>().linearVelocity, way = (to - from).normalized;
            foreach (Transform bead in Object.FindAnyObjectByType<MedicineFlow>().Beads)
            {
                if (!bead.gameObject.activeSelf) continue;
                // Its long axis points the way it's going.
                Vector3 off = bead.position - from, closing = bead.up * LiverRunMath.BeadSpeed - going;
                if (closing.sqrMagnitude < 0.01f) continue;
                float when = -Vector3.Dot(off, closing) / closing.sqrMagnitude;
                if (when < 0f || when > 1.2f) continue;
                Vector3 miss = Vector3.ProjectOnPlane(off + closing * when, way);
                if (miss.magnitude > LiverRunMath.BeadReach + 0.3f) continue;
                Vector3 clear = miss.sqrMagnitude > 0.01f ? -miss.normalized : Vector3.Cross(way, Vector3.up).normalized;
                return to + clear * 2.5f;
            }
            return to;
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
            map ??= RouteMap.FromScene(SceneManager.GetSceneByName("Zone_Liver"));
            List<Vector3> way = map.Route(from, to);
            return way.Count == 0 ? to : RouteMap.PointAlong(way, 6f);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Assert.That(done(), Is.True, what);
        }

        private IEnumerator IntoTheLiver()
        {
            map = null;
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToLiver();
            yield return UntilZone(session, "Zone_Liver");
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
