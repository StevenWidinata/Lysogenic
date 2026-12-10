using Lysogenic.Infection;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 18.1 (decided 2026-12-10, GDD 6.12): a lung cell's receptor ring opens on the breath in, and docking while
    /// it's open is easier (1.5 times the fit window), faster (the lock 1.5 times as fast) and quieter (suspicion half
    /// as fast).
    /// </summary>
    public sealed class InhaleDockTests
    {
        [Test]
        public void TheRingOpensWithTheAirComingInAndStaysShutGoingOut()
        {
            Assert.That(InhaleMath.Openness(0f), Is.EqualTo(0f));
            Assert.That(InhaleMath.Openness(-1f), Is.EqualTo(0f), "shut on the breath out");
            Assert.That(InhaleMath.Openness(1f), Is.EqualTo(1f));
            Assert.That(InhaleMath.IsOpen(InhaleMath.Openness(0.1f)), Is.False, "just starting to open");
            Assert.That(InhaleMath.IsOpen(InhaleMath.Openness(0.3f)), Is.True);
        }

        [Test]
        public void OpenItFitsMoreEasily()
        {
            Assert.That(InhaleMath.Tolerance(10f, false), Is.EqualTo(10f));
            Assert.That(InhaleMath.Tolerance(10f, true), Is.EqualTo(15f));
        }

        [Test]
        public void OpenTheLockFillsFasterAndTheCellNoticesLess()
        {
            var shut = new DockingMeter(1.2f, 6f);
            var open = new DockingMeter(1.2f, 6f);
            shut.Step(0.4f, true, InhaleMath.LockRate(false), InhaleMath.SuspicionRate(false));
            open.Step(0.4f, true, InhaleMath.LockRate(true), InhaleMath.SuspicionRate(true));
            Assert.That(open.Lock, Is.EqualTo(shut.Lock * 1.5f).Within(1e-4f), "1.5 times as fast");
            Assert.That(open.Suspicion, Is.EqualTo(shut.Suspicion * 0.5f).Within(1e-4f), "half as suspicious");

            var full = new DockingMeter(1.2f, 6f);
            Assert.That(full.Step(0.81f, true, InhaleMath.LockRate(true), 0.5f), Is.EqualTo(DockOutcome.Entered), "in after 0.8 s instead of 1.2");
        }

        // ---- Phase 18.2: jackpot cells ----

        /// <summary>One breath: <paramref name="fitFor"/> seconds of it fitted, out of 1.5 s open, then 2 s out.</summary>
        private static DockOutcome Breath(JackpotLock j, float fitFor)
        {
            DockOutcome o = DockOutcome.Ongoing;
            for (float t = 0f; t < 1.5f; t += 0.05f)
            {
                o = j.Step(0.05f, true, t < fitFor);
                if (o != DockOutcome.Ongoing) return o;
            }
            for (float t = 0f; t < 2f; t += 0.05f) j.Step(0.05f, false, true);
            return o;
        }

        [Test]
        public void AJackpotTakesThreeHeldBreathsInInARow()
        {
            var j = new JackpotLock();
            Assert.That(Breath(j, 1.5f), Is.EqualTo(DockOutcome.Ongoing));
            Assert.That(j.Lit, Is.EqualTo(1), "one ring a breath in");
            Assert.That(Breath(j, 1.5f), Is.EqualTo(DockOutcome.Ongoing));
            Assert.That(j.Lit, Is.EqualTo(2));
            Assert.That(Breath(j, 1.5f), Is.EqualTo(DockOutcome.Entered), "the third lets you in");
        }

        [Test]
        public void OnlyTheBreathInCountsAndAMissedOnePutsTheRingsOut()
        {
            var j = new JackpotLock();
            for (int i = 0; i < 100; i++) j.Step(0.05f, false, true);
            Assert.That(j.Lit, Is.EqualTo(0), "fitted on the breath out does nothing");
            Breath(j, 1.5f);
            Breath(j, 1.5f);
            Assert.That(j.Lit, Is.EqualTo(2));
            Breath(j, 0.5f);
            Assert.That(j.Lit, Is.EqualTo(0), "too short a hold: no ring, and they all go out");
            Assert.That(j.JustReset, Is.True);
            Assert.That(JackpotMath.RingHold, Is.LessThan(1.5f), "a ring fits in one breath in at rest");
        }

        [Test]
        public void AJackpotPaysAboutFiveCellsWorth()
        {
            Assert.That(JackpotMath.Rings, Is.EqualTo(3));
            Assert.That(JackpotMath.Material, Is.EqualTo(5));
            Assert.That(JackpotMath.Exp, Is.EqualTo(10));
        }
    }
}
