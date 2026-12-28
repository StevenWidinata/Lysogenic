using System;
using System.Collections.Generic;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    public enum BodyPartKind { Hub, Organ, Later }

    /// <summary>How a part of the body looks on the map.</summary>
    public enum BodyPartState { Later, Locked, Open, Infecting, Taken }

    /// <summary>One part of the body map: an organ, the bloodstream hub, or a part that comes after the eight organs.</summary>
    public sealed class BodyPart
    {
        public string Id;
        public string Name;
        public BodyPartKind Kind;
        /// <summary>The zone scene, if it's built in this version.</summary>
        public string Zone;
        /// <summary>The organ that must be finished before this one's gate opens.</summary>
        public string Requires;
        /// <summary>The level its gate needs (GDD 6.11). 0 or 1: any.</summary>
        public int RequiresLevel;
        /// <summary>Cells in it, for its progress when it isn't loaded.</summary>
        public int TotalCells;
        public string Blurb;
        /// <summary>Its shapes on the figure: ellipses as centre and half-size, in figure units (200 wide, 420 tall).</summary>
        public Rect[] Shapes;

        public bool Built => !string.IsNullOrEmpty(Zone);
    }

    /// <summary>
    /// The whole person as the body map shows it: the bloodstream, the eight organs and the parts after them, with
    /// where each sits on the figure. The figure faces you, so the host's left is on your right. Pure data and rules.
    /// </summary>
    public static class BodyAtlas
    {
        public const float FigureWidth = 200f, FigureHeight = 420f;
        public const string Bloodstream = "Bloodstream", Lungs = "Lungs", Heart = "Heart", Stomach = "Stomach", Intestines = "Intestines", Liver = "Liver", Kidneys = "Kidneys", Brain = "Brain";

        private static Rect E(float x, float y, float rx, float ry) => new(x, y, rx, ry);

        private static readonly List<BodyPart> Parts = new()
        {
            // Drawn in this order (later parts and big organs first), so small ones sit on top.
            Later("Skin and hands", "Skin is a tough wall against germs, but a scrape lets them in. Washing hands sweeps them away.",
                E(23f, 300f, 13f, 13f), E(177f, 300f, 13f, 13f)),
            Later("Feet", "Warm and sweaty inside socks: a favourite place for fungi.", E(60f, 406f, 14f, 8f), E(140f, 406f, 14f, 8f)),
            new BodyPart
            {
                Id = Brain, Name = "Brain", Kind = BodyPartKind.Organ, Zone = "Zone_Brain", Requires = Kidneys, RequiresLevel = LevelMath.BrainGateLevel,
                Blurb = "It runs everything the body does, guarded by a tight wall called the blood-brain barrier.",
                Shapes = new[] { E(100f, 36f, 25f, 17f) },
            },
            Later("Eyes", "Tears and blinking wash them clean, flushing germs away.", E(88f, 54f, 5f, 4f), E(112f, 54f, 5f, 4f)),
            Later("Nose", "Hairs and mucus catch germs in the air you breathe, and a sneeze blasts them out.", E(100f, 64f, 5f, 6f)),
            Later("Mouth", "Saliva has proteins that fight germs. It's the way in for food, and for plenty of germs too.", E(100f, 75f, 10f, 4f)),
            new BodyPart
            {
                Id = Intestines, Name = "Intestines", Kind = BodyPartKind.Organ, Zone = "Zone_Intestines", Requires = Stomach, RequiresLevel = LevelMath.IntestinesGateLevel,
                Blurb = "A long folded tube where food is broken down and taken into the blood. Trillions of helpful bacteria live there.",
                Shapes = new[] { E(100f, 236f, 27f, 17f) },
            },
            new BodyPart
            {
                Id = Kidneys, Name = "Kidneys", Kind = BodyPartKind.Organ, Zone = "Zone_Kidneys", Requires = Liver, RequiresLevel = LevelMath.KidneysGateLevel,
                Blurb = "Two bean-shaped filters that clean the blood and make urine.",
                Shapes = new[] { E(82f, 214f, 6f, 9f), E(118f, 214f, 6f, 9f) },
            },
            new BodyPart
            {
                Id = Liver, Name = "Liver", Kind = BodyPartKind.Organ, Zone = "Zone_Liver", Requires = Intestines, RequiresLevel = LevelMath.LiverGateLevel,
                Blurb = "The body's chemical factory: it cleans the blood, stores energy and breaks down medicines.",
                Shapes = new[] { E(84f, 196f, 22f, 11f) },
            },
            new BodyPart
            {
                Id = Stomach, Name = "Stomach", Kind = BodyPartKind.Organ, Zone = "Zone_Stomach", Requires = Heart, RequiresLevel = LevelMath.StomachGateLevel,
                Blurb = "A stretchy bag of muscle that churns food in strong acid. A coat of mucus stops it digesting itself.",
                Shapes = new[] { E(117f, 199f, 13f, 12f) },
            },
            new BodyPart
            {
                Id = Lungs, Name = "Lungs", Kind = BodyPartKind.Organ, Zone = "Zone_Lungs", TotalCells = 23,
                Blurb = "Two spongy organs that swap the air: oxygen in, carbon dioxide out, about 20,000 breaths a day.",
                Shapes = new[] { E(80f, 147f, 18f, 30f), E(120f, 147f, 18f, 30f) },
            },
            new BodyPart
            {
                Id = Heart, Name = "Heart", Kind = BodyPartKind.Organ, Zone = "Zone_Heart", Requires = Lungs, RequiresLevel = LevelMath.HeartGateLevel,
                Blurb = "A muscle about the size of a fist that pumps blood round the body, roughly once a second.",
                Shapes = new[] { E(107f, 162f, 10f, 11f) },
            },
            new BodyPart
            {
                Id = Bloodstream, Name = "Bloodstream", Kind = BodyPartKind.Hub, Zone = "Zone_Bloodstream",
                Blurb = "About five litres of blood loop round the body, carrying oxygen, food and immune cells everywhere. It joins every organ.",
                Shapes = new[] { E(100f, 118f, 7f, 7f) },
            },
        };

        public static IReadOnlyList<BodyPart> All => Parts;

        public static BodyPart Find(string id)
        {
            foreach (BodyPart p in Parts) if (p.Id == id) return p;
            return null;
        }

        /// <summary>The part a zone scene belongs to, or null.</summary>
        public static BodyPart ForZone(string zone)
        {
            if (string.IsNullOrEmpty(zone)) return null;
            foreach (BodyPart p in Parts) if (p.Zone == zone) return p;
            return null;
        }

        /// <summary>How <paramref name="part"/> shows, with <paramref name="exp"/> exp earned (for its gate's level).</summary>
        public static BodyPartState StateOf(BodyPart part, Func<string, bool> finished, int taken, int exp)
        {
            if (part.Kind == BodyPartKind.Later) return BodyPartState.Later;
            if (part.Kind == BodyPartKind.Hub) return BodyPartState.Open;
            if (finished(part.Id)) return BodyPartState.Taken;
            if (!string.IsNullOrEmpty(part.Requires) && !GateRule.IsOpen(finished(part.Requires), part.RequiresLevel, exp)) return BodyPartState.Locked;
            if (!part.Built && string.IsNullOrEmpty(part.Requires)) return BodyPartState.Locked;
            return taken > 0 ? BodyPartState.Infecting : BodyPartState.Open;
        }

        /// <summary>The line under the name: where it stands and, if it's shut, what opens it.</summary>
        public static string StatusLine(BodyPart part, BodyPartState state, Func<string, bool> finished, int exp)
        {
            switch (state)
            {
                case BodyPartState.Later: return "Later: after the eight organs.";
                case BodyPartState.Taken: return "Taken over.";
                case BodyPartState.Locked:
                    if (!string.IsNullOrEmpty(part.Requires))
                    {
                        string organ = Find(part.Requires)?.Name.ToLowerInvariant() ?? part.Requires.ToLowerInvariant();
                        string missing = GateRule.Missing(organ, finished(part.Requires), part.RequiresLevel, exp);
                        if (missing != null) return $"Locked. {GateRule.Capitalised(missing)} to open its gate.";
                    }
                    return "Locked. It opens later in the journey.";
                case BodyPartState.Infecting: return "Being infected.";
                default:
                    if (part.Kind == BodyPartKind.Hub) return "Open. It joins every organ.";
                    return part.Built ? "Open." : $"Its gate is open, but the {part.Name.ToLowerInvariant()} isn't in this version yet.";
            }
        }

        /// <summary>
        /// "8 of 17 cells infected (47%)", or with the bacterium's colonies "8 of 17 cells infected, colonies worth 3
        /// more (65%)"; null for parts with no cells to count.
        /// </summary>
        public static string ProgressLine(int taken, int total, int colonyPoints = 0)
        {
            if (total <= 0) return null;
            int pct = Mathf.RoundToInt(100f * ColonyMath.Share(taken, colonyPoints, total));
            if (colonyPoints <= 0) return $"{taken} of {total} cells infected ({pct}%)";
            return $"{taken} of {total} cells infected, colonies worth {colonyPoints} more ({pct}%)";
        }

        private static BodyPart Organ(string name, string zone, string blurb, params Rect[] shapes) =>
            new() { Id = name, Name = name, Kind = BodyPartKind.Organ, Zone = zone, Blurb = blurb, Shapes = shapes };

        private static BodyPart Later(string name, string blurb, params Rect[] shapes) =>
            new() { Id = name, Name = name, Kind = BodyPartKind.Later, Blurb = blurb, Shapes = shapes };
    }
}
