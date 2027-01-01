using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Progression;

namespace Lysogenic.Game
{
    /// <summary>What one step of a favour asks for.</summary>
    public enum FavourTask
    {
        /// <summary>Find things lost in the organ and swim into them.</summary>
        Fetch,
        /// <summary>Beat the immune cells that come for it.</summary>
        Beat,
        /// <summary>So many hits in a row.</summary>
        Combo,
        /// <summary>Land one named move so many times.</summary>
        Move,
        /// <summary>So many perfect dodges.</summary>
        Dodge,
    }

    /// <summary>One step of a favour: what to do, and what they say as it starts.</summary>
    public sealed class FavourStep
    {
        public readonly FavourTask Task;
        public readonly int Count;
        /// <summary>What to do, as the goal line says it.</summary>
        public readonly string Goal;
        /// <summary>What they say when it starts.</summary>
        public readonly string Says;
        /// <summary>What's lost (a shape from <see cref="Species.NeighbourShapes"/>), for a fetch.</summary>
        public string Thing;
        /// <summary>The move to land.</summary>
        public ComboMove Move;
        /// <summary>The first one that comes is an elite, or a macrophage, and what it has on its head.</summary>
        public bool Elite, Big;
        public string Hat;

        public FavourStep(FavourTask task, int count, string goal, string says)
        {
            Task = task;
            Count = count;
            Goal = goal;
            Says = says;
        }
    }

    /// <summary>A side story: somebody in an organ with a small, silly problem, in three steps.</summary>
    public sealed class Favour
    {
        /// <summary>Its id in the save, and the picture of whoever asks.</summary>
        public string Id;
        public string Zone, Name, Title;
        /// <summary>What they are, in a few words, and in their own.</summary>
        public string Kind, Who;
        /// <summary>The first thing they say; when it's all done; as they hand over the gift; and ever after.</summary>
        public string Hello, ComeBack, Thanks, After;
        public FavourStep[] Steps;
        public string Gift;
        public int Coins, Exp;
    }

