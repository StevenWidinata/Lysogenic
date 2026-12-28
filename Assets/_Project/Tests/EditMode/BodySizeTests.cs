using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 29.1: small first, then back and forth, only where you can, and your usual size again when you leave.</summary>
    public sealed class BodySizeTests
    {
        [TearDown]
        public void Back()
        {
            BodySize.Everywhere = false;
            BodySize.Enter(false);
        }

        [Test]
        public void OnlyInTheKidneysUntilTheyreYours()
        {
            Assert.That(BodySize.Change(), Is.False);
            Assert.That(BodySize.Now, Is.EqualTo(Size.Usual));
            BodySize.Enter(true);
            Assert.That(BodySize.Change(), Is.True);
            Assert.That(BodySize.Now, Is.EqualTo(Size.Small));
            BodySize.Change();
            Assert.That(BodySize.Now, Is.EqualTo(Size.Big));
            BodySize.Change();
            Assert.That(BodySize.Now, Is.EqualTo(Size.Small), "one press is always enough");
            BodySize.Enter(false);
            Assert.That(BodySize.Now, Is.EqualTo(Size.Usual));
            BodySize.Everywhere = true;
            Assert.That(BodySize.Change(), Is.True);
        }

        [Test]
        public void EachSizeHasAPrice()
        {
            Assert.That(BodySize.SeenOf(Size.Small), Is.LessThan(1f));
            Assert.That(BodySize.FlowOf(Size.Small), Is.GreaterThan(1f));
            Assert.That(BodySize.SeenOf(Size.Big), Is.GreaterThan(1f));
            Assert.That(BodySize.FlowOf(Size.Big), Is.LessThan(1f));
        }

        [Test]
        public void ItShowsWithinAMoment()
        {
            BodySize.Enter(true);
            BodySize.Set(Size.Big);
            for (int i = 0; i < 30; i++) BodySize.Step(0.02f);
            Assert.That(BodySize.Shown, Is.EqualTo(BodySize.ScaleOf(Size.Big)));
        }
    }
}
