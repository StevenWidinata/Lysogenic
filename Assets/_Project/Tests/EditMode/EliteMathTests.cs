using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 33.4: what an elite is, and when an ambush comes and who's in it.</summary>
    public sealed class EliteMathTests
    {
        [Test]
        public void AnEliteHasHalfAsMuchHealthAgain()
        {
            Assert.That(EliteMath.Health(6), Is.EqualTo(9));
            Assert.That(EliteMath.Health(12), Is.EqualTo(18));
            Assert.That(EliteMath.Health(7), Is.EqualTo(11), "rounded up");
        }

        [Test]
        public void OnlyAnEliteShrugsOffAnOrdinaryHit()
        {
            Assert.That(EliteMath.Braces(true, false, false), Is.True);
            Assert.That(EliteMath.Braces(true, true, false), Is.False, "a finisher gets through");
            Assert.That(EliteMath.Braces(true, false, true), Is.False, "so does anything on an open weak spot");
            Assert.That(EliteMath.Braces(false, false, false), Is.False);
        }

        [Test]
        public void AnEliteNeutrophilSlashesOnceMore()
        {
            Assert.That(ChainMath.SlashesAgain(3, 0, false, 5f, 13f), Is.False);
            Assert.That(ChainMath.SlashesAgain(3, 0, false, 5f, 13f, EliteMath.ExtraSlashes), Is.True);
            Assert.That(ChainMath.SlashesAgain(4, 0, false, 5f, 13f, EliteMath.ExtraSlashes), Is.False);
            Assert.That(ChainMath.SlashesAgain(2, ChainMath.MostLanded, false, 5f, 13f, EliteMath.ExtraSlashes), Is.False, "it still can't pop you from full");
        }

        [Test]
        public void AnAmbushIsDueOnceYouHoldEnoughAndOnlyOnce()
        {
            Assert.That(AmbushMath.Due(0.29f, 0, 1), Is.False);
            Assert.That(AmbushMath.Due(0.3f, 0, 1), Is.True);
            Assert.That(AmbushMath.Due(0.55f, 1, 1), Is.False, "early organs send one");
            Assert.That(AmbushMath.Due(0.55f, 1, 3), Is.True, "later ones send two");
            Assert.That(AmbushMath.Due(0.45f, 1, 3), Is.False, "not straight after each other");
            Assert.That(AmbushMath.Due(1f, 2, 7), Is.False);
            Assert.That(AmbushMath.Passed(0.55f), Is.EqualTo(2), "coming back to a half-taken organ");
        }

        [Test]
        public void ThePartyGrowsWithTheOrgansYouHold()
        {
            AmbushMath.Party first = AmbushMath.For(0, ImmuneDifficulty.Normal), second = AmbushMath.For(1, ImmuneDifficulty.Normal), late = AmbushMath.For(5, ImmuneDifficulty.Normal);
            Assert.That(first.Elite, Is.False, "no elites in the first organ");
            Assert.That(first.Count, Is.EqualTo(2));
            Assert.That(second.Elite, Is.True);
            Assert.That(second.Macrophage, Is.False);
            Assert.That(late.Macrophage, Is.True);
            Assert.That(late.Count, Is.EqualTo(3));
            for (int taken = 0; taken < 8; taken++)
            {
                AmbushMath.Party gentle = AmbushMath.For(taken, ImmuneDifficulty.Gentle), normal = AmbushMath.For(taken, ImmuneDifficulty.Normal), fierce = AmbushMath.For(taken, ImmuneDifficulty.Fierce);
                Assert.That(gentle.Count, Is.InRange(1, normal.Count), $"{taken} organs");
                Assert.That(fierce.Count, Is.EqualTo(normal.Count + 1), $"{taken} organs");
                Assert.That(AmbushMath.Bonus(fierce), Is.GreaterThan(AmbushMath.Bonus(normal)));
            }
        }

        [Test]
        public void TheyNeverSwimInWhereYouCanSeeThem()
        {
            Assert.That(AmbushMath.Score(18f, true), Is.Null);
            Assert.That(AmbushMath.Score(AmbushMath.Nearest - 1f, false), Is.Null, "nor on top of you");
            Assert.That(AmbushMath.Score(AmbushMath.Furthest + 1f, false), Is.Null);
            Assert.That(AmbushMath.Score(18f, false), Is.GreaterThan(AmbushMath.Score(28f, false)));
        }
    }
}
