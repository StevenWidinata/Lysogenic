using System;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// What you trade with (Phase 36). Coins come from fights and food chests and pay a trader; sugar crystals are hidden
    /// round the body, one to a place, and buy the things coins can't. Neither makes you stronger: exp and genetic material do.
    /// </summary>
    public static class Wallet
    {
        public const int ChestCoins = 10, AmbushCoins = 15;
        /// <summary>Coins for every point of exp a popped cell pays (a neutrophil: 4, a macrophage: 10).</summary>
        public const float CoinsPerExp = 0.4f;

        public static int Coins { get; private set; }
        public static int Sugar { get; private set; }

        /// <summary>Anything changed: earned, spent or loaded.</summary>
        public static event Action Changed;
        /// <summary>Coins earned, and from what.</summary>
        public static event Action<int, string> Earned;
        /// <summary>A sugar crystal found.</summary>
        public static event Action FoundSugar;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Coins = Sugar = 0;
            Changed = null;
            Earned = null;
            FoundSugar = null;
        }

        /// <summary>Coins for a pop that pays <paramref name="exp"/> (nothing once it pays no exp, so one post can't be farmed).</summary>
        public static int CoinsFor(int exp) => exp <= 0 ? 0 : Mathf.Max(1, Mathf.RoundToInt(exp * CoinsPerExp));

        public static void Earn(int coins, string why)
        {
            if (coins <= 0) return;
            Coins += coins;
            Earned?.Invoke(coins, why);
            Changed?.Invoke();
        }

        public static void AddSugar(int crystals = 1)
        {
            if (crystals <= 0) return;
            Sugar += crystals;
            FoundSugar?.Invoke();
            Changed?.Invoke();
        }

        public static bool CanPay(int coins, int sugar) => coins >= 0 && sugar >= 0 && Coins >= coins && Sugar >= sugar;

        /// <summary>Hand it over. False, and nothing's taken, if you haven't got it.</summary>
        public static bool Pay(int coins, int sugar)
        {
            if (!CanPay(coins, sugar)) return false;
            Coins -= coins;
            Sugar -= sugar;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Load a save (or a new game: nothing).</summary>
        public static void Restore(int coins, int sugar)
        {
            Coins = Mathf.Max(0, coins);
            Sugar = Mathf.Max(0, sugar);
            Changed?.Invoke();
        }
    }
}
