using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>The loud ending in numbers (Phase 31.3; starting values, tuned in playtests).</summary>
    public static class SneezeMath
    {
        /// <summary>Ticklish spots to touch, one after another, and how near counts as touching, m.</summary>
        public const int Spots = 3;
        public const float TouchReach = 2.4f;
        /// <summary>The long breath in: how long it lasts, s, and how hard it pulls you down to the carina, m/s.</summary>
        public const float InhaleSeconds = 4f, InhaleSpeed = 14f;
        /// <summary>The sneeze: how long it blows, s, how fast, m/s, and how long it takes to die away at the end, s.</summary>
        public const float BlastSeconds = 7.5f, BlastSpeed = 11f, FadeSeconds = 0.8f;
        /// <summary>Seconds a gob of mucus shelters you from the wind when you hit one, and before another can.</summary>
        public const float StuckSeconds = 1.3f, HitAgain = 1.8f;
        /// <summary>Rows of gobs up the trachea, and how many swing in each.</summary>
        public const int Rows = 5, PerRow = 2;
        /// <summary>Metres down from the throat to the nearest row, and between rows.</summary>
        public const float FirstRow = 9f, RowGap = 8.5f;
        /// <summary>How near a gob catches you, m; how far to each side one swings, m; and how fast.</summary>
        public const float GobReach = 1.5f, GobSwing = 2.6f, GobPace = 1.5f;
        /// <summary>This near the throat, m along the trachea, and you're out.</summary>
        public const float ThroatReach = 3.5f;
        /// <summary>How long the vocal folds take to blow open, s.</summary>
        public const float ThroatSeconds = 0.35f;
        /// <summary>Seconds before it can start again after a miss, and from leaving the throat to the ending's page.</summary>
        public const float Breather = 5f, OutSeconds = 1.6f;

        /// <summary>The wind's speed <paramref name="t"/> seconds into the sneeze: a hard start, held, then gone.</summary>
        public static float Wind(float t)
        {
            if (t <= 0f || t >= BlastSeconds) return 0f;
            return BlastSpeed * Mathf.Clamp01(t / 0.15f) * Mathf.Clamp01((BlastSeconds - t) / FadeSeconds);
        }

        /// <summary>How far down from the throat row <paramref name="row"/> is, m.</summary>
        public static float RowAt(int row) => FirstRow + row * RowGap;

        /// <summary>Where gob <paramref name="i"/> of <paramref name="row"/> is across the airway at <paramref name="t"/> seconds: the two swing side by side, on opposite beats, and each row is turned from the one before.</summary>
        public static Vector2 GobAt(int row, int i, float t)
        {
            float turn = row * 1.1f;
            var along = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
            var across = new Vector2(-along.y, along.x);
            float side = i == 0 ? -1f : 1f;
            return along * (side * GobSwing * Mathf.Sin(GobPace * t + row * 1.3f)) + across * (side * 1.4f);
        }
    }
}
