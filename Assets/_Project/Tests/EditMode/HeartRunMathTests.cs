using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 25.4: the finale's counts are fair to slow germs, and what taking the heart does to alarms.</summary>
    public sealed class HeartRunMathTests
    {
        [Test]
        public void EveryCountIsWholeBarsAndLongEnough(
            [Values(16f, 24f, 32f)] float distance, [Values(4.7f, 5.5f, 6.9f)] float speed, [Values(72f, 83f, 110f)] float rate)
        {
            int beats = HeartRunMath.BeatsFor(distance, speed, rate);
            Assert.That(beats % HeartRunMath.Bar, Is.EqualTo(0));
            float seconds = beats * 60f / rate, needed = distance / speed;
            Assert.That(seconds, Is.GreaterThan(needed), "you can get there");
            Assert.That(seconds, Is.LessThan(needed * 2f + 4f), "but not at a stroll");
        }

        [Test]
        public void ASlowerGermNeverGetsFewerBeats()
        {
            Assert.That(HeartRunMath.BeatsFor(28f, 4.7f, 83f), Is.GreaterThanOrEqualTo(HeartRunMath.BeatsFor(28f, 6.9f, 83f)));
        }

        [Test]
        public void AGentleHeartWaitsABarLongerAndAFierceOneCanStillBeBeaten(
            [Values(16f, 24f, 32f)] float distance, [Values(4.7f, 5.5f, 6.9f)] float speed)
        {
            int normal = HeartRunMath.BeatsFor(distance, speed, 83f);
            int gentle = HeartRunMath.BeatsFor(distance, speed, 83f, ImmuneDifficulty.Gentle), fierce = HeartRunMath.BeatsFor(distance, speed, 83f, ImmuneDifficulty.Fierce);
            Assert.That(HeartRunMath.BeatsFor(distance, speed, 83f, ImmuneDifficulty.Normal), Is.EqualTo(normal));
            Assert.That(gentle, Is.GreaterThanOrEqualTo(normal + HeartRunMath.Bar));
            Assert.That(fierce, Is.LessThanOrEqualTo(normal));
            Assert.That(gentle % HeartRunMath.Bar + fierce % HeartRunMath.Bar, Is.EqualTo(0), "whole bars");
            Assert.That(fierce * 60f / 83f, Is.GreaterThan(distance / speed), "you can get there");
        }

        [Test]
        public void TheCountEndsInGo()
        {
            Assert.That(HeartRunMath.Count(3), Is.EqualTo("3"));
            Assert.That(HeartRunMath.Count(0), Is.EqualTo("Go"));
        }

        [Test]
        public void WithTheHeartTakenAlarmsBuildSlowerButSettleTheSame()
        {
            var before = new AlertMeter();
            var after = new AlertMeter();
            before.Step(1f, true, false);
            after.Step(1f, true, false, HeartRunMath.AlertGainAfter);
            Assert.That(after.Value, Is.EqualTo(before.Value * HeartRunMath.AlertGainAfter).Within(1e-4f));
        }
    }
}
