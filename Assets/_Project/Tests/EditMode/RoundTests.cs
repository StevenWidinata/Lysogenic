using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.5: New Game+, what you keep and how much harder the next body is.</summary>
    public sealed class RoundTests
    {
        [TearDown]
        public void TearDown() => HostLines.MovedOn(0);

        [Test]
        public void AFirstGameIsAsItWasAndEachRoundIsNoEasierUpToALimit()
        {
            Assert.That(RoundMath.Notice(0), Is.EqualTo(1f));
            Assert.That(RoundMath.ExtraHits(0), Is.EqualTo(0));
            Assert.That(RoundMath.StepsSooner(0), Is.EqualTo(0));
            Assert.That(RoundMath.Notice(1), Is.GreaterThan(1f));
            Assert.That(RoundMath.ExtraHits(1), Is.EqualTo(1));
            Assert.That(RoundMath.StepsSooner(1), Is.EqualTo(1));
            for (int r = 1; r < 12; r++)
            {
                Assert.That(RoundMath.Notice(r), Is.GreaterThanOrEqualTo(RoundMath.Notice(r - 1)));
                Assert.That(RoundMath.ExtraHits(r), Is.GreaterThanOrEqualTo(RoundMath.ExtraHits(r - 1)));
                Assert.That(RoundMath.StepsSooner(r), Is.GreaterThanOrEqualTo(RoundMath.StepsSooner(r - 1)));
            }
            Assert.That(RoundMath.Notice(50), Is.EqualTo(RoundMath.Notice(RoundMath.Hardest)));
            Assert.That(BodyCalendar.StepOf(BodyStage.Fever, RoundMath.StepsSooner(50)), Is.EqualTo(1), "never a fever before your first organ");
        }

        [Test]
        public void TheBodyKnowsYourLastShapeFromTheStart()
        {
            Assert.That(RoundMath.Remembered, Is.GreaterThan(SpikeMemory.LearnedAt));
        }

        [Test]
        public void YouKeepWhatYouGrewAndTheBodyStartsFresh()
        {
            GameState old = GameState.NewGame("Zone_Brain", "from-bloodstream");
            old.exp = 900;
            old.material = 42;
            old.species = "virus";
            old.spike = (int)ReceptorShape.Star;
            old.mutations.Add("m");
            old.notebook.Add("n");
            old.day = 9f;
            old.popped = 30;
            old.SetFinished(BodyAtlas.Brain, true);
            old.BeatBoss("dust-keeper");
            old.SetCell("Zone_Lungs/a", (int)HostCell.CellState.Burst, 0);
            old.endings.Add(SneezeRun.EndingId);
            old.hintsDone.Add(BreathedIn.DoneId);
            old.hintsDone.Add("swim");
            GameState next = GameState.After(old, "Zone_Lungs", "start", ReceptorShape.Star);
            Assert.That(next.hintsDone, Is.EqualTo(new[] { "swim" }), "breathed in again, but not taught again");

            Assert.That((next.exp, next.material, next.species, next.spike), Is.EqualTo((900, 42, "virus", (int)ReceptorShape.Star)));
            Assert.That(next.mutations, Is.EqualTo(new[] { "m" }));
            Assert.That(next.notebook, Is.EqualTo(new[] { "n" }));
            Assert.That((next.zone, next.day, next.popped, next.round, next.hosts), Is.EqualTo(("Zone_Lungs", 1f, 0, 1, 1)));
            Assert.That(next.finishedOrgans, Is.Empty);
            Assert.That(next.bossesBeaten, Is.Empty);
            Assert.That(next.cells, Is.Empty);
            Assert.That(next.endings, Is.Empty, "both can be reached again");
            Assert.That(next.spikeMemory.Count, Is.EqualTo(1));
            Assert.That(next.spikeMemory[0].shape, Is.EqualTo((int)ReceptorShape.Star));
            Assert.That(old.mutations.Count, Is.EqualTo(1));
            next.mutations.Add("x");
            Assert.That(old.mutations.Count, Is.EqualTo(1), "its own copy");
        }

        [Test]
        public void HidingKeepsTheSameHostAndTheSneezeMovesOn()
        {
            GameState old = GameState.NewGame("Zone_Brain", "from-bloodstream");
            old.endings.Add(SneezeRun.EndingId);
            old.endings.Add(HideRun.EndingId);
            old.hintsDone.Add(BreathedIn.DoneId);
            GameState next = GameState.After(old, "Zone_Lungs", "start", ReceptorShape.Wedge);
            Assert.That(next.hosts, Is.EqualTo(0), "the last ending counts");
            Assert.That(next.hintsDone, Contains.Item(BreathedIn.DoneId), "already inside");
        }

        [Test]
        public void InRobinTheFriendOnThePhoneIsTheHostYouLeft()
        {
            HostLines.MovedOn(0);
            StringAssert.Contains("Robin", HostLines.Call(0));
            HostLines.MovedOn(1);
            for (int i = 0; i < HostLines.Calls.Length; i++)
            {
                StringAssert.DoesNotContain("Robin", HostLines.Call(i));
                StringAssert.Contains("Sam", HostLines.Call(i));
            }
            StringAssert.Contains("Sam", EndingScreen.Story(SneezeRun.EndingId));
        }
    }
}
