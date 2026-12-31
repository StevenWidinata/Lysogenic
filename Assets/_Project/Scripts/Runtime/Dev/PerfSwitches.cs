using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Things the framerate check can turn off or make cheaper while the game runs, each with its way back (Phase 32.3).
    /// <c>?bench&amp;ab=bloom,fxaa,...&amp;at=Zone_Liver</c> flips them one at a time in the same spot (<see cref="PerfBench"/>).
    /// </summary>
    public static class PerfSwitches
    {
        /// <summary>Every switch, in the order a plain <c>ab=all</c> tries them.</summary>
        public static readonly string[] All =
            { "post", "fxaa", "bloom", "bloomquarter", "bloomshort", "hdr", "shadows", "lights", "outline", "scale70", "scale60", "msaa2" };

        /// <summary>Flip <paramref name="name"/>. Returns what puts it back, or null when there's nothing to flip.</summary>
        public static Action Flip(string name)
        {
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            UniversalAdditionalCameraData cam = Camera.main != null ? Camera.main.GetUniversalAdditionalCameraData() : null;
            switch (name)
            {
                case "post" when cam != null:
                    cam.renderPostProcessing = false;
                    return () => cam.renderPostProcessing = true;
                case "fxaa" when cam != null:
                {
                    AntialiasingMode was = cam.antialiasing;
                    cam.antialiasing = AntialiasingMode.None;
                    return () => cam.antialiasing = was;
                }
                case "msaa2" when cam != null && urp != null:
                {
                    // Smooth edges while drawing, in place of the pass that smooths them afterwards.
                    AntialiasingMode was = cam.antialiasing;
                    int samples = urp.msaaSampleCount;
                    cam.antialiasing = AntialiasingMode.None;
                    urp.msaaSampleCount = 2;
                    return () => { cam.antialiasing = was; urp.msaaSampleCount = samples; };
                }
                case "bloom": return EachBloom(b => { bool was = b.active; b.active = false; return () => b.active = was; });
                case "bloomquarter":
                    return EachBloom(b =>
                    {
                        BloomDownscaleMode was = b.downscale.value;
                        bool set = b.downscale.overrideState;
                        b.downscale.Override(BloomDownscaleMode.Quarter);
                        return () => { b.downscale.value = was; b.downscale.overrideState = set; };
                    });
                case "bloomshort":
                    return EachBloom(b =>
                    {
                        int was = b.maxIterations.value;
                        bool set = b.maxIterations.overrideState;
                        b.maxIterations.Override(4);
                        return () => { b.maxIterations.value = was; b.maxIterations.overrideState = set; };
                    });
                case "hdr" when urp != null:
                {
                    bool was = urp.supportsHDR;
                    urp.supportsHDR = false;
                    return () => urp.supportsHDR = was;
                }
                case "shadows" when urp != null:
                {
                    float was = urp.shadowDistance;
                    urp.shadowDistance = 0f;
                    return () => urp.shadowDistance = was;
                }
                case "lights" when urp != null:
                {
                    int was = urp.maxAdditionalLightsCount;
                    urp.maxAdditionalLightsCount = 1;
                    return () => urp.maxAdditionalLightsCount = was;
                }
                case "scale70" when urp != null: return Scale(urp, 0.7f);
                case "scale60" when urp != null: return Scale(urp, 0.6f);
                case "outline": return Outlines();
                default: return null;
            }
        }

        private static Action Scale(UniversalRenderPipelineAsset urp, float to)
        {
            float was = urp.renderScale;
            urp.renderScale = to;
            return () => urp.renderScale = was;
        }

        private static Action EachBloom(Func<Bloom, Action> change)
        {
            var back = new List<Action>();
            var seen = new HashSet<Bloom>();
            foreach (Volume v in UnityEngine.Object.FindObjectsByType<Volume>(FindObjectsSortMode.None))
                if (v.sharedProfile != null && v.sharedProfile.TryGet(out Bloom b) && seen.Add(b)) back.Add(change(b));
            if (back.Count == 0) return null;
            return () => { foreach (Action a in back) a(); };
        }

        /// <summary>The plum outline draws everything a second time, a little bigger, from behind.</summary>
        private static Action Outlines()
        {
            var off = new HashSet<Material>();
            foreach (Renderer r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            foreach (Material m in r.sharedMaterials)
                if (m != null && m.GetShaderPassEnabled("SRPDefaultUnlit") && off.Add(m)) m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            if (off.Count == 0) return null;
            return () => { foreach (Material m in off) if (m != null) m.SetShaderPassEnabled("SRPDefaultUnlit", true); };
        }
    }
}
