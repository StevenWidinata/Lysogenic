using System.Collections.Generic;
using System.Linq;
using Lysogenic.Audio;
using Lysogenic.Immune;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.3: the score is in key, in time and layered, and every instrument has its samples.</summary>
    public sealed class MusicTests
    {
        private static List<MusicScore.Note> Bar(MusicScore.Theme theme, int bar, out int[] perStep)
        {
            var all = new List<MusicScore.Note>();
            perStep = new int[MusicScore.StepsPerBar];
            for (int s = 0; s < MusicScore.StepsPerBar; s++)
            {
                int before = all.Count;
                MusicScore.At(theme, bar * MusicScore.StepsPerBar + s, all);
                perStep[s] = all.Count - before;
            }
            return all;
        }

        [Test]
        public void MelodiesStayInKeyAndInRange()
        {
            foreach (MusicScore.Theme t in new[] { MusicScore.Theme.Lungs, MusicScore.Theme.Bloodstream, MusicScore.Theme.Boss, MusicScore.Theme.Heart, MusicScore.Theme.Stomach, MusicScore.Theme.Intestines, MusicScore.Theme.Liver, MusicScore.Theme.Kidneys, MusicScore.Theme.Brain })
            for (int bar = 0; bar < 16; bar++)
            {
                int[] m = MusicScore.Melody(t, bar);
                Assert.That(m.Count(n => n >= 0), Is.GreaterThan(2), $"{t} bar {bar} has a tune");
                foreach (int n in m.Where(n => n >= 0))
                {
                    Assert.That(MusicScore.InScale(t, n), Is.True, $"{t} bar {bar}: {n} is out of key");
                    Assert.That(n, Is.InRange(55, 90));
                }
            }
        }

        [Test]
        public void ATuneComesBackEveryEightBarsButTheTwoHalvesDiffer()
        {
            for (int bar = 0; bar < 8; bar++)
                Assert.That(MusicScore.Melody(MusicScore.Theme.Lungs, bar + 8), Is.EqualTo(MusicScore.Melody(MusicScore.Theme.Lungs, bar)));
            bool differs = false;
            for (int bar = 0; bar < 4; bar++)
                differs |= !MusicScore.Melody(MusicScore.Theme.Lungs, bar).SequenceEqual(MusicScore.Melody(MusicScore.Theme.Lungs, bar + 4));
            Assert.That(differs, Is.True);
        }

        [Test]
        public void TheKickLandsOnTheHeartbeatOnlyWhenAlarmed()
        {
            List<MusicScore.Note> bar = Bar(MusicScore.Theme.Lungs, 0, out _);
            Assert.That(bar.Where(n => n.Layer == MusicScore.Layer.Base).Any(n => n.Instrument == MusicScore.Instrument.Kick), Is.False, "calm lungs have no kick");
            for (int s = 0; s < MusicScore.StepsPerBar; s++)
            {
                var step = new List<MusicScore.Note>();
                MusicScore.At(MusicScore.Theme.Lungs, s, step);
                bool kick = step.Any(n => n.Instrument == MusicScore.Instrument.Kick && n.Layer == MusicScore.Layer.Alarmed);
                Assert.That(kick, Is.EqualTo(s % MusicScore.StepsPerBeat == 0), $"step {s}");
            }
        }

        [Test]
        public void EachThemeHasItsOwnSound()
        {
            List<MusicScore.Note> lungs = Bar(MusicScore.Theme.Lungs, 0, out _);
            List<MusicScore.Note> blood = Bar(MusicScore.Theme.Bloodstream, 0, out _);
            List<MusicScore.Note> boss = Bar(MusicScore.Theme.Boss, 0, out _);
            Assert.That(lungs.Any(n => n.Instrument == MusicScore.Instrument.Kalimba), Is.True);
            Assert.That(blood.Any(n => n.Instrument == MusicScore.Instrument.Marimba), Is.True);
            Assert.That(boss.Any(n => n.Instrument == MusicScore.Instrument.Brass), Is.True);
            Assert.That(blood.Count(n => n.Instrument == MusicScore.Instrument.Bass), Is.GreaterThan(lungs.Count(n => n.Instrument == MusicScore.Instrument.Bass)), "the blood pumps");
            var none = new List<MusicScore.Note>();
            MusicScore.At(MusicScore.Theme.None, 0, none);
            Assert.That(none, Is.Empty);
        }

        [Test]
        public void TheHeartsTuneLeavesTheBeatToTheValves()
        {
            for (int bar = 0; bar < 8; bar++)
            for (int s = 0; s < MusicScore.StepsPerBar; s += MusicScore.StepsPerBeat)
            {
                var step = new List<MusicScore.Note>();
                MusicScore.At(MusicScore.Theme.Heart, bar * MusicScore.StepsPerBar + s, step);
                Assert.That(step.Any(n => n.Layer == MusicScore.Layer.Base && n.Instrument == MusicScore.Instrument.Marimba), Is.False, $"bar {bar} step {s}: the tune covers the lub");
                Assert.That(step.Any(n => n.Layer == MusicScore.Layer.Base && n.Instrument == MusicScore.Instrument.TomLow), Is.True, "a drum lands with it");
            }
            Assert.That(Enumerable.Range(0, 8).Sum(b => Bar(MusicScore.Theme.Heart, b, out _).Count(n => n.Instrument == MusicScore.Instrument.Marimba)), Is.GreaterThan(12), "and there is a tune");
        }

        [Test]
        public void LayersFollowTheDanger()
        {
            var w = new float[MusicScore.LayerCount];
            MusicLayers.Want(w, true, AlertLevel.Calm, false, false);
            Assert.That(w, Is.EqualTo(new[] { 1f, 0f, 0f, 0f }));
            MusicLayers.Want(w, true, AlertLevel.Wary, false, false);
            Assert.That(w, Is.EqualTo(new[] { 1f, 1f, 0f, 0f }));
            MusicLayers.Want(w, true, AlertLevel.Calm, true, false);
            Assert.That(w, Is.EqualTo(new[] { 1f, 1f, 1f, 0f }), "something hunting you");
            MusicLayers.Want(w, true, AlertLevel.Calm, false, true);
            Assert.That(w, Is.EqualTo(new[] { 1f, 1f, 1f, 1f }), "a fight");
            MusicLayers.Want(w, false, AlertLevel.Alarmed, true, true);
            Assert.That(w, Is.EqualTo(new[] { 0f, 0f, 0f, 0f }), "off the title screen");
        }

        [Test]
        public void EveryInstrumentHasSamplesCoveringItsNotes()
        {
            var have = new Dictionary<MusicScore.Instrument, List<int>>();
            foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Music"))
            foreach (MusicScore.Instrument i in System.Enum.GetValues(typeof(MusicScore.Instrument)))
            {
                string f = HeartMusic.FileName(i);
                if (c.name == f) have[i] = new List<int> { 0 };
                else if (c.name.StartsWith(f + "_") && int.TryParse(c.name.Substring(f.Length + 1), out int m))
                {
                    if (!have.ContainsKey(i)) have[i] = new List<int>();
                    have[i].Add(m);
                }
            }
            foreach (MusicScore.Instrument i in System.Enum.GetValues(typeof(MusicScore.Instrument)))
                Assert.That(have.ContainsKey(i), Is.True, $"{i} ({HeartMusic.FileName(i)}) has no samples");
            // Every note any theme plays is within 3 semitones of a sample (a bigger shift changes the sound too much).
            foreach (MusicScore.Theme t in new[] { MusicScore.Theme.Lungs, MusicScore.Theme.Bloodstream, MusicScore.Theme.Boss, MusicScore.Theme.Heart, MusicScore.Theme.Stomach, MusicScore.Theme.Intestines, MusicScore.Theme.Liver, MusicScore.Theme.Kidneys, MusicScore.Theme.Brain })
            for (int bar = 0; bar < 8; bar++)
            foreach (MusicScore.Note n in Bar(t, bar, out _).Where(n => !n.IsDrum))
                Assert.That(have[n.Instrument].Min(m => Mathf.Abs(m - n.Midi)), Is.LessThanOrEqualTo(3), $"{t} {n.Instrument} {n.Midi}");
        }
    }
}
