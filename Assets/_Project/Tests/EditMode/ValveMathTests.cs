using Lysogenic.Body;
using Lysogenic.Game;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 25.1: when the heart's valves open, and what they do to whoever is in front of them.</summary>
    public sealed class ValveMathTests
    {
        private const float Dub = ValveMath.HeartDubAt;

        [Test]
        public void OutletsOpenOnTheLubAndInletsOnTheDub()
        {
            Assert.That(ValveMath.Openness(ValveKind.Outlet, 0.2f, Dub, 72f), Is.EqualTo(1f), "between lub and dub the heart squeezes");
            Assert.That(ValveMath.Openness(ValveKind.Inlet, 0.2f, Dub, 72f), Is.EqualTo(0f));
            Assert.That(ValveMath.Openness(ValveKind.Outlet, 0.7f, Dub, 72f), Is.EqualTo(0f), "after the dub it fills");
            Assert.That(ValveMath.Openness(ValveKind.Inlet, 0.7f, Dub, 72f), Is.EqualTo(1f));
        }

        [TestCase(60f)]
        [TestCase(72f)]
        [TestCase(80f)]
        public void AtRestAVentriclesTwoValvesAreNeverOpenTogether(float rate)
        {
            for (float p = 0f; p < 1f; p += 0.005f)
                Assert.That(Mathf.Min(ValveMath.Openness(ValveKind.Inlet, p, Dub, rate), ValveMath.Openness(ValveKind.Outlet, p, Dub, rate)),
                    Is.EqualTo(0f), $"both open at phase {p:0.000}");
        }

        [TestCase(72f)]
        [TestCase(94f)]
        [TestCase(125f)]
        [TestCase(160f)]
        public void HoweverFastTheHeartGoesAValveStaysOpenLongEnoughToGetThrough(float rate)
        {
            foreach (ValveKind kind in new[] { ValveKind.Inlet, ValveKind.Outlet })
            {
                float seconds = ValveMath.OpenShare(kind, Dub, rate) * 60f / rate;
                Assert.That(seconds, Is.GreaterThanOrEqualTo(ValveMath.MinOpenSeconds - 1e-4f), $"{kind} at {rate}");
                Assert.That(ValveMath.OpenShare(kind, Dub, rate), Is.LessThan(1f), "and it still shuts");
            }
        }

        [Test]
        public void TheRingFillsWhileItsShutAndIsFullAsItOpens()
        {
            float open = ValveMath.OpensAt(ValveKind.Outlet, Dub), share = ValveMath.OpenShare(ValveKind.Outlet, Dub, 72f);
            Assert.That(ValveMath.Wait(ValveKind.Outlet, open + share + 0.001f, Dub, 72f), Is.LessThan(0.01f), "just shut");
            Assert.That(ValveMath.Wait(ValveKind.Outlet, open - 0.001f, Dub, 72f), Is.GreaterThan(0.99f), "about to open");
            Assert.That(ValveMath.Wait(ValveKind.Outlet, open + share * 0.5f, Dub, 72f), Is.EqualTo(1f), "open");
        }

        [Test]
        public void TheBackwashIsStrongestAtTheValveAndTheBloodPullsFromBothSides()
        {
            Assert.That(ValveMath.Backwash(0f, 6f), Is.EqualTo(1f));
            Assert.That(ValveMath.Backwash(3f, 6f), Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(ValveMath.Backwash(7f, 6f), Is.EqualTo(0f));
            Assert.That(ValveMath.Backwash(-1f, 6f), Is.EqualTo(0f), "behind it there's none");
            Assert.That(ValveMath.Pull(-2f, 6f), Is.EqualTo(1f));
            Assert.That(ValveMath.Pull(2f, 6f), Is.EqualTo(1f));
            Assert.That(ValveMath.Pull(6f, 6f), Is.EqualTo(0f));
        }

        [Test]
        public void TheDubMovesInTheHeartAndOnlyThere()
        {
            Assert.That(RhythmMath.HeartPulse(Dub, Dub), Is.GreaterThan(0.5f));
            Assert.That(RhythmMath.HeartPulse(Dub), Is.LessThan(0.05f), "anywhere else it's still early in the beat");
            Assert.That(RhythmMath.HeartPulse(RhythmMath.DubAt), Is.GreaterThan(0.5f));
        }

        [TestCase(2)]
        [TestCase(3)]
        public void TheLeafletsMeetInTheMiddleAndHingeAtTheRim(int count)
        {
            Mesh m = HeartValve.LeafletMesh(count);
            Bounds b = m.bounds;
            Assert.That(b.max.y, Is.EqualTo(1f).Within(1e-3f), "its tip reaches the valve's middle");
            float sagitta = 1f - Mathf.Cos(Mathf.PI / count);
            Assert.That(b.min.y, Is.EqualTo(0f).Within(1e-3f), "the middle of its rim is the hinge");
            Assert.That(sagitta, Is.GreaterThan(0f));
            Assert.That(b.min.z, Is.LessThan(-0.05f), "it bellies back against the blood it holds");
        }

        [Test]
        public void EveryPartOfTheHeartSaysWhatToDo()
        {
            foreach (HeartPart part in System.Enum.GetValues(typeof(HeartPart)))
                Assert.That(GoalMath.HeartText(part), Is.Not.Null.And.Not.Empty, part.ToString());
            Assert.That(GoalMath.HeartText(HeartPart.RightAtrium), Does.Contain("dub"));
            Assert.That(GoalMath.HeartText(HeartPart.RightVentricle), Does.Contain("lub").And.Contain("{Dash}"));
            Assert.That(GoalMath.HeartText(HeartPart.LeftAtrium), Does.Contain("dub"));
            Assert.That(GoalMath.HeartText(HeartPart.LeftVentricle), Does.Contain("lub").And.Contain("{Dash}"));
        }
    }
}
