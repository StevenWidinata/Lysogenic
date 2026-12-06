using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class BronchiMathTests
    {
        [Test]
        public void TappingTheMoveKeysWrigglesYouFree()
        {
            var w = new WriggleMeter(wriggles: 7);
            for (int i = 0; i < 7; i++)
            {
                w.Feed(Vector2.up, 0.05f, 0);
                w.Feed(Vector2.zero, 0.05f, 0);
            }
            Assert.That(w.Free, Is.True);
        }

        [Test]
        public void HoldingOneKeyDownCountsOnce()
        {
            var w = new WriggleMeter(wriggles: 7);
            for (int i = 0; i < 100; i++) w.Feed(Vector2.up, 0.05f, 0);
            Assert.That(w.Progress, Is.EqualTo(1f / 7f).Within(1e-4f));
        }

        [Test]
        public void SwingingFromSideToSideCountsEachTurn()
        {
            var w = new WriggleMeter(wriggles: 7);
            for (int i = 0; i < 4; i++)
            {
                w.Feed(Vector2.left, 0.05f, 0);
                w.Feed(Vector2.right, 0.05f, 0);
            }
            Assert.That(w.Free, Is.True, "8 direction changes without letting go");
        }

        [Test]
        public void CopiesTugYouOutEvenIfYouDoNothing()
        {
            var w = new WriggleMeter(wriggles: 7, helpPerCopyPerSecond: 0.12f);
            for (int i = 0; i < 60; i++) w.Feed(Vector2.zero, 0.1f, 3); // 6 s with 3 copies
            Assert.That(w.Free, Is.True);
            var alone = new WriggleMeter();
            for (int i = 0; i < 60; i++) alone.Feed(Vector2.zero, 0.1f, 0);
            Assert.That(alone.Progress, Is.EqualTo(0f));
        }

        [Test]
        public void CiliaWavesTravelTowardsTheThroat()
        {
            // Find a crest, then check it has moved to a smaller distance a moment later.
            float Crest(float time)
            {
                float best = 0f, bestD = 0f;
                for (float d = 0f; d < 6f; d += 0.01f)
                {
                    float v = CiliaStrip.Wave(d, time, 6f, 0.7f);
                    if (v > best) { best = v; bestD = d; }
                }
                return bestD;
            }
            float a = Crest(0f), b = Crest(0.2f);
            Assert.That(Mathf.DeltaAngle(b / 6f * 360f, a / 6f * 360f), Is.GreaterThan(0f), "the crest moved towards distance 0");
            for (float d = 0f; d < 12f; d += 0.5f)
                Assert.That(CiliaStrip.Wave(d, 0.3f, 6f, 0.7f), Is.InRange(0.35f, 1f));
        }

        [Test]
        public void OnlyTheStripeNearTheWallSweeps()
        {
            Assert.That(CiliaStrip.OnStripe(10f, 0.9f, 0f, 70f, 0.55f), Is.True);
            Assert.That(CiliaStrip.OnStripe(10f, 0.3f, 0f, 70f, 0.55f), Is.False, "the middle of the airway is clear");
            Assert.That(CiliaStrip.OnStripe(50f, 0.9f, 0f, 70f, 0.55f), Is.False, "beside the stripe");
            Assert.That(CiliaStrip.OnStripe(-170f, 0.9f, 180f, 70f, 0.55f), Is.True, "wraps round");
        }
    }
}
