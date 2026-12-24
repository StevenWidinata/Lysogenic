using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace Lysogenic.Core
{
    /// <summary>
    /// What the browser build draws at each <see cref="GraphicsQuality"/> (Phase 23.3). Balanced is the look that holds
    /// 60 fps on a laptop's integrated graphics (Phase 20.6's check): 80% resolution, and no soft far focus, which cost
    /// about 2 ms a frame for a distance already deep in the fog. Fast drops to 60% and loses the glow; Sharp draws every
    /// pixel and brings the far focus back. Shadows stay in all three: leaving them out measured no faster.
    /// </summary>
    public static class WebQuality
    {
        /// <summary>One preset's choices.</summary>
        public readonly struct Preset
        {
            public readonly float RenderScale;
            public readonly bool Bloom, FarFocus;

            public Preset(float renderScale, bool bloom, bool farFocus)
            {
                RenderScale = renderScale;
                Bloom = bloom;
                FarFocus = farFocus;
            }
        }

        public static Preset For(GraphicsQuality q) => q switch
        {
            GraphicsQuality.Fast => new Preset(0.6f, false, false),
            GraphicsQuality.Sharp => new Preset(1f, true, true),
            _ => new Preset(0.8f, true, false),
        };

        /// <summary>Running in a browser (never in the editor, where it would change the shared look assets).</summary>
        public static bool Applies => Application.platform == RuntimePlatform.WebGLPlayer;

        private static GraphicsQuality? trying;
        /// <summary>The effects this has turned off, so only those come back (a look may leave one off on purpose).</summary>
        private static readonly HashSet<VolumeComponent> TurnedOff = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Hook()
        {
            trying = null;
            TurnedOff.Clear();
            if (!Applies) return;
            GameSettings.Changed += ApplyAll;
            SceneManager.sceneLoaded += (scene, mode) => Apply(scene, Now);
            ApplyAll();
        }

        private static Preset Now => For(trying ?? GameSettings.Graphics);

        /// <summary>Use a preset for this session without saving it (the benchmark's &amp;quality=).</summary>
        public static void Try(GraphicsQuality q)
        {
            trying = q;
            if (Applies) ApplyAll();
        }

        private static void ApplyAll()
        {
            // Any setting fires this, so only touch the pipeline when the preset is a different one.
            if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp && !Mathf.Approximately(urp.renderScale, Now.RenderScale))
                urp.renderScale = Now.RenderScale;
            for (int i = 0; i < SceneManager.sceneCount; i++) Apply(SceneManager.GetSceneAt(i), Now);
        }

        /// <summary>Set the glow and the far focus in every volume in <paramref name="scene"/>.</summary>
        public static void Apply(Scene scene, Preset preset)
        {
            if (!scene.isLoaded) return;
            foreach (GameObject root in scene.GetRootGameObjects())
            foreach (Volume v in root.GetComponentsInChildren<Volume>(true))
            {
                VolumeProfile p = v.sharedProfile;
                if (p == null) continue;
                if (p.TryGet(out DepthOfField focus)) Set(focus, preset.FarFocus);
                if (p.TryGet(out Bloom bloom)) Set(bloom, preset.Bloom);
            }
        }

        private static void Set(VolumeComponent effect, bool on)
        {
            if (!on && effect.active)
            {
                effect.active = false;
                TurnedOff.Add(effect);
            }
            else if (on && TurnedOff.Remove(effect)) effect.active = true;
        }
    }
}
