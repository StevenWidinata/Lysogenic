using System.Collections.Generic;
using System.Text;
using Lysogenic.Body;
using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.Audio
{
    /// <summary>
    /// The person you're inside (Phase 21.5). You never hear their words, only the shape of their speech through their
    /// own flesh: each subtitle line is spoken as muffled syllables that follow its vowels and rhythm, rising for a
    /// question. And their day goes on around you: the phone buzzes and they answer it, they make a coffee (and their
    /// heart, and the music, speed up for a while), the telly comes on next door, a door shuts, they yawn. Each of those
    /// shows as a subtitle in square brackets, so it can be followed without sound. A body stage arriving gets a line.
    /// Made at startup and kept across scenes; needs nothing in any scene.
    /// </summary>
    public sealed class HostSounds : MonoBehaviour
    {
        public enum Happening { Phone, Coffee, Telly, Door, Yawn }

        private const float CoffeeHeart = 1.25f, CoffeeSeconds = 45f;

        private AudioSource voice, room;
        private AudioClip[] syllables;
        private readonly Dictionary<string, AudioClip> roomClips = new();
        private readonly Queue<HostSpeech.Syllable> speaking = new();
        private float nextSyllableAt, nextHappeningAt = -1f, coffeeUntil = -1f;
        private int happeningIndex;
        private bool wasPlaying;
        private BodyClock hookedClock;
        private readonly List<(float at, System.Action act)> pending = new();

        public static HostSounds Current { get; private set; }
        /// <summary>Syllables spoken so far (tests count these).</summary>
        public int Spoken { get; private set; }
        public Happening? Last { get; private set; }
        public bool Caffeinated => coffeeUntil > Time.time;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Make()
        {
            var go = new GameObject("Host Sounds") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<HostSounds>();
        }

        private void Awake()
        {
            Current = this;
            voice = gameObject.AddComponent<AudioSource>();
            room = gameObject.AddComponent<AudioSource>();
            foreach (AudioSource s in new[] { voice, room })
            {
                s.playOnAwake = false;
                s.spatialBlend = 0f;
            }
            var syl = new List<AudioClip>();
            foreach (AudioClip c in Resources.LoadAll<AudioClip>("Audio/Host"))
            {
                if (c.loadState == AudioDataLoadState.Unloaded) c.LoadAudioData();
                if (c.name.StartsWith("host_syl")) syl.Add(c);
                else roomClips[c.name] = c;
            }
            syl.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
            syllables = syl.ToArray();
        }

        private void OnEnable() => HostVoice.Said += OnSaid;

        private void OnDisable()
        {
            HostVoice.Said -= OnSaid;
            if (hookedClock != null) hookedClock.StageChanged -= OnStage;
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        private void OnSaid(string line, float seconds)
        {
            speaking.Clear();
            foreach (HostSpeech.Syllable s in HostSpeech.Plan(line, seconds)) speaking.Enqueue(s);
            nextSyllableAt = Time.time;
        }

        private void Update()
        {
            GameSession session = GameSession.Current;
            bool playing = session != null && session.State == GameSession.Mode.Playing;
            float hostVolume = AudioMix.Voice * (Time.timeScale <= 0.01f ? 0.4f : 1f);

            // Speaking: one syllable at a time, on its own clock.
            while (speaking.Count > 0 && Time.time >= nextSyllableAt)
            {
                HostSpeech.Syllable s = speaking.Dequeue();
                if (syllables.Length > 0 && hostVolume > 0.002f)
                {
                    voice.pitch = s.Pitch;
                    voice.PlayOneShot(syllables[s.Vowel % syllables.Length], 0.7f * hostVolume);
                }
                Spoken++;
                nextSyllableAt = Time.time + (speaking.Count > 0 ? speaking.Peek().After : 0f);
            }

            for (int i = pending.Count - 1; i >= 0; i--)
            {
                if (Time.time < pending[i].at) continue;
                System.Action act = pending[i].act;
                pending.RemoveAt(i);
                act();
            }

            HookClock();
            if (coffeeUntil > 0f && Time.time >= coffeeUntil)
            {
                coffeeUntil = -1f;
                BodyRhythm.Current?.ClearModifier(this);
            }
            if (!playing)
            {
                // Back to the title or between games: nothing left over carries into the next one.
                if (wasPlaying) Forget();
                // Going from organ to organ they remember what they've said; a new game starts from the title.
                if (session == null || session.State == GameSession.Mode.Title) said.Clear();
                wasPlaying = false;
                nextHappeningAt = -1f;
                return;
            }
            wasPlaying = true;
            if (nextHappeningAt < 0f) nextHappeningAt = Time.time + Random.Range(40f, 70f);
            // The host keeps quiet in the cough and while a boss is after you, and never talks over themselves.
            WatchTheDay();
            bool busy = HostVoice.Speaking || (SneezeRun.Current != null && SneezeRun.Current.IsBusy) || (LungsCough.Current != null && LungsCough.Current.State is LungsCough.Phase.Warning or LungsCough.Phase.Coughing)
                || (Boss.Current != null && !Boss.Current.IsBeaten && Boss.Current.PlayerInArena);
            if (Time.time >= nextHappeningAt)
            {
                if (busy) nextHappeningAt = Time.time + 10f;
                else
                {
                    Next();
                    nextHappeningAt = Time.time + Random.Range(75f, 140f);
                }
            }
        }

        private static readonly string[] Organs = { BodyAtlas.Lungs, BodyAtlas.Heart, BodyAtlas.Stomach, BodyAtlas.Intestines, BodyAtlas.Liver, BodyAtlas.Kidneys, BodyAtlas.Brain };
        private readonly HashSet<string> said = new();
        private readonly List<string> taken = new();
        private bool talkNext;

        /// <summary>
        /// The next bit of their day (31.2): something they say and something that happens, turn and turn about, each suiting the
        /// hour. Asleep they only mumble.
        /// </summary>
        public void Next()
        {
            BodyClock clock = BodyClock.Current;
            DayPart part = clock != null ? clock.Part : DayPart.Morning;
            talkNext = !talkNext;
            if (!talkNext && part != DayPart.Night)
            {
                for (int i = 0; i < HostSpeech.Order.Length; i++)
                {
                    Happening what = HostSpeech.Order[happeningIndex++ % HostSpeech.Order.Length];
                    if (!HostLines.Suits(what, part)) continue;
                    Happen(what);
                    return;
                }
            }
            string line = HostLines.Next(part, clock != null ? clock.Stage : BodyStage.Innate, Taken(), said);
            if (line != null) HostVoice.Say(line, HostLines.Seconds(line));
        }

        private List<string> Taken()
        {
            taken.Clear();
            GameSession session = GameSession.Current;
            if (session != null) foreach (string organ in Organs) if (session.IsOrganFinished(organ)) taken.Add(organ);
            return taken;
        }

        /// <summary>Drop anything still to be said or done, and the coffee's effect.</summary>
        public void Forget()
        {
            speaking.Clear();
            pending.Clear();
            if (coffeeUntil > 0f) BodyRhythm.Current?.ClearModifier(this);
            coffeeUntil = -1f;
        }

        /// <summary>Make one of the host's everyday things happen now (the schedule calls this; tests and the dev keys can too).</summary>
        public void Happen(Happening what)
        {
            Last = what;
            switch (what)
            {
                case Happening.Phone:
                    Room("phone_buzz", 0.7f);
                    HostVoice.Say("[a phone buzzing]", 1.3f);
                    Later(1.6f, () =>
                    {
                        string call = HostLines.Call(Taken().Count);
                        HostVoice.Say(call, HostLines.Seconds(call));
                    });
                    break;
                case Happening.Coffee:
                    Room("footsteps", 0.5f);
                    HostVoice.Say("[footsteps, then the coffee machine]", 3f);
                    Later(3f, () => Room("coffee_machine", 0.6f));
                    Later(6.6f, () =>
                    {
                        Room("sip", 0.7f);
                        HostVoice.Say("Mmm. That's the stuff.", 2.5f);
                        // Coffee: their heart (and so the music, and anything that pulses with it) quickens for a while.
                        coffeeUntil = Time.time + CoffeeSeconds;
                        BodyRhythm.Current?.SetModifier(this, CoffeeHeart, 1f);
                    });
                    break;
                case Happening.Telly:
                    Room("tv", 0.5f);
                    HostVoice.Say("[the telly, in the next room]", 3f);
                    break;
                case Happening.Door:
                    Room("footsteps", 0.45f);
                    Later(2.6f, () => Room("door", 0.7f));
                    HostVoice.Say("[footsteps, a door shuts]", 3f);
                    break;
                case Happening.Yawn:
                    Room("yawn", 0.6f);
                    HostVoice.Say("(yawning) I could really do with a nap.", 3f);
                    break;
            }
        }

        private void Later(float seconds, System.Action act) => pending.Add((Time.time + seconds, act));

        private void Room(string clip, float loudness)
        {
            float v = loudness * AudioMix.Voice;
            if (v > 0.002f && roomClips.TryGetValue(clip, out AudioClip c)) room.PlayOneShot(c, v);
        }

        private void HookClock()
        {
            BodyClock clock = BodyClock.Current;
            if (clock == hookedClock) return;
            if (hookedClock != null) hookedClock.StageChanged -= OnStage;
            hookedClock = clock;
            if (clock != null) clock.StageChanged += OnStage;
        }

        private BodyClock watched;
        private bool asleep;

        /// <summary>Bedtime and waking up (31.1). Nothing is said on arriving in a zone, only when it happens while you're there.</summary>
        private void WatchTheDay()
        {
            BodyClock clock = BodyClock.Current;
            bool now = clock != null && clock.Part == DayPart.Night;
            if (clock != watched)
            {
                watched = clock;
                asleep = now;
                return;
            }
            if (now == asleep) return;
            asleep = now;
            if (now)
            {
                Room("yawn", 0.6f);
                HostVoice.Say("(yawning) Right. Bed.", 3f);
            }
            else
            {
                Room("phone_buzz", 0.6f);
                HostVoice.Say("[an alarm]", 1.5f);
                Later(2f, () => HostVoice.Say("Five more minutes.", 2.5f));
            }
        }

        private void OnStage(BodyStage stage)
        {
            string line = stage switch
            {
                BodyStage.Fever => "Is it warm in here? I think I'm running a temperature.",
                BodyStage.Antibodies => "Huh. I feel a little better today.",
                BodyStage.TCells => "Ugh, still not right. Maybe I should see someone.",
                _ => null,
            };
            if (line != null) Later(2f, () => HostVoice.Say(line, 4f));
        }
    }

    /// <summary>How a subtitle line is spoken as syllables (Phase 21.5), kept apart so it can be tested.</summary>
    public static class HostSpeech
    {
        /// <summary>The everyday things in the order they come round.</summary>
        public static readonly HostSounds.Happening[] Order =
        {
            HostSounds.Happening.Phone, HostSounds.Happening.Telly, HostSounds.Happening.Coffee,
            HostSounds.Happening.Door, HostSounds.Happening.Yawn,
        };

        public readonly struct Syllable
        {
            /// <summary>Seconds after the one before.</summary>
            public readonly float After;
            /// <summary>Which vowel's sample (follows the vowel in the word).</summary>
            public readonly int Vowel;
            public readonly float Pitch;
            public Syllable(float after, int vowel, float pitch) { After = after; Vowel = vowel; Pitch = pitch; }
        }

        public const float Beat = 0.16f;

        /// <summary>
        /// The syllables of <paramref name="line"/>, fitted into <paramref name="seconds"/>. What's in brackets or
        /// parentheses is a sound or a stage direction, not speech, and isn't spoken. Each sentence starts a little high
        /// and drifts down; a question rises at its end.
        /// </summary>
        public static List<Syllable> Plan(string line, float seconds)
        {
            var result = new List<Syllable>();
            if (string.IsNullOrEmpty(line)) return result;
            string spoken = Strip(line);
            // First pass: syllables per sentence, with the pause that comes before each.
            var raw = new List<(float gap, int vowel, int sentence)>();
            var ends = new List<char>();
            int sentence = 0;
            float gap = 0f;
            foreach (string word in spoken.Split(' '))
            {
                if (word.Length == 0) continue;
                string w = word.ToLowerInvariant();
                bool inVowels = false;
                foreach (char ch in w)
                {
                    int v = "aeiouy".IndexOf(ch);
                    if (v >= 0 && !inVowels)
                    {
                        raw.Add((gap, VowelIndex(ch), sentence));
                        gap = 0f;
                    }
                    inVowels = v >= 0;
                }
                if (!HasVowel(w)) { raw.Add((gap, 0, sentence)); gap = 0f; }
                char last = w[w.Length - 1];
                if (w.EndsWith("...")) gap += 0.45f;
                else if (last is '.' or '!' or '?')
                {
                    gap += 0.35f;
                    while (ends.Count <= sentence) ends.Add('.');
                    ends[sentence] = last;
                    sentence++;
                }
                else if (last is ',' or ';' or ':') gap += 0.2f;
            }
            while (ends.Count <= sentence) ends.Add('.');
            if (raw.Count == 0) return result;

            // Fit it into the time the subtitle shows (a little faster if need be, never slower than speech).
            float natural = 0f;
            foreach (var r in raw) natural += Beat + r.gap;
            float k = Mathf.Min(1f, seconds * 0.9f / Mathf.Max(0.01f, natural));
            for (int i = 0; i < raw.Count; i++)
            {
                int s = raw[i].sentence;
                int first = i, lastOf = i;
                while (first > 0 && raw[first - 1].sentence == s) first--;
                while (lastOf < raw.Count - 1 && raw[lastOf + 1].sentence == s) lastOf++;
                float along = lastOf > first ? (i - first) / (float)(lastOf - first) : 0f;
                float pitch = Mathf.Lerp(1.06f, 0.92f, along);
                if (ends[s] == '?' && i >= lastOf - 1) pitch = 1.18f + (i == lastOf ? 0.08f : 0f);
                if (ends[s] == '!' && i == first) pitch = 1.15f;
                // A little wobble so it isn't a drone.
                pitch *= 1f + 0.03f * Mathf.Sin(i * 2.3f);
                float after = i == 0 ? 0f : (Beat + raw[i].gap) * k;
                result.Add(new Syllable(after, raw[i].vowel, pitch));
            }
            return result;
        }

        /// <summary>The line without anything in brackets or parentheses.</summary>
        public static string Strip(string line)
        {
            var b = new StringBuilder(line.Length);
            int depth = 0;
            foreach (char c in line)
            {
                if (c is '(' or '[') { depth++; continue; }
                if (c is ')' or ']') { depth = Mathf.Max(0, depth - 1); continue; }
                if (depth == 0) b.Append(c);
            }
            return b.ToString().Trim();
        }

        private static bool HasVowel(string w)
        {
            foreach (char c in w) if ("aeiouy".IndexOf(c) >= 0) return true;
            return false;
        }

        private static int VowelIndex(char c) => c switch { 'a' => 0, 'e' => 1, 'i' => 2, 'o' => 3, 'u' => 4, _ => 5 };
    }
}
