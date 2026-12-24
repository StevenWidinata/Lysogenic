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
#endif
        /// <summary>The title is on screen: the page can take its loading drawing away. Safe to call again.</summary>
        public static void Ready()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            LysogenicReady();
#endif
        }
    }
}
