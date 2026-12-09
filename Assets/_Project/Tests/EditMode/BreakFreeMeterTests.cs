using Lysogenic.Combat;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    public sealed class BreakFreeMeterTests
    {
        private const float Frame = 1f / 60f;

        [Test]
        public void EightPressesBreakYouOut()
        {
            var m = new BreakFreeMeter();
            for (int i = 0; i < 7; i++) m.Press();
            Assert.That(m.Free, Is.False);
            m.Press();
            Assert.That(m.Free, Is.True);
            Assert.That(m.Progress, Is.EqualTo(1f));
        }

        [Test]
        public void HoldingTheKeyDownDoesNothingWhenMashing()
        {
            var m = new BreakFreeMeter();
            for (int i = 0; i < 120; i++) m.Feed(false, true, false, Frame, 0);
            Assert.That(m.Progress, Is.EqualTo(0f));
        }

        [Test]
        public void RunningOutOfTimeLosesTheStruggle()
        {
            var m = new BreakFreeMeter();
            for (int i = 0; i < 7; i++) m.Press();
            Feed(m, false, false, BreakFreeMeter.DefaultTimeLimit - 0.1f, 0);
            Assert.That(m.Lost, Is.False);
            Feed(m, false, false, 0.2f, 0);
            Assert.That(m.Lost, Is.True);
            Assert.That(m.Free, Is.False);
            Assert.That(m.TimeLeft, Is.EqualTo(0f));
        }

        [Test]
        public void OnceOverItStopsChanging()
        {
            var m = new BreakFreeMeter();
            Feed(m, false, false, BreakFreeMeter.DefaultTimeLimit + 0.1f, 0);
            Assert.That(m.Lost, Is.True);
            for (int i = 0; i < 8; i++) m.Press();
            Assert.That(m.Free, Is.False, "a press after time ran out doesn't count");
        }

        [Test]
        public void TheHoldSettingFillsItByHoldingInTwoAndAHalfSeconds()
        {
            var m = new BreakFreeMeter();
            Feed(m, false, true, BreakFreeMeter.DefaultHoldSeconds - 0.1f, 0, holdMode: true);
            Assert.That(m.Free, Is.False);
            Feed(m, false, true, 0.15f, 0, holdMode: true);
            Assert.That(m.Free, Is.True);
            Assert.That(BreakFreeMeter.DefaultHoldSeconds, Is.LessThan(BreakFreeMeter.DefaultTimeLimit), "holding always gets you out in time");
        }

        [Test]
        public void TheHoldSettingIgnoresTaps()
        {
            var m = new BreakFreeMeter();
            for (int i = 0; i < 20; i++) m.Feed(true, false, true, 0f, 0);
            Assert.That(m.Progress, Is.EqualTo(0f));
        }

        [Test]
        public void CopiesPushButNoMoreThanThree()
        {
            var three = new BreakFreeMeter();
            var ten = new BreakFreeMeter();
            Feed(three, false, false, 1f, 3);
            Feed(ten, false, false, 1f, 10);
            Assert.That(three.Progress, Is.GreaterThan(0.2f));
            Assert.That(ten.Progress, Is.EqualTo(three.Progress).Within(1e-4f));
        }

        [Test]
        public void CopiesAloneCantGetYouOutButSpeedUpYourPresses()
        {
            var alone = new BreakFreeMeter();
            Feed(alone, false, false, BreakFreeMeter.DefaultTimeLimit + 0.1f, BreakFreeMeter.MaxHelpers);
            Assert.That(alone.Lost, Is.True, "you still have to struggle");

            var helped = new BreakFreeMeter();
            for (int i = 0; i < 6; i++) helped.Press();
            Feed(helped, false, false, 1.2f, BreakFreeMeter.MaxHelpers);
            Assert.That(helped.Free, Is.True, "six presses and three copies pushing for a second is enough");
        }

        private static void Feed(BreakFreeMeter m, bool pressed, bool held, float seconds, int helpers, bool holdMode = false)
        {
            for (float t = 0f; t < seconds - 1e-5f; t += Frame) m.Feed(pressed, held, holdMode, Frame, helpers);
        }
    }
}
