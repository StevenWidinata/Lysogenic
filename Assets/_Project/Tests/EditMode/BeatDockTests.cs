using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 25.2: a heart cell's lock takes three presses on the beat, and a miss costs only that beat.</summary>
    public sealed class BeatDockTests
    {
        private const float Beat = 60f / 72f;

        [Test]
        public void OffsetIsSignedSecondsFromTheNearestLub()
        {
            Assert.That(BeatMath.Offset(0f, 1f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(BeatMath.Offset(0.1f, 1f), Is.EqualTo(0.1f).Within(1e-4f), "late");
            Assert.That(BeatMath.Offset(0.9f, 0.5f), Is.EqualTo(-0.05f).Within(1e-4f), "early, in seconds");
        }

        [Test]
        public void TheDubIsNeverOnTheBeat([Values(60f, 72f, 100f, 125f, 180f)] float rate, [Values(1f, 1.5f)] float ease)
        {
            float beat = 60f / rate;
            float dub = BeatMath.Offset(Lysogenic.Body.ValveMath.HeartDubAt, beat);
            Assert.That(BeatMath.OnBeat(dub, beat, ease), Is.False, "pressing on the second thump is a miss");
            Assert.That(BeatMath.OnBeat(0f, beat, ease), Is.True);
        }

        [Test]
        public void ThreeBeatsOpenIt()
        {
            var l = new BeatLock();
            for (int i = 1; i <= 3; i++)
            {
                Assert.That(NextBeat(l, 0.05f, true), Is.EqualTo(BeatPress.Hit));
                Assert.That(l.Lit, Is.EqualTo(i));
            }
            Assert.That(l.IsOpen, Is.True);
        }

        [Test]
        public void AMissCostsThatBeatAndNotTheOnesBefore()
        {
            var l = new BeatLock();
            NextBeat(l, 0f, true);
            Assert.That(NextBeat(l, 0.7f, true), Is.EqualTo(BeatPress.OffBeat), "well before the next lub");
            Assert.That(l.Press(0.98f, Beat, true), Is.EqualTo(BeatPress.Spent), "so that lub is gone");
            l.Step(0.02f);
            Assert.That(l.Press(0.03f, Beat, true), Is.EqualTo(BeatPress.Spent));
            Assert.That(l.Lit, Is.EqualTo(1), "the first one stays");
            Assert.That(NextBeat(l, 0f, true), Is.EqualTo(BeatPress.Hit), "and the one after counts");
        }

        [Test]
        public void OneBeatIsGoodForOnePress()
        {
            var l = new BeatLock();
            l.Step(0.5f);
            Assert.That(l.Press(0.95f, Beat, true), Is.EqualTo(BeatPress.Hit), "a touch early");
            l.Step(0.01f);
            Assert.That(l.Press(0.05f, Beat, true), Is.EqualTo(BeatPress.Spent), "the same lub");
        }

        [Test]
        public void ItHasToBeLinedUp()
        {
            var l = new BeatLock();
            Assert.That(NextBeat(l, 0f, false), Is.EqualTo(BeatPress.NotFitting));
            Assert.That(l.Lit, Is.EqualTo(0));
        }

        [Test]
        public void HammeringTheKeyDoesNotWork([Values(72f, 125f)] float rate, [Values(5f, 8f, 12f)] float pressesPerSecond)
        {
            var l = new BeatLock();
            float beat = 60f / rate, t = 0.5f * beat;
            int hits = 0, beats = 20;
            for (float next = t; t < beats * beat; t += 1f / 120f)
            {
                float phase = UnityEngine.Mathf.Repeat(t / beat, 1f);
                l.Step(phase);
                if (t < next) continue;
                next += 1f / pressesPerSecond;
                if (l.Press(phase, beat, true) == BeatPress.Hit) hits++;
            }
            Assert.That(hits, Is.LessThanOrEqualTo(beats / 4), "a press between beats uses the next one up");
        }

        /// <summary>Run on to the next beat and press at this phase of it.</summary>
        private static BeatPress NextBeat(BeatLock l, float phase, bool fits)
        {
            l.Step(0.6f);
            l.Step(0.99f);
            l.Step(0f);
            return l.Press(phase, Beat, fits);
        }
    }
}
