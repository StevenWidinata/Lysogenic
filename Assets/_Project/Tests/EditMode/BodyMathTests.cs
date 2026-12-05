using Lysogenic.Immune;
using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class BodyMathTests
    {
        [Test]
        public void StagesArriveInOrderOnTheirDays()
        {
            Assert.That(BodyCalendar.StageOn(1f, 3f, 5f, 7f), Is.EqualTo(BodyStage.Innate));
            Assert.That(BodyCalendar.StageOn(3f, 3f, 5f, 7f), Is.EqualTo(BodyStage.Fever));
            Assert.That(BodyCalendar.StageOn(6.9f, 3f, 5f, 7f), Is.EqualTo(BodyStage.Antibodies));
            Assert.That(BodyCalendar.StageOn(20f, 3f, 5f, 7f), Is.EqualTo(BodyStage.TCells));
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
