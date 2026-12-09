using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Slipping past one immune cell unseen (GDD 6.11), on straight lines past a cell at the origin.</summary>
    public sealed class SneakPassTests
    {
        private const float Near = 5f, Clear = 10f;

        /// <summary>Walk from <paramref name="from"/> to <paramref name="to"/> in small steps; the last result that wasn't None.</summary>
        private static SneakPass.Result Walk(SneakPass pass, Vector3 from, Vector3 to, System.Func<Vector3, bool> noticed = null)
        {
            SneakPass.Result last = SneakPass.Result.None;
            for (int i = 0; i <= 200; i++)
            {
                Vector3 at = Vector3.Lerp(from, to, i / 200f);
                SneakPass.Result r = pass.Step(at, noticed != null && noticed(at), Near, Clear);
                if (r != SneakPass.Result.None) last = r;
            }
            return last;
        }

        [Test]
        public void GoingRightPastItUnseenPaysOnce()
        {
            var pass = new SneakPass();
            Assert.That(Walk(pass, new Vector3(-15f, 0f, 3f), new Vector3(15f, 0f, 3f)), Is.EqualTo(SneakPass.Result.Slipped));
            Assert.That(pass.Paid, Is.True);
            Assert.That(Walk(pass, new Vector3(15f, 0f, 3f), new Vector3(-15f, 0f, 3f)), Is.EqualTo(SneakPass.Result.None), "once per cell per visit");
        }

        [Test]
        public void StayingFarAwayIsNoPass()
        {
            var pass = new SneakPass();
            Assert.That(Walk(pass, new Vector3(-15f, 0f, 6f), new Vector3(15f, 0f, 6f)), Is.EqualTo(SneakPass.Result.None));
            Assert.That(pass.Passing, Is.False);
            Assert.That(pass.Paid, Is.False);
        }

        [Test]
        public void SkimmingTheEdgeOfTheRangeStillCounts()
        {
            // Just inside the near range: it turns about 72 degrees around the cell before it's clear.
            var pass = new SneakPass();
            Assert.That(Walk(pass, new Vector3(-15f, 0f, 4.9f), new Vector3(15f, 0f, 4.9f)), Is.EqualTo(SneakPass.Result.Slipped));
        }

        [Test]
        public void BackingOffTheWayYouCamePaysNothingButYouCanTryAgain()
        {
            var pass = new SneakPass();
            Assert.That(Walk(pass, new Vector3(-15f, 0f, 2f), new Vector3(-3f, 0f, 2f)), Is.EqualTo(SneakPass.Result.None), "still close");
            Assert.That(pass.Passing, Is.True);
            Assert.That(Walk(pass, new Vector3(-3f, 0f, 2f), new Vector3(-15f, 0f, 2f)), Is.EqualTo(SneakPass.Result.TurnedBack));
            Assert.That(pass.Paid, Is.False);
            Assert.That(Walk(pass, new Vector3(-15f, 0f, 2f), new Vector3(15f, 0f, 2f)), Is.EqualTo(SneakPass.Result.Slipped));
        }

        [Test]
        public void BeingNoticedOnTheWaySpoilsThePass()
        {
            var pass = new SneakPass();
            // It notices you for a moment, right beside it.
            SneakPass.Result r = Walk(pass, new Vector3(-15f, 0f, 3f), new Vector3(15f, 0f, 3f), at => Mathf.Abs(at.x) < 0.5f);
            Assert.That(r, Is.EqualTo(SneakPass.Result.Spoiled));
            Assert.That(pass.Paid, Is.False);
            // Noticed just as you come close, then it loses you: still spoiled.
            Assert.That(Walk(pass, new Vector3(15f, 0f, 3f), new Vector3(-15f, 0f, 3f), at => at.x > 3f), Is.EqualTo(SneakPass.Result.Spoiled));
            // Noticed only once you're clear of it is fine.
            Assert.That(Walk(pass, new Vector3(-15f, 0f, 3f), new Vector3(15f, 0f, 3f), at => at.x > 12f), Is.EqualTo(SneakPass.Result.Slipped));
        }

        [Test]
        public void ACancelledPassIsForgotten()
        {
            var pass = new SneakPass();
            Walk(pass, new Vector3(-15f, 0f, 2f), new Vector3(0f, 0f, 2f));
            Assert.That(pass.Passing, Is.True);
            pass.Cancel();
            Assert.That(pass.Passing, Is.False);
            Assert.That(pass.Step(new Vector3(15f, 0f, 2f), false, Near, Clear), Is.EqualTo(SneakPass.Result.None), "popped and sent back: no pay");
            Assert.That(pass.Paid, Is.False);
        }

        [Test]
        public void SneakingPaysAboutAFifthOfAFight()
        {
            Assert.That(LevelMath.ExpForInfection, Is.EqualTo(2));
            Assert.That(LevelMath.ExpForSlipPast, Is.EqualTo(3));
            Assert.That(LevelMath.ExpForSlipPast, Is.LessThan(LevelMath.PopReward(10, 0)), "less than the cheapest fight");
        }
    }
}
