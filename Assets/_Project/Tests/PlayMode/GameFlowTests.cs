using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// The real Game scene and zones: start, change zone, save, "quit" (reload the Game scene), continue,
    /// and restart an organ. Uses its own save slot.
    /// </summary>
    public sealed class GameFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-game-flow-test";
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
        public IEnumerator LeaveAZoneQuitReloadAndContinueWhereYouWere()
        {
            yield return LoadGame();
            GameSession session = GameSession.Current;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Title));
            Assert.That(session.HasSave, Is.False);

            session.NewGame();
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"), "a new game starts by being breathed in");
            Assert.That(session.CanRestartOrgan, Is.True);

            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Bloodstream"));
            Assert.That(session.CanRestartOrgan, Is.False, "the bloodstream isn't an organ");

            session.Travel("Zone_Lungs", "from-bloodstream");
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            Assert.That(SceneManager.GetSceneByName("Zone_Bloodstream").isLoaded, Is.False, "the old zone was unloaded");
            Assert.That(session.CanRestartOrgan, Is.True);
            float entryDay = BodyClock.Current.Day;

            Cell("Lining Cell 1").InfectBySwarm(ReceptorShape.Wedge);
            BodyClock.Current.SetDay(4.2f);
            Vector3 savedAt = GameObject.FindWithTag("Player").transform.position;
            session.SaveNow();

            // Quit and come back.
            yield return LoadGame();
            session = GameSession.Current;
            Assert.That(session.HasSave, Is.True);
            session.Continue();
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            Assert.That(Cell("Lining Cell 1").State, Is.EqualTo(HostCell.CellState.Sleeping));
            Assert.That(Cell("Lining Cell 1").InfectedWith, Is.EqualTo(ReceptorShape.Wedge));
            Assert.That(BodyClock.Current.Day, Is.EqualTo(4.2f).Within(0.05f));
            Assert.That(Vector3.Distance(GameObject.FindWithTag("Player").transform.position, savedAt), Is.LessThan(0.5f));

            // Restart the organ: back to how it was on the way in.
            Cell("Lining Cell 2").InfectBySwarm(ReceptorShape.Wedge);
            session.RestartOrgan();
            yield return null;
            yield return UntilPlaying(session);
            Assert.That(Cell("Lining Cell 1").State, Is.EqualTo(HostCell.CellState.Healthy));
            Assert.That(Cell("Lining Cell 2").State, Is.EqualTo(HostCell.CellState.Healthy));
            Assert.That(BodyClock.Current.Day, Is.EqualTo(entryDay).Within(0.05f), "the clock rolled back");
        }

        /// <summary>Phase 32.1: the body answers to what you've taken, and a save or a restarted organ keeps to it.</summary>
        [UnityTest]
        public IEnumerator TakingOrgansBringsTheFeverAndASaveKeepsIt()
        {
            yield return LoadGame();
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilPlaying(session);
            session.SetOrganFinished(BodyAtlas.Lungs, true);
            session.SetOrganFinished(BodyAtlas.Heart, true);
            Assert.That(session.OrgansTaken, Is.EqualTo(2));
            Assert.That(BodyClock.Current.Stage, Is.EqualTo(BodyStage.Innate), "not at once");
            for (float t = 0f; BodyClock.Current.Stage == BodyStage.Innate && t < BodyClock.ReactionSeconds + 3f; t += Time.deltaTime) yield return null;
            Assert.That(BodyClock.Current.Stage, Is.EqualTo(BodyStage.Fever));
            StringAssert.Contains("Antibodies when you take 2 more", BodyMapScreen.NextLine(BodyClock.Current));

            yield return LoadGame();
            session = GameSession.Current;
            session.Continue();
            yield return UntilPlaying(session);
            Assert.That(BodyClock.Current.Stage, Is.EqualTo(BodyStage.Fever), "from the start");
            session.QuitToTitle();
            for (float t = 0f; session.State != GameSession.Mode.Title && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            yield return null;
            session.NewGame();
            yield return UntilPlaying(session);
            Assert.That(BodyClock.Current.Stage, Is.EqualTo(BodyStage.Innate), "a new body");
        }

        [UnityTest]
        public IEnumerator AnUnreadableSaveStartsANewGameInsteadOfBreaking()
        {
            SaveStore.Write("{ this is not a save");
            yield return LoadGame();
            GameSession session = GameSession.Current;
            session.Continue();
            yield return UntilPlaying(session);
            Assert.That(session.SaveWasUnreadable, Is.True);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
        }

        private static IEnumerator LoadGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            Assert.That(GameSession.Current, Is.Not.Null);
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

        private static HostCell Cell(string name)
        {
            foreach (HostCell c in HostCell.Cells)
                if (c.name == name && c.gameObject.scene.name == "Zone_Lungs") return c;
            Assert.Fail($"no cell {name}");
            return null;
        }
    }
}
