using Lysogenic.World;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 27.2: passing through the Locals is free, staying isn't, and more phages clear them sooner.</summary>
    public sealed class GutCrowdMathTests
    {
        [Test]
        public void SwimmingThroughCostsNothingAndStayingDoes()
        {
            float among = 0f;
            int stung = 0;
            for (float t = 0f; t < 2.2f; t += 0.02f) Assert.That(GutCrowdMath.Sting(ref among, ref stung, true, 0.02f), Is.False);
            int plates = 0;
            for (float t = 0f; t < 5f; t += 0.02f) if (GutCrowdMath.Sting(ref among, ref stung, true, 0.02f)) plates++;
            Assert.That(plates, Is.InRange(2, 3));
            for (float t = 0f; t < 2f; t += 0.02f) GutCrowdMath.Sting(ref among, ref stung, false, 0.02f);
            Assert.That(among, Is.EqualTo(0f));
            Assert.That(stung, Is.EqualTo(0), "it all starts over once you've been out for a bit");
        }

        [Test]
        public void TheyShoveHardestInTheMiddleAndNotAtAllOutside()
        {
            Assert.That(GutCrowdMath.ShoveAt(0.5f, 5f, 1f), Is.GreaterThan(GutCrowdMath.ShoveAt(4f, 5f, 1f)));
            Assert.That(GutCrowdMath.ShoveAt(5.1f, 5f, 1f), Is.EqualTo(0f));
            Assert.That(GutCrowdMath.ShoveAt(1f, 5f, 0.5f), Is.LessThan(GutCrowdMath.ShoveAt(1f, 5f, 1f)), "half eaten, half as strong");
        }

        [Test]
        public void MorePhagesAreQuicker()
        {
            Assert.That(GutCrowdMath.ClearSeconds(1), Is.InRange(6f, 10f));
            Assert.That(GutCrowdMath.ClearSeconds(3), Is.EqualTo(GutCrowdMath.ClearSeconds(1) / 3f).Within(0.01f));
        }
    }
}
