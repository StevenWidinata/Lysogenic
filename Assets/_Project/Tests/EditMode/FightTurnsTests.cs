using Lysogenic.Core;
using Lysogenic.Immune;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>The rules of a group fight (Phase 33.3): turns, breathers and where the others stand.</summary>
    public sealed class FightTurnsTests
    {
        [Test]
        public void OneAttacksAtATimeAndTwoOnFierce()
        {
            Assert.That(FightTurns.MayAttack(0, 10f, false, ImmuneDifficulty.Normal), Is.True);
            Assert.That(FightTurns.MayAttack(1, 10f, false, ImmuneDifficulty.Normal), Is.False);
            Assert.That(FightTurns.MayAttack(1, 10f, false, ImmuneDifficulty.Gentle), Is.False);
            Assert.That(FightTurns.MayAttack(1, 10f, false, ImmuneDifficulty.Fierce), Is.True);
            Assert.That(FightTurns.MayAttack(2, 10f, false, ImmuneDifficulty.Fierce), Is.False);
        }

        [Test]
        public void ThereIsABreatherAndItIsLongestOnGentle()
        {
            Assert.That(FightTurns.MayAttack(0, 0.1f, false, ImmuneDifficulty.Normal), Is.False);
            Assert.That(FightTurns.Breather(ImmuneDifficulty.Gentle), Is.GreaterThan(FightTurns.Breather(ImmuneDifficulty.Normal)));
            Assert.That(FightTurns.Breather(ImmuneDifficulty.Normal), Is.GreaterThan(FightTurns.Breather(ImmuneDifficulty.Fierce)));
        }

        [Test]
        public void WhoeverWaitedLongestGoesFirst() => Assert.That(FightTurns.MayAttack(0, 10f, true, ImmuneDifficulty.Normal), Is.False);

        [Test]
        public void ALoneFlankerKeepsToItsSideAndMoreSpreadOut()
        {
            Assert.That(FightTurns.FlankAngle(0, 1, 40f), Is.EqualTo(FightTurns.FirstFlank));
            Assert.That(FightTurns.FlankAngle(0, 1, 300f), Is.EqualTo(FightTurns.LastFlank));
            Assert.That(FightTurns.FlankAngle(0, 3, 0f), Is.EqualTo(FightTurns.FirstFlank));
            Assert.That(FightTurns.FlankAngle(1, 3, 0f), Is.EqualTo(180f).Within(0.01f));
            Assert.That(FightTurns.FlankAngle(2, 3, 0f), Is.EqualTo(FightTurns.LastFlank));
        }

        [Test]
        public void AnglesGoRoundYouFromWhoeverIsInFront()
        {
            Vector3 you = new(3f, 1f, 2f);
            Assert.That(FightTurns.AngleRound(you, you + Vector3.forward * 4f, you + Vector3.right * 6f), Is.EqualTo(90f).Within(0.1f));
            Assert.That(FightTurns.AngleRound(you, you + Vector3.forward * 4f, you + Vector3.left * 6f), Is.EqualTo(270f).Within(0.1f));
            Assert.That(FightTurns.AngleRound(you, you + Vector3.forward * 4f, you + Vector3.back * 6f + Vector3.up * 3f), Is.EqualTo(180f).Within(0.1f));
        }
    }
}
