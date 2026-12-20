using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 20.3a: the shapes of the player's moves and the freeze rule, without a scene.</summary>
    public sealed class MotionMathTests
    {
        private static readonly ReceptorShape[] Spikes = { ReceptorShape.Wedge, ReceptorShape.Block, ReceptorShape.Star };

        [Test]
        public void StretchingKeepsTheBodysVolume()
        {
            foreach (float k in new[] { 0.6f, 1f, 1.4f })
            {
                Vector3 s = MotionMath.Stretch(k);
                Assert.That(s.z, Is.EqualTo(k).Within(1e-4f));
                Assert.That(s.x * s.y * s.z, Is.EqualTo(1f).Within(1e-3f));
            }
        }

        [Test]
        public void AGapIsTightOnlyWhenItsNearlyAsNarrowAsYou()
        {
            Assert.That(MotionMath.Tightness(5f), Is.EqualTo(0f), "a whole doorway");
            Assert.That(MotionMath.Tightness(float.MaxValue), Is.EqualTo(0f), "open water");
            Assert.That(MotionMath.Tightness(1f), Is.EqualTo(1f), "barely fits");
            Assert.That(MotionMath.Tightness(1.6f), Is.GreaterThan(MotionMath.Tightness(2.2f)));
        }

        [Test]
        public void EverySpikePullsBackThenLungesForwardInItsOwnWay()
        {
            foreach (ReceptorShape s in Spikes)
            {
                Assert.That(MotionMath.WindUp(s, 0f).Offset.z, Is.EqualTo(0f).Within(1e-4f), $"{s} starts from rest");
                BodyPose back = MotionMath.WindUp(s, 1f), lunge = MotionMath.Lunge(s, 0.5f);
                Assert.That(back.Offset.z, Is.LessThan(-0.2f), $"{s} pulls back");
                Assert.That(back.Turn.x, Is.LessThan(0f), $"{s} cocks its spike back");
                Assert.That(back.Scale.z, Is.LessThan(0.9f), $"{s} squashes up");
                Assert.That(lunge.Offset.z, Is.GreaterThan(0f), $"{s} lunges forward");
                Assert.That(lunge.Turn.x, Is.GreaterThan(30f), $"{s} goes spike first");
            }
            Assert.That(MotionMath.Lunge(ReceptorShape.Star, 1f).Spin, Is.EqualTo(360f).Within(0.1f), "the star spins a whole turn");
            Assert.That(MotionMath.Lunge(ReceptorShape.Wedge, 0.5f).Spin, Is.EqualTo(0f));
            Assert.That(MotionMath.Lunge(ReceptorShape.Wedge, 0.5f).Turn.x, Is.GreaterThan(MotionMath.Lunge(ReceptorShape.Block, 0.5f).Turn.x), "the wedge stabs");
            Assert.That(MotionMath.Lunge(ReceptorShape.Block, 0.5f).Scale.x, Is.GreaterThan(1.1f), "the block goes in wide");
        }

        [Test]
        public void TheLashCoilsBackThenWhipsRoundAndSettles()
        {
            Assert.That(MotionMath.LashSwing(0f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(MotionMath.LashSwing(0.2f), Is.EqualTo(-1f).Within(1e-3f));
            Assert.That(MotionMath.LashSwing(0.6f), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(MotionMath.LashSwing(1f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(MotionMath.Lash(0.6f, 1f).Turn.y, Is.EqualTo(-MotionMath.Lash(0.6f, -1f).Turn.y).Within(1e-3f), "either side");
        }

        [Test]
        public void WholeTurnsEndWhereTheyBegan()
        {
            Assert.That(MotionMath.Tumble(0f), Is.EqualTo(0f).Within(1e-3f));
            Assert.That(MotionMath.Tumble(1f), Is.EqualTo(360f).Within(1e-3f));
            Assert.That(MotionMath.Dash(1f, true).Spin, Is.EqualTo(360f).Within(1e-3f), "a perfect dodge twirls");
            Assert.That(MotionMath.Dash(0.5f, false).Spin, Is.EqualTo(0f), "a plain dash doesn't");
        }

        [Test]
        public void TheTwitchHangsBackThenSnapsForwardWithNoJumpBetweenStrides()
        {
            Assert.That(MotionMath.Twitch(0f), Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(MotionMath.Twitch(0.72f), Is.EqualTo(-0.5f).Within(1e-3f));
            Assert.That(MotionMath.Twitch(0.9999f), Is.EqualTo(0.5f).Within(1e-2f));
            Assert.That(MotionMath.TwitchSnap(0.3f), Is.EqualTo(0f));
            Assert.That(MotionMath.TwitchSnap(0.86f), Is.GreaterThan(0.9f));
        }

        [Test]
        public void YouOnlyTrembleOnceTheCellIsHalfWayToThrowingYouOff()
        {
            Assert.That(MotionMath.Tremble(0.4f), Is.EqualTo(0f));
            Assert.That(MotionMath.Tremble(0.75f), Is.EqualTo(0.5f).Within(1e-3f));
            Assert.That(MotionMath.Dock(1f, 0.5f, true, 0f, 1f, 1f).Shake, Is.EqualTo(1f).Within(1e-3f));
        }

        [Test]
        public void TheHopLeavesTheGroundAndEndsSmallInsideTheCell()
        {
            Assert.That(MotionMath.HopIn(0f).Offset.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(MotionMath.HopIn(0.6f).Offset.y, Is.GreaterThan(0.3f));
            Assert.That(MotionMath.HopIn(1f).Offset.y, Is.EqualTo(0f).Within(0.01f));
            Assert.That(MotionMath.HopIn(1f).Scale.y, Is.LessThan(0.5f));
        }

        [Test]
        public void TheSpringOvershootsThenSettlesEvenOnASlowFrame()
        {
            var s = new BodySpring();
            float most = 0f;
            for (int i = 0; i < 60; i++) { s.Step(1f, 200f, 12f, 1f / 60f); most = Mathf.Max(most, s.Value); }
            Assert.That(most, Is.GreaterThan(1.05f), "it pops past");
            for (int i = 0; i < 10; i++) s.Step(1f, 200f, 12f, 0.3f);
            Assert.That(s.Value, Is.EqualTo(1f).Within(0.01f));
        }

        [Test]
        public void YouFreezeAfterAMomentOfKeepingStillNearACalmCell()
        {
            var f = new FreezeMeter(0.35f);
            f.Step(0.2f, true, true, false);
            Assert.That(f.IsFrozen, Is.False, "not at once");
            f.Step(0.2f, true, true, false);
            Assert.That(f.IsFrozen, Is.True);
            f.Step(0.01f, false, true, false);
            Assert.That(f.IsFrozen, Is.False, "moving breaks it at once");
            f.Step(1f, true, false, false);
            Assert.That(f.IsFrozen, Is.False, "nothing near to freeze for");
            f.Step(1f, true, true, true);
            Assert.That(f.IsFrozen, Is.False, "too late once one is after you");
        }
    }
}
