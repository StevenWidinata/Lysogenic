using Lysogenic.Game;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>The places you've been: kept once each, saved, and named the way a player would say them.</summary>
    public sealed class ExploredTests
    {
        [TearDown]
        public void TearDown() => Explored.Restore(null);

        [Test]
        public void APlaceIsFoundOnce()
        {
            int found = 0;
            void On(string zone, string piece) => found++;
            Explored.Restore(null);
            Explored.Found += On;
            try
            {
                Assert.That(Explored.Mark("Zone_Heart", "Right Atrium"), Is.True);
                Assert.That(Explored.Mark("Zone_Heart", "Right Atrium"), Is.False);
                Assert.That(Explored.Mark("Zone_Heart", "Aorta", quiet: true), Is.True);
                Assert.That(found, Is.EqualTo(1));
                Assert.That(Explored.Has("Zone_Heart", "Aorta"), Is.True);
                Assert.That(Explored.Has("Zone_Liver", "Aorta"), Is.False, "another organ's");
            }
            finally { Explored.Found -= On; }
        }

        [Test]
        public void NamesAreTheOnesAPlayerWouldSay()
        {
            Assert.That(Explored.NameOf("Zone_Heart", "Resting Cell: Right Atrium"), Is.EqualTo("Right Atrium"));
            Assert.That(Explored.NameOf("Zone_Stomach", "Resting Cell: Body"), Is.EqualTo("Stomach Body"));
            Assert.That(Explored.NameOf("Zone_Heart", "Pacekeeper's Room"), Is.EqualTo("Pacekeeper's Room"));
            Assert.That(Explored.NameOf("Zone_Heart", "Left Atrium Room"), Is.Null, "a side room has no name of its own");
        }

        [Test]
        public void TheSaveKeepsThemAndAnOldSaveHasNone()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            s.explored.Add("Zone_Lungs/Carina");
            Assert.That(GameState.FromJson(s.ToJson()).explored, Is.EqualTo(new[] { "Zone_Lungs/Carina" }));
            Assert.That(GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\",\"entrance\":\"start\"}").explored, Is.Empty);
        }
    }
}
