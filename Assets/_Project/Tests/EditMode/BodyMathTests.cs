using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class BodyMathTests
    {
        [Test]
        public void TheBodyFightsHarderWithEverySecondOrgan()
        {
            BodyStage After(int organs) => BodyCalendar.StageAt(BodyCalendar.Steps(1f, organs));
            Assert.That(new[] { After(0), After(1), After(2), After(3), After(4), After(5), After(6), After(7) }, Is.EqualTo(new[]
            {
                BodyStage.Innate, BodyStage.Innate, BodyStage.Fever, BodyStage.Fever,
                BodyStage.Antibodies, BodyStage.Antibodies, BodyStage.TCells, BodyStage.TCells,
            }));
        }

        [Test]
        public void WaitingBringsThemTooButLater()
        {
            BodyStage On(float day) => BodyCalendar.StageAt(BodyCalendar.Steps(day, 0));
            foreach (BodyStage s in new[] { BodyStage.Fever, BodyStage.Antibodies, BodyStage.TCells })
            {
                float day = BodyCalendar.LatestDay(s);
                Assert.That(On(day - 0.1f), Is.EqualTo(s - 1), $"the day before {s}");
                Assert.That(On(day), Is.EqualTo(s));
            }
            Assert.That(BodyCalendar.LatestDay(BodyStage.Fever), Is.EqualTo(10f), "an hour and a half of play");
            Assert.That(BodyCalendar.StageAt(BodyCalendar.Steps(10f, 1)), Is.EqualTo(BodyStage.Fever), "whichever is further along");
        }

        [Test]
        public void SoonerNeverTakesYourFirstOrganAndKeepsTheOrder()
        {
            for (int sooner = 0; sooner <= 6; sooner++)
            {
                Assert.That(BodyCalendar.StepOf(BodyStage.Fever, sooner), Is.GreaterThanOrEqualTo(1));
                Assert.That(BodyCalendar.StageAt(0f, sooner), Is.EqualTo(BodyStage.Innate));
            }
            Assert.That(BodyCalendar.StepOf(BodyStage.TCells, 2), Is.EqualTo(4));
        }

        [Test]
        public void EveryStageHasAnOrganOfItsOwnHoweverSoonOrLate()
        {
            int[] Steps(int sooner) => new[] { BodyCalendar.StepOf(BodyStage.Fever, sooner), BodyCalendar.StepOf(BodyStage.Antibodies, sooner), BodyCalendar.StepOf(BodyStage.TCells, sooner) };
            Assert.That(Steps(DifficultyMath.StepsSooner(ImmuneDifficulty.Gentle)), Is.EqualTo(new[] { 3, 5, 6 }), "T cells still come before the last organ");
            Assert.That(Steps(DifficultyMath.StepsSooner(ImmuneDifficulty.Normal)), Is.EqualTo(new[] { 2, 4, 6 }));
            Assert.That(Steps(DifficultyMath.StepsSooner(ImmuneDifficulty.Fierce)), Is.EqualTo(new[] { 1, 3, 5 }));
            // From the gentlest first game to the fiercest New Game+, and past both.
            for (int sooner = -4; sooner <= 6; sooner++)
            {
                int[] s = Steps(sooner);
                Assert.That(s[0] >= 1 && s[0] <= s[1] && s[1] <= s[2] && s[2] <= BodyCalendar.LastStep, Is.True, $"{sooner}: {s[0]}, {s[1]}, {s[2]}");
                if (sooner >= -1) Assert.That(s[0] < s[1] && s[1] < s[2], Is.True, $"{sooner}: {s[0]}, {s[1]}, {s[2]}");
            }
        }

        [Test]
        public void TheSpikeYouShowIsLearnedOnlyWhileYoureOutInTheOpen()
        {
            var m = new SpikeMemory(exposureRate: 0.1f, forgetRate: 0.01f);
            m.Step(2f, ReceptorShape.Wedge, true, 1f);
            Assert.That(m[ReceptorShape.Wedge], Is.EqualTo(0.2f).Within(1e-5f));
            m.Step(5f, ReceptorShape.Wedge, false, 1f);
            Assert.That(m[ReceptorShape.Wedge], Is.EqualTo(0.2f).Within(1e-5f), "hidden: neither learned nor forgotten");
            m.Step(2f, ReceptorShape.Wedge, true, 0.5f);
            Assert.That(m[ReceptorShape.Wedge], Is.EqualTo(0.3f).Within(1e-5f), "slower before antibodies");
            Assert.That(m.IsLearned(ReceptorShape.Wedge), Is.False);
            m.Expose(ReceptorShape.Wedge, 0.1f);
            Assert.That(m.IsLearned(ReceptorShape.Wedge), Is.True);
        }

        [Test]
        public void SwappingLetsTheOldSpikeBeForgottenAndStartsTheNewOneFresh()
        {
            var m = new SpikeMemory(exposureRate: 0.1f, forgetRate: 0.01f);
            m.Expose(ReceptorShape.Wedge, 0.8f);
            m.Step(10f, ReceptorShape.Star, true, 1f);
            Assert.That(m[ReceptorShape.Wedge], Is.EqualTo(0.7f).Within(1e-5f));
            Assert.That(m[ReceptorShape.Star], Is.EqualTo(1f).Within(1e-5f), "learning caps at 1");
            Assert.That(m[ReceptorShape.Block], Is.EqualTo(0f));
        }
    }
}
