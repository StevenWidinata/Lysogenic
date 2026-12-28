using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The liver's cells at work (Phase 28.1): they break down whatever stays put. Get <see cref="Roam"/> metres away from
    /// where you stopped and they lose hold of you; hang about and it costs a plate, then another. Starting numbers.
    /// </summary>
    public static class DetoxMath
    {
        /// <summary>Metres from where you stopped that count as having moved on.</summary>
        public const float Roam = 2.5f;
        /// <summary>Seconds in one place before they start on you, before it costs a plate, and before each plate after that.</summary>
        public const float Notice = 3f, First = 7f, Next = 3f;

        /// <summary>0 while they leave you alone, up to 1 as a plate goes.</summary>
        public static float Hold(float still) => Mathf.Clamp01((still - Notice) / (First - Notice));

        /// <summary>Counts the time in one place. True when a plate goes.</summary>
        public static bool Tick(ref Vector3 stoodAt, ref float still, Vector3 at, bool among, float dt)
        {
            if (!among || (at - stoodAt).sqrMagnitude > Roam * Roam)
            {
                stoodAt = at;
                still = 0f;
                return false;
            }
            still += dt;
            if (still < First) return false;
            still = First - Next;
            return true;
        }
    }
}
