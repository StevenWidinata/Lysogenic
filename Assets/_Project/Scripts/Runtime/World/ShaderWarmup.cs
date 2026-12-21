using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.World
{
    /// <summary>
    /// Draws every material in the loaded scenes once, as a speck just in front of the camera, while the loading fade
    /// is black. The browser compiles a shader the first time something drawn with it comes into view, and Phase 20.6's
    /// check found that freezing the game for 0.1 to 0.2 s the first time you saw some places (the dust keeper's arena).
    /// Doing them all here moves that wait into the load.
    /// </summary>
    public static class ShaderWarmup
    {
        private static Mesh speck;

        /// <summary>How many materials the last warm-up drew.</summary>
        public static int LastCount { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => LastCount = 0;

        /// <summary>Every material on a renderer in the loaded scenes, switched on or not.</summary>
        public static HashSet<Material> Materials()
        {
            var all = new HashSet<Material>();
            foreach (Renderer r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            foreach (Material m in r.sharedMaterials)
                if (m != null) all.Add(m);
            return all;
        }

        public static IEnumerator Run(Camera cam)
        {
            if (cam == null) yield break;
            HashSet<Material> all = Materials();
            if (speck == null) speck = Resources.GetBuiltinResource<Mesh>("Quad.fbx");
            for (int frame = 0; frame < 2; frame++)
            {
                Transform c = cam.transform;
                Matrix4x4 at = Matrix4x4.TRS(c.position + c.forward * (cam.nearClipPlane + 0.6f), c.rotation, Vector3.one * 0.02f);
                foreach (Material m in all)
                    Graphics.RenderMesh(new RenderParams(m) { camera = cam, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true }, speck, 0, at);
                yield return null;
            }
            LastCount = all.Count;
        }
    }
}
