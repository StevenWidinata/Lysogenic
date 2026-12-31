using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The rules of the immune cells' own combos (Phase 33.2), pure so they can be tested. Every kind has one chain that
    /// never changes, so it can be learned: the neutrophil slashes three times then tires, the macrophage grabs then
    /// slams, the T cell feints then stabs. A perfect dodge or a block breaks the chain: the rest of it never comes, and
    /// the cell is left open for longer. The numbers are first guesses for the playtest.
    /// </summary>
    public static class ChainMath
    {
        /// <summary>A neutrophil's slashes before it tires.</summary>
        public const int Slashes = 3;
        /// <summary>Slashes that may land in one chain: after these it's satisfied, so one chain can't pop you from full.</summary>
        public const int MostLanded = 2;
        /// <summary>How much longer a cell is open when you broke its chain than when it finished it.</summary>
        public const float BrokenRest = 1.6f;

        /// <summary>
        /// Whether a neutrophil slashes again after <paramref name="done"/> slashes, <paramref name="landed"/> of them on
        /// you. An elite has <paramref name="extra"/> slashes more.
        /// </summary>
        public static bool SlashesAgain(int done, int landed, bool broken, float distance, float reach, int extra = 0) =>
            !broken && done < Slashes + extra && landed < MostLanded && distance <= reach;

        /// <summary>Seconds it's open after its attack.</summary>
        public static float Rest(float seconds, bool broken) => broken ? seconds * BrokenRest : seconds;

        /// <summary>Whether a body of <paramref name="radius"/> at <paramref name="at"/> is caught by a slam reaching <paramref name="reach"/>.</summary>
        public static bool InSlam(Vector3 centre, float reach, Vector3 at, float radius) =>
            (at - centre).sqrMagnitude <= (reach + radius) * (reach + radius);
    }
}
