using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Lysogenic.Core
{
    /// <summary>
    /// What the browser build leaves out to hold 60 fps on a laptop's integrated graphics (Phase 20.6's check):
    /// the zones' soft far focus. It cost about 2 ms a frame on Intel UHD graphics at 1080p, the difference between
    /// 54 and 60 fps in the lungs, and the distance it blurs is already deep in the fog. Everything else stays.
    /// </summary>
    public static class WebQuality
    {
        /// <summary>Running in a browser (never in the editor, where it would change the shared look assets).</summary>
        public static bool Applies => Application.platform == RuntimePlatform.WebGLPlayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            if (!Applies) return;
            SceneManager.sceneLoaded += (scene, mode) => Strip(scene);
        }

        /// <summary>Turn the far focus off in every volume in <paramref name="scene"/>. Returns how many it turned off.</summary>
        public static int Strip(Scene scene)
        {
            int off = 0;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Volume v in root.GetComponentsInChildren<Volume>(true))
            {
                VolumeProfile p = v.sharedProfile;
                if (p != null && p.TryGet(out DepthOfField dof) && dof.active)
                {
                    dof.active = false;
                    off++;
                }
            }
            return off;
        }
    }
}
