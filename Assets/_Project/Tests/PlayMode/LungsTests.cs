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
    /// The real lungs: a new game breathes you in at the top of the trachea with the first hint up, the way out stays
    /// shut until the lungs are taken, the airways hold you in, and followed hints stay followed after a reload.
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
        public IEnumerator ANewGameBreathesYouInAtTheTopOfTheTracheaWithTheFirstHint()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            ProceduralTube trachea = GameObject.Find("Trachea").GetComponent<ProceduralTube>();
            Vector3 at = Player().transform.position;
            TubePath.Sample s0 = trachea.Path.Nearest(at);
            Assert.That(s0.Distance, Is.LessThan(8f), "near the top of the trachea");
            Assert.That(Vector3.Distance(at, s0.Position), Is.LessThan(s0.Radius), "inside it");

            yield return new WaitForSeconds(0.6f); // the fade in
            TutorialHints hints = Object.FindFirstObjectByType<TutorialHints>();
            Assert.That(hints.Showing, Is.EqualTo("look"));
            Zone lungs = Zone.At(at);
            Assert.That(lungs != null && lungs.IsOrgan && lungs.CellCount >= 12, Is.True, "the lungs are an organ full of cells");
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
            yield return new WaitForSeconds(1.5f); // the shown hint lingers a moment before the next one
            Assert.That(Object.FindFirstObjectByType<TutorialHints>().Showing, Is.EqualTo("rise"));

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
