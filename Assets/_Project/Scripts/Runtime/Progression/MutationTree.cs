using System.Collections.Generic;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Stealth and Mobility are shared by every species; Entry is the virus's own, Disguise the shape-shifter's and
    /// Biofilm the bacterium's (decided 2026-12-07 and 2026-12-10).
    /// </summary>
    public enum Branch { Entry, Stealth, Mobility, Disguise, Biofilm }

    /// <summary>One mutation: where it sits in the tree, what it costs and what it does, in plain words.</summary>
    public sealed class Mutation
    {
        public string Id;
        public Branch Branch;
        /// <summary>0 to 3: each needs the one before it in its branch.</summary>
        public int Tier;
        public int Cost;
        public string Name;
        public string Effect;
    }

    /// <summary>
    /// Every mutation in the slice: branches of four, each needing the one before in its branch. Each species sees
    /// three branches (its own, Stealth and Mobility), 51 genetic material in all; a typical run through the lungs
    /// earns about half that, so you choose.
    ///
    /// Phase 16.5 (decided 2026-12-10): the shape-shifter's own branch, Disguise, shares the Block and Star spikes with
    /// the virus's Entry branch (tiers 1 and 3 of both): a spike is grown once and is yours whichever virus you play.
    /// What you've grown stays yours when you switch species and works wherever it applies; only buying is limited to
    /// the branches of the species you're playing.
    /// </summary>
    public static class MutationTree
    {
        public const string BlockSpike = "block-spike", QuickLock = "quick-lock", StarSpike = "star-spike", CrowdEntry = "crowd-entry";
        public const string QuietBurst = "quiet-burst", SlowAlarm = "slow-alarm", SlickCoat = "slick-coat", Faint = "faint";
        public const string StrongTail = "strong-tail", SureGrip = "sure-grip", LongSpring = "long-spring", AgainstCurrent = "against-current";
        public const string LongShift = "long-shift", LastingShape = "lasting-shape";
        public const string QuickPlanting = "quick-planting", FastGrowth = "fast-growth", ToughMats = "tough-mats", WideBloom = "wide-bloom";

        public static readonly IReadOnlyList<Mutation> All = new List<Mutation>
        {
            M(BlockSpike, Branch.Entry, 0, 2, "Block spike", "Grow a block-shaped spike (swap with {SwapSpike} inside a cell or a resting cell). Opens cells with block receptors, like goblet cells."),
            M(QuickLock, Branch.Entry, 1, 4, "Quick lock", "Locking onto a receptor takes a third less time."),
            M(StarSpike, Branch.Entry, 2, 5, "Star spike", "Grow a star-shaped spike. Opens cells with star receptors, like club cells."),
            M(CrowdEntry, Branch.Entry, 3, 6, "Crowd entry", "Cells that need several virions at once need one fewer, and your copies dock faster."),

            M(QuietBurst, Branch.Stealth, 0, 2, "Quiet burst", "Bursting a cell is half as loud and carries less far."),
            M(SlowAlarm, Branch.Stealth, 1, 4, "Slow alarm", "Cells you've infected wait half as long again before warning their neighbours."),
            M(SlickCoat, Branch.Stealth, 2, 5, "Slick coat", "Antibodies stuck to you slow you down and give you away half as much."),
            M(Faint, Branch.Stealth, 3, 6, "Faint", "Immune cells see you a quarter less well."),

            M(StrongTail, Branch.Mobility, 0, 2, "Strong tail", "Swim 20% faster."),
            M(SureGrip, Branch.Mobility, 1, 4, "Sure grip", "Crawl 25% faster, cilia drag you half as much, and mucus lets go after 4 wriggles instead of 7."),
            M(LongSpring, Branch.Mobility, 2, 5, "Long spring", "Spring off walls half as hard again."),
            M(AgainstCurrent, Branch.Mobility, 3, 6, "Against the current", "Currents pushing against you are half as strong, cough blasts included."),

            // Disguise's tiers 1 and 3 are the Block and Star spikes above.
            M(LongShift, Branch.Disguise, 1, 4, "Long shift", "After a Shift ({Skill}) the antibodies lose you for 7 seconds, not 4."),
            M(LastingShape, Branch.Disguise, 3, 6, "Lasting shape", "New shape ({Ultimate}) lasts 30 seconds, not 20."),

            M(QuickPlanting, Branch.Biofilm, 0, 2, "Quick planting", "Plant a colony in 1 second of holding {Dock}, not 2."),
            M(FastGrowth, Branch.Biofilm, 1, 4, "Fast growth", "Your colonies grow a size every 40 seconds, not every minute, and mats bud sooner too."),
            M(ToughMats, Branch.Biofilm, 2, 5, "Tough mats", "Immune cells take 8 seconds to scrape one of your colonies down a size, not 4."),
            M(WideBloom, Branch.Biofilm, 3, 6, "Wide bloom", "Bloom ({Ultimate}) reaches colonies within 45 m, not 30, and each throws 3 spores, not 2."),
        };

        /// <summary>The Disguise branch, top to bottom: the spikes are shared with Entry.</summary>
        private static readonly string[] DisguiseLadder = { BlockSpike, LongShift, StarSpike, LastingShape };

        private static Mutation M(string id, Branch branch, int tier, int cost, string name, string effect) =>
            new() { Id = id, Branch = branch, Tier = tier, Cost = cost, Name = name, Effect = effect };

        public static Mutation Find(string id)
        {
            foreach (Mutation m in All) if (m.Id == id) return m;
            return null;
        }

        /// <summary>The mutation at <paramref name="tier"/> (0 to 3) of <paramref name="branch"/>, as the tree shows it.</summary>
        public static Mutation At(Branch branch, int tier)
        {
            if (tier < 0 || tier > 3) return null;
            if (branch == Branch.Disguise) return Find(DisguiseLadder[tier]);
            foreach (Mutation m in All) if (m.Branch == branch && m.Tier == tier) return m;
            return null;
        }

        /// <summary>Where <paramref name="id"/> sits in <paramref name="branch"/> (0 to 3), or -1 if it isn't in it.</summary>
        public static int TierIn(Branch branch, string id)
        {
            for (int t = 0; t < 4; t++)
                if (At(branch, t)?.Id == id) return t;
            return -1;
        }

        /// <summary>A species' own branch: the virus Entry, the shape-shifter Disguise, the bacterium Biofilm.</summary>
        public static Branch OwnBranch(string species) => species switch
        {
            SpeciesCatalog.ShapeShifter => Branch.Disguise,
            SpeciesCatalog.Bacterium => Branch.Biofilm,
            _ => Branch.Entry,
        };

        /// <summary>The three branches a species sees and buys from, in the order the mutation screen shows them.</summary>
        public static Branch[] BranchesFor(string species) => new[] { OwnBranch(species), Branch.Stealth, Branch.Mobility };

        /// <summary>The branch of <paramref name="species"/>'s tree that holds <paramref name="id"/>, or null.</summary>
        public static Branch? BranchFor(string id, string species)
        {
            foreach (Branch b in BranchesFor(species))
                if (TierIn(b, id) >= 0) return b;
            return null;
        }

        /// <summary>What everything in <paramref name="species"/>'s tree costs together.</summary>
        public static int CostFor(string species)
        {
            int n = 0;
            foreach (Branch b in BranchesFor(species))
                for (int t = 0; t < 4; t++) n += At(b, t).Cost;
            return n;
        }

        /// <summary>The virus's whole tree (every species' tree costs the same).</summary>
        public static int TotalCost => CostFor(SpeciesCatalog.Virus);
    }
}
