using System.Collections.Generic;
using Lysogenic.Body;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Audio
{
    /// <summary>
    /// Plays <see cref="MusicScore"/> on the host's heartbeat (Phase 21.3). Each heartbeat is four steps; every frame it
    /// works out when the next step falls from the heart's phase and rate and schedules that step's notes on the audio
    /// clock, so they land in time however the frames fall. When coffee speeds the heart up, the music speeds up; when a
    /// perfect dodge slows time, so does the music; in the pause menu it holds its breath.
    /// Layers fade in and out with what's going on: wary when the zone is uneasy, alarmed when something hunts you, a
    /// fight layer when something's on you; the dust keeper has its own theme while you're in its arena.
    /// Made at startup and kept across scenes; needs nothing in any scene.
    /// </summary>
    public sealed class HeartMusic : MonoBehaviour
    {
        private const int Voices = 24;
        private const float Lookahead = 0.12f;
        private const float Mix = 0.55f;

        private readonly AudioSource[] voices = new AudioSource[Voices];
        private int nextVoice;
        private readonly Dictionary<MusicScore.Instrument, (int midi, AudioClip clip)[]> samples = new();
        private readonly List<MusicScore.Note> notes = new();
        private readonly float[] gain = new float[MusicScore.LayerCount];
        private readonly float[] want = new float[MusicScore.LayerCount];
        private readonly int[] scheduled = new int[MusicScore.LayerCount];
        private float lastPhase;
        private int beat, lastStep = -1;
        private float lastHurtAt = -100f;
        private ImmuneTarget hookedTarget;

        public static HeartMusic Current { get; private set; }
        public MusicScore.Theme Theme { get; private set; }
        public float Gain(MusicScore.Layer layer) => gain[(int)layer];
        /// <summary>Notes scheduled so far, per layer (tests count these: batch mode has no sound device).</summary>
        public int Scheduled(MusicScore.Layer layer) => scheduled[(int)layer];
        public int Step => lastStep;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Make()
        {
            var go = new GameObject("Heart Music") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<HeartMusic>();
        }

        private void Awake()
        {
            Current = this;
            for (int i = 0; i < Voices; i++)
            {
                voices[i] = gameObject.AddComponent<AudioSource>();
                voices[i].playOnAwake = false;
                voices[i].spatialBlend = 0f;
            }
            LoadSamples();
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void LoadSamples()
        {
            var byName = new Dictionary<string, List<(int, AudioClip)>>();
            foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Music"))
            {
                if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
                string n = c.name;
                int cut = n.LastIndexOf('_');
                int midi = 0;
                if (cut > 0 && int.TryParse(n.Substring(cut + 1), out midi)) n = n.Substring(0, cut);
                if (!byName.TryGetValue(n, out var list)) byName[n] = list = new List<(int, AudioClip)>();
                list.Add((midi, c));
            }
            foreach (MusicScore.Instrument i in System.Enum.GetValues(typeof(MusicScore.Instrument)))
            {
                if (!byName.TryGetValue(FileName(i), out var list)) continue;
                list.Sort((a, b) => a.Item1.CompareTo(b.Item1));
                samples[i] = list.ToArray();
            }
        }

        /// <summary><c>TomLow</c> to <c>drum_tom_low</c>, <c>Kalimba</c> to <c>kalimba</c>.</summary>
        public static string FileName(MusicScore.Instrument i)
        {
            var b = new System.Text.StringBuilder(i >= MusicScore.Instrument.Kick ? "drum_" : "");
            string n = i.ToString();
            for (int k = 0; k < n.Length; k++)
            {
                if (k > 0 && char.IsUpper(n[k])) b.Append('_');
                b.Append(char.ToLowerInvariant(n[k]));
            }
            return b.ToString();
        }

        /// <summary>How many sample files an instrument has (0: missing).</summary>
        public int Samples(MusicScore.Instrument i) => samples.TryGetValue(i, out var s) ? s.Length : 0;

        private void Update()
        {
            BodyRhythm rhythm = BodyRhythm.Current;
            GameSession session = GameSession.Current;
            bool playing = rhythm != null && !rhythm.Still && (session == null || session.State == GameSession.Mode.Playing);
            Theme = playing ? PickTheme(session) : MusicScore.Theme.None;
            Listen(Theme != MusicScore.Theme.None);

            float dt = Time.unscaledDeltaTime;
            for (int l = 0; l < gain.Length; l++)
                gain[l] = Mathf.MoveTowards(gain[l], want[l], dt * (want[l] > gain[l] ? 0.6f : 0.3f));
            if (!playing || Time.timeScale <= 0.01f) { lastPhase = rhythm != null ? rhythm.HeartPhase : 0f; return; }

            // Count heartbeats from the phase wrapping round (the beat event may come before or after this frame).
            float phase = rhythm.HeartPhase;
            if (phase < lastPhase - 0.5f) beat++;
            lastPhase = phase;
            int inBeat = Mathf.Min(MusicScore.StepsPerBeat - 1, Mathf.FloorToInt(phase * MusicScore.StepsPerBeat));
            int step = beat * MusicScore.StepsPerBeat + inBeat;
            if (lastStep < 0 || step > lastStep + 1) lastStep = step; // just started, or a long frame: don't play the missed ones
            float beatSeconds = 60f / Mathf.Max(30f, rhythm.HeartRate) / Mathf.Max(0.05f, Time.timeScale);
            float until = ((inBeat + 1f) / MusicScore.StepsPerBeat - phase) * beatSeconds;
            if (until < Lookahead && step + 1 > lastStep)
            {
                lastStep = step + 1;
                Schedule(step + 1, AudioSettings.dspTime + Mathf.Max(0f, until));
            }
        }

        private MusicScore.Theme PickTheme(GameSession session)
        {
            Boss boss = Boss.Current;
            if (boss != null && !boss.IsBeaten && boss.isActiveAndEnabled && boss.PlayerInArena) return MusicScore.Theme.Boss;
            string zone = session != null ? session.ZoneName : null;
            if (string.IsNullOrEmpty(zone)) return MusicScore.Theme.None;
            if (zone.Contains("Heart")) return MusicScore.Theme.Heart;
            if (zone.Contains("Kidneys")) return MusicScore.Theme.Kidneys;
            // The brain borrows the bloodstream's until it gets its own.
            if (zone.Contains("Bloodstream") || zone.Contains("Brain")) return MusicScore.Theme.Bloodstream;
            if (zone.Contains("Lungs")) return MusicScore.Theme.Lungs;
            if (zone.Contains("Stomach")) return MusicScore.Theme.Stomach;
            if (zone.Contains("Intestines")) return MusicScore.Theme.Intestines;
            if (zone.Contains("Liver")) return MusicScore.Theme.Liver;
            return MusicScore.Theme.None;
        }

        /// <summary>Which layers should be up, from the zone's alert and what the immune cells are doing.</summary>
        private void Listen(bool on)
        {
            ImmuneTarget you = ImmuneTarget.Current;
            if (you != hookedTarget)
            {
                if (hookedTarget != null) hookedTarget.Struck -= OnStruck;
                hookedTarget = you;
                if (you != null) you.Struck += OnStruck;
            }
            Vector3 at = you != null ? you.transform.position : Vector3.zero;
            Zone zone = you != null ? Zone.At(at) : null;
            AlertLevel level = zone != null ? zone.AlertLevel : AlertLevel.Calm;
            bool hunted = false, onYou = false;
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (a == null || !a.isActiveAndEnabled || a.IsPopped) continue;
                float d = you != null ? (a.transform.position - at).magnitude : 999f;
                if (a.IsHunting && d < 45f) hunted = true;
                if ((a.IsAfterYou || a.IsHolding) && d < 25f) onYou = true;
            }
            bool fighting = onYou || Time.time - lastHurtAt < 4f;
            MusicLayers.Want(want, on, level, hunted, fighting);
        }

        private void OnStruck() => lastHurtAt = Time.time;

        private void Schedule(int step, double when)
        {
            notes.Clear();
            MusicScore.At(Theme, step, notes);
            float music = AudioMix.Music * Mix;
            foreach (MusicScore.Note n in notes)
            {
                float v = n.Volume * gain[(int)n.Layer] * music;
                if (v < 0.01f) continue;
                if (!samples.TryGetValue(n.Instrument, out var set) || set.Length == 0) continue;
                var (clip, pitch) = Pick(set, n);
                AudioSource s = voices[nextVoice];
                nextVoice = (nextVoice + 1) % Voices;
                s.Stop();
                s.clip = clip;
                s.volume = Mathf.Clamp01(v);
                s.pitch = pitch;
                s.panStereo = n.Pan;
                s.PlayScheduled(when);
                scheduled[(int)n.Layer]++;
            }
        }

        /// <summary>The sample nearest the note, and how far to shift its pitch to reach it.</summary>
        public static (AudioClip clip, float pitch) Pick((int midi, AudioClip clip)[] set, MusicScore.Note n)
        {
            if (n.IsDrum || set.Length == 1) return (set[0].clip, 1f);
            int best = 0;
            for (int i = 1; i < set.Length; i++)
                if (Mathf.Abs(set[i].midi - n.Midi) < Mathf.Abs(set[best].midi - n.Midi)) best = i;
            return (set[best].clip, Mathf.Pow(2f, (n.Midi - set[best].midi) / 12f));
        }
    }

    /// <summary>Which music layers are wanted for the danger you're in (Phase 21.3), kept apart so it can be tested.</summary>
    public static class MusicLayers
    {
        public static void Want(float[] want, bool on, AlertLevel level, bool hunted, bool fighting)
        {
            float k = on ? 1f : 0f;
            want[(int)MusicScore.Layer.Base] = k;
            want[(int)MusicScore.Layer.Wary] = k * (level >= AlertLevel.Wary || hunted || fighting ? 1f : 0f);
            want[(int)MusicScore.Layer.Alarmed] = k * (level >= AlertLevel.Alarmed || hunted || fighting ? 1f : 0f);
            want[(int)MusicScore.Layer.Fight] = k * (fighting ? 1f : 0f);
        }
    }
}
