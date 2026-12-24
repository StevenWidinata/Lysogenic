using System;
using UnityEngine;

namespace Lysogenic.Audio
{
    /// <summary>The four sound groups the player can turn up or down, each on its own slider.</summary>
    public enum Bus { Effects, Body, Music, Voice }

    /// <summary>
    /// The volumes: one for everything and one for each <see cref="Bus"/>, kept in PlayerPrefs like the other options
    /// so a new game keeps them. Every sound multiplies its own loudness by its bus here when it plays, and the
    /// looping ones read it every frame; the browser build has no audio mixer to do it for us.
    /// </summary>
    public static class AudioMix
    {
        private const string Prefix = "lysogenic.volume.";
        private static readonly float[] Defaults = { 1f, 1f, 0.7f, 1f };
        private static float[] volumes;
        private static float master = -1f;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            volumes = null;
            master = -1f;
            Changed = null;
        }

        /// <summary>Everything at once (the listener's volume).</summary>
        public static float Master
        {
            get
            {
                if (master < 0f)
                {
                    master = PlayerPrefs.GetFloat(Prefix + "master", 0.8f);
                    AudioListener.volume = master;
                }
                return master;
            }
            set
            {
                if (Mathf.Approximately(Master, Mathf.Clamp01(value))) return;
                master = Mathf.Clamp01(value);
                AudioListener.volume = master;
                PlayerPrefs.SetFloat(Prefix + "master", master);
                Changed?.Invoke();
            }
        }

        public static float Of(Bus bus)
        {
            Load();
            return volumes[(int)bus];
        }

        public static void Set(Bus bus, float volume)
        {
            Load();
            if (Mathf.Approximately(volumes[(int)bus], Mathf.Clamp01(volume))) return;
            volumes[(int)bus] = Mathf.Clamp01(volume);
            PlayerPrefs.SetFloat(Prefix + bus.ToString().ToLowerInvariant(), volumes[(int)bus]);
            Changed?.Invoke();
        }

        /// <summary>Write the volumes out now (the pause menu calls it when it closes, not on every slider step).</summary>
        public static void Save() => PlayerPrefs.Save();

        public static float Effects => Of(Bus.Effects);
        public static float Body => Of(Bus.Body);
        public static float Music => Of(Bus.Music);
        public static float Voice => Of(Bus.Voice);

        /// <summary>Every bus at nothing for this session only, so no effect or note starts (the benchmark's &amp;sound=0).</summary>
        public static void Silence()
        {
            Load();
            for (int i = 0; i < volumes.Length; i++) volumes[i] = 0f;
        }

        /// <summary>Back to how the game ships (tests use it).</summary>
        public static void ResetToDefaults()
        {
            Load();
            for (int i = 0; i < volumes.Length; i++) Set((Bus)i, Defaults[i]);
            Master = 0.8f;
            PlayerPrefs.Save();
        }

        private static void Load()
        {
            if (volumes != null) return;
            volumes = new float[Defaults.Length];
            for (int i = 0; i < volumes.Length; i++)
                volumes[i] = PlayerPrefs.GetFloat(Prefix + ((Bus)i).ToString().ToLowerInvariant(), Defaults[i]);
            _ = Master;
        }
    }
}
