using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>Something to wear, and what a trader wants for it: coins or sugar.</summary>
    public sealed class Accessory
    {
        public string Id { get; }
        public string Name { get; }
        public int Coins { get; }
        public int Sugar { get; }
        /// <summary>Who gives it to you, for a favour (Phase 39). Null if a trader sells it.</summary>
        public string From { get; }

        public Accessory(string id, string name, string from) : this(id, name, 0) => From = from;

        public Accessory(string id, string name, int coins, int sugar = 0)
        {
            Id = id;
            Name = name;
            Coins = coins;
            Sugar = sugar;
        }
    }

    /// <summary>
    /// The accessories you own and the one you're wearing (Phase 36). They only ever change how you look, never a number
    /// (GDD 3.4), so there's nothing here for a fight to read.
    /// </summary>
    public static class Wardrobe
    {
        public const string Flower = "flower", PartyHat = "party-hat", BowTie = "bow-tie", ChefHat = "chef-hat",
            SantaHat = "santa-hat", TopHat = "top-hat", Crown = "crown", Halo = "halo";
        public const string Bubbles = "bubbles", Headphones = "headphones", Umbrella = "umbrella", Moustache = "moustache",
            JesterHat = "jester-hat", HardHat = "hard-hat", GraduationCap = "graduation-cap";

        /// <summary>Cheapest first; the two that only sugar buys come last.</summary>
        public static readonly IReadOnlyList<Accessory> All = new[]
        {
            new Accessory(Flower, "Flower", 30),
            new Accessory(PartyHat, "Party hat", 45),
            new Accessory(BowTie, "Bow tie", 60),
            new Accessory(ChefHat, "Chef's hat", 80),
            new Accessory(SantaHat, "Santa hat", 100),
            new Accessory(TopHat, "Top hat", 130),
            new Accessory(Crown, "Crown", 0, 8),
            new Accessory(Halo, "Halo", 0, 16),
        };

        /// <summary>Never sold: each is somebody's thanks for a favour (<see cref="Game.FavourBook"/>).</summary>
        public static readonly IReadOnlyList<Accessory> Gifts = new[]
        {
            new Accessory(Bubbles, "Bubble hat", "Puff"),
            new Accessory(Headphones, "Headphones", "Bump"),
            new Accessory(Umbrella, "Umbrella hat", "Yog"),
            new Accessory(Moustache, "Moustache", "Colin"),
            new Accessory(JesterHat, "Two-point hat", "Olive"),
            new Accessory(HardHat, "Hard hat", "Pebble"),
            new Accessory(GraduationCap, "Graduation cap", "Astrid"),
        };

        private static readonly List<string> owned = new();

        public static IReadOnlyList<string> Owned => owned;
        /// <summary>What you're wearing, or null.</summary>
        public static string Worn { get; private set; }
        /// <summary>Bought something, or changed what you wear (or a save loaded).</summary>
        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            owned.Clear();
            Worn = null;
            Changed = null;
        }

        public static Accessory Find(string id)
        {
            foreach (Accessory a in All) if (a.Id == id) return a;
            foreach (Accessory a in Gifts) if (a.Id == id) return a;
            return null;
        }

        public static bool IsGift(string id) => Find(id)?.From != null;

        /// <summary>Somebody gives it to you. It's yours from now on, and you wear what you were wearing.</summary>
        public static void Give(string id)
        {
            if (Find(id) == null || Has(id)) return;
            owned.Add(id);
            Changed?.Invoke();
        }

        public static bool Has(string id) => id != null && owned.Contains(id);

        /// <summary>Pay for it and put it on. False if you have it already or can't pay.</summary>
        public static bool Buy(string id)
        {
            Accessory a = Find(id);
            if (a == null || a.From != null || Has(id) || !Wallet.Pay(a.Coins, a.Sugar)) return false;
            owned.Add(id);
            Worn = id;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Put on something you own, or null to take off what you're wearing.</summary>
        public static bool Wear(string id)
        {
            if (string.IsNullOrEmpty(id)) id = null;
            if (id != null && !Has(id)) return false;
            if (Worn == id) return true;
            Worn = id;
            Changed?.Invoke();
            return true;
        }

        /// <summary>Load a save. Anything this version doesn't know is dropped.</summary>
        public static void Restore(IEnumerable<string> ids, string worn)
        {
            owned.Clear();
            if (ids != null) foreach (string id in ids) if (Find(id) != null && !owned.Contains(id)) owned.Add(id);
            Worn = Has(worn) ? worn : null;
            Changed?.Invoke();
        }
    }
}
