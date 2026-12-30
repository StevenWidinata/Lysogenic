using System.Collections.Generic;
using Lysogenic.Game;
using Lysogenic.Immune;

namespace Lysogenic.Audio
{
    /// <summary>
    /// What the host says to themselves and on the phone (Phase 31.2). Each line can ask for a time of day, how far the body's
    /// defences have got, and an organ you've taken; of the lines that fit now, the ones asking for the most come first, and none
    /// comes back until every line that fits has been said. The phone calls are one story: a friend, Robin, wants to come over.
    /// </summary>
    public static class HostLines
    {
        public readonly struct Line
        {
            public readonly string Text;
            public readonly DayPart? Part;
            public readonly BodyStage? Stage;
            public readonly string Organ;
            public Line(string text, DayPart? part = null, BodyStage? stage = null, string organ = null)
            {
                Text = text;
                Part = part;
                Stage = stage;
                Organ = organ;
            }

            /// <summary>How much it asks for: an organ says more about your game than the hour does.</summary>
            public int Weight => (Organ != null ? 4 : 0) + (Stage != null ? 2 : 0) + (Part != null ? 1 : 0);
        }

        public static readonly Line[] All =
        {
            // Mornings.
            new("Where did I put my other sock?", DayPart.Morning),
            new("Toast. Toast fixes most things.", DayPart.Morning),
            new("I slept eight hours. Why am I still tired?", DayPart.Morning),
            new("(humming) Hm hm hmm, hm hm hmm.", DayPart.Morning),
            // Afternoons.
            new("Right. What was I doing?", DayPart.Afternoon),
            new("I'll answer that email tomorrow.", DayPart.Afternoon),
            new("Is it too early for a biscuit? No. No, it isn't.", DayPart.Afternoon),
            new("I should go for a walk. After this.", DayPart.Afternoon),
            // Evenings.
            new("One more episode. Then I'm stopping.", DayPart.Evening),
            new("What's for dinner? Oh. Me. I'm making dinner.", DayPart.Evening),
            new("I'll do the washing up in the morning.", DayPart.Evening),
            // Asleep.
            new("(mumbling) No, the blue one.", DayPart.Night),
            new("(mumbling) It wasn't me. It was the goose.", DayPart.Night),
            new("(mumbling) Five more stops.", DayPart.Night),
            new("(mumbling) Who's in there?", DayPart.Night),
            // How ill they feel.
            new("Hot. Now cold. Now hot again.", null, BodyStage.Fever),
            new("Where's the thermometer? Not that one. That's for the oven.", null, BodyStage.Fever),
            new("(mumbling) Too many blankets.", DayPart.Night, BodyStage.Fever),
            new("Maybe I'm over the worst of it.", null, BodyStage.Antibodies),
            new("Soup again. I like soup. I used to like soup.", null, BodyStage.Antibodies),
            new("They said rest and plenty of water. I could have told me that.", null, BodyStage.TCells),
            new("Everything aches. Even my elbows. Who gets ill in the elbows?", null, BodyStage.TCells),
            // What you've done to them. Said awake, so none of these asks for the night.
            new("One flight of stairs and I'm puffing.", null, null, BodyAtlas.Lungs),
            new("My heart skipped again. It does that now, I suppose.", null, null, BodyAtlas.Heart),
            new("I just ate. How can I be hungry?", null, null, BodyAtlas.Stomach),
            new("That rumble was not me. All right, it was me.", null, null, BodyAtlas.Intestines),
            new("I look a bit yellow. It's the light. Is it the light?", null, null, BodyAtlas.Liver),
            new("The bathroom? Again? I was just there.", null, null, BodyAtlas.Kidneys),
            new("I came in here for something. It'll come to me.", null, null, BodyAtlas.Brain),
        };

        /// <summary>
        /// Who the host's friend is. Robin at first; ride a sneeze into Robin (New Game+, 31.5) and the friend on the phone is
        /// the host you left, Sam. Set from the save.
        /// </summary>
        public static string Friend { get; private set; } = "Robin";

        /// <param name="hosts">How many hosts you've moved on from.</param>
        public static void MovedOn(int hosts) => Friend = hosts % 2 == 0 ? "Robin" : "Sam";

        /// <summary>What they say to Robin on the phone, by how many organs you've taken.</summary>
        public static readonly string[] Calls =
        {
            "Hello? Oh, hi, Robin! No, I'm fine. Just a bit tired, that's all.",
            "Hi, Robin. It's only a cough. Yes, come over at the weekend!",
            "Robin, hi. Can we make it next week? I need to sit down for a bit.",
            "I can't talk, Robin, I'm eating. Yes, again.",
            "Robin, let me call you back. Right now. Sorry. Bye!",
            "I took something for it, Robin. No, it didn't help.",
            "I'm drinking plenty, Robin. You have no idea how much.",
            "Come over, Robin. I'd like that. Is it... what day is it?",
        };

        public static string Call(int organsTaken) => Calls[organsTaken < 0 ? 0 : organsTaken >= Calls.Length ? Calls.Length - 1 : organsTaken].Replace("Robin", Friend);

        public static bool Fits(Line line, DayPart part, BodyStage stage, ICollection<string> taken)
        {
            // Asleep, they only mumble; awake, they never do.
            if ((part == DayPart.Night) != (line.Part == DayPart.Night)) return false;
            return (line.Part == null || line.Part == part) && (line.Stage == null || line.Stage == stage)
                && (line.Organ == null || (taken != null && taken.Contains(line.Organ)));
        }

        /// <summary>The next thing to say, noted in <paramref name="said"/>. Once all that fit are said they start over.</summary>
        public static string Next(DayPart part, BodyStage stage, ICollection<string> taken, HashSet<string> said)
        {
            string best = Pick(part, stage, taken, said);
            if (best == null)
            {
                foreach (Line l in All) if (Fits(l, part, stage, taken)) said.Remove(l.Text);
                best = Pick(part, stage, taken, said);
            }
            if (best != null) said.Add(best);
            return best;
        }

        private static string Pick(DayPart part, BodyStage stage, ICollection<string> taken, HashSet<string> said)
        {
            string best = null;
            int weight = -1;
            foreach (Line l in All)
            {
                if (l.Weight <= weight || said.Contains(l.Text) || !Fits(l, part, stage, taken)) continue;
                best = l.Text;
                weight = l.Weight;
            }
            return best;
        }

        /// <summary>Would they do this now? No coffee after the afternoon, and nothing at all asleep.</summary>
        public static bool Suits(HostSounds.Happening what, DayPart part) => part != DayPart.Night && what switch
        {
            HostSounds.Happening.Coffee => part is DayPart.Morning or DayPart.Afternoon,
            HostSounds.Happening.Telly => part != DayPart.Morning,
            HostSounds.Happening.Yawn => part != DayPart.Afternoon,
            _ => true,
        };

        /// <summary>Seconds a line shows for: long enough to read it.</summary>
        public static float Seconds(string line) => 1.8f + 0.045f * line.Length;
    }
}
