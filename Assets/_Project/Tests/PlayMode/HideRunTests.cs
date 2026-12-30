using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.4: the quiet ending, in the real brain.</summary>
    public sealed class HideRunTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-hide-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
            Zone.AlertGain = 1f;
            Zone.Calming = 1f;
            FoodChest.Worth = 1;
            ImmuneTarget.Quiet = 1f;
            Lysogenic.Species.SpeciesAbilities.SkillWait = 1f;
            BodySize.Everywhere = false;
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator StandingInABeamGetsYouFoundAndStartsItOver()
        {
            yield return IntoTheSearch();
            HideRun run = HideRun.Current;
            Assert.That(SneezeRun.IsOpen(GameSession.Current), Is.False, "one ending or the other");
            Assert.That(GoalLine.Current.Id, Is.EqualTo("hide"));
            Transform searcher = run.Rooms[0].searchers[0];
            yield return Until(() => run.TimesFound > 0, "found", 6f, () =>
            {
                if (run.State == HideRun.Phase.Running) Swimmer().Teleport(searcher.position + searcher.forward * 5f);
            });
            Assert.That(run.State, Is.EqualTo(HideRun.Phase.Ready));
            yield return null;
            Assert.That(GoalLine.Current.Id, Is.EqualTo("hide-again"), "not sent out of the brain");
            Assert.That(Vector3.Distance(Swimmer().transform.position, run.StartRoom), Is.LessThan(13f), "back at the start");
            yield return Until(() => run.State == HideRun.Phase.Running, "they look again", 4f);
            Assert.That(run.Seen, Is.EqualTo(0f));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator SleepingInTheOldNeuronIsTheEnd()
        {
            yield return IntoTheSearch();
            HideRun run = HideRun.Current;
            yield return FallAsleep(run);
            Assert.That(run.TimesFound, Is.EqualTo(0));
            yield return Until(() => EndingScreen.Current.IsOpen, "the page", 6f);
            Assert.That(EndingScreen.Current.Ending, Is.EqualTo(HideRun.EndingId));
            Assert.That(GameSession.Current.HasEnding(HideRun.EndingId), Is.True);
            StringAssert.Contains("hidden", SaveStore.Read());
            EndingScreen.Current.Close();
            yield return null;
            Assert.That(run.State, Is.EqualTo(HideRun.Phase.Done));
            Assert.That(ImmuneTarget.Current.Unnoticed, Is.False, "you can be seen again");
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator QuittingWhileFallingAsleepLetsYouBeSeenAgain()
        {
            yield return IntoTheSearch();
            yield return FallAsleep(HideRun.Current);
            ImmuneTarget you = ImmuneTarget.Current;
            Assert.That(you.Unnoticed, Is.True, "nothing wakes you");
            GameSession.Current.QuitToTitle();
            yield return Until(() => GameSession.Current.State == GameSession.Mode.Title, "the title", 15f);
            Assert.That(you.Unnoticed, Is.False, "the player outlives the zone");
            Assert.That(GameSession.Current.HasEnding(HideRun.EndingId), Is.False, "not asleep yet");
        }

        private static IEnumerator FallAsleep(HideRun run)
        {
            Vector3 room = run.Rooms[2].chamber.transform.position;
            Vector3 beside = run.Bed + (room - run.Bed).normalized * 2f;
            // Beside it, slipping off into the fornix whenever a beam comes near, as a player would.
            Vector3 away = BrainRoute.Current.Tube(BrainPart.Fornix).Path.Evaluate(10f).Position;
            yield return Until(() => run.State == HideRun.Phase.Asleep, "asleep", 60f, () => Swimmer().Teleport(run.Seen > 0.4f && run.InBeam ? away : beside));
        }

        private static IEnumerator IntoTheSearch()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return Until(() => session.State == GameSession.Mode.Playing, "a new game", 15f);
            BreathedIn.Current?.Stop();
            session.SkipToHiding();
            yield return Until(() => session.State == GameSession.Mode.Playing && session.ZoneName == "Zone_Brain", "into the brain", 15f);
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None)) a.gameObject.SetActive(false);
            yield return Until(() => HideRun.Current.State == HideRun.Phase.Running, "the search starts", 5f);
            yield return null;
        }

        private static SwimController Swimmer() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static IEnumerator Until(System.Func<bool> done, string what, float seconds, System.Action each = null)
        {
            float t = 0f;
            while (!done() && t < seconds)
            {
                each?.Invoke();
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(done(), Is.True, $"{what} within {seconds} s");
        }
    }
}
