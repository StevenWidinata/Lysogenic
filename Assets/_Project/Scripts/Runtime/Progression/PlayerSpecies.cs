using System;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Which species you're playing, and your ultimate's charge (GDD 3.3). You switch at resting cells. The ultimate
    /// charges by playing (decided 2026-12-09): infecting cells, popping immune cells and slipping past them fill it,
    /// and when it's full you can fire it. Saved by the game session.
    /// </summary>
    public static class PlayerSpecies
    {
        /// <summary>Ultimate charge per cell taken (you or your copies), immune cell popped, immune cell slipped past.</summary>
        public const float ChargePerInfection = 0.1f, ChargePerPop = 0.25f, ChargePerSlipPast = 0.15f;

        public static string CurrentId { get; private set; } = SpeciesCatalog.Virus;
        public static SpeciesInfo Current => SpeciesCatalog.Find(CurrentId);
        /// <summary>0..1; at 1 the ultimate is ready.</summary>
        public static float Charge { get; private set; }
        public static bool UltimateReady => Charge >= 1f;

        /// <summary>Plates the species has on top of (or below) the virus's 5.</summary>
        public static int PlateBonus => Current.Plates - SpeciesCatalog.Find(SpeciesCatalog.Virus).Plates;
        public static float SpeedFactor => Current.Speed;
        /// <summary>
        /// You're the bacterium: you never get inside cells, you plant colonies on walls instead, and you have no spikes
        /// (the body learns your coat).
        /// </summary>
        public static bool BuildsColonies => CurrentId == SpeciesCatalog.Bacterium;

        /// <summary>You switched species, or a save was loaded.</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            CurrentId = SpeciesCatalog.Virus;
            Charge = 0f;
            Changed = null;
        }

        /// <summary>Become <paramref name="id"/>, if it's unlocked at your level and playable. False if not.</summary>
        public static bool Switch(string id)
        {
            if (id == CurrentId || !SpeciesCatalog.CanPlay(id, Experience.Level)) return false;
            CurrentId = id;
            Changed?.Invoke();
            return true;
        }

        public static void AddCharge(float amount)
        {
            if (amount <= 0f) return;
            Charge = Mathf.Min(1f, Charge + amount);
        }

        /// <summary>Use a full charge. False if it isn't full.</summary>
        public static bool SpendCharge()
        {
            if (!UltimateReady) return false;
            Charge = 0f;
            return true;
        }

        /// <summary>Load a save (or a new game): a species you can't play falls back to the virus.</summary>
        public static void Restore(string id, float charge)
        {
            CurrentId = !string.IsNullOrEmpty(id) && SpeciesCatalog.CanPlay(id, Experience.Level) ? id : SpeciesCatalog.Virus;
            Charge = Mathf.Clamp01(charge);
            Changed?.Invoke();
        }
    }
}
