using UnityEngine;

namespace Lysogenic.Core
{
    /// <summary>
    /// Player options that live outside the save file, so they stay the same across new games. Only the
    /// accessibility switches for now; the full settings screen comes in Phase 22.
    /// </summary>
    public static class GameSettings
    {
        private const string HoldKey = "lysogenic.holdToBreakFree";
        private static int hold = -1;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => hold = -1;

        /// <summary>Hold the ram key to break free when swallowed, instead of mashing it.</summary>
        public static bool HoldToBreakFree
        {
            get
            {
                if (hold < 0) hold = PlayerPrefs.GetInt(HoldKey, 0);
                return hold == 1;
            }
            set
            {
                hold = value ? 1 : 0;
                PlayerPrefs.SetInt(HoldKey, hold);
                PlayerPrefs.Save();
            }
        }
    }
}
