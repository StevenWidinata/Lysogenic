using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// What makes an elite immune cell (Phase 33.4), pure so it can be tested. In a real body a neutrophil that has been
    /// "primed", or a macrophage that has been "activated", hits harder and is harder to stop. Here it's bigger, tougher
    /// and pays more, its chain is one step meaner, and only a finisher, an open weak spot or a broken chain shakes it.
    /// The numbers are first guesses for the playtest.
    /// </summary>
    public static class EliteMath
    {
        /// <summary>How much bigger it is.</summary>
        public const float Size = 1.2f;
        /// <summary>Times the exp an ordinary one pays.</summary>
        public const int Exp = 3;
        /// <summary>Share of an ordinary hit's shove it feels.</summary>
        public const float LightPush = 0.25f;
        /// <summary>Slashes an elite neutrophil adds to its chain, and metres an elite macrophage adds to its slam.</summary>
        public const int ExtraSlashes = 1;
        public const float ExtraSlam = 1f;

        /// <summary>Half as much health again.</summary>
        public static int Health(int ordinary) => Mathf.CeilToInt(ordinary * 1.5f);

        /// <summary>An ordinary hit bounces off: it hurts, but doesn't daze it or stop its attack.</summary>
        public static bool Braces(bool elite, bool heavy, bool weakSpotOpen) => elite && !heavy && !weakSpotOpen;
    }
}
