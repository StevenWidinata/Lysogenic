using System.Collections.Generic;

namespace Lysogenic.Audio
{
    /// <summary>
    /// The game's music as rules, not recordings (Phase 21.3). The beat is the host's heart: each heartbeat is four
    /// steps, four heartbeats a bar, four bars a phrase over the zone's chords. <see cref="At"/> says which notes fall on
    /// a step; <see cref="HeartMusic"/> plays them in time. Melodies are written fresh from a seed for each pair of
    /// phrases and then repeat, so a tune comes back often enough to hum but never loops a recording.
    /// </summary>
    public static class MusicScore
    {
        public enum Theme { None, Lungs, Bloodstream, Boss, Heart, Stomach, Intestines, Liver, Kidneys, Brain }

        /// <summary>What each note belongs to: the layers come and go with the danger you're in.</summary>
        public enum Layer { Base, Wary, Alarmed, Fight }

        public enum Instrument { Kalimba, Marimba, Bass, Pizz, Brass, Kick, Snap, Shaker, Bubble, TomLow, TomHigh, Hat }

        public readonly struct Note
        {
            public readonly Instrument Instrument;
            /// <summary>MIDI note (60 is middle C); drums ignore it.</summary>
            public readonly int Midi;
            public readonly float Volume;
            public readonly Layer Layer;
            /// <summary>-1 left .. 1 right.</summary>
            public readonly float Pan;

            public Note(Instrument instrument, int midi, float volume, Layer layer, float pan = 0f)
            {
                Instrument = instrument;
                Midi = midi;
                Volume = volume;
                Layer = layer;
                Pan = pan;
            }

            public bool IsDrum => Instrument >= Instrument.Kick;
        }

        public const int StepsPerBeat = 4, StepsPerBar = 16, BarsPerPhrase = 4;
        public const int LayerCount = 4;

        /// <summary>A chord: its root (MIDI) and whether it's minor.</summary>
        public readonly struct Chord
        {
            public readonly int Root;
            public readonly bool Minor;
            public Chord(int root, bool minor) { Root = root; Minor = minor; }
            public int Third => Root + (Minor ? 3 : 4);
            public int Fifth => Root + 7;
        }

        // The lungs: C major, curious and airy (C, A minor, F, G). The bloodstream: A minor, onward (Am, F, C, G).
        // The bosses: D minor with a sour turn (Dm, Dm, Bb, A). The heart: A minor again, climbing (Am, C, F, G).
        private static readonly Chord[] LungsChords = { new(48, false), new(45, true), new(41, false), new(43, false) };
        private static readonly Chord[] BloodChords = { new(45, true), new(41, false), new(48, false), new(43, false) };
        private static readonly Chord[] HeartChords = { new(45, true), new(48, false), new(41, false), new(43, false) };
        // The stomach: F major, a full belly rolling from side to side (F, C, G, Am).
        private static readonly Chord[] StomachChords = { new(41, false), new(48, false), new(43, false), new(45, true) };
        // The intestines: C major, on the move all the time (C, F, Am, G).
        private static readonly Chord[] GutChords = { new(48, false), new(41, false), new(45, true), new(43, false) };
        // The liver: A minor on tiptoe, never settling (Am, G, Am, F).
        private static readonly Chord[] LiverChords = { new(45, true), new(43, false), new(45, true), new(41, false) };
        // The kidneys: water running down and climbing back (F, G, Am, Em).
        private static readonly Chord[] KidneyChords = { new(41, false), new(43, false), new(45, true), new(40, true) };
        // The brain: a thought that keeps coming back to where it began (C, Em, F, Em).
        private static readonly Chord[] BrainChords = { new(48, false), new(40, true), new(41, false), new(40, true) };
        private static readonly Chord[] BossChords = { new(38, true), new(38, true), new(34, false), new(33, false) };

        // Pentatonic for the zones (C D E G A), harmonic minor for the boss (D E F G A Bb C#).
        private static readonly int[] Pentatonic = { 0, 2, 4, 7, 9 };
        private static readonly int[] BossScale = { 2, 4, 5, 7, 9, 10, 13 };

