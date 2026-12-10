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
    }
}
