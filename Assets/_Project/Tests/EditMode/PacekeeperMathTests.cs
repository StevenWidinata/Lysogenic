using Lysogenic.Immune;
using NUnit.Framework;
using UnityEngine;
using Move = Lysogenic.Immune.PacekeeperMath.Move;

namespace Lysogenic.Tests
{
    /// <summary>Phase 25.3: the Pacekeeper's moves, and that its beat always gives you time to answer.</summary>
    public sealed class PacekeeperMathTests
    {
        [Test]
        public void EachStageAddsAMove()
        {
            Assert.That(PacekeeperMath.MoveFor(1, 0), Is.EqualTo(Move.Lunge));
            Assert.That(PacekeeperMath.MoveFor(1, 1), Is.EqualTo(Move.Lunge));
            Assert.That(PacekeeperMath.MoveFor(2, 1), Is.EqualTo(Move.Wave));
            Assert.That(PacekeeperMath.MoveFor(3, 0), Is.EqualTo(Move.Skip), "the last stage opens with its new trick");
            Assert.That(PacekeeperMath.MoveFor(3, 3), Is.EqualTo(Move.Skip), "round again");
        }

        [Test]
        public void TheHeartRacesMoreWithEachStage()
        {
            Assert.That(PacekeeperMath.HeartSpeed(1), Is.GreaterThan(1f));
            Assert.That(PacekeeperMath.HeartSpeed(2), Is.GreaterThan(PacekeeperMath.HeartSpeed(1)));
            Assert.That(PacekeeperMath.HeartSpeed(3), Is.GreaterThan(PacekeeperMath.HeartSpeed(2)));
        }

        [Test]
        public void WhereverInTheBeatItStartsYouGetAWarning([Values(1, 2, 3)] int stage, [Values(Move.Lunge, Move.Wave, Move.Skip)] Move move)
        {
            float beat = 60f / (72f * PacekeeperMath.HeartSpeed(stage));
            for (float phase = 0f; phase < 1f; phase += 0.05f)
            {
                float warn = PacekeeperMath.TimeLeft(PacekeeperMath.BeatsToCount(move, phase), phase, beat);
                Assert.That(warn, Is.GreaterThan(move == Move.Lunge ? 0.7f : 1.2f), $"phase {phase:0.00}");
                Assert.That(warn, Is.LessThan(3.5f), "and it doesn't stand there for ever");
            }
        }

        [Test]
        public void TheWaveReachesEveryoneAndPasses()
        {
            Assert.That(PacekeeperMath.InWave(5f, 4f), Is.False, "not there yet");
            Assert.That(PacekeeperMath.InWave(5f, 5.5f), Is.True);
            Assert.That(PacekeeperMath.InWave(5f, 9f), Is.False, "gone past");
        }
    }
}