        private static readonly string[] Rhythms =
        {
            "x..x..x...x.x...",
            "x...x.x...x..x..",
            "..x.x...x..x.x..",
            "x.....x.x.x.....",
            "x..x....x.x.x.x.",
            "x...x...x..xx...",
        };

        public static Chord ChordFor(Theme theme, int bar)
        {
            Chord[] set = theme == Theme.Bloodstream ? BloodChords : theme == Theme.Boss ? BossChords : theme == Theme.Heart ? HeartChords : theme == Theme.Stomach ? StomachChords : theme == Theme.Intestines ? GutChords : theme == Theme.Liver ? LiverChords : theme == Theme.Kidneys ? KidneyChords : theme == Theme.Brain ? BrainChords : LungsChords;
            return set[Mod(bar, BarsPerPhrase)];
        }

        /// <summary>Does <paramref name="midi"/> belong to the theme's scale?</summary>
        public static bool InScale(Theme theme, int midi)
        {
            int pc = Mod(midi, 12);
            if (theme == Theme.Boss)
            {
                foreach (int d in BossScale) if (Mod(d, 12) == pc) return true;
                return false;
            }
            foreach (int d in Pentatonic) if (d == pc) return true;
            // The chords' own notes (F and B in F and G) are allowed too.
            return pc == 5 || pc == 11;
        }

        /// <summary>The lead's notes for one bar: a MIDI note per step, or -1 for a rest.</summary>
        public static int[] Melody(Theme theme, int bar)
        {
            var notes = new int[StepsPerBar];
            Chord chord = ChordFor(theme, bar);
            // A fresh tune every two phrases (eight bars), the same one each time round.
            var rng = new System.Random((int)theme * 7919 + Mod(bar, BarsPerPhrase * 2) * 104729 + 17);
            string rhythm = Rhythms[rng.Next(Rhythms.Length)];
            int baseOctave = theme == Theme.Lungs ? 72 : theme == Theme.Boss ? 62 : theme == Theme.Heart ? 64 : theme == Theme.Stomach ? 62 : 67;
            int last = Nearest(baseOctave + Mod(chord.Root, 12), baseOctave);
            for (int s = 0; s < StepsPerBar; s++)
            {
                if (rhythm[s] != 'x') { notes[s] = -1; continue; }
                if (s % StepsPerBeat == 0)
                {
                    // On the beat: a note of the chord, the one nearest the last.
                    int[] tones = { chord.Root, chord.Third, chord.Fifth };
                    int pick = tones[rng.Next(3)];
                    last = Nearest(pick, last);
                }
                else
                {
                    // Between beats: a step or two along the scale.
                    int dir = rng.Next(2) == 0 ? -1 : 1, steps = 1 + rng.Next(2);
                    for (int k = 0, m = last; k < 12 && steps > 0; k++)
                    {
                        m += dir;
                        if (InScale(theme, m)) { last = m; steps--; }
                    }
                }
                // Keep it in the instrument's sweet range.
                while (last > baseOctave + 14) last -= 12;
                while (last < baseOctave - 5) last += 12;
                notes[s] = last;
            }
            return notes;
        }

