using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>What a mutation makes better. Each has its own colour and picture on the tree, and the same colour on your body.</summary>
    public enum Trait { Attack, Skill, Ultimate, Cells, Moving, Hiding, Shell }

    /// <summary>One mutation: what it costs and what it does, in plain words.</summary>
    public sealed class Mutation
    {
        public string Id;
        public Trait Trait;
        public int Cost;
        public string Name;
        public string Effect;
        /// <summary>
        /// The only germ this works for, or null for the first eighteen, which work for every germ once they're grown (as
        /// they did before each germ had its own tree).
        /// </summary>
        public string Own;
    }

    /// <summary>A mutation's place on one germ's tree.</summary>
    public sealed class TreeNode
    {
        public string Id;
        /// <summary>Where it's drawn, in the tree's own units: right and down from the middle, about 160 by 90 each way.</summary>
        public Vector2 At;
        /// <summary>Grow any one of these first. Empty: open from the start.</summary>
        public string[] Needs = new string[0];
        /// <summary>Its name is written over it, not under.</summary>
        public bool NameAbove;
    }

    /// <summary>
    /// One germ's tree. Each is shaped like the germ itself, and grows the way that shape grows (Phase 36.3, asked for by
    /// the owner 2027-01-01): the virus is a ball with eight short spikes, so every road is two steps long; the
    /// shape-shifter is its twisted genome, two strands you can cross between at any of eight rungs (the flu's genome
    /// really is eight pieces); the bacterium is its ring of DNA, grown both ways round from one spot like the real one,
    /// with two loose little rings (plasmids) and a tail that open from the start.
    /// </summary>
    public sealed class GermTree
    {
        public readonly string Germ;
        public readonly IReadOnlyList<TreeNode> Nodes;

        public GermTree(string germ, List<TreeNode> nodes)
        {
            Germ = germ;
            Nodes = nodes;
        }

        public TreeNode Find(string id)
        {
            foreach (TreeNode n in Nodes) if (n.Id == id) return n;
            return null;
        }

        public bool Holds(string id) => Find(id) != null;

        /// <summary>What everything on it costs together.</summary>
        public int Cost
        {
            get
            {
                int sum = 0;
                foreach (TreeNode n in Nodes) sum += MutationTree.Find(n.Id).Cost;
                return sum;
            }
        }
    }

    /// <summary>
    /// Every mutation, and each germ's tree of sixteen. All three trees cost the same. Eight of each germ's sixteen are its
    /// own and work only for it; the older ones are kept from before and still work for whoever grew them, so an old save
    /// loses nothing.
    /// </summary>
    public static class MutationTree
    {
        // The first eighteen (Phases 13 and 16). Saves name them: never rename one.
        public const string BlockSpike = "block-spike", QuickLock = "quick-lock", StarSpike = "star-spike", CrowdEntry = "crowd-entry";
        public const string QuietBurst = "quiet-burst", SlowAlarm = "slow-alarm", SlickCoat = "slick-coat", Faint = "faint";
        public const string StrongTail = "strong-tail", SureGrip = "sure-grip", LongSpring = "long-spring", AgainstCurrent = "against-current";
        public const string LongShift = "long-shift", LastingShape = "lasting-shape";
        public const string QuickPlanting = "quick-planting", FastGrowth = "fast-growth", ToughMats = "tough-mats", WideBloom = "wide-bloom";
        // The virus's own.
        public const string BigLitter = "big-litter", PackHunt = "pack-hunt", MoreDecoys = "more-decoys", PoppingDecoys = "popping-decoys",
            StormHunger = "storm-hunger", BigStorm = "big-storm", SharpTip = "sharp-tip", SelfAssembly = "self-assembly";
        // The shape-shifter's own.
        public const string QuickHands = "quick-hands", SecondDodge = "second-dodge", Ambush = "ambush", Counter = "counter",
            QuickShift = "quick-shift", OldSkin = "old-skin", SlipOut = "slip-out", StolenFace = "stolen-face";
        // The bacterium's own.
        public const string ThickWall = "thick-wall", LongSlime = "long-slime", StickySlime = "sticky-slime", IronThief = "iron-thief",
            LongLash = "long-lash", Toxin = "toxin", Quorum = "quorum", DrugPump = "drug-pump";

        private const string V = SpeciesCatalog.Virus, S = SpeciesCatalog.ShapeShifter, B = SpeciesCatalog.Bacterium;

        public static readonly IReadOnlyList<Mutation> All = new List<Mutation>
        {
            M(BlockSpike, Trait.Cells, 2, "Block spike", "Grow a block-shaped spike (swap with {SwapSpike} inside a cell or a resting cell). Opens cells with block receptors, like goblet cells."),
            M(StarSpike, Trait.Cells, 5, "Star spike", "Grow a star-shaped spike. Opens cells with star receptors, like club cells."),
            M(QuickLock, Trait.Cells, 3, "Quick lock", "Locking onto a receptor takes a third less time."),
            M(CrowdEntry, Trait.Cells, 6, "Crowd entry", "Cells that need several virions at once need one fewer, and your copies dock faster."),
            M(QuietBurst, Trait.Hiding, 2, "Quiet burst", "Bursting a cell is half as loud and carries less far."),
            M(SlowAlarm, Trait.Hiding, 4, "Slow alarm", "Cells you've infected wait half as long again before warning their neighbours."),
            M(SlickCoat, Trait.Hiding, 3, "Slick coat", "Antibodies stuck to you slow you down and give you away half as much."),
            M(Faint, Trait.Hiding, 5, "Faint", "Immune cells see you a quarter less well."),
            M(StrongTail, Trait.Moving, 2, "Strong tail", "Swim 20% faster."),
            M(SureGrip, Trait.Moving, 4, "Sure grip", "Crawl 25% faster, cilia drag you half as much, and mucus lets go after 4 wriggles instead of 7."),
            M(LongSpring, Trait.Moving, 3, "Long spring", "Spring off walls half as hard again."),
            M(AgainstCurrent, Trait.Moving, 3, "Against the current", "Currents pushing against you are half as strong, cough blasts included."),
            M(LongShift, Trait.Skill, 4, "Long shift", "After a Shift ({Skill}) the antibodies lose you for 7 seconds, not 4."),
            M(LastingShape, Trait.Ultimate, 6, "Lasting shape", "New shape ({Ultimate}) lasts 30 seconds, not 20."),
            M(QuickPlanting, Trait.Cells, 2, "Quick planting", "Plant a colony in 1 second of holding {Dock}, not 2."),
            M(FastGrowth, Trait.Cells, 4, "Fast growth", "Your colonies grow a size every 40 seconds, not every minute, and mats bud sooner too."),
            M(ToughMats, Trait.Cells, 5, "Tough mats", "Immune cells take 8 seconds to scrape one of your colonies down a size, not 4."),
            M(WideBloom, Trait.Ultimate, 6, "Wide bloom", "Bloom ({Ultimate}) reaches colonies within 45 m, not 30, and each throws 3 spores, not 2."),

            M(BigLitter, Trait.Cells, 3, "Big litter", "Every cell you burst makes 6 copies of you, not 4.", V),
            M(PackHunt, Trait.Attack, 6, "Pack hunt", "The last hit of a combo sends two of your copies at the same immune cell.", V),
            M(MoreDecoys, Trait.Skill, 3, "More decoys", "Your skill ({Skill}) sheds 5 decoys, not 3.", V),
            M(PoppingDecoys, Trait.Skill, 5, "Popping decoys", "An immune cell that swallows a decoy is left dizzy for 3 seconds.", V),
            M(StormHunger, Trait.Ultimate, 4, "Storm hunger", "Every cell you take fills your ultimate twice as much.", V),
            M(BigStorm, Trait.Ultimate, 7, "Big storm", "Lytic storm ({Ultimate}) reaches cells within 45 m, not 30, and your copies hit twice as hard in it.", V),
            M(SharpTip, Trait.Attack, 3, "Sharp tip", "The last hit of every combo does 2 more damage.", V),
            M(SelfAssembly, Trait.Shell, 6, "Self-assembly", "After 20 seconds without being hit, a lost plate builds itself back.", V),

            M(QuickHands, Trait.Attack, 3, "Quick hands", "Your jabs come a third faster.", S),
            M(SecondDodge, Trait.Moving, 5, "Second dodge", "Dodge ({Dash}) twice in a row before you have to wait.", S),
            M(Ambush, Trait.Attack, 4, "Ambush", "Your first hit on an immune cell that hasn't noticed you does double damage.", S),
            M(Counter, Trait.Attack, 6, "Counter", "After a perfect dodge, your next hit does 4 more damage.", S),
            M(QuickShift, Trait.Skill, 3, "Quick shift", "Shift ({Skill}) is ready again after 5 seconds, not 8.", S),
            M(OldSkin, Trait.Skill, 4, "Old skin", "Every Shift ({Skill}) leaves your old shape behind as a decoy.", S),
            M(SlipOut, Trait.Shell, 4, "Slip out", "Break out of a macrophage in half as many presses.", S),
            M(StolenFace, Trait.Hiding, 5, "Stolen face", "Pop an immune cell and you wear its face: for 4 seconds nothing sees you.", S),

            M(ThickWall, Trait.Shell, 3, "Thick wall", "One more plate.", B),
            M(LongSlime, Trait.Skill, 3, "Long slime", "Your slime shield ({Skill}) stays up for 4 seconds, not 2.", B),
            M(StickySlime, Trait.Skill, 5, "Sticky slime", "An immune cell that hits your slime shield is left dizzy for 2 seconds.", B),
            M(IronThief, Trait.Shell, 6, "Iron thief", "Popping an immune cell gives you back a plate, at most once every 15 seconds.", B),
            M(LongLash, Trait.Attack, 3, "Long lash", "Your tail reaches 1.5 m further.", B),
            M(Toxin, Trait.Attack, 5, "Toxin", "Immune cells your tail hits lose 1 health a second for the next 3 seconds.", B),
            M(Quorum, Trait.Attack, 6, "Quorum", "Within 15 m of one of your colonies you hit 1 harder and swim 15% faster.", B),
            M(DrugPump, Trait.Shell, 5, "Drug pump", "Acid, bile and phages only hurt you every second time.", B),
        };

        private static Mutation M(string id, Trait trait, int cost, string name, string effect, string own = null) =>
            new() { Id = id, Trait = trait, Cost = cost, Name = name, Effect = effect, Own = own };

        private static Dictionary<string, GermTree> trees;

        /// <summary>The virus: eight spikes round a ball, each two mutations long.</summary>
        private static GermTree VirusTree()
        {
            // Clockwise from the upper right, so the first pair is where the eye lands.
            (string inner, string outer)[] spikes =
            {
                (BlockSpike, StarSpike), (QuickLock, CrowdEntry), (BigLitter, PackHunt), (SharpTip, SelfAssembly),
                (StrongTail, SureGrip), (QuietBurst, SlowAlarm), (StormHunger, BigStorm), (MoreDecoys, PoppingDecoys),
            };
            var nodes = new List<TreeNode>();
            for (int i = 0; i < spikes.Length; i++)
            {
                float a = (-67.5f + 45f * i) * Mathf.Deg2Rad;
                Vector2 d = new(Mathf.Cos(a), Mathf.Sin(a));
                nodes.Add(new TreeNode { Id = spikes[i].inner, At = new Vector2(d.x * 72f, d.y * 43f) });
                nodes.Add(new TreeNode { Id = spikes[i].outer, At = new Vector2(d.x * 134f, d.y * 78f), Needs = new[] { spikes[i].inner } });
            }
            return new GermTree(V, nodes);
        }

        /// <summary>Which side of the middle a strand is on at column <paramref name="x"/> (0 to 7, fractions between), -1 to 1.</summary>
        public static float Twist(float x) => -Mathf.Sin((x + 0.5f) * Mathf.PI * 0.5f);

        /// <summary>The shape-shifter: two strands twisting round each other, joined by a rung at every step.</summary>
        private static GermTree ShapeShifterTree()
        {
            string[] fight = { BlockSpike, QuickHands, LongSpring, StarSpike, SecondDodge, Ambush, AgainstCurrent, Counter };
            string[] hide = { SlickCoat, QuickShift, LongShift, OldSkin, Faint, SlipOut, StolenFace, LastingShape };
            var nodes = new List<TreeNode>();
            for (int i = 0; i < 8; i++)
            {
                float x = StrandX(i), y = Twist(i) * StrandHeight;
                nodes.Add(new TreeNode
                {
                    Id = fight[i], At = new Vector2(x, y), NameAbove = y < 0f,
                    Needs = i == 0 ? new string[0] : new[] { fight[i - 1], hide[i] },
                });
                nodes.Add(new TreeNode
                {
                    Id = hide[i], At = new Vector2(x, -y), NameAbove = y > 0f,
                    Needs = i == 0 ? new string[0] : new[] { hide[i - 1], fight[i] },
                });
            }
            return new GermTree(S, nodes);
        }

        public const float StrandHeight = 72f;
        public static float StrandX(float column) => -136f + column * 38.8f;

        // The bacterium's body on its tree: the ring, the two plasmids and the tail.
        public static readonly Vector2 RingAt = new(-52f, 0f), RingSize = new(76f, 45f), PlasmidA = new(98f, -62f), PlasmidB = new(98f, 62f), PlasmidSize = new(27f, 13f);
        /// <summary>The tail's line at <paramref name="t"/> (0 at the body, 1 at the tip).</summary>
        public static Vector2 Tail(float t) => new(Mathf.Lerp(50f, 158f, t), Mathf.Sin(t * Mathf.PI * 3.6f) * 13f);

        /// <summary>The bacterium: a ring grown both ways round from one spot, two loose rings and a tail.</summary>
        private static GermTree BacteriumTree()
        {
            var nodes = new List<TreeNode>();
            // Over the top: its colonies. Under: its slime and its wall. The two ends meet.
            string[] over = { QuickPlanting, FastGrowth, ToughMats, WideBloom }, under = { ThickWall, LongSlime, StickySlime, IronThief };
            for (int i = 0; i < 4; i++)
            {
                float a = (180f - 22.5f - 45f * i) * Mathf.Deg2Rad;
                Vector2 d = new(Mathf.Cos(a) * RingSize.x, Mathf.Sin(a) * RingSize.y);
                nodes.Add(new TreeNode { Id = over[i], At = RingAt + new Vector2(d.x, -d.y), NameAbove = i is 1 or 2, Needs = i == 0 ? new string[0] : i == 3 ? new[] { over[2], under[3] } : new[] { over[i - 1] } });
                nodes.Add(new TreeNode { Id = under[i], At = RingAt + new Vector2(d.x, d.y), Needs = i == 0 ? new string[0] : i == 3 ? new[] { under[2], over[3] } : new[] { under[i - 1] } });
            }
            string[] tail = { StrongTail, LongLash, Toxin, Quorum };
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = Tail(0.14f + i * 0.277f);
                nodes.Add(new TreeNode { Id = tail[i], At = at, NameAbove = i % 2 == 1, Needs = i == 0 ? new string[0] : new[] { tail[i - 1] } });
            }
            void Plasmid(Vector2 at, string first, string second)
            {
                nodes.Add(new TreeNode { Id = first, At = at - new Vector2(PlasmidSize.x, 0f) });
                nodes.Add(new TreeNode { Id = second, At = at + new Vector2(PlasmidSize.x, 0f), Needs = new[] { first } });
            }
            Plasmid(PlasmidA, SureGrip, AgainstCurrent);
            Plasmid(PlasmidB, SlickCoat, DrugPump);
            return new GermTree(B, nodes);
        }

        public static Mutation Find(string id)
        {
            foreach (Mutation m in All) if (m.Id == id) return m;
            return null;
        }

        /// <summary>A germ's own tree (the virus's for a name nobody knows).</summary>
        public static GermTree For(string germ)
        {
            trees ??= new Dictionary<string, GermTree> { [V] = VirusTree(), [S] = ShapeShifterTree(), [B] = BacteriumTree() };
            return germ != null && trees.TryGetValue(germ, out GermTree t) ? t : trees[V];
        }

        /// <summary>The tree of the germ you're playing.</summary>
        public static GermTree Yours => For(PlayerSpecies.CurrentId);
    }
}
