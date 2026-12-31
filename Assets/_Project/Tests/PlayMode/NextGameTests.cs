using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.5: New Game+ in the real game.</summary>
    public sealed class NextGameTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-next-game-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            RoundMath.Round = 0;
            Lysogenic.Audio.HostLines.MovedOn(0);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheNextBodyIsFreshAndHarderAndYouKeepYourLevel()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return Playing(session);
            Assert.That(session.NextGame(), Is.False, "no ending yet");
            int health = Neutrophil().MaxHealth;
            int fever = BodyClock.Current.StepOf(BodyStage.Fever);
            Experience.Gain(300, "test");
            int level = Experience.Level;
            Assert.That(GameObject.Find("Lining Cell 1").GetComponent<HostCell>().InfectBySwarm(), Is.True);
            session.SetOrganFinished(BodyAtlas.Lungs, true);
            session.ReachEnding(SneezeRun.EndingId);

            Assert.That(session.NextGame(), Is.True);
            yield return null;
            yield return Playing(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            Assert.That(session.Round, Is.EqualTo(1));
            Assert.That(Experience.Level, Is.EqualTo(level));
            Assert.That(session.IsOrganFinished(BodyAtlas.Lungs), Is.False);
            Assert.That(session.HasEnding(SneezeRun.EndingId), Is.False);
            Assert.That(GameObject.Find("Lining Cell 1").GetComponent<HostCell>().State, Is.EqualTo(HostCell.CellState.Healthy), "the zone was loaded again");
            Assert.That(Neutrophil().MaxHealth, Is.EqualTo(health + 2));
            Assert.That(BodyClock.Current.StepOf(BodyStage.Fever), Is.EqualTo(fever - 1), "an organ sooner");
            Assert.That(BodyClock.Current.Memory.IsLearned(ReceptorShape.Wedge), Is.True, "it knows you");

            // An ordinary new game is an ordinary body again.
            session.QuitToTitle();
            for (float t = 0f; session.State != GameSession.Mode.Title && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            yield return null;
            session.NewGame();
            yield return Playing(session);
            Assert.That(session.Round, Is.EqualTo(0));
            Assert.That(Neutrophil().MaxHealth, Is.EqualTo(health));
        }

        private static ImmuneAgent Neutrophil()
        {
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None)) if (a is Neutrophil) return a;
            Assert.Fail("no neutrophil");
            return null;
        }

        private static IEnumerator Playing(GameSession session)
        {
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            yield return null;
        }
    }
}