        /// <summary>Every note on global step <paramref name="step"/> (sixteenths since the music began), added to <paramref name="into"/>.</summary>
        public static void At(Theme theme, int step, List<Note> into)
        {
            if (theme == Theme.None) return;
            int bar = step / StepsPerBar, s = Mod(step, StepsPerBar);
            Chord c = ChordFor(theme, bar);
            bool onBeat = s % StepsPerBeat == 0;
            int lead = Melody(theme, bar)[s];

            switch (theme)
            {
                case Theme.Lungs:
                    if (s == 0) into.Add(new Note(Instrument.Bass, c.Root, 0.7f, Layer.Base));
                    if (s == 8) into.Add(new Note(Instrument.Bass, c.Fifth, 0.5f, Layer.Base));
                    if (lead >= 0) into.Add(new Note(Instrument.Kalimba, lead, 0.55f, Layer.Base, 0.15f));
                    // A little bubble on the off-beats, like a breath catching.
                    if (s == 6 || s == 14) into.Add(new Note(Instrument.Bubble, 0, 0.3f, Layer.Base, s == 6 ? -0.4f : 0.4f));
                    // Wary: a shaker and a high sparkle.
                    if (s % 2 == 0) into.Add(new Note(Instrument.Shaker, 0, s % 4 == 2 ? 0.35f : 0.2f, Layer.Wary, 0.3f));
                    if (s == 2 || s == 10) into.Add(new Note(Instrument.Kalimba, c.Fifth + 36, 0.3f, Layer.Wary, -0.3f));
                    break;

                case Theme.Bloodstream:
                    // The blood pumps: bass on every eighth, an octave up on the off-beats.
                    if (s % 2 == 0) into.Add(new Note(Instrument.Bass, onBeat ? c.Root : c.Root + 12, onBeat ? 0.6f : 0.4f, Layer.Base));
                    if (lead >= 0) into.Add(new Note(Instrument.Marimba, lead, 0.5f, Layer.Base, -0.1f));
                    if (s % 2 == 0) into.Add(new Note(Instrument.Shaker, 0, s % 4 == 2 ? 0.3f : 0.15f, Layer.Wary, 0.3f));
                    if (s % 4 == 2) into.Add(new Note(Instrument.Pizz, (s % 8 == 2 ? c.Third : c.Fifth) + 12, 0.35f, Layer.Wary, -0.35f));
                    break;

                case Theme.Heart:
                    // The valves are the beat here (25.6), so the music is built on their two sounds and leaves them room:
                    // a drum with each lub, the bass answering where the dub falls, and the tune only in between.
                    if (onBeat) into.Add(new Note(Instrument.TomLow, 0, 0.4f, Layer.Base));
                    if (onBeat) into.Add(new Note(Instrument.Bass, s < 8 ? c.Root : c.Fifth, 0.6f, Layer.Base));
                    if (s % StepsPerBeat == 2) into.Add(new Note(Instrument.Bass, c.Root + 12, 0.35f, Layer.Base));
                    if (lead >= 0 && !onBeat) into.Add(new Note(Instrument.Marimba, lead, 0.5f, Layer.Base, -0.15f));
                    if (s % 8 == 7) into.Add(new Note(Instrument.Kalimba, c.Fifth + 24, 0.3f, Layer.Base, 0.35f));
                    if (s % 2 == 0) into.Add(new Note(Instrument.Shaker, 0, s % 4 == 2 ? 0.3f : 0.15f, Layer.Wary, 0.3f));
                    if (s % 4 == 3) into.Add(new Note(Instrument.Pizz, (s % 8 == 3 ? c.Third : c.Fifth) + 12, 0.35f, Layer.Wary, -0.35f));
                    break;

                case Theme.Stomach:
                    // A slow oom-pah (26.6): the bass steps, plucked strings answer, and something bubbles in between.
                    if (s % 8 == 0) into.Add(new Note(Instrument.Bass, s == 0 ? c.Root : c.Fifth, 0.7f, Layer.Base));
                    if (s % 8 == 4)
                    {
                        into.Add(new Note(Instrument.Pizz, c.Third + 12, 0.35f, Layer.Base, -0.25f));
                        into.Add(new Note(Instrument.Pizz, c.Fifth + 12, 0.3f, Layer.Base, 0.25f));
                    }
                    if (lead >= 0) into.Add(new Note(Instrument.Marimba, lead, 0.45f, Layer.Base, 0.1f));
                    if (s == 7 || s == 10 || s == 15) into.Add(new Note(Instrument.Bubble, 0, s == 10 ? 0.2f : 0.35f, Layer.Base, s == 7 ? -0.4f : 0.4f));
                    if (s % 2 == 0) into.Add(new Note(Instrument.Shaker, 0, s % 4 == 2 ? 0.3f : 0.15f, Layer.Wary, 0.3f));
                    if (s % 8 == 6) into.Add(new Note(Instrument.Pizz, c.Root + 24, 0.3f, Layer.Wary, -0.35f));
                    break;

                case Theme.Intestines:
                    // A busy little march (27.7): the bass walks on every beat, plucked strings run up the chord behind it
                    // like the squeeze going by, and the kalimba has the tune.
                    if (s % 4 == 0) into.Add(new Note(Instrument.Bass, s == 0 ? c.Root : s == 8 ? c.Fifth : c.Third, s % 8 == 0 ? 0.65f : 0.45f, Layer.Base));
                    if (s % 4 == 2) into.Add(new Note(Instrument.Pizz, (s == 2 ? c.Root : s == 6 ? c.Third : s == 10 ? c.Fifth : c.Third) + 12, 0.35f, Layer.Base, -0.45f + s * 0.06f));
                    if (lead >= 0) into.Add(new Note(Instrument.Kalimba, lead, 0.5f, Layer.Base, 0.1f));
                    if (s == 5 || s == 13) into.Add(new Note(Instrument.Bubble, 0, 0.3f, Layer.Base, s == 5 ? -0.35f : 0.35f));
                    if (s % 2 == 1) into.Add(new Note(Instrument.Shaker, 0, 0.2f, Layer.Wary, 0.3f));
                    if (s % 8 == 7) into.Add(new Note(Instrument.Marimba, c.Fifth + 12, 0.35f, Layer.Wary, -0.35f));
                    break;

                case Theme.Liver:
                    // Sneaking about in disguise (28.6): plucked strings on tiptoe with a hole where the last step should be, a
                    // low answer behind you, and the marimba has the tune.
                    if (s == 0 || s == 4 || s == 8) into.Add(new Note(Instrument.Pizz, s == 0 ? c.Root : s == 4 ? c.Third : c.Fifth, 0.5f, Layer.Base, -0.2f));
                    if (s == 6 || s == 14) into.Add(new Note(Instrument.Bass, s == 6 ? c.Root : c.Fifth - 12, 0.45f, Layer.Base));
                    if (lead >= 0) into.Add(new Note(Instrument.Marimba, lead, 0.45f, Layer.Base, 0.2f));
                    if (s == 11) into.Add(new Note(Instrument.Bubble, 0, 0.25f, Layer.Base, 0.4f));
                    if (s % 4 == 2) into.Add(new Note(Instrument.Shaker, 0, 0.18f, Layer.Wary, -0.3f));
                    if (s == 12 || s == 13) into.Add(new Note(Instrument.Pizz, c.Fifth + 12, 0.32f, Layer.Wary, 0.35f));
                    break;

                case Theme.Brain:
                    // Nerve cells calling to each other (30.6): the marimba fires the relay neurons' own pattern, quick, quick,
                    // long, on one side, a plucked string answers it a moment later on the other, and the kalimba thinks out loud.
                    if (s is 0 or 1 or 2 or 6) into.Add(new Note(Instrument.Marimba, s == 6 ? c.Fifth + 12 : c.Root + 12, s == 0 ? 0.42f : 0.32f, Layer.Base, -0.45f));
                    if (s is 8 or 9 or 10 or 14) into.Add(new Note(Instrument.Pizz, s == 14 ? c.Third + 12 : c.Fifth + 12, s == 8 ? 0.38f : 0.28f, Layer.Base, 0.45f));
                    if (s == 0) into.Add(new Note(Instrument.Bass, c.Root, 0.5f, Layer.Base));
                    if (s == 11) into.Add(new Note(Instrument.Bass, c.Fifth - 12, 0.35f, Layer.Base));
                    if (lead >= 0) into.Add(new Note(Instrument.Kalimba, lead, 0.45f, Layer.Base, 0.1f));
                    if (s % 4 == 2) into.Add(new Note(Instrument.Hat, 0, 0.16f, Layer.Wary, 0.3f));
                    if (s is 4 or 5 or 12 or 13) into.Add(new Note(Instrument.Pizz, c.Root + 12, 0.28f, Layer.Wary, -0.2f));
                    break;

                case Theme.Kidneys:
                    // Trickling water, small and big (29.6): plucked strings run in threes across the bar like drops down a
                    // pipe, the kalimba has the tune up high, and a big low answer comes at the end of it.
                    if (s % 3 == 0) into.Add(new Note(Instrument.Pizz, (s % 9 == 0 ? c.Fifth : s % 9 == 3 ? c.Third : c.Root) + 12, s == 0 ? 0.42f : 0.32f, Layer.Base, -0.35f + s * 0.045f));
                    if (s == 0) into.Add(new Note(Instrument.Bass, c.Root, 0.55f, Layer.Base));
                    if (s == 12 || s == 14) into.Add(new Note(Instrument.Bass, s == 12 ? c.Fifth - 12 : c.Root, 0.45f, Layer.Base));
                    if (lead >= 0) into.Add(new Note(Instrument.Kalimba, lead, 0.48f, Layer.Base, 0.15f));
                    if (s == 5 || s == 11) into.Add(new Note(Instrument.Bubble, 0, s == 5 ? 0.28f : 0.18f, Layer.Base, s == 5 ? 0.4f : -0.4f));
                    if (s % 4 == 2) into.Add(new Note(Instrument.Shaker, 0, 0.2f, Layer.Wary, 0.3f));
                    if (s == 7 || s == 8) into.Add(new Note(Instrument.Marimba, c.Fifth + 12, 0.32f, Layer.Wary, -0.3f));
                    break;

                case Theme.Boss:
                    if (s == 0 || s == 3 || s == 6) into.Add(new Note(Instrument.Brass, c.Root + 12, 0.6f, Layer.Base));
                    if (s == 0 || s == 3 || s == 6) into.Add(new Note(Instrument.Brass, c.Fifth + 12, 0.45f, Layer.Base));
                    if (s % 2 == 0) into.Add(new Note(Instrument.Bass, c.Root, 0.55f, Layer.Base));
                    if (onBeat) into.Add(new Note(Instrument.Kick, 0, 0.75f, Layer.Base));
                    if (s == 12 || s == 14) into.Add(new Note(Instrument.TomLow, 0, 0.5f, Layer.Base, s == 12 ? -0.3f : 0.3f));
                    if (lead >= 0 && Mod(bar, 2) == 1) into.Add(new Note(Instrument.Pizz, lead, 0.4f, Layer.Base));
                    if (s % 2 == 1) into.Add(new Note(Instrument.Pizz, c.Root + 24, 0.25f, Layer.Wary, 0.4f));
                    break;
            }

            // Alarmed, everywhere: the kick lands on the heartbeat, a snap on the backbeat, nervous plucks.
            if (theme != Theme.Boss && onBeat) into.Add(new Note(Instrument.Kick, 0, 0.7f, Layer.Alarmed));
            if (s == 4 || s == 12) into.Add(new Note(Instrument.Snap, 0, 0.6f, Layer.Alarmed));
            if (s % 4 == 3) into.Add(new Note(Instrument.Pizz, c.Root + 13, 0.3f, Layer.Alarmed, 0.3f));
            if (s % 2 == 1) into.Add(new Note(Instrument.Hat, 0, 0.2f, Layer.Alarmed, -0.2f));

            // Fighting: busier drums and a fill into every other bar.
            into.Add(new Note(Instrument.Hat, 0, s % 2 == 0 ? 0.18f : 0.1f, Layer.Fight, 0.25f));
            if (s == 10) into.Add(new Note(Instrument.Kick, 0, 0.55f, Layer.Fight));
            if (Mod(bar, 2) == 1 && s >= 12)
                into.Add(new Note(s % 2 == 0 ? Instrument.TomHigh : Instrument.TomLow, 0, 0.45f, Layer.Fight, s % 2 == 0 ? 0.3f : -0.3f));
        }

        private static int Nearest(int pitch, int to)
        {
            int pc = Mod(pitch, 12), best = to;
            int bestD = int.MaxValue;
            for (int m = to - 12; m <= to + 12; m++)
            {
                if (Mod(m, 12) != pc) continue;
                int d = System.Math.Abs(m - to);
                if (d < bestD) { bestD = d; best = m; }
            }
            return best;
        }

        private static int Mod(int a, int n) => ((a % n) + n) % n;
    }
}
