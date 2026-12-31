using System.Collections.Generic;

namespace Lysogenic.Progression
{
    /// <summary>A species' basic attack (left click).</summary>
    public enum BasicAttack
    {
        /// <summary>The virus: a short dash that hits with your spike, each spike its own way.</summary>
        SpikeRam,
        /// <summary>The shape-shifter: a faster, shorter dash for a point of damage, the same with every spike.</summary>
        QuickJab,
        /// <summary>The bacterium: a wide whip of its flagellum (Phase 16.3).</summary>
        TailLash,
    }

    /// <summary>One playable germ: the level that unlocks it, its stats and its two abilities (GDD 3.3).</summary>
    public sealed class SpeciesInfo
    {
        public string Id;
        public string Name;
        public int UnlockLevel;
        public BasicAttack Attack;
        /// <summary>The basic attack's name, for the HUD.</summary>
        public string AttackName => Attack switch
        {
            BasicAttack.QuickJab => "Quick jab",
            BasicAttack.TailLash => "Tail lash",
            _ => "Spike ram",
        };
        /// <summary>Shell plates before any from levels.</summary>
        public int Plates;
        /// <summary>Swim and crawl speed, times the virus's.</summary>
        public float Speed;
        /// <summary>What the attack, the skill and the ultimate do, for the Esc menu's germs page.</summary>
        public string AttackText, SkillText, UltimateText;
        public string Skill;
        /// <summary>Seconds before the skill can be used again.</summary>
        public float SkillCooldown;
        public string Ultimate;
        /// <summary>Playable in this version (the others arrive during Phase 16).</summary>
        public bool Built;
        public string Feel;
    }

    /// <summary>
    /// The slice's playable species, the level each unlocks at and their stats (GDD 3.3 and 6.11). Your level
    /// belongs to you, not the species, so an unlock never goes away. Starting values, tuned in playtests.
    /// </summary>
    public static class SpeciesCatalog
    {
        public const string Virus = "virus", ShapeShifter = "shape-shifter", Bacterium = "bacterium";

        private static readonly List<SpeciesInfo> Species = new()
        {
            new SpeciesInfo
            {
                Id = Virus, Name = "The virus", UnlockLevel = 1, Plates = 5, Speed = 1f,
                Skill = "Decoys", SkillCooldown = 12f, Ultimate = "Lytic storm", Built = true, Feel = "the all-rounder",
                AttackText = "Lunges spike first. The spike you wear changes how it hits.",
                SkillText = "Sheds decoys that immune cells chase instead of you.",
                UltimateText = "Bursts every sleeping cell near you and sends all your copies on the attack. Loud.",
            },
            // Unlock levels decided 2026-12-09: both are reachable in the slice (the heart gate itself needs level 5).
            new SpeciesInfo
            {
                Id = ShapeShifter, Name = "The shape-shifter", UnlockLevel = 3, Plates = 4, Speed = 1.25f, Attack = BasicAttack.QuickJab,
                Skill = "Shift", SkillCooldown = 8f, Ultimate = "New shape", Built = true, Feel = "fast but fragile",
                AttackText = "A short, fast stab that hits as you click.",
                SkillText = "Changes your spike, so antibodies let go and lose you for a moment.",
                UltimateText = "A whole new shape. For 20 seconds antibodies and T cells don't know you or your cells.",
            },
            // Based on Pseudomonas aeruginosa (decided 2026-12-09): a whip-like flagellum and slimy biofilms.
            new SpeciesInfo
            {
                Id = Bacterium, Name = "The bacterium", UnlockLevel = 5, Plates = 6, Speed = 0.85f, Attack = BasicAttack.TailLash,
                Skill = "Slime shield", SkillCooldown = 10f, Ultimate = "Bloom", Built = true, Feel = "tough and spreading",
                AttackText = "Whips its tail and hits everything in front.",
                SkillText = "A coat of slime that stops the next hit.",
                UltimateText = "Every colony near you grows and throws out new ones. Loud, and it needs a colony close by.",
            },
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

        /// <summary>Unlocked at <paramref name="level"/> and playable in this version.</summary>
        public static bool CanPlay(string id, int level) => IsUnlocked(id, level) && Find(id).Built;

        /// <summary>The next species after <paramref name="id"/> you can play at <paramref name="level"/>, wrapping round (itself if none).</summary>
        public static string Next(string id, int level)
        {
            int at = Species.FindIndex(s => s.Id == id);
            for (int k = 1; k <= Species.Count; k++)
            {
                SpeciesInfo s = Species[(at + k + Species.Count) % Species.Count];
                if (CanPlay(s.Id, level)) return s.Id;
            }
            return id;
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
