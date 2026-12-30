using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>The quiet ending in numbers (Phase 31.4; starting values, tuned in playtests).</summary>
    public static class HideMath
    {
        /// <summary>How far a searcher sees, m, and half the width of its beam, degrees.</summary>
        public const float Sight = 12f, HalfAngle = 24f;
        /// <summary>Seconds in the open, mid-beam, before you're found; and how fast they forget once you're out of it, per second.</summary>
        public const float NoticeSeconds = 1.3f, Forget = 0.35f;
        /// <summary>How far from the middle of its room a searcher goes round, as a share of the room, and how fast, radians a second.</summary>
        public const float Orbit = 0.35f, Pace = 0.4f;
        /// <summary>How near the old neuron you have to be, m, and for how long, s.</summary>
        public const float SleepReach = 2.8f, SleepSeconds = 3f;
        /// <summary>Seconds before it starts again once you're found, and from falling asleep to the ending's page.</summary>
        public const float Breather = 2f, AsleepSeconds = 3f;

        /// <summary>
        /// Where searcher <paramref name="i"/> of <paramref name="count"/> is, from the middle of a room of <paramref name="radius"/>,
        /// and which way it looks: each goes round on a tilt of its own, looking ahead and out at the wall.
        /// </summary>
        public static void SearcherAt(int i, int count, float radius, float t, out Vector3 offset, out Vector3 look)
        {
            Quaternion tilt = Quaternion.Euler(i * 70f, i * 40f, 25f);
            float a = t * Pace * (i % 2 == 0 ? 1f : -1f) + i * Mathf.PI * 2f / Mathf.Max(1, count);
            var outward = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            Vector3 ahead = new Vector3(-Mathf.Sin(a), 0f, Mathf.Cos(a)) * (i % 2 == 0 ? 1f : -1f);
            offset = tilt * outward * (radius * Orbit);
            look = tilt * (outward + ahead * 0.7f).normalized;
        }
    }
}
