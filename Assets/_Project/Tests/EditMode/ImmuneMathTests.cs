using Lysogenic.Immune;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class ImmuneMathTests
    {
        [Test]
        public void ConeSeesAheadButNotBehindOrTooFar()
        {
            Assert.That(Perception.InCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 5f), 10f, 45f), Is.True);
            Assert.That(Perception.InCone(Vector3.zero, Vector3.forward, new Vector3(4f, 0f, 5f), 10f, 45f), Is.True);
            Assert.That(Perception.InCone(Vector3.zero, Vector3.forward, new Vector3(6f, 0f, 5f), 10f, 45f), Is.False);
            Assert.That(Perception.InCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -5f), 10f, 45f), Is.False);
            Assert.That(Perception.InCone(Vector3.zero, Vector3.forward, new Vector3(0f, 0f, 11f), 10f, 45f), Is.False);
        }

        [Test]
        public void NoticingIsFasterUpCloseAndSlowerWhileCrawling()
        {
            float near = Perception.NoticeRate(2f, 14f, 1.2f, 1f);
            float far = Perception.NoticeRate(13f, 14f, 1.2f, 1f);
            float crawling = Perception.NoticeRate(2f, 14f, 1.2f, 0.5f);
            Assert.That(near, Is.GreaterThan(far * 2f));
            Assert.That(crawling, Is.EqualTo(near * 0.5f).Within(1e-5f));
            Assert.That(Perception.NoticeRate(2f, 14f, 1.2f, 0f), Is.EqualTo(0f));
        }

        [Test]
        public void AlertWaitsBeforeSettlingAndSettlesFasterWhileHidden()
        {
            var open = new AlertMeter(quietDelay: 4f);
            var hidden = new AlertMeter(quietDelay: 4f);
            open.Add(0.8f);
            hidden.Add(0.8f);
            Assert.That(open.Level, Is.EqualTo(AlertLevel.Alarmed));

            open.Step(3f, false, false);
            Assert.That(open.Value, Is.EqualTo(0.8f), "nothing settles in the first quiet seconds");

            for (int i = 0; i < 100; i++)
            {
                open.Step(0.1f, false, false);
                hidden.Step(0.1f, false, true);
            }
            Assert.That(hidden.Value, Is.LessThan(open.Value));
            Assert.That(open.Value, Is.LessThan(0.8f));
        }

        [Test]
        public void BeingSeenRaisesTheAlertAndResetsTheQuietClock()
        {
            var m = new AlertMeter(seenRate: 0.25f, quietDelay: 4f);
            for (int i = 0; i < 20; i++) m.Step(0.1f, true, false);
            Assert.That(m.Value, Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(m.Level, Is.EqualTo(AlertLevel.Wary));
            m.Step(2f, false, false);
            Assert.That(m.Value, Is.EqualTo(0.5f).Within(1e-4f));
        }
    }
}
