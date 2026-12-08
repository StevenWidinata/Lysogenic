using UnityEngine;

namespace Lysogenic.Combat
{
    /// <summary>
    /// Shell plates, the capsid's health, as plain numbers: hits knock plates off (never below none), and plates grow
    /// back one at a time as regrowth builds up. Popped when none are left.
    /// </summary>
    public static class PlateMath
    {
        /// <summary>Plates you start with. Levels add more in Phase 15 (up to 8).</summary>
        public const int StartingPlates = 5;

        /// <summary>Plates left after losing <paramref name="damage"/> of them.</summary>
        public static int AfterHit(int current, int damage) => Mathf.Max(0, current - Mathf.Max(0, damage));

        public static bool IsPopped(int current) => current <= 0;

        /// <summary>
        /// Grow back for <paramref name="dt"/> seconds at <paramref name="perSecond"/> plates a second. Progress is the
        /// part of the next plate already grown (0..1); it is dropped once you're full.
        /// </summary>
        public static (int plates, float progress) Regrow(int current, int max, float progress, float perSecond, float dt)
        {
            current = Mathf.Clamp(current, 0, max);
            if (current >= max) return (max, 0f);
            progress += Mathf.Max(0f, perSecond) * Mathf.Max(0f, dt);
            while (progress >= 1f && current < max)
            {
                current++;
                progress -= 1f;
            }
            return current >= max ? (max, 0f) : (current, progress);
        }
    }
}