    /// <summary>
    /// Every favour there is (Phase 39.1; the owner asked for funny, short ones, one to an organ). Most of each is fighting.
    /// What they say about themselves is true of the real thing; the problems are ours.
    /// </summary>
    public static class FavourBook
    {
        public static readonly IReadOnlyList<Favour> All = new[]
        {
            new Favour
            {
                Id = "puff", Zone = GoalLine.LungsZone, Name = "Puff", Kind = "a lung cell", Title = "Three lost bubbles",
                Hello = "Oh good, somebody with time. I blow the bubbles that keep the air sacs open, and three of my best ones got away. Would you fetch them?",
                Who = "Puff. Lung cell, type two. I make the soap that stops the air sacs sticking shut. Every breath, no days off.",
                Steps = new[]
                {
                    new FavourStep(FavourTask.Fetch, 3, "Find Puff's bubbles", "They drift. Look in the corners. One of them answers to Kevin.") { Thing = "bubble" },
                    new FavourStep(FavourTask.Beat, 2, "Beat the neutrophils who pop bubbles", "You found Kevin! Now, two neutrophils have been popping bubbles for fun. They're on their way. Pop them back."),
                    new FavourStep(FavourTask.Combo, 8, "Land 8 hits in a row", "Ha! Do that again, but longer. Eight hits in a row. I'll count."),
                },
                ComeBack = "I lost count at five, but I believe you. Come and see me. I made you something.",
                Thanks = "It's a hat. It's all bubbles. Please don't sneeze.",
                After = "Kevin says hello.",
                Gift = Wardrobe.Bubbles, Coins = 40, Exp = 30,
            },
            new Favour
            {
                Id = "bump", Zone = GoalLine.HeartZone, Name = "Bump", Kind = "a heart muscle cell", Title = "A drummer needs sticks",
                Hello = "I beat a hundred thousand times a day and nobody has ever called it music. I'm starting a band, but I've lost my drumsticks. Will you help?",
                Who = "Bump. Heart muscle. We beat by ourselves, nobody has to tell us. That's why I don't take advice.",
                Steps = new[]
                {
                    new FavourStep(FavourTask.Fetch, 2, "Find Bump's drumsticks", "Two sticks. The blood took them round a corner. It takes everything round a corner.") { Thing = "drumstick" },
                    new FavourStep(FavourTask.Beat, 2, "Beat the noise committee", "Lovely sticks. Now the neutrophils say I'm too loud. They've formed a committee, and the big one is the chairman. Have a word.") { Elite = true },
                    new FavourStep(FavourTask.Combo, 10, "Land 10 hits in a row", "Peace at last. Now I need a beat to practise to. Hit something ten times in a row."),
                },
                ComeBack = "That's it. That's the song! Come over, I have something for you.",
                Thanks = "Headphones. You'll want them when I practise.",
                After = "We have one song. It goes bump, bump.",
                Gift = Wardrobe.Headphones, Coins = 60, Exp = 50,
            },
            new Favour
            {
                Id = "yog", Zone = GoalLine.StomachZone, Name = "Yog", Kind = "a yoghurt bacterium", Title = "Caught in the rain",
                Hello = "I came down with the yoghurt. It was only meant to be a short visit. Then it rained acid and my umbrella came apart. Could you find the pieces?",
                Who = "Yog. I'm the kind of bacterium that turns milk into yoghurt. You're welcome.",
                Steps = new[]
                {
                    new FavourStep(FavourTask.Fetch, 3, "Find the pieces of Yog's umbrella", "Three pieces. They float, so they could be anywhere. That's the trouble with floating.") { Thing = "umbrella" },
                    new FavourStep(FavourTask.Beat, 1, "Beat the elite in Yog's hat", "All three! Now, a big neutrophil took my chef's hat. He can't even cook. He's coming this way in it.") { Elite = true, Hat = Wardrobe.ChefHat },
                    new FavourStep(FavourTask.Move, 1, "Land a Slam", "Serves him right. One more thing. Slam somebody, hard. I want to see a splash.") { Move = ComboMove.Slam },
                },
                ComeBack = "What a splash. Come back here, I've mended it.",
                Thanks = "I mended the umbrella. It's a hat now. I'm not sure how that happened.",
                After = "If anyone asks for yoghurt, I'm not here.",
                Gift = Wardrobe.Umbrella, Coins = 70, Exp = 60,
            },
            new Favour
            {
                Id = "colin", Zone = GoalLine.IntestinesZone, Name = "Colin", Kind = "a harmless E. coli", Title = "One of the nice ones",
                Hello = "Before you ask: yes, I'm an E. coli. One of the nice ones. Nobody ever believes me. Could you help me look respectable?",
                Who = "Colin. Most E. coli are harmless. A few give the rest of us a bad name. I make vitamins!",
                Steps = new[]
                {
                    new FavourStep(FavourTask.Beat, 2, "Beat the neutrophils asking for papers", "Two neutrophils keep asking for my papers. I'm a bacterium. I don't have pockets. Please send them away."),
                    new FavourStep(FavourTask.Fetch, 3, "Find Colin's vitamins", "Thank you. I dropped three vitamins when they stopped me. I make them myself, you know.") { Thing = "vitamin" },
                    new FavourStep(FavourTask.Dodge, 2, "Dodge 2 attacks at the last moment", "Not a scratch on them. Now show somebody manners: let them strike, and step aside at the last moment. Twice. It's only polite."),
                },
                ComeBack = "Very well mannered. Do come by, I have something for you.",
                Thanks = "A moustache. It's my spare. Nobody suspects a germ with a moustache.",
                After = "My mother makes vitamins too. We divided last Tuesday.",
                Gift = Wardrobe.Moustache, Coins = 80, Exp = 70,
            },
            new Favour
            {
                Id = "olive", Zone = GoalLine.LiverZone, Name = "Olive", Kind = "a liver cell", Title = "In two minds",
                Hello = "\"Hello.\" \"Who is it?\" \"A germ.\" \"Ask it, then.\" \"We put our sugar somewhere safe. Only one of us remembers where, and it isn't me.\"",
                Who = "\"Olive. Liver cell.\" \"One cell, two middles.\" \"It's common in livers.\" \"She's common in livers.\"",
                Steps = new[]
                {
                    new FavourStep(FavourTask.Fetch, 3, "Find Olive's sugar stores", "\"Three lumps.\" \"Four.\" \"Three. You ate one.\"") { Thing = "store" },
                    new FavourStep(FavourTask.Beat, 1, "Beat the macrophage moving Olive on", "\"I said it was there.\" \"Now there's a macrophage telling us to move.\" \"One of us was rude to it.\" \"It's coming.\"") { Big = true },
                    new FavourStep(FavourTask.Combo, 12, "Land 12 hits in a row", "\"That was eleven hits in a row.\" \"Twelve.\" \"It can't do twelve.\" \"Show her.\""),
                },
                ComeBack = "\"Twelve.\" \"Fine. Twelve.\" \"Come here, we made you a hat.\"",
                Thanks = "\"It has two points.\" \"One each.\" \"Don't ask which is hers.\"",
                After = "\"We missed you.\" \"I didn't.\" \"She did.\"",
                Gift = Wardrobe.JesterHat, Coins = 90, Exp = 80,
            },
            new Favour
            {
                Id = "pebble", Zone = GoalLine.KidneysZone, Name = "Pebble", Kind = "a very small crystal", Title = "Big plans",
                Hello = "I'm going to be a kidney stone one day. Everybody has to start small. I need four grains of salt to grow, and I can't reach them. I can't reach anything.",
                Who = "Pebble. Crystal. My kind grows when there isn't enough water about. So if the host picks up a glass, look sad.",
                Steps = new[]
                {
                    new FavourStep(FavourTask.Fetch, 4, "Find grains of salt for Pebble", "Four grains. Any size. I'm not proud.") { Thing = "salt" },
                    new FavourStep(FavourTask.Beat, 2, "Beat the neutrophils who said gravel", "I can feel it working. Two neutrophils called me gravel. They're coming. Tell them I'm a boulder."),
                    new FavourStep(FavourTask.Move, 2, "Land 2 Dash strikes", "Now show me how something big moves. Dash, then hit. Twice. I'll take notes.") { Move = ComboMove.DashStrike },
                },
                ComeBack = "So that's how. Come by. I've made a decision.",
                Thanks = "I've decided to stay small. Here's a hard hat. Wear it near me anyway, just in case.",
                After = "Still small. Still happy.",
                Gift = Wardrobe.HardHat, Coins = 100, Exp = 90,
            },
            new Favour
            {
                Id = "astrid", Zone = GoalLine.BrainZone, Name = "Astrid", Kind = "an astrocyte", Title = "What was it again?",
                Hello = "Hello, I'm Astrid. I look after the nerve cells. I put three memories down and I can't think where. Hello, I'm Astrid. Will you look?",
                Who = "Astrid. Astrocyte. It means star cell. We feed the nerve cells and hold them in place. They get all the credit.",
                Steps = new[]
                {
                    new FavourStep(FavourTask.Fetch, 3, "Find Astrid's memories", "Three of them. One is a birthday. One is a smell. One is where I put the other two.") { Thing = "memory" },
                    new FavourStep(FavourTask.Beat, 2, "Beat whoever tidies memories away", "The birthday! It was mine. Something keeps tidying my memories away. There, that's them. I think. Stop them.") { Elite = true },
                    new FavourStep(FavourTask.Dodge, 3, "Dodge 3 attacks at the last moment", "Did I thank you? Now dodge at the very last moment, three times. I read that it's good for the memory. I forget where."),
                },
                ComeBack = "That was it. That was the thing. Come and see me before I forget.",
                Thanks = "A graduation cap. You earned it. What did you study?",
                After = "Hello, I'm Astrid. Have we met?",
                Gift = Wardrobe.GraduationCap, Coins = 120, Exp = 100,
            },
        };

        public static Favour Find(string id)
        {
            foreach (Favour f in All) if (f.Id == id) return f;
            return null;
        }

        /// <summary>The favour somebody in <paramref name="zone"/> has to ask, or null.</summary>
        public static Favour In(string zone)
        {
            foreach (Favour f in All) if (f.Zone == zone) return f;
            return null;
        }
    }
}
