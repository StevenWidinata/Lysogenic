using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// The real lungs: a new game breathes you in at the top of the trachea and the air carries you down it before the
    /// first hint waits its turn (22.4), the way out stays shut until the lungs are taken, the airways hold you in, and
    /// followed hints stay followed after a reload.
    /// </summary>
    public sealed class LungsTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-lungs-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator ANewGameBreathesYouInDownTheTracheaThenTheFirstHintWaitsItsTurn()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            ProceduralTube trachea = GameObject.Find("Trachea").GetComponent<ProceduralTube>();
            Vector3 at = Player().transform.position;
            TubePath.Sample s0 = trachea.Path.Nearest(at);
            Assert.That(s0.Distance, Is.LessThan(8f), "near the top of the trachea");
            Assert.That(Vector3.Distance(at, s0.Position), Is.LessThan(s0.Radius), "inside it");

            // The host breathes in and the air carries you down, saying nothing yet.
            BreathedIn breath = BreathedIn.Current;
            Assert.That(breath != null && breath.Riding, Is.True, "the opening breath is carrying you");
            TutorialHints hints = Object.FindFirstObjectByType<TutorialHints>();
            GoalLine goal = GoalLine.Current;
            while (breath.Riding)
            {
                Assert.That(hints.Showing, Is.Null, "no hints while the breath carries you in");
                Assert.That(goal.Visible, Is.False, "nor the goal line");
                yield return null;
            }
            TubePath.Sample s1 = trachea.Path.Nearest(Player().transform.position);
            Assert.That(s1.Distance - s0.Distance, Is.GreaterThan(15f), $"carried down the trachea (from {s0.Distance:0} to {s1.Distance:0} m)");
            Assert.That(session.HintDone(BreathedIn.DoneId), Is.True, "once only");

            // Then the goal says what to do, and the first hint waits to see whether you look around on your own.
            yield return new WaitForSeconds(1f); // the goal line fades in
            Assert.That(goal.Id, Is.EqualTo("first-cell"));
            Assert.That(goal.Visible, Is.True);
            Assert.That(hints.Showing, Is.Null, "the hint waits");
            yield return new WaitForSeconds(hints.WaitOf("look"));
            Assert.That(hints.Showing, Is.EqualTo("look"));
            Zone lungs = Zone.At(at);
            Assert.That(lungs != null && lungs.IsOrgan && lungs.CellCount >= 12, Is.True, "the lungs are an organ full of cells");
        }

        /// <summary>
        /// Phase 22.6c: the goal sits at the top centre, its arrow shows by itself for a while whenever the goal changes,
        /// goes, and comes back once you've gone 20 s on your own without getting closer.
        /// </summary>
        [UnityTest]
        public IEnumerator TheGoalPointsTheWayAtFirstThenOnlyWhenYouAreLost()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            BreathedIn.Current.Stop();
            GoalLine goal = GoalLine.Current;
            yield return new WaitForSeconds(1f);
            Assert.That(goal.Id, Is.EqualTo("first-cell"));
            Assert.That(goal.Pointing, Is.True, "a new goal shows the way at once");
            float shown = Time.time;
            while (goal.Pointing && Time.time - shown < GoalLine.IntroSeconds + 2f) yield return null;
            Assert.That(goal.Pointing, Is.False, "then the arrow goes");
            Assert.That(Time.time - shown, Is.GreaterThan(GoalLine.IntroSeconds - 2f), "after about 15 s");
            // Held where you are (the trachea's air would otherwise drift you closer, which counts as getting somewhere).
            SwimController me = Player();
            Vector3 spot = me.transform.position;
            for (float t = 0f; t < GoalLine.LostAfter + 1.5f && !goal.Pointing; t += Time.deltaTime)
            {
                me.Teleport(spot);
                yield return null;
            }
            Assert.That(goal.Pointing, Is.True, "back once you're lost (20 s on your own without getting closer)");
        }

        [UnityTest]
        public IEnumerator TheWayOutStaysShutUntilTheLungsAreTaken()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            ZoneGate exit = GameObject.Find("Gate: Bloodstream").GetComponent<ZoneGate>();
            Assert.That(exit.IsOpen, Is.False);

            Player().Teleport(exit.transform.position);
            yield return new WaitForSeconds(0.5f);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"), "a shut gate takes you nowhere");

            session.SetOrganFinished("Lungs", true);
            yield return null;
            Assert.That(exit.IsOpen && exit.LeadsSomewhere, Is.True);
            Player().Teleport(exit.transform.position + exit.transform.forward * 0.1f);
            float t = 0f;
            while (session.ZoneName != "Zone_Bloodstream" && t < 10f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"));
        }

        [UnityTest]
        public IEnumerator LeftAloneInTheTracheaYouDriftButStayInside()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            ProceduralTube trachea = GameObject.Find("Trachea").GetComponent<ProceduralTube>();
            SwimController swim = Player();
            swim.Teleport(trachea.Path.Evaluate(trachea.Path.Length * 0.5f).Position);
            yield return new WaitForSeconds(6f); // more than a full breath
            TubePath.Sample s = trachea.Path.Nearest(swim.transform.position);
            Assert.That(Vector3.Distance(swim.transform.position, s.Position), Is.LessThan(s.Radius + 0.1f), "still in the trachea");
        }

        [UnityTest]
        public IEnumerator FollowedHintsStayFollowedAfterAReload()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            session.MarkHintDone("look");
            session.MarkHintDone("swim");
            session.SaveNow();
            while (BreathedIn.Current.Riding) yield return null;
            TutorialHints hints = Object.FindFirstObjectByType<TutorialHints>();
            yield return new WaitForSeconds(hints.WaitOf("rise") + 0.5f); // the next hint waits its turn
            Assert.That(hints.Showing, Is.EqualTo("rise"));

            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilPlaying(session);
            Assert.That(session.HintDone("look") && session.HintDone("swim"), Is.True);
            Assert.That(session.HintDone("rise"), Is.False);
        }

        private static IEnumerator NewGame(System.Action<GameSession> got)
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            Assert.That(session, Is.Not.Null);
            session.NewGame();
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            got(session);
        }

        private static IEnumerator UntilPlaying(GameSession session)
        {
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing), "the zone loaded");
            yield return null;
        }

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();
    }
}
