using System.Collections.Generic;
using Lysogenic.Game;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>The body map's parts and the rules for how each one shows.</summary>
    public sealed class BodyAtlasTests
    {
        private static readonly HashSet<string> None = new();

        private static BodyPartState State(string id, HashSet<string> finished, int taken = 0) =>
            BodyAtlas.StateOf(BodyAtlas.Find(id), finished.Contains, taken);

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
            Assert.That(State(BodyAtlas.Heart, None), Is.EqualTo(BodyPartState.Locked));
            Assert.That(BodyAtlas.StatusLine(heart, BodyPartState.Locked), Is.EqualTo("Locked. Finish the lungs to open its gate."));
            Assert.That(State(BodyAtlas.Heart, new HashSet<string> { "Lungs" }), Is.EqualTo(BodyPartState.Open));
            Assert.That(BodyAtlas.StatusLine(heart, BodyPartState.Open), Does.Contain("isn't in this version yet"));
        }

        [Test]
        public void TheOtherOrgansAreLockedTheHubIsOpenAndTheRestComeLater()
        {
            var all = new HashSet<string> { "Lungs", "Heart" };
            foreach (string id in new[] { "Brain", "Stomach", "Intestines", "Liver", "Kidneys" })
                Assert.That(State(id, all), Is.EqualTo(BodyPartState.Locked), id);
            Assert.That(State(BodyAtlas.Bloodstream, None), Is.EqualTo(BodyPartState.Open));
            foreach (string id in new[] { "Eyes", "Nose", "Mouth", "Skin and hands", "Feet" })
                Assert.That(State(id, all), Is.EqualTo(BodyPartState.Later), id);
        }
    }
}
