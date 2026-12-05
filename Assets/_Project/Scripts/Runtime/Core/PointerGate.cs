using UnityEngine;

namespace Lysogenic.Core
{
    /// <summary>Lets on-screen panels keep the mouse: while any panel wants it, the camera won't capture the cursor.</summary>
    public static class PointerGate
    {
        private static int holders;

        public static bool UiWantsPointer => holders > 0;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => holders = 0;

        public static void Hold()
        {
            holders++;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public static void Release() => holders = Mathf.Max(0, holders - 1);
    }
}
