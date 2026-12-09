using System.Collections.Generic;

namespace Lysogenic.Progression
{
    /// <summary>One playable germ and the level that unlocks it.</summary>
    public sealed class SpeciesInfo
    {
        public string Id;
        public string Name;
        public int UnlockLevel;
    }

    /// <summary>
    /// The slice's playable species and the level each unlocks at (GDD 3.3 and 6.11). Your level belongs to you, not
    /// the species, so an unlock never goes away. Only the current virus is playable until Phase 16 adds the others
    /// and the choice at resting cells; until then this just holds the numbers. Starting values, tuned in playtests.
    /// </summary>
    public static class SpeciesCatalog
    {
        public const string Virus = "virus", ShapeShifter = "shape-shifter", Bacterium = "bacterium";

        private static readonly List<SpeciesInfo> Species = new()
        {
            new SpeciesInfo { Id = Virus, Name = "The virus", UnlockLevel = 1 },
            // Decided 2026-12-09: both are reachable in the slice (the heart gate itself needs level 5).
            new SpeciesInfo { Id = ShapeShifter, Name = "The shape-shifter", UnlockLevel = 3 },
            new SpeciesInfo { Id = Bacterium, Name = "The bacterium", UnlockLevel = 5 },
        };

        public static IReadOnlyList<SpeciesInfo> All => Species;

        public static SpeciesInfo Find(string id)
        {
            foreach (SpeciesInfo s in Species) if (s.Id == id) return s;
            return null;
        }

        public static bool IsUnlocked(string id, int level)
        {
            SpeciesInfo s = Find(id);
            return s != null && level >= s.UnlockLevel;
        }

        /// <summary>Species that unlock exactly at <paramref name="level"/> (for a note on levelling up, later).</summary>
        public static List<SpeciesInfo> UnlockedAt(int level)
        {
            var list = new List<SpeciesInfo>();
            foreach (SpeciesInfo s in Species) if (s.UnlockLevel == level && level > 1) list.Add(s);
            return list;
        }
    }
}
