using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Sound captions (Phase 22.1, GDD 10): short bracketed lines for sounds that matter, so the game can be followed
    /// with the sound off. The host's day already comes as bracketed subtitle lines (<see cref="HostVoice"/>); these
    /// are the rest, chiefly an immune cell heard nearby but not yet seen, with the side it's on.
    /// Drawn by the subtitles HUD when <see cref="Core.GameSettings.SoundCaptions"/> is on.
    /// </summary>
    public static class Captions
    {
        public sealed class Caption
        {
            public string Key;
            public string Text;
            public float Until;
        }

        private const int MaxShown = 3;
        private static readonly List<Caption> shown = new();

        public static IReadOnlyList<Caption> Shown => shown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => shown.Clear();

        /// <summary>
        /// Show <paramref name="text"/> for <paramref name="seconds"/>. A caption with the same <paramref name="key"/>
        /// (the same cell, say) is updated in place rather than stacked.
        /// </summary>
        public static void Show(string key, string text, float seconds = 3f)
        {
            float until = Time.unscaledTime + seconds;
            foreach (Caption c in shown)
            {
                if (c.Key != key) continue;
                c.Text = text;
                c.Until = until;
                return;
            }
            shown.Add(new Caption { Key = key, Text = text, Until = until });
            if (shown.Count > MaxShown) shown.RemoveAt(0);
        }

        /// <summary>Drop captions whose time is up.</summary>
        public static void Expire()
        {
            float now = Time.unscaledTime;
            shown.RemoveAll(c => c.Until <= now);
        }

        public static void Clear() => shown.Clear();
    }

    /// <summary>Pure helpers behind the danger captions, unit-tested.</summary>
    public static class CaptionMath
    {
        /// <summary>
        /// Where <paramref name="to"/> (from the camera to the sound) is, in words: "behind you", "to your left",
        /// "above you", "ahead". Behind wins when it's well behind; then whichever of left/right or up/down is larger.
        /// </summary>
        public static string Side(Vector3 right, Vector3 up, Vector3 forward, Vector3 to)
        {
            if (to.sqrMagnitude < 1e-6f) return "right by you";
            Vector3 d = to.normalized;
            float x = Vector3.Dot(right, d), y = Vector3.Dot(up, d), z = Vector3.Dot(forward, d);
            if (z < -0.5f) return "behind you";
            if (Mathf.Abs(x) >= Mathf.Abs(y) && Mathf.Abs(x) > 0.35f) return x > 0f ? "to your right" : "to your left";
            if (Mathf.Abs(y) > 0.35f) return y > 0f ? "above you" : "below you";
            return z < 0f ? "behind you" : "ahead";
        }

        /// <summary>How much of something <paramref name="distance"/> away still shows through fog of <paramref name="density"/> (exp-squared fog).</summary>
        public static float FogVisibility(float distance, float density)
        {
            if (density <= 0f) return 1f;
            float k = density * Mathf.Max(0f, distance);
            return Mathf.Exp(-k * k);
        }

        /// <summary>
        /// True when the player can see it: inside the view (<paramref name="viewport"/> from WorldToViewportPoint) and
        /// not mostly hidden by fog.
        /// </summary>
        public static bool Seen(Vector3 viewport, float distance, float density)
        {
            bool inView = viewport.z > 0f && viewport.x > 0.02f && viewport.x < 0.98f && viewport.y > 0.02f && viewport.y < 0.98f;
            return inView && FogVisibility(distance, density) > 0.4f;
        }

        /// <summary>What each kind sounds like, as a caption says it.</summary>
        public static string Sound(Audio.AgentVoices.Kind k, bool hunting) => k switch
        {
            Audio.AgentVoices.Kind.Macrophage => hunting ? "a macrophage gurgling closer" : "a macrophage's belly gurgling",
            Audio.AgentVoices.Kind.Neutrophil => hunting ? "a neutrophil ticking fast" : "a neutrophil ticking",
            Audio.AgentVoices.Kind.DustKeeper => hunting ? "the dust keeper roaring" : "the dust keeper rumbling",
            Audio.AgentVoices.Kind.Pacekeeper => hunting ? "the Pacekeeper thumping closer" : "the Pacekeeper thumping in time",
            Audio.AgentVoices.Kind.Grumbler => hunting ? "the Grumbler's belly growling closer" : "the Grumbler grumbling",
            Audio.AgentVoices.Kind.Gardener => hunting ? "the Gardener rustling closer" : "the Gardener rustling",
            Audio.AgentVoices.Kind.Inspector => hunting ? "the Inspector snuffling closer" : "the Inspector snuffling",
            Audio.AgentVoices.Kind.Sifter => hunting ? "the Sifter rumbling closer" : "the Sifter rumbling",
            Audio.AgentVoices.Kind.Pruner => hunting ? "the Pruner rumbling closer" : "the Pruner rumbling",
            _ => hunting ? "a T cell's hum rising" : "a T cell humming",
        };

        /// <summary>The whole caption: "[a neutrophil ticking, to your left]".</summary>
        public static string Line(Audio.AgentVoices.Kind k, bool hunting, string side) => $"[{Sound(k, hunting)}, {side}]";
    }
}
