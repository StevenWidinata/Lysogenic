using System.Collections;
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
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 25.4, the heart's finale: it waits for the cells and the Pacekeeper, starts in the right atrium, holds each
    /// valve shut for its count, washes you back to the start of the chamber if you miss, and out by the aorta the heart
    /// is yours, saved, with every alarm slower from then on.
    /// </summary>
    public sealed class HeartRunTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-heart-run-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            yield return SceneReset.ToEmpty();
            Zone.AlertGain = 1f;
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator ItWaitsForTheCellsThenThePacekeeperThenTheRightAtrium()
        {
            yield return IntoTheHeart();
            HeartRun run = HeartRun.Current;
            Assert.That(run, Is.Not.Null);
            Assert.That(run.State, Is.EqualTo(HeartRun.Phase.Spreading));
            Put(HeartPart.LeftVentricle);
            Take(14);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(HeartRun.Phase.Spreading), "14 of 24 isn't enough");
            Take(1);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(HeartRun.Phase.WaitingForBoss));
            Assert.That(GoalLine.Current.Id, Is.EqualTo("find-pacekeeper"));
            Pacekeeper.Current.Pop();
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(HeartRun.Phase.Ready), "but you're in the left ventricle");
            Assert.That(GoalLine.Current.Id, Is.EqualTo("heart-run-ready"));
            Put(HeartPart.RightAtrium);
            yield return null;
            yield return null;
            Assert.That(run.State, Is.EqualTo(HeartRun.Phase.Running));
            Assert.That(run.Counting, Is.True);
            Assert.That(run.BeatsLeft, Is.GreaterThanOrEqualTo(HeartRunMath.Bar));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator MissingAValveCarriesYouBackToTheStartOfThatChamberOnly()
        {
            yield return IntoTheHeart();
            yield return StartTheRun();
            HeartRun run = HeartRun.Current;
            HeartRoute route = HeartRoute.Current;
            HeartValve tricuspid = route.ValveOutOf(HeartPart.RightAtrium);
            // Held shut through every beat of the count.
            while (run.BeatsLeft > 0) { Assert.That(tricuspid.IsOpen, Is.False, $"{run.BeatsLeft} beats to go"); Put(HeartPart.RightAtrium); yield return new WaitForFixedUpdate(); yield return null; }
            yield return Until(() => tricuspid.IsOpen, "then it opens", 2f);
            Put(HeartPart.RightVentricle);
            yield return Until(() => run.Chamber == 1 && run.Counting, "through, and the next count starts", 2f);

            int washed = 0;
            HeartPart where = HeartPart.Aorta;
            void OnWashed(HeartRun _, HeartPart p) { washed++; where = p; }
            HeartRun.WashedBack += OnWashed;
            try
            {
                yield return Until(() => washed > 0, "waiting it out is a miss", 25f);
                Assert.That(where, Is.EqualTo(HeartPart.RightVentricle));
                yield return Until(() => run.Counting, "washed back, and it counts again", 3f);
                Assert.That(run.Chamber, Is.EqualTo(1), "not back to the first");
                Assert.That(run.Misses, Is.EqualTo(1));
                Assert.That(route.PartAt(Swimmer().transform.position), Is.EqualTo(HeartPart.RightVentricle));
                Assert.That(Swimmer().IsHeld, Is.False, "and you can swim again");
                Vector3 valve = route.ValveOutOf(HeartPart.RightVentricle).transform.position;
                Assert.That(Vector3.Distance(Swimmer().transform.position, valve), Is.GreaterThan(20f), "at the far side from the valve");
            }
            finally { HeartRun.WashedBack -= OnWashed; }
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ThroughAllFourTheHeartIsYoursAndStaysYours()
        {
            yield return IntoTheHeart();
            yield return StartTheRun();
            HeartRun run = HeartRun.Current;
            HeartRoute route = HeartRoute.Current;
            GameSession session = GameSession.Current;
            var hud = run.GetComponent<HeartRunHud>();
            HeartPart[] order = { HeartPart.RightAtrium, HeartPart.RightVentricle, HeartPart.LeftAtrium, HeartPart.LeftVentricle };
            for (int i = 0; i < order.Length; i++)
            {
                HeartValve valve = route.ValveOutOf(order[i]);
                yield return Until(() => run.Chamber == i && run.Counting, $"counting in the {order[i]}", 3f);
                yield return null;
                Assert.That(hud.Showing, Is.EqualTo(HeartRunMath.Count(run.BeatsLeft)));
                yield return Until(() => run.BeatsLeft == 0 && valve.IsOpen, $"the {order[i]}'s valve opens", 25f);
                // Out of the far side of the valve, as a well-timed dash would leave you.
                Swimmer().Teleport(valve.transform.position + valve.transform.forward * 4f);
                yield return null;
                yield return null;
                if (order[i] == HeartPart.RightVentricle)
                {
                    Assert.That(run.Counting, Is.False, "the ride round the lungs is a rest");
                    Put(HeartPart.LeftAtrium);
                }
            }
            yield return Until(() => run.State == HeartRun.Phase.Done, "out by the aorta", 3f);
            Assert.That(run.Misses, Is.EqualTo(0));
            Assert.That(session.IsOrganFinished(BodyAtlas.Heart), Is.True);
            Assert.That(Zone.AlertGain, Is.EqualTo(HeartRunMath.AlertGainAfter), "every alarm is slower now");
            foreach (HeartValve v in HeartValve.All) Assert.That(v.IsHeld, Is.False, "the valves are back on the beat");

            session.Travel("Zone_Bloodstream", "from-heart");
            yield return UntilZone(session, "Zone_Bloodstream");
            Assert.That(Zone.AlertGain, Is.EqualTo(HeartRunMath.AlertGainAfter), "in the other zones too");
            session.Travel("Zone_Heart", "from-bloodstream");
            yield return UntilZone(session, "Zone_Heart");
            yield return new WaitForSeconds(0.5f);
            Assert.That(HeartRun.Current.State, Is.EqualTo(HeartRun.Phase.Done), "it doesn't start over");
        }

        // ---- Playing it ----

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static void Put(HeartPart part) => Swimmer().Teleport(HeartRoute.Current.Chamber(part).transform.position);

        private static void Take(int cells)
        {
            foreach (HostCell c in HostCell.Cells)
            {
                if (cells == 0) return;
                if (c.Type.dockOnBeat && c.InfectBySwarm()) cells--;
            }
            Assert.That(cells, Is.EqualTo(0));
        }

        private static IEnumerator StartTheRun()
        {
            // The count is what's being tested, not dodging: nobody else about.
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None))
                if (a is not Boss) a.gameObject.SetActive(false);
            Put(HeartPart.RightAtrium);
            Take(15);
            Pacekeeper.Current.Pop();
            yield return Until(() => HeartRun.Current.State == HeartRun.Phase.Running, "it starts", 3f);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, what);
        }

        private static IEnumerator IntoTheHeart()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToHeart();
            yield return UntilZone(session, "Zone_Heart");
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
