using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Combat
{
    /// <summary>What one spike ram does to what it hits. Each spike rams differently (GDD 6.10).</summary>
    public readonly struct RamStats
    {
        /// <summary>Hit points knocked off the cell you hit.</summary>
        public readonly int Damage;
        /// <summary>Speed the cell is knocked back at, m/s.</summary>
        public readonly float Knockback;
        /// <summary>Seconds the cell is dizzy.</summary>
        public readonly float Stun;
        /// <summary>Other cells within this many metres of the one you hit are hit too (0 = none).</summary>
        public readonly float Spread;

        public RamStats(int damage, float knockback, float stun, float spread)
        {
            Damage = damage;
            Knockback = knockback;
            Stun = stun;
            Spread = spread;
        }
    }

    /// <summary>Pure maths for the soft lock and the spike ram, unit-tested.</summary>
    public static class CombatMath
    {
        /// <summary>
        /// The Wedge pierces (more damage), the Block shoves (a big knockback and a longer daze), the Star spreads
        /// (it also hits cells beside the one you rammed). Starting numbers, tuned in playtests.
        /// </summary>
        public static RamStats Ram(ReceptorShape spike) => spike switch
        {
            ReceptorShape.Block => new RamStats(1, 9f, 1.4f, 0f),
            ReceptorShape.Star => new RamStats(1, 4f, 0.8f, 3.5f),
            _ => new RamStats(2, 3f, 0.8f, 0f),
        };

        /// <summary>
        /// The shape-shifter's quick jab: a point of damage, a light shove and a short daze, whatever spike it wears
        /// (decided 2026-12-10: its spikes are for hiding, not fighting). Starting numbers, tuned in playtests.
        /// </summary>
        public static readonly RamStats Jab = new(1, 3f, 0.5f, 0f);

        /// <summary>
        /// The bacterium's tail lash: a wide whip of its flagellum that hits every immune cell in the arc for a point
        /// of damage and a big shove (decided 2026-12-10). Starting numbers, tuned in playtests.
        /// </summary>
        public static readonly RamStats Lash = new(1, 8f, 0.8f, 0f);
        /// <summary>How far the lash reaches past touching, m, and half its arc, degrees (140 in all).</summary>
        public const float LashReach = 2.5f, LashHalfAngle = 70f;

        /// <summary>
        /// Whether a body of <paramref name="radius"/> at <paramref name="at"/> is caught by a sweep from
        /// <paramref name="origin"/> along <paramref name="forward"/>: within <paramref name="reach"/> of touching and
        /// <paramref name="halfAngle"/> degrees of straight ahead (a body you're touching always counts).
        /// </summary>
        public static bool InArc(Vector3 origin, Vector3 forward, Vector3 at, float radius, float reach, float halfAngle)
        {
            Vector3 to = at - origin;
            float d = to.magnitude;
            if (d > reach + radius) return false;
            if (d <= radius || forward.sqrMagnitude < 1e-6f) return true;
            return Vector3.Angle(forward, to) <= halfAngle;
        }

        /// <summary>
        /// The slime shield stops an attack coming from <paramref name="from"/> if it's in front of you: in the half
        /// your shield faces (decided 2026-12-10: everything from the front, swallows too; hits from behind land).
        /// </summary>
        public static bool ShieldBlocks(Vector3 facing, Vector3 self, Vector3 from)
        {
            Vector3 to = from - self;
            if (to.sqrMagnitude < 1e-6f) return true;
            return Vector3.Dot(facing, to) > 0f;
        }

        /// <summary>What your basic attack does: the quick jab, or the spike ram for <paramref name="spike"/>.</summary>
        public static RamStats Hit(ReceptorShape spike, bool quickJab) => quickJab ? Jab : Ram(spike);

        /// <summary>
        /// How good a lock target is: lower is better, -1 if it can't be locked (out of range or outside the cone).
        /// Being near the middle of the view counts more than being close.
        /// </summary>
        public static float LockScore(Vector3 eye, Vector3 forward, Vector3 at, float range, float halfAngle)
        {
            Vector3 to = at - eye;
            float d = to.magnitude;
            if (d > range) return -1f;
            if (d < 1e-4f) return 0f;
            float angle = Vector3.Angle(forward, to);
            if (angle > halfAngle) return -1f;
            return 0.6f * angle / Mathf.Max(1e-3f, halfAngle) + 0.4f * d / Mathf.Max(1e-3f, range);
        }

        /// <summary>
        /// Left (negative) to right (positive) angle of <paramref name="at"/> around the view, in degrees, so
        /// switching targets moves across the screen in a predictable order.
        /// </summary>
        public static float SideAngle(Vector3 eye, Vector3 forward, Vector3 right, Vector3 at)
        {
            Vector3 to = at - eye;
            return Mathf.Atan2(Vector3.Dot(to, right), Vector3.Dot(to, forward)) * Mathf.Rad2Deg;
        }

        /// <summary>
        /// The next target to the right of <paramref name="current"/> (wrapping round to the leftmost), from each
        /// candidate's <see cref="SideAngle"/>. -1 when there are none; with no current target, the leftmost.
        /// </summary>
        public static int NextToTheRight(float[] sideAngles, int count, int current)
        {
            if (count <= 0) return -1;
            float from = current >= 0 && current < count ? sideAngles[current] : float.NegativeInfinity;
            int best = -1, leftmost = -1;
            for (int i = 0; i < count; i++)
            {
                if (i == current) continue;
                if (leftmost < 0 || sideAngles[i] < sideAngles[leftmost]) leftmost = i;
                if (sideAngles[i] > from && (best < 0 || sideAngles[i] < sideAngles[best])) best = i;
            }
            if (best >= 0) return best;
            return leftmost >= 0 ? leftmost : current;
        }

        /// <summary>
        /// The warning's line follows you for the first <paramref name="aimShare"/> of it, then it's set: that's when
        /// stepping aside works.
        /// </summary>
        public static bool AimLocked(float warnElapsed, float warnTime, float aimShare) => warnElapsed >= warnTime * aimShare;

        /// <summary>A dash in the last <paramref name="window"/> seconds of a warning is a perfect dodge.</summary>
        public static bool InPerfectWindow(float warnElapsed, float warnTime, float window) =>
            warnElapsed >= warnTime - window && warnElapsed <= warnTime;

        /// <summary>
        /// Whether <paramref name="at"/> is in the way of a line attack from <paramref name="origin"/> along
        /// <paramref name="direction"/> (unit length) for <paramref name="length"/> m, by a body of
        /// <paramref name="bodyRadius"/>, with <paramref name="slack"/> m to spare either side.
        /// </summary>
        public static bool OnLine(Vector3 origin, Vector3 direction, float length, float bodyRadius, Vector3 at, float slack)
        {
            Vector3 to = at - origin;
            float along = Vector3.Dot(to, direction);
            if (along < -bodyRadius || along > length + bodyRadius) return false;
            return (to - direction * along).magnitude <= bodyRadius + slack;
        }

        /// <summary>Where a ram (or dash) goes: at the target if there is one, else straight ahead.</summary>
        public static Vector3 RamDirection(Vector3 from, Vector3? target, Vector3 fallback)
        {
            if (target.HasValue)
            {
                Vector3 to = target.Value - from;
                if (to.sqrMagnitude > 1e-4f) return to.normalized;
            }
            return fallback.sqrMagnitude > 1e-6f ? fallback.normalized : Vector3.forward;
        }
    }
}
