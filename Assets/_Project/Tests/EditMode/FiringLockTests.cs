using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 30.2: only quick or long counts, a wrong gap starts it over, and turning too far costs nothing.</summary>
    public sealed class FiringLockTests
    {
        private static void Wait(FiringLock f, float seconds)
        {
            for (float t = 0f; t < seconds - 0.001f; t += 0.01f) f.Step(0.01f, out _);
        }

        private static FiringLock Ready(string gaps, float ease = 1f)
        {
            var f = new FiringLock(gaps, ease);
            int fired = 0;
            for (float t = 0f; t < 10f && !f.Listening; t += 0.01f) if (f.Step(0.01f, out _)) fired++;
            Assert.That(f.Listening, Is.True);
            Assert.That(fired, Is.EqualTo(gaps.Length + 1), "it fires every spike once");
            return f;
        }

        [Test]
        public void SloppyIsFineAsLongAsQuickIsQuick([Values(0.15f, 0.35f, 0.55f)] float quick, [Values(0.7f, 0.95f, 1.6f)] float slow)
        {
            FiringLock f = Ready("ssl");
            Assert.That(f.Press(true), Is.EqualTo(FiringPress.Right));
            Wait(f, quick);
            Assert.That(f.Press(true), Is.EqualTo(FiringPress.Right));
            Wait(f, quick);
            Assert.That(f.Press(true), Is.EqualTo(FiringPress.Right));
            Wait(f, slow);
            Assert.That(f.Press(true), Is.EqualTo(FiringPress.Open));
            Assert.That(f.IsOpen, Is.True);
        }

        [Test]
        public void AWrongGapStartsItOver()
        {
            FiringLock f = Ready("ls");
            f.Press(true);
            Wait(f, 0.3f);
            Assert.That(f.Press(true), Is.EqualTo(FiringPress.TooSoon));
            Assert.That(f.Copied, Is.EqualTo(0));
            Assert.That(f.Press(true), Is.EqualTo(FiringPress.NotYet), "it fires again first");
            Assert.That(f.Misses, Is.EqualTo(1));

            f = Ready("sl");
            f.Press(true);
            Wait(f, 0.9f);
            Assert.That(f.Press(true), Is.EqualTo(FiringPress.TooLate));
        }

        [Test]
        public void HammeringNeverGetsYouIn()
        {
            foreach (string gaps in new[] { "ssl", "lsss", "lsl" })
            {
                var f = new FiringLock(gaps, 2f);
                for (float t = 0f; t < 60f; t += 0.01f)
                {
                    f.Step(0.01f, out _);
                    if ((int)(t * 100f) % 12 == 0) f.Press(true);
                }
                Assert.That(f.IsOpen, Is.False, gaps);
            }
        }

        [Test]
        public void NotLinedUpDoesntCountAndGivingUpFiresItAgain()
        {
            FiringLock f = Ready("ss");
            Assert.That(f.Press(false), Is.EqualTo(FiringPress.NotFitting));
            Assert.That(f.Misses, Is.EqualTo(0));
            Wait(f, 5f);
            Assert.That(f.Listening, Is.True, "it waits for your first press as long as you like");
            f.Press(true);
            bool gave = false;
            for (float t = 0f; t < 2.5f && !gave; t += 0.01f) f.Step(0.01f, out gave);
            Assert.That(gave, Is.True);
            Assert.That(f.Listening, Is.False);
        }
    }
}
