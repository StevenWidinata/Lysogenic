using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 30.4: the barrier's guards, and the brain's reward.</summary>
    public sealed class BrainRunMathTests
    {
        [Test]
        public void AGuardMoreForEverySeamAndTheySweepAcrossTheMiddle()
        {
            Assert.That(BrainRunMath.GuardsFor(0), Is.EqualTo(2));
            Assert.That(BrainRunMath.GuardsFor(2), Is.EqualTo(BrainRunMath.MostGuards));
            for (int i = 0; i < BrainRunMath.MostGuards; i++)
            {
                float nearest = 99f, furthest = 0f;
                for (float t = 0f; t < 6f; t += 0.02f)
                {
                    float d = BrainRunMath.GuardAt(i, t).magnitude;
                    nearest = Mathf.Min(nearest, d);
                    furthest = Mathf.Max(furthest, d);
                }
                Assert.That(nearest, Is.LessThan(0.2f), "through the middle");
                Assert.That(furthest, Is.EqualTo(BrainRunMath.GuardSweep).Within(0.1f));
            }
        }

        [Test]
        public void TheresAlwaysAGapInTheMiddleBeforeLong([Values(2, 3, 4)] int guards)
        {
            float shut = 0f, longest = 0f;
            for (float t = 0f; t < 60f; t += 0.02f)
            {
                bool clear = true;
                // Long enough to swim past them.
                for (float a = 0f; a < 0.55f; a += 0.05f)
                    for (int i = 0; i < guards; i++) clear &= BrainRunMath.GuardAt(i, t + a).magnitude > BrainRunMath.GuardReach + 0.2f;
                shut = clear ? 0f : shut + 0.02f;
                longest = Mathf.Max(longest, shut);
            }
            Assert.That(longest, Is.LessThan(5f), "a spark lasts long enough to wait for one");
        }

        [Test]
        public void WithTheBrainYoursAlarmsCalmFaster()
        {
            var usual = new AlertMeter(0.2f, 0.05f, 0.1f, 0f);
            var after = new AlertMeter(0.2f, 0.05f, 0.1f, 0f);
            usual.Add(0.9f);
            after.Add(0.9f);
            for (int i = 0; i < 40; i++) { usual.Step(0.1f, false, false); after.Step(0.1f, false, false, 1f, BrainRunMath.CalmAfter); }
            Assert.That(after.Value, Is.LessThan(usual.Value - 0.05f));
        }
    }
}
