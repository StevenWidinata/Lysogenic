using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Audio
{
    /// <summary>Short sounds made in code so the prototype has feedback before the sound pass (Phase 16).</summary>
    public enum Sfx
    {
        /// <summary>Your spike just lined up with the receptor.</summary>
        Fit,
        /// <summary>You slipped into the cell.</summary>
        Enter,
        /// <summary>The cell threw you off.</summary>
        Reject,
        /// <summary>An infected cell warned its neighbours.</summary>
        Alarm,
        /// <summary>A scan finished.</summary>
        Scanned,
        /// <summary>A cell burst open.</summary>
        Burst,
        /// <summary>A copy was sent off.</summary>
        Send,
        /// <summary>An immune cell noticed something ("?").</summary>
        Notice,
        /// <summary>An immune cell is coming for you ("!").</summary>
        Spotted,
        /// <summary>You (or a copy) got swallowed.</summary>
        Swallowed,
        /// <summary>You shot off in a spike ram.</summary>
        Ram,
        /// <summary>Your ram hit an immune cell.</summary>
        Hit,
        /// <summary>An immune cell popped.</summary>
        Pop,
        /// <summary>You dashed.</summary>
        Dash,
        /// <summary>An immune cell is about to attack (the yellow warning).</summary>
        Warn,
        /// <summary>A perfect dodge: time slows.</summary>
        Perfect,
    }

    public static class PlaceholderSfx
    {
        private const int Rate = 44100;
        private static AudioSource source;
        private static readonly Dictionary<Sfx, AudioClip> Clips = new();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            source = null;
            Clips.Clear();
        }

        public static void Play(Sfx sfx, float volume = 0.6f)
        {
            if (volume <= 0.001f) return;
            if (source == null)
            {
                var go = new GameObject("Placeholder Sfx") { hideFlags = HideFlags.HideAndDontSave };
                Object.DontDestroyOnLoad(go);
                source = go.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
            }
            source.PlayOneShot(Get(sfx), volume);
        }

        /// <summary>Plays quieter the further <paramref name="position"/> is from the camera, gone at <paramref name="range"/> metres.</summary>
        public static void PlayNear(Sfx sfx, Vector3 position, float volume = 0.6f, float range = 40f)
        {
            Camera cam = Camera.main;
            float d = cam != null ? Vector3.Distance(cam.transform.position, position) : 0f;
            Play(sfx, volume * Mathf.Clamp01(1f - d / range));
        }

        private static AudioClip Get(Sfx sfx)
        {
            if (Clips.TryGetValue(sfx, out AudioClip clip)) return clip;
            clip = sfx switch
            {
                Sfx.Fit => Make("Fit", 0.05f, (t, n) => Sine(t, 1500f) * Decay(t, 0.012f) * 0.5f),
                Sfx.Enter => Make("Enter", 0.4f, (t, n) => (Sweep(t, 420f, 150f, 0.4f) + 0.35f * Sweep(t, 840f, 300f, 0.4f)) * Decay(t, 0.12f) * Attack(t)),
                Sfx.Reject => Make("Reject", 0.32f, (t, n) => Mathf.Clamp(Sine(t, 120f) * 3f, -1f, 1f) * (0.6f + 0.4f * Sine(t, 18f)) * Decay(t, 0.12f) * 0.45f),
                Sfx.Alarm => Make("Alarm", 0.3f, (t, n) => Sine(t, t < 0.13f ? 880f : 660f) * Decay(t < 0.13f ? t : t - 0.13f, 0.05f) * 0.4f),
                Sfx.Scanned => Make("Scanned", 0.3f, (t, n) => Sweep(t, 620f, 990f, 0.3f) * Decay(t, 0.1f) * Attack(t) * 0.5f),
                Sfx.Burst => Make("Burst", 0.45f, (t, n) => (0.7f * Noise(n) * Decay(t, 0.06f) + Sweep(t, 160f, 50f, 0.45f) * Decay(t, 0.15f)) * Attack(t) * 0.7f),
                Sfx.Send => Make("Send", 0.12f, (t, n) => Sweep(t, 500f, 900f, 0.12f) * Decay(t, 0.04f) * 0.35f),
                Sfx.Notice => Make("Notice", 0.22f, (t, n) => Sweep(t, 330f, 440f, 0.22f) * Decay(t, 0.08f) * Attack(t) * 0.4f),
                Sfx.Spotted => Make("Spotted", 0.35f, (t, n) => (Sine(t, 220f) + 0.6f * Sine(t, 233f)) * Decay(t, 0.12f) * Attack(t) * 0.45f),
                Sfx.Swallowed => Make("Swallowed", 0.5f, (t, n) => (Sweep(t, 260f, 70f, 0.5f) + 0.25f * Noise(n) * Decay(t, 0.05f)) * Decay(t, 0.18f) * Attack(t) * 0.6f),
                Sfx.Ram => Make("Ram", 0.16f, (t, n) => (Sweep(t, 300f, 620f, 0.16f) * 0.6f + 0.3f * Noise(n)) * Decay(t, 0.05f) * Attack(t) * 0.4f),
                Sfx.Hit => Make("Hit", 0.2f, (t, n) => (Mathf.Clamp(Sine(t, 150f) * 2.5f, -1f, 1f) * Decay(t, 0.05f) + 0.4f * Noise(n) * Decay(t, 0.015f)) * Attack(t) * 0.55f),
                Sfx.Pop => Make("Pop", 0.3f, (t, n) => (Sweep(t, 900f, 220f, 0.3f) * Decay(t, 0.07f) + 0.5f * Noise(n) * Decay(t, 0.02f)) * Attack(t) * 0.55f),
                Sfx.Dash => Make("Dash", 0.2f, (t, n) => Noise(n) * Decay(t, 0.06f) * Mathf.Clamp01(t / 0.03f) * 0.3f),
                Sfx.Warn => Make("Warn", 0.5f, (t, n) => Sweep(t, 300f, 700f, 0.5f) * (0.6f + 0.4f * Sine(t, 24f)) * Mathf.Clamp01(t / 0.3f) * Decay(t, 0.4f) * 0.4f),
                Sfx.Perfect => Make("Perfect", 0.6f, (t, n) => (Sine(t, 1320f) + 0.5f * Sine(t, 1980f)) * Decay(t, 0.2f) * Attack(t) * 0.3f),
                _ => Make("Silence", 0.01f, (t, n) => 0f),
            };
            Clips[sfx] = clip;
            return clip;
        }

        private static AudioClip Make(string name, float length, System.Func<float, int, float> sample)
        {
            int n = Mathf.CeilToInt(Rate * length);
            var data = new float[n];
            for (int i = 0; i < n; i++) data[i] = sample(i / (float)Rate, i);
            AudioClip clip = AudioClip.Create(name, n, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Repeatable white noise from the sample index.</summary>
        private static float Noise(int i)
        {
            float x = Mathf.Sin(i * 12.9898f) * 43758.5453f;
            return (x - Mathf.Floor(x)) * 2f - 1f;
        }

        private static float Sine(float t, float hz) => Mathf.Sin(2f * Mathf.PI * hz * t);
        private static float Decay(float t, float tau) => Mathf.Exp(-t / tau);
        private static float Attack(float t) => Mathf.Clamp01(t / 0.008f);

        /// <summary>A sine gliding from one pitch to another (phase integrated, so it doesn't click).</summary>
        private static float Sweep(float t, float from, float to, float length)
        {
            float k = (to - from) / length;
            return Mathf.Sin(2f * Mathf.PI * (from * t + 0.5f * k * t * t));
        }
    }
}
