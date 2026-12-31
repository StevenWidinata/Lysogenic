using System;
using UnityEngine;

namespace Lysogenic.Core
{
    /// <summary>How hard the immune system pushes back (GDD 10, "adjustable immune difficulty").</summary>
    public enum ImmuneDifficulty { Gentle, Normal, Fierce }

    /// <summary>How the browser game trades looks for framerate (Phase 23.3); <see cref="WebQuality"/> says what each means.</summary>
    public enum GraphicsQuality { Fast, Balanced, Sharp }

    /// <summary>
    /// Player options that live outside the save file, so they stay the same across new games: the accessibility
    /// switches and the controls' feel (Phase 22.1). Each is read once from PlayerPrefs and written straight back when
    /// it changes. <see cref="Changed"/> fires after any change, for whatever draws or uses one.
    /// </summary>
    public static class GameSettings
    {
        private const string Prefix = "lysogenic.";

        private static int hold = -1, reduceMotion = -1, subtitles = -1, captions = -1, bigSubtitles = -1, invertY = -1;
        private static int difficulty = -1, graphics = -1;
        private static float sensitivity = -1f;

        /// <summary>Any setting changed.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            hold = reduceMotion = subtitles = captions = bigSubtitles = invertY = difficulty = graphics = -1;
            sensitivity = -1f;
            Changed = null;
        }

        /// <summary>Hold the ram key to break free when swallowed, instead of mashing it.</summary>
        public static bool HoldToBreakFree { get => Get(ref hold, "holdToBreakFree", false); set => Set(ref hold, "holdToBreakFree", value); }

        /// <summary>
        /// Less movement on screen: no camera shake (the cough, the dust keeper's slam), the tissue's glow doesn't pulse
        /// with the breath and heartbeat, and warnings shake less. What you play with (currents, the breath's timing)
        /// is unchanged.
        /// </summary>
        public static bool ReduceMotion { get => Get(ref reduceMotion, "reduceMotion", false); set => Set(ref reduceMotion, "reduceMotion", value); }

        /// <summary>The host's lines as subtitles.</summary>
        public static bool Subtitles { get => Get(ref subtitles, "subtitles", true); set => Set(ref subtitles, "subtitles", value); }

        /// <summary>Captions for important sounds, an immune cell heard nearby among them, with the side it's on.</summary>
        public static bool SoundCaptions { get => Get(ref captions, "soundCaptions", true); set => Set(ref captions, "soundCaptions", value); }

        /// <summary>Subtitles and captions a size up.</summary>
        public static bool LargeSubtitles { get => Get(ref bigSubtitles, "largeSubtitles", false); set => Set(ref bigSubtitles, "largeSubtitles", value); }

        /// <summary>Moving the mouse or stick up looks down.</summary>
        public static bool InvertLook { get => Get(ref invertY, "invertLook", false); set => Set(ref invertY, "invertLook", value); }

        /// <summary>Look speed as a 0..1 slider; 0.5 is the game's own speed (see <see cref="LookScale"/>).</summary>
        public static float LookSensitivity
        {
            get
            {
                if (sensitivity < 0f) sensitivity = PlayerPrefs.GetFloat(Prefix + "lookSensitivity", 0.5f);
                return sensitivity;
            }
            set
            {
                value = Mathf.Clamp01(value);
                if (Mathf.Approximately(value, LookSensitivity)) return;
                sensitivity = value;
                PlayerPrefs.SetFloat(Prefix + "lookSensitivity", value);
                Changed?.Invoke();
            }
        }

        /// <summary>What <see cref="LookSensitivity"/> multiplies look speed by: a quarter at 0, 1 at the middle, 4 at 1.</summary>
        public static float LookScale => SensitivityScale(LookSensitivity);

        public static float SensitivityScale(float slider) => Mathf.Pow(4f, Mathf.Clamp01(slider) * 2f - 1f);

