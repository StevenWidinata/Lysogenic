using System;
using Lysogenic.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.1: every sound has its files, they're sound (not silent, not clipped), and the volumes hold.</summary>
    public sealed class SoundTests
    {
        [Test]
        public void NamesBecomeFileNames()
        {
            Assert.That(Sound.FileName(Sfx.Hit), Is.EqualTo("hit"));
            Assert.That(Sound.FileName(Sfx.WeakHit), Is.EqualTo("weak_hit"));
            Assert.That(Sound.FileName(Sfx.UiConfirm), Is.EqualTo("ui_confirm"));
            Assert.That(Sound.FileName(Sfx.CoughBlast), Is.EqualTo("cough_blast"));
        }

        [Test]
        public void EverySoundHasItsFiles()
        {
            foreach (Sfx s in Enum.GetValues(typeof(Sfx)))
                Assert.That(Sound.Variants(s), Is.GreaterThan(0), $"{s} ({Sound.FileName(s)}.wav) is missing");
            Assert.That(Sound.Variants(Sfx.Hit), Is.GreaterThanOrEqualTo(3), "hits repeat a lot, so they have variants");
            Assert.That(Sound.Variants(Sfx.Gem), Is.EqualTo(5), "one gem per note of the scale");
        }

        [Test]
        public void EveryFileIsShortMonoAndNeitherSilentNorClipped()
        {
            foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Sfx"))
            {
                Assert.That(c.channels, Is.EqualTo(1), c.name);
                Assert.That(c.length, Is.InRange(0.03f, 4f), c.name);
                var data = new float[c.samples];
                Assert.That(c.GetData(data, 0), Is.True, c.name);
                float peak = 0f;
                foreach (float x in data) peak = Mathf.Max(peak, Mathf.Abs(x));
                Assert.That(peak, Is.InRange(0.3f, 0.999f), $"{c.name} peaks at {peak}");
                Assert.That(Mathf.Abs(data[data.Length - 1]), Is.LessThan(0.01f), $"{c.name} stops dead (it would click)");
            }
        }

        [Test]
        public void SoundsFadeWithDistanceAndTunedOnesStayInTune()
        {
            Assert.That(SoundMath.Falloff(0f, 40f), Is.EqualTo(1f));
            Assert.That(SoundMath.Falloff(40f, 40f), Is.EqualTo(0f));
            Assert.That(SoundMath.Falloff(10f, 40f), Is.GreaterThan(SoundMath.Falloff(20f, 40f)));
            Assert.That(SoundMath.Falloff(5f, 0f), Is.EqualTo(0f));
            Assert.That(SoundMath.Pitch(Sfx.Gem, 0f), Is.EqualTo(1f));
            Assert.That(SoundMath.Pitch(Sfx.LevelUp, 1f), Is.EqualTo(1f));
            Assert.That(SoundMath.Pitch(Sfx.Hit, 0f), Is.LessThan(1f));
            Assert.That(SoundMath.Pitch(Sfx.Hit, 1f), Is.GreaterThan(1f).And.LessThan(1.1f));
        }

        [Test]
        public void VolumesAreClampedAndKept()
        {
            float master = AudioMix.Master;
            var was = new float[4];
            for (int i = 0; i < 4; i++) was[i] = AudioMix.Of((Bus)i);
            try
            {
                int changed = 0;
                void OnChanged() => changed++;
                AudioMix.Changed += OnChanged;
                AudioMix.Set(Bus.Music, 1.7f);
                Assert.That(AudioMix.Music, Is.EqualTo(1f));
                AudioMix.Set(Bus.Music, 0.25f);
                Assert.That(AudioMix.Music, Is.EqualTo(0.25f));
                Assert.That(PlayerPrefs.GetFloat("lysogenic.volume.music"), Is.EqualTo(0.25f), "kept between games");
                AudioMix.Set(Bus.Music, 0.25f);
                Assert.That(changed, Is.EqualTo(2), "setting the same value again changes nothing");
                AudioMix.Master = -1f;
                Assert.That(AudioMix.Master, Is.EqualTo(0f));
                Assert.That(AudioListener.volume, Is.EqualTo(0f));
                AudioMix.Changed -= OnChanged;
            }
            finally
            {
                for (int i = 0; i < 4; i++) AudioMix.Set((Bus)i, was[i]);
                AudioMix.Master = master;
                AudioMix.Save();
            }
        }
    }
}
