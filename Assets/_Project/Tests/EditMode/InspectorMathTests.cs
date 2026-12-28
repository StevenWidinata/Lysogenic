using Lysogenic.Immune;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 28.3: the Inspector's moves, that it never asks for the same food twice running, and that there's time to fetch it.</summary>
    public sealed class InspectorMathTests
    {
        [Test]
        public void ItInspectsFromTheStartAndFrisksAtTheEnd()
        {
            Assert.That(InspectorMath.MoveFor(1, 0), Is.EqualTo(InspectorMath.Move.Lunge));
            Assert.That(InspectorMath.MoveFor(1, 2), Is.EqualTo(InspectorMath.Move.Inspect), "you learn it in stage 1");
            Assert.That(InspectorMath.MoveFor(2, 1), Is.EqualTo(InspectorMath.Move.Inspect));
            Assert.That(InspectorMath.MoveFor(3, 0), Is.EqualTo(InspectorMath.Move.Frisk));
        }

        [Test]
        public void TheresTimeToFetchWhatItWantsAndADifferentThingEachTime()
        {
            // From wall to wall of its room at a swimmer's 7 m/s, a little under.
            Assert.That(34f / 7f, Is.LessThan(InspectorMath.WarnSeconds(InspectorMath.Move.Inspect)));
            Assert.That(34f / 7f, Is.LessThan(InspectorMath.FriskLookAt));
            for (int i = 0; i < 9; i++) Assert.That(InspectorMath.AsksFor(i), Is.Not.EqualTo(InspectorMath.AsksFor(i + 1)));
            float round = InspectorMath.WarnSeconds(InspectorMath.Move.Lunge) + InspectorMath.WarnSeconds(InspectorMath.Move.Inspect) + 2 * 2.4f;
            Assert.That(Lysogenic.World.FoodCoatMath.Back, Is.LessThanOrEqualTo(round + 0.5f), "what you wore last time is back by the next inspection");
            Assert.That(InspectorMath.WarnSeconds(InspectorMath.Move.Frisk) - InspectorMath.FriskLookAt, Is.GreaterThan(1.5f), "and to dodge after a frisk");
        }
    }
}
