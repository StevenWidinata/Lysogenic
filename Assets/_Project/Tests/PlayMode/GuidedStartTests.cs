using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 22.6b: the guided first minute. Armed by the title's Start, it waits for the opening breath, then shows its
    /// steps in order while the usual hints stay quiet; it rings a plain lining cell, not the jackpot or a shaking
    /// ciliated cell; it can be skipped; and a new game that isn't armed (every other test) runs without it.
    /// </summary>
    public sealed class GuidedStartTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-guided-start-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            GuidedStart.Arm(false);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator ArmedItWaitsForTheBreathThenTeachesStepByStep()
        {
            GameSession session = null;
            yield return NewGame(true, s => session = s);
            GuidedStart guide = GuidedStart.Current;
            Assert.That(guide, Is.Not.Null);
            Assert.That(GuidedStart.Active, Is.True, "armed by Start, it runs");
            Assert.That(BreathedIn.Current != null && BreathedIn.Current.Riding, Is.True);
            BreathedIn.Current.Stop();
            for (int i = 0; i < 5; i++) yield return null;

            TutorialHints hints = Object.FindFirstObjectByType<TutorialHints>();
            Assert.That(guide.Step, Is.EqualTo(0));
            Assert.That(guide.Text, Does.Contain("{Look}"));
            yield return new WaitForSeconds(hints.WaitOf("look") + 1f);
            Assert.That(hints.Showing, Is.Null, "the usual hints wait while the guide talks");
            Assert.That(TutorialHints.CardBottom, Is.GreaterThanOrEqualTo(0f));

            // The third step rings a plain lining cell your spike fits.
            guide.SkipTo(2);
            yield return null;
            yield return null;
            HostCell target = guide.Target;
            Assert.That(target, Is.Not.Null, "a cell to swim to");
            Assert.That(target.IsJackpot, Is.False, "not the golden jackpot");
            Assert.That(target.Type.displayName, Is.EqualTo("Lining cell"), "the calm one, not a ciliated cell");
            Assert.That(target.VirionsNeeded, Is.EqualTo(1));

            // Scanning it moves the guide on once you're close enough.
            Encyclopedia.Learn(target.Entry);
            Object.FindFirstObjectByType<Lysogenic.Movement.SwimController>().Teleport(target.Receptor.position + target.Receptor.forward * 3f);
            yield return null;
            yield return null;
            Assert.That(guide.Step, Is.EqualTo(3), "scanned: on to docking");

            // The last line hands over to the goal, then the guide is done and the hints come back.
            guide.SkipTo(GuidedStart.StepCount);
            yield return null;
            Assert.That(guide.Text, Is.EqualTo(GuidedStart.ReadyText));
            yield return new WaitForSeconds(GuidedStart.ReadySeconds + 0.5f);
            Assert.That(GuidedStart.Active, Is.False, "done");
        }

        [UnityTest]
        public IEnumerator SkipStopsItAndANewGameThatIsntArmedNeverRunsIt()
        {
            yield return NewGame(true, _ => { });
            Assert.That(GuidedStart.Active, Is.True);
            GuidedStart.Current.Skip();
            yield return null;
            Assert.That(GuidedStart.Active, Is.False, "skipped");

            yield return SceneReset.ToEmpty();
            yield return NewGame(false, _ => { });
            BreathedIn.Current?.Stop();
            for (int i = 0; i < 10; i++) yield return null;
            Assert.That(GuidedStart.Active, Is.False, "not armed: no guide (Start without the tutorial, and every other test)");
        }

        private static IEnumerator NewGame(bool armed, System.Action<GameSession> got)
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            Assert.That(session, Is.Not.Null);
            GuidedStart.Arm(armed);
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            yield return null;
            got(session);
        }
    }
}
