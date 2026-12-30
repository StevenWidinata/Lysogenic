using Lysogenic.Game;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.3: loud or quiet, counted from what you did, and kept in the save.</summary>
    public sealed class PlayStyleTests
    {
        [Test]
        public void ItLeansTheWayYouPlay()
        {
            Assert.That(new PlayStyle(9, 3).IsLoud, Is.True);
            Assert.That(new PlayStyle(3, 9).IsLoud, Is.False);
            Assert.That(new PlayStyle(9, 3).Lean, Is.EqualTo(0.75f).Within(1e-4f));
            Assert.That(new PlayStyle(0, 0).Lean, Is.EqualTo(0.5f));
            Assert.That(new PlayStyle(10, 10).IsLoud, Is.True, "an ending always opens");
        }

        [Test]
        public void ItSaysNothingUntilThereIsEnoughToGoOn()
        {
            Assert.That(new PlayStyle(PlayStyle.Enough - 1, 0).TooEarly, Is.True);
            Assert.That(new PlayStyle(PlayStyle.Enough, 0).TooEarly, Is.False);
            // The words never disagree with the ending.
            for (int loud = 0; loud <= 40; loud++)
            {
                var s = new PlayStyle(loud, 40 - loud);
                StringAssert.Contains(s.IsLoud ? "oud" : "uiet", s.Line);
            }
        }

        [Test]
        public void ASaveCountsWhatYouDidButNotWhatTheCopiesDid()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            s.SetCell("Zone_Lungs/a", (int)HostCell.CellState.Sleeping, 0);
            s.SetCell("Zone_Lungs/b", (int)HostCell.CellState.Sleeping, 0, bySwarm: true);
            s.SetCell("Zone_Lungs/c", (int)HostCell.CellState.Burst, 0, bySwarm: true);
            s.SetCell("Zone_Lungs/d", (int)HostCell.CellState.Burst, 0, jackpot: true);
            s.SetCell("Zone_Lungs/e", (int)HostCell.CellState.Cleared, 0);
            s.popped = 2;
            s.slippedPast = 4;
            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back.Style.Loud, Is.EqualTo(3), "one burst, two pops");
            Assert.That(back.Style.Quiet, Is.EqualTo(5), "one hidden, four slipped past");
        }

        [Test]
        public void WakingASleepingCellMovesItToTheLoudSide()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            s.SetCell("Zone_Lungs/a", (int)HostCell.CellState.Sleeping, 0);
            Assert.That(s.Style.Quiet, Is.EqualTo(1));
            s.SetCell("Zone_Lungs/a", (int)HostCell.CellState.Burst, 0);
            Assert.That(s.Style.Quiet, Is.EqualTo(0));
            Assert.That(s.Style.Loud, Is.EqualTo(1));
        }
    }
}
