using System;
using System.Collections.Generic;
using System.Linq;
using Lysogenic.Audio;
using Lysogenic.Game;
using Lysogenic.Immune;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.2: the host always has something to say that suits the hour, their health and what you've taken.</summary>
    public sealed class HostLinesTests
    {
        private static readonly string[] Organs = { BodyAtlas.Lungs, BodyAtlas.Heart, BodyAtlas.Stomach, BodyAtlas.Intestines, BodyAtlas.Liver, BodyAtlas.Kidneys, BodyAtlas.Brain };

        [Test]
        public void ThereIsALineForEveryHourAndStage()
        {
            foreach (DayPart part in Enum.GetValues(typeof(DayPart)))
                foreach (BodyStage stage in Enum.GetValues(typeof(BodyStage)))
                    Assert.That(HostLines.Next(part, stage, null, new HashSet<string>()), Is.Not.Null, $"{part}, {stage}");
        }

        [Test]
        public void NothingIsSaidTwiceUntilEverythingThatFitsHasBeen()
        {
            var said = new HashSet<string>();
            int fit = HostLines.All.Count(l => HostLines.Fits(l, DayPart.Morning, BodyStage.Fever, Organs));
            var heard = new List<string>();
            for (int i = 0; i < fit; i++) heard.Add(HostLines.Next(DayPart.Morning, BodyStage.Fever, Organs, said));
            Assert.That(heard.Distinct().Count(), Is.EqualTo(fit));
            Assert.That(HostLines.Next(DayPart.Morning, BodyStage.Fever, Organs, said), Is.EqualTo(heard[0]), "then they start over");
        }

        [Test]
        public void WhatYouTookComesUpFirstAndOnlyOnceYouTookIt()
        {
            string line = HostLines.Next(DayPart.Morning, BodyStage.Innate, new[] { BodyAtlas.Liver }, new HashSet<string>());
            StringAssert.Contains("yellow", line);
            Assert.That(HostLines.All.Where(l => l.Organ != null).Any(l => HostLines.Fits(l, DayPart.Morning, BodyStage.Innate, null)), Is.False);
            foreach (string organ in Organs) Assert.That(HostLines.All.Any(l => l.Organ == organ), Is.True, organ);
        }

        [Test]
        public void AsleepTheyOnlyMumble()
        {
            foreach (BodyStage stage in Enum.GetValues(typeof(BodyStage)))
                foreach (HostLines.Line l in HostLines.All.Where(l => HostLines.Fits(l, DayPart.Night, stage, Organs)))
                    StringAssert.StartsWith("(mumbling)", l.Text);
            foreach (HostSounds.Happening h in Enum.GetValues(typeof(HostSounds.Happening))) Assert.That(HostLines.Suits(h, DayPart.Night), Is.False);
        }

        [Test]
        public void EveryLineCanBeReadAndSpokenInItsTime()
        {
            foreach (string text in HostLines.All.Select(l => l.Text).Concat(HostLines.Calls))
            {
                Assert.That(text.Length, Is.LessThanOrEqualTo(80), text);
                Assert.That(HostSpeech.Plan(text, HostLines.Seconds(text)).Count, Is.GreaterThan(0), text);
            }
            Assert.That(HostLines.Calls.Length, Is.EqualTo(Organs.Length + 1), "a call for every number of organs taken");
        }
    }
}
