using System;
using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A food chest (GDD 6.11): a pocket of one nutrient tucked into a side passage. Latch on and hold Dock for about
    /// two seconds to absorb it (you can't move meanwhile; see <c>DockingController</c>). Each nutrient has one job:
    /// sugar gives exp, iron mends every cracked shell plate, fat gives genetic material. Once absorbed it stays an
    /// empty husk, and that's saved.
    /// </summary>
    public sealed class FoodChest : MonoBehaviour
    {
        public enum Nutrient { Sugar, Iron, Fat }

        /// <summary>Exp in a sugar chest: a bit more than popping a neutrophil.</summary>
        public const int SugarExp = 15;
        /// <summary>Genetic material in a fat chest: about two bursts' worth.</summary>
        public const int FatMaterial = 4;

        private static readonly List<FoodChest> AllChests = new();

        [SerializeField] private Nutrient nutrient;
        [Tooltip("On the surface, facing out: where you latch on.")]
        [SerializeField] private Transform mouth;
        [Tooltip("The nutrient itself: shrinks as you absorb it, gone once you have.")]
        [SerializeField] private Transform food;
        [SerializeField] private Renderer husk;
        [SerializeField] private Material fullMaterial;
        [SerializeField] private Material emptyMaterial;

        private Vector3 foodScale = Vector3.one;

        /// <summary>Sugar and fat pay this many times over (2 once the stomach is yours, 26.4).</summary>
        public static int Worth { get; set; } = 1;

        public static IReadOnlyList<FoodChest> All => AllChests;
        /// <summary>A chest was absorbed (not when a save marks it empty).</summary>
        public static event Action<FoodChest> Absorbed;

        public Nutrient Kind => nutrient;
        public bool IsEmpty { get; private set; }
        public Transform Mouth => mouth;
        /// <summary>Where you're held while absorbing: just outside the mouth.</summary>
        public Vector3 LatchPoint => mouth.position + mouth.forward * 0.9f;
        public string DisplayName => $"{nutrient} chest";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllChests.Clear();
            Absorbed = null;
        }

        public void Configure(Nutrient kind, Transform mouthPoint, Transform foodBody, Renderer huskRenderer, Material full, Material empty)
        {
            nutrient = kind;
            mouth = mouthPoint;
            food = foodBody;
            husk = huskRenderer;
            fullMaterial = full;
            emptyMaterial = empty;
            if (food != null) foodScale = food.localScale;
        }

        private void Awake()
        {
            if (food != null) foodScale = food.localScale;
            Show();
        }

        private void OnEnable() => AllChests.Add(this);
        private void OnDisable() => AllChests.Remove(this);

        /// <summary>What it does, for the prompt.</summary>
        public string Effect => nutrient switch
        {
            Nutrient.Sugar => $"{SugarExp * Worth} exp",
            Nutrient.Iron => "mends every cracked shell plate",
            _ => $"{FatMaterial * Worth} genetic material",
        };

        /// <summary>0..1 of the way through absorbing it: the nutrient shrinks.</summary>
        public void ShowDrain(float amount)
        {
            if (IsEmpty || food == null) return;
            food.localScale = foodScale * Mathf.Lerp(1f, 0.35f, Mathf.Clamp01(amount));
        }

        /// <summary>
        /// Absorbed: its nutrient does its job (iron mends <paramref name="plates"/>) and it's empty from now on.
        /// False if it already was.
        /// </summary>
        public bool Absorb(ShellPlates plates)
        {
            if (IsEmpty) return false;
            IsEmpty = true;
            switch (nutrient)
            {
                case Nutrient.Sugar: Experience.Gain(SugarExp * Worth, "sugar"); break;
                case Nutrient.Iron: if (plates != null) plates.RefillAll(); break;
                case Nutrient.Fat: Genome.Earn(FatMaterial * Worth, "fat"); break;
            }
            Wallet.Earn(Wallet.ChestCoins, "chest");
            Show();
            Absorbed?.Invoke(this);
            return true;
        }

        /// <summary>Loading a save: empty or full, with no reward.</summary>
        public void SetEmpty(bool empty)
        {
            IsEmpty = empty;
            Show();
        }

        /// <summary>The full chest whose mouth is nearest <paramref name="position"/>, within <paramref name="reach"/>.</summary>
        public static FoodChest Nearest(Vector3 position, float reach, out float distance)
        {
            FoodChest best = null;
            float bestSq = reach * reach;
            foreach (FoodChest c in AllChests)
            {
                if (c.IsEmpty || c.mouth == null) continue;
                float sq = (c.LatchPoint - position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            distance = best != null ? Mathf.Sqrt(bestSq) : float.MaxValue;
            return best;
        }

        private void Show()
        {
            if (food != null)
            {
                food.gameObject.SetActive(!IsEmpty);
                if (!IsEmpty) food.localScale = foodScale;
            }
            Material m = IsEmpty ? emptyMaterial : fullMaterial;
            if (husk != null && m != null) husk.sharedMaterial = m;
        }
    }
}
