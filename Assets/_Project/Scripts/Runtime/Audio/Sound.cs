using System.Collections.Generic;
using System.Text;
using UnityEngine;

namespace Lysogenic.Audio
{
    /// <summary>
    /// Every one-shot sound in the game. Each is a WAV in Resources/Audio/Sfx named after it in snake_case
    /// (<c>WeakHit</c> is <c>weak_hit.wav</c>, or <c>weak_hit_1.wav</c>, <c>_2</c>... for variants), made by
    /// docs/audio/make_sounds.py.
    /// </summary>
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
        /// <summary>Your ram hit a weak spot.</summary>
        WeakHit,
        /// <summary>You were hit.</summary>
        Hurt,
        /// <summary>The slime shield took a hit for you.</summary>
        Shield,
        /// <summary>You burst out of a macrophage.</summary>
        BreakFree,
        /// <summary>A shove from inside a macrophage.</summary>
        Struggle,
        /// <summary>An exp gem picked up (a run of them plays a tune).</summary>
        Gem,
        /// <summary>A level gained.</summary>
        LevelUp,
        /// <summary>A food chest opened.</summary>
        Chest,
        /// <summary>Eating from a food chest.</summary>
        Absorb,
        /// <summary>A resting cell took you in (the game saved).</summary>
        Checkpoint,
        /// <summary>A mutation grew.</summary>
        Mutation,
        /// <summary>An organ is yours.</summary>
        OrganTaken,
        /// <summary>The dust keeper comes down on the wall.</summary>
        Slam,
        /// <summary>The dust keeper's big breath in.</summary>
        BigBreath,
        /// <summary>One of the host's coughs.</summary>
        CoughBlast,
        /// <summary>The host's chest tightening before the cough.</summary>
        Wheeze,
        /// <summary>A macrophage's "hm?" (low and wet).</summary>
        MacrophageNotice,
        /// <summary>A neutrophil's "hm?" (a quick chitter).</summary>
        NeutrophilNotice,
        /// <summary>A T cell's "hm?" (its hum bending up).</summary>
        TCellNotice,
        UiMove,
        UiConfirm,
        UiBack,
        /// <summary>A sheet of the field kit slides in (pause, notebook, mutations, the map).</summary>
        UiOpen,
        UiClose,
        /// <summary>Can't do that (not enough genetic material).</summary>
        UiDenied,
        /// <summary>The stomach, before its acid comes up.</summary>
        StomachGrowl,
        /// <summary>You shrank (29.6).</summary>
        Shrink,
        /// <summary>You swelled up.</summary>
        Swell,
        /// <summary>You slipped through a filter's slits.</summary>
        Slip,
        /// <summary>A filter's flaps folded back for you.</summary>
        Flaps,
        /// <summary>A nerve cell fired, or you copied it (30.6).</summary>
        Spike,
        /// <summary>You kept a signal's spark.</summary>
        Spark,
        /// <summary>A microglia snipped some of it off.</summary>
        Snip,
        /// <summary>A seam in the barrier snapped.</summary>
        Seam,
    }

    /// <summary>
    /// Plays the one-shots: a small pool of voices, each with its own pan, so sounds from the left come from the left.
    /// No 3D audio and no mixer effects, which the browser build can't do; distance and side are worked out here.
    /// </summary>
    public static class Sound
    {
        private const int Voices = 16;
        private const string Folder = "Audio/Sfx";

        private static AudioSource[] pool;
        private static float[] startedAt;
        private static readonly Dictionary<Sfx, AudioClip[]> Clips = new();
        private static readonly Dictionary<Sfx, float> LastPlayed = new();
        private static bool loaded;
        private static int gemStep;
        private static float lastGemAt = -10f;

        /// <summary>The last sound asked for (tests listen to this).</summary>
        public static Sfx Last { get; private set; }
        public static int Played { get; private set; }
        /// <summary>What the last sound that got a voice played: its file, side (-1 left, 1 right) and loudness.</summary>
        public static AudioClip LastClip { get; private set; }
        public static float LastPan { get; private set; }
        public static float LastVolume { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            pool = null;
            startedAt = null;
            Clips.Clear();
            LastPlayed.Clear();
            loaded = false;
            gemStep = 0;
            lastGemAt = -10f;
            Played = 0;
            LastClip = null;
        }

        /// <summary>Load every clip now (Boot does, so the first sound of a fight doesn't wait on it).</summary>
        public static void Preload()
        {
            if (loaded) return;
            loaded = true;
            var byName = new Dictionary<string, List<AudioClip>>();
            foreach (AudioClip c in Resources.LoadAll<AudioClip>(Folder))
            {
                string n = c.name;
                int cut = n.LastIndexOf('_');
                if (cut > 0 && int.TryParse(n.Substring(cut + 1), out _)) n = n.Substring(0, cut);
                if (!byName.TryGetValue(n, out List<AudioClip> list)) byName[n] = list = new List<AudioClip>();
                list.Add(c);
                // The files are set not to load their sound until asked: ask now, not on the first hit.
                if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
            }
            foreach (Sfx s in System.Enum.GetValues(typeof(Sfx)))
            {
                if (!byName.TryGetValue(FileName(s), out List<AudioClip> list)) continue;
                list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
                Clips[s] = list.ToArray();
            }
        }

        /// <summary><c>WeakHit</c> to <c>weak_hit</c>.</summary>
        public static string FileName(Sfx s)
        {
            string n = s.ToString();
            var b = new StringBuilder(n.Length + 4);
            for (int i = 0; i < n.Length; i++)
            {
                if (i > 0 && char.IsUpper(n[i])) b.Append('_');
                b.Append(char.ToLowerInvariant(n[i]));
            }
            return b.ToString();
        }

        /// <summary>How many files a sound has (0: missing).</summary>
        public static int Variants(Sfx s)
        {
            Preload();
            return Clips.TryGetValue(s, out AudioClip[] c) ? c.Length : 0;
        }

        public static void Play(Sfx sfx, float volume = 0.6f) => PlayPanned(sfx, volume, 0f);

        /// <summary>Quieter the further <paramref name="position"/> is from the camera (gone at <paramref name="range"/> m), and from its side.</summary>
        public static void PlayNear(Sfx sfx, Vector3 position, float volume = 0.6f, float range = 40f)
        {
            Camera cam = Camera.main;
            if (cam == null) { Play(sfx, volume); return; }
            Vector3 to = position - cam.transform.position;
            float d = to.magnitude;
            float pan = d > 0.5f ? Vector3.Dot(cam.transform.right, to / d) * 0.75f : 0f;
            PlayPanned(sfx, volume * SoundMath.Falloff(d, range), pan);
        }

        public static void PlayPanned(Sfx sfx, float volume, float pan)
        {
            Last = sfx;
            Played++;
            float v = volume * AudioMix.Effects;
            if (v <= 0.002f) return;
            Preload();
            if (!Clips.TryGetValue(sfx, out AudioClip[] clips) || clips.Length == 0) return;
            // The same sound twice in one moment (a hit landing on three copies at once) is just louder, not doubled.
            float now = Time.unscaledTime;
            if (LastPlayed.TryGetValue(sfx, out float was) && now - was < 0.03f) return;
            LastPlayed[sfx] = now;

            AudioClip clip;
            if (sfx == Sfx.Gem)
            {
                // Gems caught one after another climb the scale.
                gemStep = now - lastGemAt < 1.2f ? gemStep + 1 : 0;
                lastGemAt = now;
                clip = clips[Mathf.Min(gemStep, clips.Length - 1)];
            }
            else clip = clips[Random.Range(0, clips.Length)];

            AudioSource s = Voice();
            s.clip = clip;
            s.volume = Mathf.Clamp01(v);
            s.panStereo = Mathf.Clamp(pan, -1f, 1f);
            s.pitch = SoundMath.Pitch(sfx, Random.value);
            s.Play();
            LastClip = clip;
            LastPan = s.panStereo;
            LastVolume = s.volume;
        }

        /// <summary>A free voice, else the one that started longest ago.</summary>
        private static AudioSource Voice()
        {
            if (pool == null || pool[0] == null)
            {
                var go = new GameObject("Sound Voices") { hideFlags = HideFlags.HideAndDontSave };
                Object.DontDestroyOnLoad(go);
                pool = new AudioSource[Voices];
                startedAt = new float[Voices];
                for (int i = 0; i < Voices; i++)
                {
                    pool[i] = go.AddComponent<AudioSource>();
                    pool[i].playOnAwake = false;
                    pool[i].spatialBlend = 0f;
                }
            }
            int pick = 0;
            for (int i = 0; i < Voices; i++)
            {
                if (!pool[i].isPlaying) { pick = i; break; }
                if (startedAt[i] < startedAt[pick]) pick = i;
            }
            startedAt[pick] = Time.unscaledTime;
            return pool[pick];
        }
    }

    /// <summary>The numbers behind how sounds play, kept apart so they can be tested.</summary>
    public static class SoundMath
    {
        /// <summary>Loudness at <paramref name="distance"/>: full up close, easing to nothing at <paramref name="range"/>.</summary>
        public static float Falloff(float distance, float range)
        {
            if (range <= 0f) return 0f;
            float k = Mathf.Clamp01(1f - distance / range);
            return k * k * (3f - 2f * k);
        }

        /// <summary>
        /// A little pitch wander for sounds that repeat a lot (hits, pops), so they don't machine-gun; none for the
        /// tuned ones (gems, chimes, the UI), which would go out of tune. <paramref name="roll"/> is 0..1.
        /// </summary>
        public static float Pitch(Sfx sfx, float roll)
        {
            float spread = sfx switch
            {
                Sfx.Hit or Sfx.Pop or Sfx.Struggle or Sfx.Burst or Sfx.Ram or Sfx.Dash or Sfx.Hurt or Sfx.Shield
                    or Sfx.Send or Sfx.Absorb or Sfx.Swallowed or Sfx.CoughBlast or Sfx.Notice => 0.06f,
                _ => 0f,
            };
            return 1f + (roll * 2f - 1f) * spread;
        }
    }
}
