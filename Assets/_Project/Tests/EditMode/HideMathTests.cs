using Lysogenic.Game;
using Lysogenic.Immune;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.4: the last search can always be slipped past, and never ignored.</summary>
    public sealed class HideMathTests
    {
        private static bool Lit(int count, float radius, float t, Vector3 at)
        {
            for (int i = 0; i < count; i++)
            {
                HideMath.SearcherAt(i, count, radius, t, out Vector3 off, out Vector3 look);
                if (Vector3.Distance(off, at) <= HideMath.Sight && Vector3.Dot((at - off).normalized, look) > Mathf.Cos(HideMath.HalfAngle * Mathf.Deg2Rad)) return true;
            }
            return false;
        }

        [Test]
        public void EveryPlaceOnTheWallsIsDarkLongEnoughToMoveOn([Values(2, 3)] int count)
        {
            float radius = count == 3 ? 17f : 13f;
            for (int n = 0; n < 60; n++)
            {
                // Spread evenly over the wall, a body's width off it.
                float y = 1f - 2f * (n + 0.5f) / 60f, round = Mathf.Sqrt(1f - y * y), a = n * 2.4f;
                Vector3 at = new Vector3(Mathf.Cos(a) * round, y, Mathf.Sin(a) * round) * (radius - 1f);
                float dark = 0f, longest = 0f, lit = 0f;
                for (float t = 0f; t < 60f; t += 0.1f)
                {
                    if (Lit(count, radius, t, at)) { dark = 0f; lit += 0.1f; }
                    else dark += 0.1f;
                    longest = Mathf.Max(longest, dark);
                }
                Assert.That(longest, Is.GreaterThan(4f), $"place {n}: a gap to use");
                Assert.That(lit, Is.LessThan(30f), $"place {n}: dark more often than not");
            }
        }

        [Test]
        public void TheSearchersDoSweepTheWalls([Values(2, 3)] int count)
        {
            float radius = count == 3 ? 17f : 13f;
            int swept = 0;
            for (int n = 0; n < 60; n++)
            {
                float y = 1f - 2f * (n + 0.5f) / 60f, round = Mathf.Sqrt(1f - y * y), a = n * 2.4f;
                Vector3 at = new Vector3(Mathf.Cos(a) * round, y, Mathf.Sin(a) * round) * (radius - 1f);
                for (float t = 0f; t < 20f; t += 0.1f) if (Lit(count, radius, t, at)) { swept++; break; }
            }
            Assert.That(swept, Is.GreaterThan(24), $"{swept} of 60 places are looked at");
        }

        [Test]
        public void ASearcherStaysWellInsideItsRoomAndLooksOut()
        {
            for (int i = 0; i < 3; i++)
                for (float t = 0f; t < 20f; t += 0.25f)
                {
                    HideMath.SearcherAt(i, 3, 17f, t, out Vector3 off, out Vector3 look);
                    Assert.That(off.magnitude, Is.EqualTo(17f * HideMath.Orbit).Within(1e-2f));
                    Assert.That(look.magnitude, Is.EqualTo(1f).Within(1e-3f));
                    Assert.That(Vector3.Dot(off.normalized, look), Is.GreaterThan(0.5f));
                }
        }

        [Test]
        public void ACrossingBeamGivesYouAMomentToGetOut()
        {
            float open = 1f / Perception.NoticeRate(HideMath.Sight * 0.5f, HideMath.Sight, HideMath.NoticeSeconds, 1f);
            Assert.That(open, Is.InRange(0.6f, 1.5f), "swimming in the open");
            float crawling = 1f / Perception.NoticeRate(HideMath.Sight * 0.5f, HideMath.Sight, HideMath.NoticeSeconds, 0.5f);
            Assert.That(crawling, Is.EqualTo(open * 2f).Within(1e-3f), "crawling buys twice as long");
        }
    }
}
