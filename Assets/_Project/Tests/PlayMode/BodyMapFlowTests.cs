using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// In the real lungs: the body map stops time and opens on where you are; the lungs fill in as cells fall, with
    /// the count matching the zone; finishing the lungs opens the heart; progress survives leaving the zone's save.
    /// </summary>
    public sealed class BodyMapFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-bodymap-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            BodyMapScreen.Current?.Close();
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            Genome.Restore(0, null);
            Experience.Restore(0);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheMapShowsTheLungsFillingUpAndTheHeartOpening()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;

            BodyMapScreen map = BodyMapScreen.Current;
            Assert.That(map, Is.Not.Null);
            BodyPart lungs = BodyAtlas.Find(BodyAtlas.Lungs);
            BodyPart heart = BodyAtlas.Find(BodyAtlas.Heart);
            Assert.That(session.TotalCells(lungs.Zone, 0), Is.EqualTo(lungs.TotalCells), "the map's cell count matches the lungs");
            Assert.That(BodyMapScreen.StateOf(lungs), Is.EqualTo(BodyPartState.Open));
            Assert.That(BodyMapScreen.StateOf(heart), Is.EqualTo(BodyPartState.Locked));

            Assert.That(map.CanOpen, Is.True);
            map.Open();
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(map.Selected, Is.EqualTo(BodyAtlas.Lungs), "opens on where you are");
            map.Select("Brain");
            Assert.That(map.Selected, Is.EqualTo("Brain"));
            map.Close();
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            Assert.That(GameObject.Find("Lining Cell 1").GetComponent<HostCell>().InfectBySwarm(), Is.True);
            // Loud or quiet (31.3): a cell the copies hid in says nothing about you.
            Assert.That(session.Style.Choices, Is.EqualTo(0));
            Assert.That(GameObject.Find("Lining Cell 1").GetComponent<HostCell>().TakenBySwarm, Is.True);
            Assert.That(GameObject.Find("Lining Cell 2").GetComponent<HostCell>().InfectBySwarm(), Is.True);
            Assert.That(session.TakenCells(lungs.Zone), Is.EqualTo(2));
            Assert.That(BodyMapScreen.StateOf(lungs), Is.EqualTo(BodyPartState.Infecting));

            session.SetOrganFinished(BodyAtlas.Lungs, true);
            Assert.That(BodyMapScreen.StateOf(lungs), Is.EqualTo(BodyPartState.Taken));
            Assert.That(BodyMapScreen.StateOf(heart), Is.EqualTo(BodyPartState.Locked), "it needs level 5 as well");
            Experience.Gain(LevelMath.TotalFor(LevelMath.HeartGateLevel), "test");
            Assert.That(BodyMapScreen.StateOf(heart), Is.EqualTo(BodyPartState.Open), "the heart's gate opens");

            // What's saved is what the map reads for a zone you're not in.
            session.SaveNow();
            GameState saved = GameState.FromJson(SaveStore.Read());
            int savedTaken = 0;
            foreach (CellRecord r in saved.cells) if (r.key.StartsWith(lungs.Zone + "/") && r.state != (int)HostCell.CellState.Healthy) savedTaken++;
            Assert.That(savedTaken, Is.EqualTo(2));
        }
    }
}
