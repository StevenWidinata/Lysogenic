using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>
    /// Placeholder heartbeat until the real sound pass (Phase 16): a muffled lub-dub made in code, played on
    /// every beat. The dub is timed from the current heart rate, so a racing heart sounds tighter.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class HeartbeatSound : MonoBehaviour
    {
        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;

        private AudioSource source;
        private AudioClip lub, dub;
        private BodyRhythm rhythm;
        private float dubAt = -1f;

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            lub = Thump("Lub", 58f, 0.16f, 1f);
            dub = Thump("Dub", 74f, 0.12f, 0.7f);
        }

        private void OnEnable() => TryHook();

        private void OnDisable()
        {
            if (rhythm != null) rhythm.Beat -= OnBeat;
            rhythm = null;
        }

        private void Update()
        {
            if (rhythm == null) TryHook();
            if (dubAt >= 0f && Time.time >= dubAt)
            {
                dubAt = -1f;
                source.PlayOneShot(dub, volume);
            }
        }

        private void TryHook()
        {
            if (rhythm != null || BodyRhythm.Current == null) return;
            rhythm = BodyRhythm.Current;
            rhythm.Beat += OnBeat;
        }

        private void OnBeat()
        {
            source.PlayOneShot(lub, volume);
            dubAt = Time.time + RhythmMath.DubAt * 60f / Mathf.Max(30f, rhythm.HeartRate);
        }

        /// <summary>A low sine that drops in pitch and dies away fast, with a little second harmonic so laptop speakers can hear it.</summary>
        private static AudioClip Thump(string name, float hz, float length, float gain)
        {
            const int rate = 44100;
            int n = Mathf.CeilToInt(rate * length);
            var data = new float[n];
            float phase = 0f;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)rate;
                float f = hz * Mathf.Lerp(1.25f, 0.8f, t / length);
                phase += 2f * Mathf.PI * f / rate;
                float attack = Mathf.Clamp01(t / 0.006f);
                float decay = Mathf.Exp(-t / (length * 0.28f));
                data[i] = gain * attack * decay * (0.8f * Mathf.Sin(phase) + 0.25f * Mathf.Sin(2f * phase));
            }
            AudioClip clip = AudioClip.Create(name, n, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
