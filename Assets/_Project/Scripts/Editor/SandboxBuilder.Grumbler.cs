using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 26.3: the Grumbler's room, the stomach boss's arena. A round room off the side of the stomach's body, through
    /// a neck too narrow for it. Three cells sit low and three high, so the acid it brings up loosens some and covers
    /// others, and two coats of mucus on the lower walls are somewhere to sit a flare out.
    /// </summary>
    public static partial class SandboxBuilder
    {
        /// <summary>From the body's centre to the neck: clear of its cells, food pocket, shafts and gate.</summary>
        private static readonly Vector3 GrumbleNeckDir = new Vector3(0.45f, 0.1f, -0.89f).normalized;
        private const float GrumbleRadius = 18f, GrumbleNeckRadius = 3.4f, GrumbleNeckLength = 8f, GrumblerRadius = 3.8f;
        private static Vector3 GrumbleCentre => StomachBody + GrumbleNeckDir * (StomachBodyRadius + GrumbleNeckLength + GrumbleRadius);
        private static readonly Color GrumblerCalm = new(0.78f, 0.6f, 0.88f);
        /// <summary>Grey-box: the macrophage's model in the mast cell's purple. Its own comes with the stomach's art (26.5).</summary>
        private static readonly ImmuneModel GrumblerModel = new("CH_Macrophage", 1.2f, "Character_Grumbler", GrumblerCalm);

        private static void BuildGrumbleRoom(Transform parent, Material wall, Material mucus, Transform coats)
        {
            Vessel("Grumbler's Neck", parent,
                new[] { Mouth(StomachBody, StomachBodyRadius, GrumbleNeckDir, GrumbleNeckRadius), Mouth(GrumbleCentre, GrumbleRadius, -GrumbleNeckDir, GrumbleNeckRadius) },
                new[] { GrumbleNeckRadius, GrumbleNeckRadius }, wall, 0f, 0f, pulse: false);
            Junction("Grumbler's Room", parent, GrumbleCentre, GrumbleRadius, wall, Port(-GrumbleNeckDir, GrumbleNeckRadius, JunctionChamber.PortFlow.None));
            Coat("Grumbler 1", coats, GrumbleCentre, GrumbleRadius, new Vector3(0.93f, -0.3f, 0.2f), mucus);
            Coat("Grumbler 2", coats, GrumbleCentre, GrumbleRadius, new Vector3(-0.9f, -0.3f, -0.3f), mucus);
        }

        private static void BuildGrumbler(Transform room, ImmuneMaterials mats)
        {
            Grumbler boss = ImmuneCellObject<Grumbler>("The Grumbler", room.Find("Immune Cells"), GrumbleCentre, -GrumbleNeckDir, GrumblerRadius,
                GrumblerCalm, mats, GrumblerModel);
            boss.Configure("The Grumbler", new EncyclopediaEntry
            {
                id = "mast-cell", title = "Mast cell",
                whatItIs = "An immune cell that stays put in the tissue, packed with hundreds of tiny parcels of histamine.",
                whatItDoes = "When something sets it off it empties them all at once. It's what makes hay fever itch and sting; in the stomach, histamine also tells the lining to make acid.",
                whatItMeansForYou = "This one is huge and short-tempered. When it swells, the acid is about to come up.",
            }, GrumblerRadius, GrumbleCentre, GrumbleRadius);
        }

        /// <summary>Three low, where a flare covers them, and three high, where it only loosens them.</summary>
        private static void GrumbleCells(System.Action<string, CellType, Vector3, float, float, float, float> cell, CellType mucous, CellType chief, CellType parietal)
        {
            cell("Mucous Cell 10", mucous, GrumbleCentre, GrumbleRadius, 0.55f, -0.45f, -0.7f);
            cell("Chief Cell 4", chief, GrumbleCentre, GrumbleRadius, -0.45f, -0.5f, -0.74f);
            cell("Mucous Cell 11", mucous, GrumbleCentre, GrumbleRadius, 0.35f, -0.5f, 0.8f);
            cell("Parietal Cell 4", parietal, GrumbleCentre, GrumbleRadius, 0.7f, 0.42f, -0.58f);
            cell("Mucous Cell 12", mucous, GrumbleCentre, GrumbleRadius, -0.75f, 0.45f, -0.48f);
            cell("Chief Cell 5", chief, GrumbleCentre, GrumbleRadius, 0.45f, 0.5f, 0.74f);
        }
    }
}
