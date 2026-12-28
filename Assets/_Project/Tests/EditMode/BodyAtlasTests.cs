using System.Collections.Generic;
using Lysogenic.Game;
using Lysogenic.Progression;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>The body map's parts and the rules for how each one shows.</summary>
    public sealed class BodyAtlasTests
    {
        private static readonly HashSet<string> None = new();

        /// <summary>Exp enough for the heart gate's level.</summary>
        private static readonly int Strong = LevelMath.TotalFor(LevelMath.HeartGateLevel);

        private static BodyPartState State(string id, HashSet<string> finished, int taken = 0, int exp = int.MaxValue / 2) =>
            BodyAtlas.StateOf(BodyAtlas.Find(id), finished.Contains, taken, exp);

        [Test]
        public void TheWholePersonIsOnTheMapInsideTheFigure()
        {
            var ids = new HashSet<string>();
            int organs = 0, later = 0, hubs = 0;
            foreach (BodyPart p in BodyAtlas.All)
            {
                Assert.That(ids.Add(p.Id), Is.True, $"{p.Id} twice");
                Assert.That(p.Blurb, Is.Not.Empty, p.Id);
                Assert.That(p.Shapes.Length, Is.GreaterThan(0), p.Id);
                foreach (UnityEngine.Rect s in p.Shapes)
                {
                    Assert.That(s.x - s.width, Is.GreaterThanOrEqualTo(0f), p.Id);
                    Assert.That(s.x + s.width, Is.LessThanOrEqualTo(BodyAtlas.FigureWidth), p.Id);
                    Assert.That(s.y + s.height, Is.LessThanOrEqualTo(BodyAtlas.FigureHeight), p.Id);
                }
                if (p.Kind == BodyPartKind.Organ) organs++;
                else if (p.Kind == BodyPartKind.Later) later++;
                else hubs++;
            }
            Assert.That(organs, Is.EqualTo(7), "seven organs; with the bloodstream, the eight zones of the design doc");
            Assert.That(hubs, Is.EqualTo(1), "the bloodstream");
            Assert.That(later, Is.EqualTo(5), "eyes, nose, mouth, skin and hands, feet");
            Assert.That(BodyAtlas.ForZone("Zone_Lungs").Id, Is.EqualTo(BodyAtlas.Lungs));
            Assert.That(BodyAtlas.ForZone("Zone_Bloodstream").Id, Is.EqualTo(BodyAtlas.Bloodstream));
        }

        [Test]
        public void TheLungsGoFromOpenToBeingInfectedToTaken()
        {
            Assert.That(State(BodyAtlas.Lungs, None), Is.EqualTo(BodyPartState.Open));
            Assert.That(State(BodyAtlas.Lungs, None, 3), Is.EqualTo(BodyPartState.Infecting));
            Assert.That(State(BodyAtlas.Lungs, new HashSet<string> { "Lungs" }, 11), Is.EqualTo(BodyPartState.Taken));
            Assert.That(BodyAtlas.ProgressLine(8, 17), Is.EqualTo("8 of 17 cells infected (47%)"));
            Assert.That(BodyAtlas.ProgressLine(0, 0), Is.Null);
        }

        [Test]
        public void TheHeartOpensWhenTheLungsAreTakenAndSaysWhatItNeeds()
        {
            BodyPart heart = BodyAtlas.Find(BodyAtlas.Heart);
            var lungs = new HashSet<string> { "Lungs" };
            Assert.That(heart.RequiresLevel, Is.EqualTo(5));
            Assert.That(State(BodyAtlas.Heart, None, exp: Strong), Is.EqualTo(BodyPartState.Locked));
            Assert.That(BodyAtlas.StatusLine(heart, BodyPartState.Locked, None.Contains, Strong), Is.EqualTo("Locked. Take over the lungs to open its gate."));
            Assert.That(State(BodyAtlas.Heart, lungs, exp: 30), Is.EqualTo(BodyPartState.Locked), "the lungs alone aren't enough");
            Assert.That(BodyAtlas.StatusLine(heart, BodyPartState.Locked, lungs.Contains, 30),
                Is.EqualTo("Locked. Reach level 5 (you're level 2, 110 exp to go) to open its gate."));
            Assert.That(BodyAtlas.StatusLine(heart, BodyPartState.Locked, None.Contains, 0),
                Is.EqualTo("Locked. Take over the lungs and reach level 5 (you're level 1, 140 exp to go) to open its gate."));
            Assert.That(State(BodyAtlas.Heart, lungs, exp: Strong), Is.EqualTo(BodyPartState.Open));
            Assert.That(BodyAtlas.StatusLine(heart, BodyPartState.Open, lungs.Contains, Strong), Is.EqualTo("Open."));
            Assert.That(BodyAtlas.ForZone("Zone_Heart"), Is.SameAs(heart), "the map shows you in it");
        }

        [Test]
        public void TheOtherOrgansAreLockedTheHubIsOpenAndTheRestComeLater()
        {
            var all = new HashSet<string> { "Lungs", "Heart" };
            Assert.That(State(BodyAtlas.Stomach, new HashSet<string> { "Lungs" }), Is.EqualTo(BodyPartState.Locked), "the heart comes first");
            Assert.That(State(BodyAtlas.Stomach, all, exp: Strong), Is.EqualTo(BodyPartState.Locked), "and it needs a higher level than the heart");
            Assert.That(State(BodyAtlas.Stomach, all, exp: LevelMath.TotalFor(LevelMath.StomachGateLevel)), Is.EqualTo(BodyPartState.Open));
            int gutExp = LevelMath.TotalFor(LevelMath.IntestinesGateLevel);
            Assert.That(State(BodyAtlas.Intestines, all, exp: gutExp), Is.EqualTo(BodyPartState.Locked), "the stomach comes first");
            Assert.That(State(BodyAtlas.Intestines, new HashSet<string> { "Lungs", "Heart", "Stomach" }, exp: gutExp), Is.EqualTo(BodyPartState.Open));
            int liverExp = LevelMath.TotalFor(LevelMath.LiverGateLevel);
            Assert.That(State(BodyAtlas.Liver, new HashSet<string> { "Lungs", "Heart", "Stomach" }, exp: liverExp), Is.EqualTo(BodyPartState.Locked), "the intestines come first");
            Assert.That(State(BodyAtlas.Liver, new HashSet<string> { "Lungs", "Heart", "Stomach", "Intestines" }, exp: liverExp), Is.EqualTo(BodyPartState.Open));
            int kidneyExp = LevelMath.TotalFor(LevelMath.KidneysGateLevel);
            Assert.That(State(BodyAtlas.Kidneys, new HashSet<string> { "Lungs", "Heart", "Stomach", "Intestines" }, exp: kidneyExp), Is.EqualTo(BodyPartState.Locked), "the liver comes first");
            Assert.That(State(BodyAtlas.Kidneys, new HashSet<string> { "Lungs", "Heart", "Stomach", "Intestines", "Liver" }, exp: kidneyExp), Is.EqualTo(BodyPartState.Open));
            int brainExp = LevelMath.TotalFor(LevelMath.BrainGateLevel);
            Assert.That(State(BodyAtlas.Brain, new HashSet<string> { "Lungs", "Heart", "Stomach", "Intestines", "Liver" }, exp: brainExp), Is.EqualTo(BodyPartState.Locked), "the kidneys come first");
            Assert.That(State(BodyAtlas.Brain, new HashSet<string> { "Lungs", "Heart", "Stomach", "Intestines", "Liver", "Kidneys" }, exp: brainExp), Is.EqualTo(BodyPartState.Open));
            Assert.That(State(BodyAtlas.Bloodstream, None), Is.EqualTo(BodyPartState.Open));
            foreach (string id in new[] { "Eyes", "Nose", "Mouth", "Skin and hands", "Feet" })
                Assert.That(State(id, all), Is.EqualTo(BodyPartState.Later), id);
        }
    }
}