        public static ImmuneDifficulty Difficulty
        {
            get
            {
                if (difficulty < 0) difficulty = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "difficulty", (int)ImmuneDifficulty.Normal), 0, 2);
                return (ImmuneDifficulty)difficulty;
            }
            set
            {
                if (value == Difficulty) return;
                difficulty = (int)value;
                PlayerPrefs.SetInt(Prefix + "difficulty", difficulty);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Tests: play at this difficulty without saving it, so the player's own choice is never touched.</summary>
        public static void PlayAt(ImmuneDifficulty d)
        {
            difficulty = (int)d;
            Changed?.Invoke();
        }

        public static GraphicsQuality Graphics
        {
            get
            {
                if (graphics < 0) graphics = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "graphics", (int)GraphicsQuality.Balanced), 0, 2);
                return (GraphicsQuality)graphics;
            }
            set
            {
                if (value == Graphics) return;
                graphics = (int)value;
                PlayerPrefs.SetInt(Prefix + "graphics", graphics);
                PlayerPrefs.Save();
                Changed?.Invoke();
            }
        }

        /// <summary>Writes anything still held back (the look slider saves on release) to disk.</summary>
        public static void Save() => PlayerPrefs.Save();

        /// <summary>Back to how the game ships. Key bindings are reset on their own page.</summary>
        public static void ResetAll()
        {
            foreach (string k in new[] { "holdToBreakFree", "reduceMotion", "subtitles", "soundCaptions", "largeSubtitles", "invertLook", "lookSensitivity", "difficulty", "graphics" })
                PlayerPrefs.DeleteKey(Prefix + k);
            PlayerPrefs.Save();
            hold = reduceMotion = subtitles = captions = bigSubtitles = invertY = difficulty = graphics = -1;
            sensitivity = -1f;
            Changed?.Invoke();
        }

        private static bool Get(ref int cache, string key, bool fallback)
        {
            if (cache < 0) cache = PlayerPrefs.GetInt(Prefix + key, fallback ? 1 : 0);
            return cache == 1;
        }

        private static void Set(ref int cache, string key, bool value)
        {
            int v = value ? 1 : 0;
            if (cache == v) return;
            cache = v;
            PlayerPrefs.SetInt(Prefix + key, v);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }

    /// <summary>
    /// The numbers behind <see cref="ImmuneDifficulty"/>, pure so they can be tested. Gentle: immune cells notice you
    /// more slowly, swim a little slower and their hits cost a plate less (never nothing). Fierce: the other way.
    /// Since 32.2 the bosses, the finale runs and the body clock follow it too. A boss warns for just as long at any
    /// difficulty, so what it teaches stays the same.
    /// </summary>
    public static class DifficultyMath
    {
        /// <summary>Multiplies how fast an immune cell's awareness of you fills.</summary>
        public static float Notice(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => 0.6f,
            ImmuneDifficulty.Fierce => 1.35f,
            _ => 1f,
        };

        /// <summary>Multiplies an immune cell's swimming speed.</summary>
        public static float Speed(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => 0.85f,
            ImmuneDifficulty.Fierce => 1.12f,
            _ => 1f,
        };

        /// <summary>Plates a hit costs: one less when gentle (at least 1), one more when fierce.</summary>
        public static int Plates(int plates, ImmuneDifficulty d)
        {
            if (plates <= 0) return plates;
            return d switch
            {
                ImmuneDifficulty.Gentle => Mathf.Max(1, plates - 1),
                ImmuneDifficulty.Fierce => plates + 1,
                _ => plates,
            };
        }

        /// <summary>The time you get to break free of a macrophage: a third longer when gentle.</summary>
        public static float BreakFreeTime(float seconds, ImmuneDifficulty d) => d == ImmuneDifficulty.Gentle ? seconds * 1.33f : seconds;

        /// <summary>Multiplies how long a boss stalls with its nucleus open.</summary>
        public static float Opening(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => 1.35f,
            ImmuneDifficulty.Fierce => 0.8f,
            _ => 1f,
        };

        /// <summary>Whether a boss heals to the top of its stage when you leave or are popped. A gentle one stays hurt.</summary>
        public static bool BossHeals(ImmuneDifficulty d) => d != ImmuneDifficulty.Gentle;

        /// <summary>Multiplies the speed of what chases you in an organ's finale, or how fast you're expected to be.</summary>
        public static float RunPace(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => 0.85f,
            ImmuneDifficulty.Fierce => 1.1f,
            _ => 1f,
        };

        /// <summary>Multiplies the time a finale gives you.</summary>
        public static float RunTime(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => 1.3f,
            ImmuneDifficulty.Fierce => 0.9f,
            _ => 1f,
        };

        /// <summary>How many organs sooner the fever, antibodies and T cells come (later, below 0).</summary>
        public static int StepsSooner(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => -1,
            ImmuneDifficulty.Fierce => 1,
            _ => 0,
        };
    }
}
