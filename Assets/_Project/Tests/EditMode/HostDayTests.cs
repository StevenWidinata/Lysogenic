using Lysogenic.Immune;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.1: the host wakes, goes to bed, and their sleep slows the body and sharpens the immune system.</summary>
    public sealed class HostDayTests
    {
        [Test]
        public void ANewGameStartsInTheMorningWithTheHostAwake()
        {
            Assert.That(HostDay.PartOf(1f), Is.EqualTo(DayPart.Morning));
            Assert.That(HostDay.Asleep(1f), Is.EqualTo(0f));
        }

        [Test]
        public void EveryDayGoesThroughItsFourPartsInOrder()
        {
            foreach (int day in new[] { 1, 2, 9 })
            {
                var last = DayPart.Morning;
                for (float s = 0f; s < 0.999f; s += 0.01f)
                {
                    DayPart now = HostDay.PartOf(day + s);
                    Assert.That(now, Is.GreaterThanOrEqualTo(last), $"day {day + s}");
                    last = now;
                }
                Assert.That(last, Is.EqualTo(DayPart.Night));
            }
        }

        [Test]
        public void SleepSlowsTheHeartAndBreathAndGetsYouNoticedSooner()
        {
            Assert.That(HostDay.Asleep(1.85f), Is.EqualTo(1f));
            Assert.That(HostDay.Heart(1.85f), Is.EqualTo(HostDay.SleepHeart).Within(1e-4f));
            Assert.That(HostDay.Breath(1.85f), Is.EqualTo(HostDay.SleepBreath).Within(1e-4f));
            Assert.That(HostDay.Notice(1.85f), Is.EqualTo(HostDay.SleepNotice).Within(1e-4f));
            Assert.That(HostDay.Heart(1.4f), Is.EqualTo(1f));
            Assert.That(HostDay.Notice(1.4f), Is.EqualTo(1f));
        }

        [Test]
        public void NothingJumpsAsTheyDropOffOrWake()
        {
            for (float d = 1f; d < 3f; d += 0.001f)
                Assert.That(HostDay.Asleep(d + 0.001f), Is.EqualTo(HostDay.Asleep(d)).Within(0.06f), $"day {d}");
        }
    }
}
