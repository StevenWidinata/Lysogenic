using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// The stomach's docking twist (Phase 26.2): acid eats at a cell's own coat, so its receptor gets looser the closer
    /// the acid is below it. Just before the acid covers the cell it opens fastest; once it's covered it clamps shut.
    /// </summary>
    public static class AcidDockMath
    {
        /// <summary>It starts to loosen with the acid this far below, m.</summary>
        public const float Reach = 8f;
        /// <summary>With the acid right at the receptor, how many times faster the lock fills and how much of the suspicion is left.</summary>
        public const float FastestLock = 2.5f, LeastSuspicion = 0.5f;

        /// <param name="above">How far the receptor is above the acid, m. Negative under it.</param>
        /// <returns>0 firm, 1 as loose as it gets. Under the acid it's shut: 0.</returns>
        public static float Looseness(float above) => above < 0f ? 0f : Mathf.Clamp01(1f - above / Reach);

        public static float LockRate(float looseness) => Mathf.Lerp(1f, FastestLock, looseness);
        public static float SuspicionRate(float looseness) => Mathf.Lerp(1f, LeastSuspicion, looseness);
    }
}
