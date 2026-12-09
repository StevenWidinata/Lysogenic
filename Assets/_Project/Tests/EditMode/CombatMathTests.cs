using Lysogenic.Combat;
using Lysogenic.Infection;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class CombatMathTests
    {
        [Test]
        public void TheWedgePiercesTheBlockShovesAndTheStarSpreads()
        {
            RamStats wedge = CombatMath.Ram(ReceptorShape.Wedge);
            RamStats block = CombatMath.Ram(ReceptorShape.Block);
            RamStats star = CombatMath.Ram(ReceptorShape.Star);
            Assert.That(wedge.Damage, Is.GreaterThan(block.Damage).And.GreaterThan(star.Damage), "the Wedge hits hardest");
            Assert.That(block.Knockback, Is.GreaterThan(wedge.Knockback).And.GreaterThan(star.Knockback), "the Block shoves furthest");
            Assert.That(block.Stun, Is.GreaterThanOrEqualTo(wedge.Stun), "and dazes longest");
            Assert.That(star.Spread, Is.GreaterThan(0f), "the Star also hits cells beside it");
            Assert.That(wedge.Spread, Is.EqualTo(0f));
            Assert.That(block.Spread, Is.EqualTo(0f));
        }

        [Test]
        public void ACellCanOnlyBeLockedInRangeAndInFront()
        {
            Vector3 eye = Vector3.zero, fwd = Vector3.forward;
            Assert.That(CombatMath.LockScore(eye, fwd, new Vector3(0f, 0f, 20f), 14f, 35f), Is.EqualTo(-1f), "too far");
            Assert.That(CombatMath.LockScore(eye, fwd, new Vector3(0f, 0f, -5f), 14f, 35f), Is.EqualTo(-1f), "behind you");
            Assert.That(CombatMath.LockScore(eye, fwd, new Vector3(8f, 0f, 5f), 14f, 35f), Is.EqualTo(-1f), "outside the cone");
            Assert.That(CombatMath.LockScore(eye, fwd, new Vector3(0f, 0f, 5f), 14f, 35f), Is.GreaterThanOrEqualTo(0f));
        }

        [Test]
        public void TheMiddleOfTheViewBeatsBeingClose()
        {
            Vector3 eye = Vector3.zero, fwd = Vector3.forward;
            float middleFar = CombatMath.LockScore(eye, fwd, new Vector3(0f, 0f, 10f), 14f, 35f);
            float edgeNear = CombatMath.LockScore(eye, fwd, new Vector3(2.5f, 0f, 4f), 14f, 35f);
            float middleNear = CombatMath.LockScore(eye, fwd, new Vector3(0f, 0f, 4f), 14f, 35f);
            Assert.That(middleFar, Is.LessThan(edgeNear));
            Assert.That(middleNear, Is.LessThan(middleFar), "with both in the middle, the closer one wins");
        }

        [Test]
        public void SwitchingMovesToTheNextCellToTheRightAndWraps()
        {
            float[] sides = { 0f, -20f, 25f, 10f };
            Assert.That(CombatMath.NextToTheRight(sides, 4, 0), Is.EqualTo(3), "from the middle to the next one right");
            Assert.That(CombatMath.NextToTheRight(sides, 4, 3), Is.EqualTo(2));
            Assert.That(CombatMath.NextToTheRight(sides, 4, 2), Is.EqualTo(1), "past the rightmost wraps to the leftmost");
            Assert.That(CombatMath.NextToTheRight(sides, 4, -1), Is.EqualTo(1), "no lock yet: start at the left");
            Assert.That(CombatMath.NextToTheRight(sides, 1, 0), Is.EqualTo(0), "alone it stays");
            Assert.That(CombatMath.NextToTheRight(sides, 0, -1), Is.EqualTo(-1));
        }

        [Test]
        public void SideAngleIsNegativeOnTheLeftAndPositiveOnTheRight()
        {
            Vector3 eye = Vector3.zero, fwd = Vector3.forward, right = Vector3.right;
            Assert.That(CombatMath.SideAngle(eye, fwd, right, new Vector3(-3f, 0f, 5f)), Is.LessThan(0f));
            Assert.That(CombatMath.SideAngle(eye, fwd, right, new Vector3(3f, 0f, 5f)), Is.GreaterThan(0f));
            Assert.That(CombatMath.SideAngle(eye, fwd, right, new Vector3(0f, 0f, 5f)), Is.EqualTo(0f).Within(1e-4f));
        }

        [Test]
        public void TheWarningLineFollowsYouThenIsSet()
        {
            Assert.That(CombatMath.AimLocked(0.2f, 0.8f, 0.55f), Is.False);
            Assert.That(CombatMath.AimLocked(0.5f, 0.8f, 0.55f), Is.True);
        }

        [Test]
        public void OnlyWhatsInTheWayOfALineAttackIsOnTheLine()
        {
            Vector3 o = Vector3.zero, dir = Vector3.forward;
            Assert.That(CombatMath.OnLine(o, dir, 7f, 0.75f, new Vector3(0f, 0f, 5f), 0.5f), Is.True, "straight ahead");
            Assert.That(CombatMath.OnLine(o, dir, 7f, 0.75f, new Vector3(1f, 0f, 5f), 0.5f), Is.True, "within its width and the slack");
            Assert.That(CombatMath.OnLine(o, dir, 7f, 0.75f, new Vector3(4f, 0f, 5f), 0.5f), Is.False, "stepped aside");
            Assert.That(CombatMath.OnLine(o, dir, 7f, 0.75f, new Vector3(0f, 0f, 9f), 0.5f), Is.False, "past its reach");
            Assert.That(CombatMath.OnLine(o, dir, 7f, 0.75f, new Vector3(0f, 0f, -3f), 0.5f), Is.False, "behind it");
        }

        [Test]
        public void OnlyTheEndOfTheWarningIsAPerfectDodge()
        {
            Assert.That(CombatMath.InPerfectWindow(0.2f, 0.8f, 0.35f), Is.False, "too early");
            Assert.That(CombatMath.InPerfectWindow(0.6f, 0.8f, 0.35f), Is.True);
            Assert.That(CombatMath.InPerfectWindow(0.8f, 0.8f, 0.35f), Is.True, "right as it goes");
            Assert.That(CombatMath.InPerfectWindow(0.9f, 0.8f, 0.35f), Is.False, "the warning is over");
        }

        [Test]
        public void ARamGoesAtTheTargetOrStraightAhead()
        {
            Vector3 at = CombatMath.RamDirection(Vector3.zero, new Vector3(3f, 0f, 4f), Vector3.forward);
            Assert.That(Vector3.Distance(at, new Vector3(0.6f, 0f, 0.8f)), Is.LessThan(1e-4f));
            Assert.That(CombatMath.RamDirection(Vector3.zero, null, Vector3.left * 3f), Is.EqualTo(Vector3.left));
            Assert.That(CombatMath.RamDirection(Vector3.one, Vector3.one, Vector3.up), Is.EqualTo(Vector3.up), "on top of it: straight ahead");
        }
    }
}
