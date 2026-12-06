using Lysogenic.Core;
using Lysogenic.Game;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class GameStateTests
    {
        [Test]
        public void AStateSurvivesTheTripThroughJson()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "from-bloodstream");
            s.day = 4.5f;
            s.spike = 5;
            s.hasPosition = true;
            s.position = new Vector3(1f, 2f, 3f);
            s.notebook.Add("lining-cell");
            s.spikeMemory.Add(new SpikeLevel { shape = 3, level = 0.6f });
            s.SetCell(GameState.CellKey("Zone_Lungs", "Lining Cell 1"), 3, 3);
            s.respawnCell = GameState.CellKey("Zone_Lungs", "Lining Cell 1");
            s.organEntry = GameState.NewGame("Zone_Lungs", "from-bloodstream").ToJson();

            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back, Is.Not.Null);
            Assert.That(back.zone, Is.EqualTo("Zone_Lungs"));
            Assert.That(back.day, Is.EqualTo(4.5f));
            Assert.That(back.spike, Is.EqualTo(5));
            Assert.That(back.position, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(back.notebook, Is.EqualTo(new[] { "lining-cell" }));
            Assert.That(back.spikeMemory[0].level, Is.EqualTo(0.6f));
            Assert.That(back.FindCell("Zone_Lungs/Lining Cell 1").state, Is.EqualTo(3));
            Assert.That(GameState.FromJson(back.organEntry).entrance, Is.EqualTo("from-bloodstream"));
        }

        [Test]
        public void FinishedOrgansAreSavedAndCanBeUnset()
        {
            GameState s = GameState.NewGame("Zone_Bloodstream", "start");
            Assert.That(s.IsFinished("Lungs"), Is.False);
            s.SetFinished("Lungs", true);
            s.SetFinished("Lungs", true);
            Assert.That(s.finishedOrgans.Count, Is.EqualTo(1), "no duplicates");
            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back.IsFinished("Lungs"), Is.True);
            back.SetFinished("Lungs", false);
            Assert.That(back.IsFinished("Lungs"), Is.False);
        }

        [Test]
        public void ASaveFromBeforeFinishedOrgansStillLoads()
        {
            GameState old = GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\",\"entrance\":\"from-bloodstream\"}");
            Assert.That(old, Is.Not.Null);
            Assert.That(old.finishedOrgans, Is.Not.Null);
            Assert.That(old.IsFinished("Lungs"), Is.False);
        }

        [Test]
        public void SettingACellTwiceUpdatesItInPlace()
        {
            var s = GameState.NewGame("Z", "start");
            s.SetCell("Z/A", 3, 3);
            s.SetCell("Z/A", 4, 3);
            Assert.That(s.cells.Count, Is.EqualTo(1));
            Assert.That(s.FindCell("Z/A").state, Is.EqualTo(4));
        }

        [Test]
        public void UnreadableSavesAreRejectedNotThrown()
        {
            Assert.That(GameState.FromJson(null), Is.Null);
            Assert.That(GameState.FromJson(""), Is.Null);
            Assert.That(GameState.FromJson("not json at all"), Is.Null);
            Assert.That(GameState.FromJson("{\"version\":99,\"zone\":\"Z\"}"), Is.Null, "from a newer game");
            Assert.That(GameState.FromJson("{\"version\":1}"), Is.Null, "no zone");
        }

        [Test]
        public void TheStoreWritesReadsAndDeletes()
        {
            string was = SaveStore.Slot;
            SaveStore.Slot = "editmode-test";
            try
            {
                SaveStore.Delete();
                Assert.That(SaveStore.Exists, Is.False);
                SaveStore.Write("first");
                SaveStore.Write("second");
                Assert.That(SaveStore.Exists, Is.True);
                Assert.That(SaveStore.Read(), Is.EqualTo("second"));
                SaveStore.Delete();
                Assert.That(SaveStore.Exists, Is.False);
                Assert.That(SaveStore.Read(), Is.Null);
            }
            finally
            {
                SaveStore.Delete();
                SaveStore.Slot = was;
            }
        }
    }
}
