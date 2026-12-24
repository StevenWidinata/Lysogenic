#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace Lysogenic.Core
{
    /// <summary>
    /// Talks to the web page around the browser build (Assets/WebGLTemplates/Lysogenic/index.html). Does nothing anywhere else.
    /// </summary>
    public static class WebPage
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern void LysogenicReady();
        [DllImport("__Internal")] private static extern int LysogenicOpen(string address);
#endif
        /// <summary>The title is on screen: the page can take its loading drawing away. Safe to call again.</summary>
        public static void Ready()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            LysogenicReady();
#endif
        }

        /// <summary>
        /// Open a web page in a new tab. False if the browser blocked it: it only allows one just after a click or a key
        /// press, and a gamepad's buttons don't count.
        /// </summary>
        public static bool Open(string address)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            return LysogenicOpen(address) != 0;
#else
            UnityEngine.Application.OpenURL(address);
            return true;
#endif
        }
    }
}
