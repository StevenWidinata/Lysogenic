using Lysogenic.Game;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 31.3: the sneeze's wind, and the mucus in its way.</summary>
    public sealed class SneezeMathTests
    {
        /// <summary>From the bottom of the carina to the throat, m (the trachea is about 53, the carina 5 below its middle).</summary>
        private const float Way = 68f;

        /// <summary>Seconds to get out while swimming at <paramref name="swim"/> m/s and hitting <paramref name="hits"/> gobs, or null if it dies away first.</summary>
        private static float? Ride(float swim, int hits)
        {
            float at = 0f, stuck = hits * SneezeMath.StuckSeconds;
            for (float t = 0f; t < SneezeMath.BlastSeconds; t += 0.02f)
            {
                bool held = t > 1f && t < 1f + stuck;
                at += (swim + (held ? 0f : SneezeMath.Wind(t))) * 0.02f;
                if (at >= Way) return t;
            }
            return null;
        }

        [Test]
        public void SwimmingWithItForgivesTwoGobsButNotFive()
        {
            Assert.That(Ride(5.5f, 0), Is.Not.Null);
            Assert.That(Ride(5.5f, 2), Is.Not.Null, "two slips are fine");
            Assert.That(Ride(5.5f, 5), Is.Null, "hitting every row isn't");
        }

        [Test]
        public void TheWindStartsHardAndDiesAway()
        {
            Assert.That(SneezeMath.Wind(0f), Is.EqualTo(0f));
            Assert.That(SneezeMath.Wind(0.3f), Is.EqualTo(SneezeMath.BlastSpeed).Within(1e-3f));
            Assert.That(SneezeMath.Wind(SneezeMath.BlastSeconds - 0.1f), Is.LessThan(SneezeMath.BlastSpeed * 0.3f));
            Assert.That(SneezeMath.Wind(SneezeMath.BlastSeconds), Is.EqualTo(0f));
        }

        [Test]
        public void EveryRowAlwaysHasAWayRoundInsideTheAirway()
        {
            for (int row = 0; row < SneezeMath.Rows; row++)
            {
                for (float t = 0f; t < 12f; t += 0.05f)
                {
                    bool way = false;
                    for (float a = 0f; a < 6.28f && !way; a += 0.2f)
                    {
                        // The airway is 4.2 m across its radius; you need about a metre of it.
                        Vector2 p = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * 3f;
                        way = true;
                        for (int i = 0; i < SneezeMath.PerRow; i++) way &= Vector2.Distance(p, SneezeMath.GobAt(row, i, t)) > SneezeMath.GobReach + 0.3f;
                    }
                    Assert.That(way, Is.True, $"row {row} at {t:0.0} s");
                }
            }
        }

        [Test]
        public void TheRowsFitInTheTrachea()
        {
            Assert.That(SneezeMath.RowAt(0), Is.GreaterThan(SneezeMath.ThroatReach + SneezeMath.GobReach));
            Assert.That(SneezeMath.RowAt(SneezeMath.Rows - 1), Is.LessThan(48f));
        }

        [Test]
        public void AnEndingIsKeptInTheSaveAndOldSavesHaveNone()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            Assert.That(s.endings, Is.Empty);
            s.endings.Add(SneezeRun.EndingId);
            Assert.That(GameState.FromJson(s.ToJson()).endings, Is.EqualTo(new[] { "sneeze" }));
            Assert.That(GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\"}").endings, Is.Empty);
        }
    }
}
