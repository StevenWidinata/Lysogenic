using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The stomach boss's numbers (Phase 26.3; starting values, tuned in playtests). Its health, stages and the jobs each
    /// kit has are the dust keeper's (<see cref="DustKeeperMath"/>); what's its own is the acid, which comes up in its
    /// room whenever it loses its temper.
    /// </summary>
    public static class GrumblerMath
    {
        /// <summary>
        /// Lunge: along a line. Flare: the acid comes up past the middle of the room, stays a while and drains. Flood: the
        /// acid comes up while it's still warning, then it lunges, so there's only the top of the room to dodge in.
        /// </summary>
        public enum Move { Lunge, Flare, Flood }

        private static readonly Move[][] Patterns =
        {
            new[] { Move.Lunge },
            new[] { Move.Lunge, Move.Flare },
            new[] { Move.Flood, Move.Flare, Move.Lunge },
        };

        public const int RewardMaterial = 12;

        /// <summary>Its <paramref name="index"/>th attack (from 0) in <paramref name="stage"/>.</summary>
        public static Move MoveFor(int stage, int index)
        {
            Move[] p = Patterns[Mathf.Clamp(stage, 1, Patterns.Length) - 1];
            return p[Mathf.Abs(index) % p.Length];
        }

        /// <summary>Seconds it warns for.</summary>
        public static float WarnSeconds(Move move) => move switch { Move.Lunge => 1.5f, Move.Flare => 2.4f, _ => 4.2f };
        /// <summary>The aim is set this long before a lunge.</summary>
        public const float LockSeconds = 0.45f;
        /// <summary>How long a flare lasts, from the acid starting up to it starting to drain.</summary>
        public const float FlareSeconds = 6.5f;
        /// <summary>After a flare or a flood it stalls this much longer: the acid has to drain off it first.</summary>
        public const float DrainSeconds = 1.6f;
        /// <summary>How fast the acid moves in its room, m/s: a little slower than you swim going up, faster going down.</summary>
        public const float RiseSpeed = 5f, DrainSpeed = 9f;

        /// <summary>
        /// The acid's height in its room, from the room's middle, as a share of the room's radius. A puddle to begin with;
        /// in the last stage it never drains as far.
        /// </summary>
        public static float Level(int stage, bool up) => up ? 0.12f : stage >= 3 ? -0.45f : -0.75f;
    }
}
