using Lysogenic.Audio;
using Lysogenic.Game;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>
    /// The body, heard from inside it (Phase 21.2). Lives on the body's rhythm, in the Game scene:
    /// <list type="bullet">
    /// <item>the heartbeat: a lub on every beat and a dub after it, timed from the heart rate, so a racing heart sounds
    /// tighter; in the bloodstream it's louder and each beat shoves the blood along with a surge;</item>
    /// <item>each zone's room tone (a deep rumble in the vessels and the heart, a hollow hush in the lungs, wet gurgles in
    /// the stomach);</item>
    /// <item>in the stomach, the acid's fizz, louder the nearer its surface is (26.6);</item>
    /// <item>in the intestines, small bubbles, and the squeeze creaking past while it has hold of you (27.7);</item>
    /// <item>in the liver, slow blood and far-off work, fizzing while it breaks you down, and beads clacking while there's
    /// medicine in it (28.6);</item>
    /// <item>in the kidneys, water trickling through thin pipes, and the flood behind you, louder the closer it is (29.6);</item>
    /// <item>in the brain, a slow hum with nerve cells crackling far off, and every signal that goes by (30.6);</item>
    /// <item>in the lungs, air pouring in and back out with the breathing (and roaring in the cough);</item>
    /// <item>wind past you when you go fast, and wet steps on the wall while you crawl.</item>
    /// </list>
    /// The sounds are files from docs/audio/make_sounds.py; the loops' loudness is set here every frame, as the browser
    /// has no audio mixer. Everything goes through the "body" volume.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public sealed class HeartbeatSound : MonoBehaviour
    {
        public enum Place { None, Bloodstream, Lungs, Heart, Stomach, Intestines, Liver, Kidneys, Brain }

        [SerializeField, Range(0f, 1f)] private float volume = 0.55f;

        private AudioSource source, bed, airIn, airOut, rush, fizz, squeeze, detox, medicine, flood, signal;
        private AudioClip[] lubs, dubs, surges, squishes;
        private AudioClip bloodBed, lungsBed, stomachBed, gutBed, liverBed, kidneyBed, brainBed;
        private BodyRhythm rhythm;
        private float dubAt = -1f, surgeAt = -1f, nextStep;
        private SwimController swimmer;
        private CrawlController crawler;

        /// <summary>Where the sounds think you are.</summary>
        public Place Where { get; private set; }
        /// <summary>The loops, for tests and the dev overlay.</summary>
        public AudioSource Bed => bed;
        public AudioSource Fizz => fizz;
        public AudioSource Squeeze => squeeze;
        public AudioSource Detoxing => detox;
        public AudioSource Medicine => medicine;
        public AudioSource Flood => flood;
        public AudioSource Signal => signal;
        public AudioSource AirIn => airIn;
        public AudioSource AirOut => airOut;
        public AudioSource Rush => rush;
        public int Beats { get; private set; }
        public int Steps { get; private set; }

        private void Awake()
        {
            source = GetComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            lubs = Load("heart_lub");
            dubs = Load("heart_dub");
            surges = Load("blood_surge");
            squishes = Load("squish");
            bloodBed = Resources.Load<AudioClip>("Audio/Body/blood_bed_loop");
            lungsBed = Resources.Load<AudioClip>("Audio/Body/lungs_bed_loop");
            stomachBed = Resources.Load<AudioClip>("Audio/Body/stomach_bed_loop");
            gutBed = Resources.Load<AudioClip>("Audio/Body/gut_bed_loop");
            liverBed = Resources.Load<AudioClip>("Audio/Body/liver_bed_loop");
            kidneyBed = Resources.Load<AudioClip>("Audio/Body/kidney_bed_loop");
            brainBed = Resources.Load<AudioClip>("Audio/Body/brain_bed_loop");
            bed = Loop("Room Tone", null);
            signal = Loop("Signal", Resources.Load<AudioClip>("Audio/Body/signal_loop"));
            flood = Loop("Flood", Resources.Load<AudioClip>("Audio/Body/flood_loop"));
            detox = Loop("Detox", Resources.Load<AudioClip>("Audio/Body/detox_loop"));
            medicine = Loop("Medicine", Resources.Load<AudioClip>("Audio/Body/medicine_loop"));
            squeeze = Loop("Squeeze", Resources.Load<AudioClip>("Audio/Body/gut_squeeze_loop"));
            fizz = Loop("Acid", Resources.Load<AudioClip>("Audio/Body/acid_fizz_loop"));
            airIn = Loop("Air In", Resources.Load<AudioClip>("Audio/Body/air_in_loop"));
            airOut = Loop("Air Out", Resources.Load<AudioClip>("Audio/Body/air_out_loop"));
            rush = Loop("Rush", Resources.Load<AudioClip>("Audio/Body/rush_loop"));
        }

        private static AudioClip[] Load(string name)
        {
            var list = new System.Collections.Generic.List<AudioClip>();
            AudioClip one = Resources.Load<AudioClip>("Audio/Body/" + name);
            if (one != null) list.Add(one);
            for (int i = 1; i < 10; i++)
            {
                AudioClip c = Resources.Load<AudioClip>($"Audio/Body/{name}_{i}");
                if (c == null) break;
                list.Add(c);
            }
            return list.ToArray();
        }

        private AudioSource Loop(string name, AudioClip clip)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            var s = go.AddComponent<AudioSource>();
            s.playOnAwake = false;
            s.spatialBlend = 0f;
            s.loop = true;
            s.volume = 0f;
            s.clip = clip;
            // Start each loop somewhere different, so the noise beds don't line up.
            if (clip != null)
            {
                s.Play();
                s.time = Random.value * clip.length * 0.9f;
            }
            return s;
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
            float body = AudioMix.Body;
            if (dubAt >= 0f && Time.time >= dubAt)
            {
                dubAt = -1f;
                Shot(dubs, volume * 0.8f * Loudness(), 1f);
            }
            if (surgeAt >= 0f && Time.time >= surgeAt)
            {
                surgeAt = -1f;
                Shot(surges, volume * 0.6f, 1f);
            }

            Where = Find();
            bool playing = GameSession.Current == null || GameSession.Current.State == GameSession.Mode.Playing;
            float duck = Time.timeScale <= 0.01f ? 0.4f : 1f;
            float k = (playing ? 1f : 0f) * duck * body;
            float dt = Time.unscaledDeltaTime;

            // The room tone swaps when you change zone (at silence, so it doesn't jump).
            AudioClip want = Where == Place.Lungs ? lungsBed : InBlood ? bloodBed : Where == Place.Stomach ? stomachBed : Where == Place.Intestines ? gutBed : Where == Place.Liver ? liverBed : Where == Place.Kidneys ? kidneyBed : Where == Place.Brain ? brainBed : null;
            if (bed.clip != want)
            {
                bed.volume = Mathf.MoveTowards(bed.volume, 0f, dt * 2f);
                if (bed.volume <= 0.001f)
                {
                    bed.clip = want;
                    if (want != null) bed.Play();
                }
            }
            else Ease(bed, (want != null ? 0.35f : 0f) * k, dt, 1f);

            float flow = Where == Place.Lungs && rhythm != null ? rhythm.Sample(RhythmChannel.BreathFlow) : 0f;
            Ease(airIn, BodySoundMath.AirIn(flow) * k, dt, 6f);
            Ease(airOut, BodySoundMath.AirOut(flow) * k, dt, 6f);

            AcidTide acid = Where == Place.Stomach ? AcidTide.Current : null;
            Ease(fizz, (acid != null && swimmer != null ? BodySoundMath.Fizz(swimmer.transform.position.y - acid.Level) : 0f) * k, dt, 2f);

            Ease(detox, (Where == Place.Liver && Detox.Current != null ? 0.5f * Detox.Current.Hold : 0f) * k, dt, 6f);
            Ease(medicine, (Where == Place.Liver && Detox.Rush > 1f ? 0.3f : 0f) * k, dt, 2f);

            KidneyRun chase = Where == Place.Kidneys ? KidneyRun.Current : null;
            Ease(flood, (chase != null && chase.State == KidneyRun.Phase.Running ? BodySoundMath.Flood(chase.Gap) : 0f) * k, dt, 1.5f);

            Ease(signal, (Where == Place.Brain && swimmer != null ? BodySoundMath.Signal(NearestSignal(swimmer.transform.position)) : 0f) * k, dt, 4f);

            bool inGut = Where == Place.Intestines && swimmer != null;
            Ease(squeeze, (inGut ? 0.45f * Peristalsis.PushAt(swimmer.transform.position) : 0f) * k, dt, 3f);

            float speed = swimmer != null && swimmer.isActiveAndEnabled ? swimmer.Velocity.magnitude : 0f;
            Ease(rush, BodySoundMath.Rush(speed) * k, dt, 4f);

            // Wet steps while crawling, quicker the faster you go.
            if (crawler != null && crawler.IsCrawling && playing && Time.timeScale > 0.01f)
            {
                float interval = BodySoundMath.StepInterval(crawler.SurfaceSpeed);
                if (interval > 0f && Time.time >= nextStep)
                {
                    nextStep = Time.time + interval * Random.Range(0.85f, 1.15f);
                    Shot(squishes, 0.22f, Random.Range(0.9f, 1.12f));
                    Steps++;
                }
            }
        }

        private static void Ease(AudioSource s, float to, float dt, float rate)
        {
            if (s == null || s.clip == null) return;
            s.volume = Mathf.MoveTowards(s.volume, Mathf.Clamp01(to), dt * rate);
        }

        /// <summary>In the vessels or the heart itself: the beat is louder and shoves the blood along.</summary>
        private bool InBlood => Where == Place.Bloodstream || Where == Place.Heart;

        private float Loudness() => InBlood ? 1f : 0.7f;

        private Place Find()
        {
            if (swimmer == null)
            {
                GameObject p = GameObject.FindWithTag("Player");
                if (p != null)
                {
                    swimmer = p.GetComponent<SwimController>();
                    crawler = p.GetComponent<CrawlController>();
                }
            }
            string zone = GameSession.Current != null ? GameSession.Current.ZoneName : null;
            if (string.IsNullOrEmpty(zone)) return Place.None;
            if (zone.Contains("Lungs")) return Place.Lungs;
            if (zone.Contains("Brain")) return Place.Brain;
            if (zone.Contains("Bloodstream")) return Place.Bloodstream;
            if (zone.Contains("Kidneys")) return Place.Kidneys;
            if (zone.Contains("Liver")) return Place.Liver;
            if (zone.Contains("Heart")) return Place.Heart;
            if (zone.Contains("Stomach")) return Place.Stomach;
            if (zone.Contains("Intestines")) return Place.Intestines;
            return Place.None;
        }

        /// <summary>Metres to the nearest signal running down a nerve, or far away if none is.</summary>
        private static float NearestSignal(Vector3 from)
        {
            float nearest = float.MaxValue;
            foreach (NerveSignal s in NerveSignal.Signals)
                if (s.State == NerveSignal.Phase.Running) nearest = Mathf.Min(nearest, Vector3.Distance(from, s.transform.position));
            return nearest;
        }

        private void Shot(AudioClip[] clips, float loudness, float pitch)
        {
            if (clips == null || clips.Length == 0) return;
            float v = loudness * AudioMix.Body * (Time.timeScale <= 0.01f ? 0.4f : 1f);
            if (v <= 0.002f) return;
            source.pitch = pitch;
            source.PlayOneShot(clips[Random.Range(0, clips.Length)], v);
        }

        private void TryHook()
        {
            if (rhythm != null || BodyRhythm.Current == null) return;
            rhythm = BodyRhythm.Current;
            rhythm.Beat += OnBeat;
        }

        private void OnBeat()
        {
            Beats++;
            Shot(lubs, volume * Loudness(), 1f);
            float beat = 60f / Mathf.Max(30f, rhythm.HeartRate);
            dubAt = Time.time + rhythm.DubAt * beat;
            if (InBlood) surgeAt = Time.time + RhythmMath.DubAt * beat * 0.5f;
        }
    }

    /// <summary>How loud the body's loops are for what it's doing (Phase 21.2), kept apart so it can be tested.</summary>
    public static class BodySoundMath
    {
        /// <summary>How loud the flood is, <paramref name="gap"/> metres behind you: it's always there in the chase, and close up it's all you hear.</summary>
        public static float Flood(float gap) => Mathf.Lerp(0.75f, 0.14f, Mathf.InverseLerp(2f, 22f, gap));

        /// <summary>How loud a signal is, <paramref name="away"/> metres off: full when you're riding it, nothing from 20 m.</summary>
        public static float Signal(float away)
        {
            float k = 1f - Mathf.Clamp01(away / 20f);
            return 0.5f * k * k;
        }

        /// <summary>Air pouring in: from the breath's flow (-1 out .. 1 in).</summary>
        public static float AirIn(float flow) => 0.5f * Mathf.Clamp01(flow) * Mathf.Clamp01(flow + 0.3f);

        /// <summary>Air going back out: softer.</summary>
        public static float AirOut(float flow) => 0.35f * Mathf.Clamp01(-flow);

        /// <summary>The acid, from how far you are above it, m: nothing from 14 m up, full at its surface and in it.</summary>
        public static float Fizz(float above)
        {
            float k = 1f - Mathf.Clamp01(above / 14f);
            return 0.45f * k * k;
        }

        /// <summary>Wind past you: nothing at a swim, rising past 4 m/s, full by 14.</summary>
        public static float Rush(float speed)
        {
            float k = Mathf.Clamp01((speed - 4f) / 10f);
            return 0.5f * k * k * (3f - 2f * k);
        }

        /// <summary>Seconds between wet steps crawling at <paramref name="speed"/> m/s (0: standing still, no steps).</summary>
        public static float StepInterval(float speed) => speed < 0.3f ? 0f : Mathf.Clamp(0.75f / speed, 0.18f, 0.55f);
    }
}
