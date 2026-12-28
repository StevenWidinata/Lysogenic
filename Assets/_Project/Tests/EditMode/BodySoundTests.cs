using Lysogenic.Body;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.2: the body's sounds are there, its loops loop cleanly, and they follow what the body does.</summary>
    public sealed class BodySoundTests
    {
        [Test]
        public void TheBodysSoundsAreAllThere()
        {
            foreach (string n in new[] { "heart_lub_1", "heart_dub_1", "blood_surge_1", "squish_1", "blood_bed_loop", "lungs_bed_loop", "air_in_loop", "air_out_loop", "rush_loop", "stomach_bed_loop", "gut_bed_loop", "gut_squeeze_loop", "liver_bed_loop", "detox_loop", "medicine_loop", "kidney_bed_loop", "flood_loop", "brain_bed_loop", "signal_loop", "acid_fizz_loop" })
                Assert.That(Resources.Load<AudioClip>("Audio/Body/" + n), Is.Not.Null, n);
        }

        [Test]
        public void LoopsJoinWithoutAClick()
        {
            foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Body"))
            {
                if (!c.name.EndsWith("_loop")) continue;
                Assert.That(c.length, Is.GreaterThan(3f), c.name);
                var d = new float[c.samples];
                c.GetData(d, 0);
                float peak = 0f;
                foreach (float x in d) peak = Mathf.Max(peak, Mathf.Abs(x));
                // Where the end meets the start, the step is no bigger than the sound's ordinary sample-to-sample moves.
                float typical = 0f;
                for (int i = 1; i < d.Length; i++) typical = Mathf.Max(typical, Mathf.Abs(d[i] - d[i - 1]));
                Assert.That(Mathf.Abs(d[0] - d[d.Length - 1]), Is.LessThanOrEqualTo(typical * 1.05f + 1e-4f), c.name);
                Assert.That(peak, Is.GreaterThan(0.3f), c.name);
            }
        }

        [Test]
        public void AirFollowsTheBreathAndWindFollowsSpeed()
        {
            Assert.That(BodySoundMath.AirIn(1f), Is.GreaterThan(0.3f));
            Assert.That(BodySoundMath.AirIn(-1f), Is.EqualTo(0f));
            Assert.That(BodySoundMath.AirOut(-1f), Is.GreaterThan(0.2f));
            Assert.That(BodySoundMath.AirOut(1f), Is.EqualTo(0f));
            Assert.That(BodySoundMath.Rush(3f), Is.EqualTo(0f), "no wind at a swim");
            Assert.That(BodySoundMath.Rush(9f), Is.InRange(0.05f, 0.45f));
            Assert.That(BodySoundMath.Rush(20f), Is.EqualTo(0.5f));
        }

        [Test]
        public void TheAcidFizzesLouderTheNearerItIs()
        {
            Assert.That(BodySoundMath.Fizz(20f), Is.EqualTo(0f));
            Assert.That(BodySoundMath.Fizz(3f), Is.GreaterThan(BodySoundMath.Fizz(8f)));
            Assert.That(BodySoundMath.Fizz(-2f), Is.EqualTo(BodySoundMath.Fizz(0f)), "no louder under it");
        }

        [Test]
        public void ASignalIsLoudestWhenYoureInIt()
        {
            Assert.That(BodySoundMath.Signal(0f), Is.EqualTo(0.5f));
            Assert.That(BodySoundMath.Signal(4f), Is.GreaterThan(BodySoundMath.Signal(12f)));
            Assert.That(BodySoundMath.Signal(float.MaxValue), Is.EqualTo(0f), "none running");
        }

        [Test]
        public void StepsQuickenWithSpeedAndStopWhenStill()
        {
            Assert.That(BodySoundMath.StepInterval(0f), Is.EqualTo(0f));
            Assert.That(BodySoundMath.StepInterval(1f), Is.GreaterThan(BodySoundMath.StepInterval(3f)));
            Assert.That(BodySoundMath.StepInterval(100f), Is.EqualTo(0.18f));
        }
    }
}
