using System.Collections.Generic;

namespace Lysogenic.Progression
{
    public enum Branch { Entry, Stealth, Mobility }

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
    /// Every mutation in the slice: three branches of four, each needing the one before. 51 genetic material buys the
    /// lot; a typical run through the lungs earns about half that, so you choose.
    /// </summary>
    public static class MutationTree
    {
        public const string BlockSpike = "block-spike", QuickLock = "quick-lock", StarSpike = "star-spike", CrowdEntry = "crowd-entry";
        public const string QuietBurst = "quiet-burst", SlowAlarm = "slow-alarm", SlickCoat = "slick-coat", Faint = "faint";
        public const string StrongTail = "strong-tail", SureGrip = "sure-grip", LongSpring = "long-spring", AgainstCurrent = "against-current";

        public static readonly IReadOnlyList<Mutation> All = new List<Mutation>
        {
            M(BlockSpike, Branch.Entry, 0, 2, "Block spike", "Grow a block-shaped spike (swap with T inside a cell). Opens cells with block receptors, like goblet cells."),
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
        };

        private static Mutation M(string id, Branch branch, int tier, int cost, string name, string effect) =>
            new() { Id = id, Branch = branch, Tier = tier, Cost = cost, Name = name, Effect = effect };

        public static Mutation Find(string id)
        {
            foreach (Mutation m in All) if (m.Id == id) return m;
            return null;
        }

        public static Mutation At(Branch branch, int tier)
        {
            foreach (Mutation m in All) if (m.Branch == branch && m.Tier == tier) return m;
            return null;
        }

        public static int TotalCost
        {
            get
            {
                int n = 0;
                foreach (Mutation m in All) n += m.Cost;
                return n;
            }
        }
    }
}
