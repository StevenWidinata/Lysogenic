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

        public static int Material { get; private set; }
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
            Material = 0;
            Changed = null;
            Earned = null;
            Bought = null;
        }

        public static bool Has(string id) => Owned.Contains(id);

        public static void Earn(int amount, string why)
        {
            if (amount <= 0) return;
            Material += amount;
            Earned?.Invoke(amount, why);
            Changed?.Invoke();
        }

        /// <summary>OtherSpecies: it's in another species' own branch, so it can't be bought as the one you're playing.</summary>
        public enum Verdict { Ok, Owned, NeedsEarlier, TooExpensive, Unknown, OtherSpecies }

        /// <summary>Whether you can grow <paramref name="id"/> now, as the species you're playing.</summary>
        public static Verdict Check(string id)
        {
            Mutation m = MutationTree.Find(id);
            if (m == null) return Verdict.Unknown;
            if (Owned.Contains(id)) return Verdict.Owned;
            Branch? branch = MutationTree.BranchFor(id, PlayerSpecies.CurrentId);
            if (branch == null) return Verdict.OtherSpecies;
            int tier = MutationTree.TierIn(branch.Value, id);
            if (tier > 0 && !Owned.Contains(MutationTree.At(branch.Value, tier - 1).Id)) return Verdict.NeedsEarlier;
            if (Material < m.Cost) return Verdict.TooExpensive;
            return Verdict.Ok;
        }

        /// <summary>Spend material on a mutation. Permanent: there are no refunds.</summary>
        public static bool Buy(string id)
        {
            if (Check(id) != Verdict.Ok) return false;
            Mutation m = MutationTree.Find(id);
            Material -= m.Cost;
            Owned.Add(id);
            Bought?.Invoke(m);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Load a save (or a new game: 0 and nothing), with no events but <see cref="Changed"/>.</summary>
        public static void Restore(int material, IEnumerable<string> owned)
        {
            Material = Mathf.Max(0, material);
            Owned.Clear();
            if (owned != null)
                foreach (string id in owned)
                    if (MutationTree.Find(id) != null) Owned.Add(id);
            Changed?.Invoke();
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

        public static float SwimSpeed => Has(MutationTree.StrongTail) ? 1.2f : 1f;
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
