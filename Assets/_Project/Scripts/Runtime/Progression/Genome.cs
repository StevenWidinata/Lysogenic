using System;
using System.Collections.Generic;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// What the virus has become: its genetic material and the mutations bought with it. Every system that a mutation
    /// changes reads the effect from here (<see cref="SwimSpeed"/>, <see cref="LockTime"/> and so on), so the whole tree
    /// is in one place. Saved by the game session.
    /// </summary>
    public static class Genome
    {
        /// <summary>Genetic material for each way of earning it.</summary>
        public const int ForScan = 1, ForInfection = 1, ForBurst = 2;

        private static readonly HashSet<string> Owned = new();

        /// <summary>Everything you've ever found. It counts for every germ: each has its own tree to spend it on.</summary>
        public static int Found { get; private set; }
        /// <summary>What each germ has spent on its own tree.</summary>
        private static readonly Dictionary<string, int> spent = new();
        public static int SpentBy(string germ) => germ != null && spent.TryGetValue(germ, out int n) ? n : 0;

        /// <summary>What the germ you're playing can still spend.</summary>
        public static int Material => Mathf.Max(0, Found - SpentBy(PlayerSpecies.CurrentId));
        public static IEnumerable<string> OwnedIds => Owned;
        public static int OwnedCount => Owned.Count;

        /// <summary>Anything changed: material earned or spent, a mutation bought, a save loaded.</summary>
        public static event Action Changed;
        /// <summary>Material earned, and why ("scan", "infection", "burst").</summary>
        public static event Action<int, string> Earned;
        public static event Action<Mutation> Bought;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Owned.Clear();
            spent.Clear();
            Found = 0;
            NearColony = false;
            Changed = null;
            Earned = null;
            Bought = null;
        }

        public static bool Has(string id) => Owned.Contains(id);

        /// <summary>
        /// It's grown and it works for the germ you're playing: a germ's own powers only work for it, the older mutations
        /// work for every germ.
        /// </summary>
        public static bool Works(string id)
        {
            if (!Owned.Contains(id)) return false;
            string own = MutationTree.Find(id)?.Own;
            return own == null || own == PlayerSpecies.CurrentId;
        }

        public static void Earn(int amount, string why)
        {
            if (amount <= 0) return;
            Found += amount;
            Earned?.Invoke(amount, why);
            Changed?.Invoke();
        }

        /// <summary>OtherSpecies: it isn't on the tree of the germ you're playing.</summary>
        public enum Verdict { Ok, Owned, NeedsEarlier, TooExpensive, Unknown, OtherSpecies }

        /// <summary>Whether you can grow <paramref name="id"/> now, as the germ you're playing.</summary>
        public static Verdict Check(string id)
        {
            Mutation m = MutationTree.Find(id);
            if (m == null) return Verdict.Unknown;
            if (Owned.Contains(id)) return Verdict.Owned;
            TreeNode node = MutationTree.Yours.Find(id);
            if (node == null) return Verdict.OtherSpecies;
            if (!Reached(node)) return Verdict.NeedsEarlier;
            return Material < m.Cost ? Verdict.TooExpensive : Verdict.Ok;
        }

        /// <summary>The tree has grown as far as this: it's open from the start, or something it needs is grown.</summary>
        public static bool Reached(TreeNode node)
        {
            if (node.Needs.Length == 0) return true;
            foreach (string n in node.Needs) if (Owned.Contains(n)) return true;
            return false;
        }

        /// <summary>Spend material on a mutation. Permanent: there are no refunds.</summary>
        public static bool Buy(string id)
        {
            if (Check(id) != Verdict.Ok) return false;
            Mutation m = MutationTree.Find(id);
            spent[PlayerSpecies.CurrentId] = SpentBy(PlayerSpecies.CurrentId) + m.Cost;
            Owned.Add(id);
            Bought?.Invoke(m);
            Changed?.Invoke();
            return true;
        }

        /// <summary>
        /// Load a save (or a new game: 0 and nothing), with no events but <see cref="Changed"/>. A save from before each
        /// germ had its own tree has only what was left to spend: what was found is worked out from it, and each germ has
        /// spent what's grown on its own tree, so nobody is worse off.
        /// </summary>
        public static void Restore(int material, IEnumerable<string> owned, int found = -1, IEnumerable<string> spentBy = null)
        {
            Owned.Clear();
            spent.Clear();
            int worth = 0;
            if (owned != null)
                foreach (string id in owned)
                    if (MutationTree.Find(id) is Mutation m && Owned.Add(id)) worth += m.Cost;
            if (found >= 0)
            {
                Found = found;
                if (spentBy != null)
                    foreach (string line in spentBy)
                    {
                        string[] bits = line.Split(':');
                        if (bits.Length == 2 && int.TryParse(bits[1], out int n)) spent[bits[0]] = Mathf.Max(0, n);
                    }
            }
            else
            {
                Found = Mathf.Max(0, material) + worth;
                foreach (SpeciesInfo s in SpeciesCatalog.All)
                {
                    int n = 0;
                    foreach (TreeNode node in MutationTree.For(s.Id).Nodes) if (Owned.Contains(node.Id)) n += MutationTree.Find(node.Id).Cost;
                    spent[s.Id] = n;
                }
            }
            Changed?.Invoke();
        }

        /// <summary>What each germ has spent, as it's saved: "virus:12".</summary>
        public static List<string> SpentLines()
        {
            var lines = new List<string>();
            foreach (KeyValuePair<string, int> p in spent) if (p.Value > 0) lines.Add($"{p.Key}:{p.Value}");
            return lines;
        }

        /// <summary>Tests and dev tools: own these without paying.</summary>
        public static void Grant(params string[] ids)
        {
            foreach (string id in ids)
                if (MutationTree.Find(id) != null) Owned.Add(id);
            Changed?.Invoke();
        }

        // ---- What the mutations do ----

        public static bool HasSpike(ReceptorShape shape) => shape switch
        {
            ReceptorShape.Block => Has(MutationTree.BlockSpike),
            ReceptorShape.Star => Has(MutationTree.StarSpike),
            _ => true,
        };

        public static float LockTime => Has(MutationTree.QuickLock) ? 0.67f : 1f;
        public static int FewerVirions => Has(MutationTree.CrowdEntry) ? 1 : 0;
        public static float CopyDockTime => Has(MutationTree.CrowdEntry) ? 0.6f : 1f;

        public static float BurstAlert => Has(MutationTree.QuietBurst) ? 0.5f : 1f;
        public static float BurstReach => Has(MutationTree.QuietBurst) ? 0.7f : 1f;
        public static float AlarmDelay => Has(MutationTree.SlowAlarm) ? 1.5f : 1f;
        public static float AntibodyEffect => Has(MutationTree.SlickCoat) ? 0.5f : 1f;
        public static float Visibility => Has(MutationTree.Faint) ? 0.75f : 1f;

        public static float SwimSpeed => (Has(MutationTree.StrongTail) ? 1.2f : 1f) * (QuorumOn ? 1.15f : 1f);
        public static float CrawlSpeed => Has(MutationTree.SureGrip) ? 1.25f : 1f;
        public static float CiliaDrag => Has(MutationTree.SureGrip) ? 0.5f : 1f;
        public static int MucusWriggles => Has(MutationTree.SureGrip) ? 4 : 7;
        public static float SpringSpeed => Has(MutationTree.LongSpring) ? 1.5f : 1f;
        /// <summary>Share of a current pushing against you that you still feel.</summary>
        public static float HeadwindShare => Has(MutationTree.AgainstCurrent) ? 0.5f : 1f;

        // The shape-shifter's Disguise branch.
        /// <summary>Seconds the antibodies lose you after a Shift.</summary>
        public static float ShiftLostSeconds => Has(MutationTree.LongShift) ? 7f : 4f;
        /// <summary>Seconds New shape lasts.</summary>
        public static float NewShapeSeconds => Has(MutationTree.LastingShape) ? 30f : 20f;

        // The bacterium's Biofilm branch.
        /// <summary>Seconds of holding E to plant a colony.</summary>
        public static float PlantSeconds => Has(MutationTree.QuickPlanting) ? 1f : 2f;
        /// <summary>Share of the usual time colonies take to grow a size and to bud.</summary>
        public static float GrowthTimeShare => Has(MutationTree.FastGrowth) ? 40f / 60f : 1f;
        /// <summary>Seconds an immune cell takes to scrape a colony down a size.</summary>
        public static float ScrapeSeconds => Has(MutationTree.ToughMats) ? 8f : 4f;
        /// <summary>How far Bloom reaches, m, and the spores each colony throws.</summary>
        public static float BloomRange => Has(MutationTree.WideBloom) ? 45f : 30f;
        public static int BloomSpores => Has(MutationTree.WideBloom) ? 3 : 2;

        // The virus's own.
        /// <summary>Copies a burst cell makes on top of its usual four.</summary>
        public static int ExtraCopies => Works(MutationTree.BigLitter) ? 2 : 0;
        public static int ExtraDecoys => Works(MutationTree.MoreDecoys) ? 2 : 0;
        /// <summary>Seconds an immune cell is dizzy after swallowing a decoy (0 without Popping decoys).</summary>
        public static float DecoyDaze => Works(MutationTree.PoppingDecoys) ? 3f : 0f;
        /// <summary>How much of the usual charge a taken cell gives.</summary>
        public static float CellCharge => Works(MutationTree.StormHunger) ? 2f : 1f;
        /// <summary>The lytic storm's reach and its copies' damage, against the usual.</summary>
        public static float StormReach => Works(MutationTree.BigStorm) ? 1.5f : 1f;
        public static int StormDamage => Works(MutationTree.BigStorm) ? 2 : 1;
        public static int FinisherDamage => Works(MutationTree.SharpTip) ? 2 : 0;
        /// <summary>Copies that follow a finisher in.</summary>
        public static int PackSize => Works(MutationTree.PackHunt) ? 2 : 0;
        /// <summary>Seconds without a hit before a plate builds itself back (0: never).</summary>
        public static float AssemblySeconds => Works(MutationTree.SelfAssembly) ? 20f : 0f;

        // The shape-shifter's own.
        /// <summary>Share of the usual wait between attacks.</summary>
        public static float AttackWait => Works(MutationTree.QuickHands) ? 0.67f : 1f;
        public static bool DodgesTwice => Works(MutationTree.SecondDodge);
        public static bool Ambushes => Works(MutationTree.Ambush);
        /// <summary>Extra damage on the first hit after a perfect dodge.</summary>
        public static int CounterDamage => Works(MutationTree.Counter) ? 4 : 0;
        /// <summary>Share of the usual wait for your skill.</summary>
        public static float SkillShare => Works(MutationTree.QuickShift) ? 0.625f : 1f;
        public static bool LeavesOldSkin => Works(MutationTree.OldSkin);
        /// <summary>Share of the usual presses to break out of a macrophage.</summary>
        public static float BreakFreeShare => Works(MutationTree.SlipOut) ? 0.5f : 1f;
        /// <summary>Seconds nothing sees you after you pop an immune cell.</summary>
        public static float StolenFaceSeconds => Works(MutationTree.StolenFace) ? 4f : 0f;

        // The bacterium's own.
        public static int ExtraPlates => Works(MutationTree.ThickWall) ? 1 : 0;
        /// <summary>How long the slime shield stays up, against the usual.</summary>
        public static float ShieldTime => Works(MutationTree.LongSlime) ? 2f : 1f;
        public static float ShieldDaze => Works(MutationTree.StickySlime) ? 2f : 0f;
        /// <summary>Seconds between plates taken from popped immune cells (0: never).</summary>
        public static float IronSeconds => Works(MutationTree.IronThief) ? 15f : 0f;
        public static float LashExtra => Works(MutationTree.LongLash) ? 1.5f : 0f;
        /// <summary>Health a lashed immune cell loses afterwards, one a second.</summary>
        public static int ToxinTicks => Works(MutationTree.Toxin) ? 3 : 0;
        public static bool PumpsPoison => Works(MutationTree.DrugPump);
        /// <summary>One of your colonies is close by (<see cref="Combat.MutationPowers"/> looks a few times a second).</summary>
        public static bool NearColony { get; set; }
        public const float QuorumRange = 15f;
        private static bool QuorumOn => NearColony && Works(MutationTree.Quorum);
        public static int QuorumDamage => QuorumOn ? 1 : 0;

        /// <summary>The current you feel while swimming with <paramref name="intent"/>: weaker where it pushes against you.</summary>
        public static Vector3 Headwind(Vector3 flow, Vector3 intent, float share)
        {
            if (share >= 1f || intent.sqrMagnitude < 0.0025f) return flow;
            Vector3 dir = intent.normalized;
            float along = Vector3.Dot(flow, dir);
            return along < 0f ? flow - dir * along * (1f - share) : flow;
        }
    }
}
