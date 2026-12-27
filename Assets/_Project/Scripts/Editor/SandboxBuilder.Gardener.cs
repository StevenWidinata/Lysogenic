using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 27.4: the Gardener's crypt, the gut boss's arena. A round room off the ileum, through a neck too narrow for
    /// it, with three patches of Squatters to shelter in, two of Locals to win over, six cells and a phage of its own.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 CryptNeckDir = new Vector3(0.05f, -0.4f, 0.92f).normalized;
        private const float CryptRadius = 18f, CryptNeckRadius = 3.4f, CryptNeckLength = 8f, GardenerRadius = 3.8f;
        private static Vector3 CryptCentre => Ileum + CryptNeckDir * (IleumRadius + CryptNeckLength + CryptRadius);
        private static readonly Color GardenerCalm = new(0.52f, 0.82f, 0.7f);
        /// <summary>A Paneth cell: wide at the foot, its grains crowded at the crown (27.6, docs/art/gut.blend).</summary>
        private static readonly ImmuneModel GardenerModel = new("CH_Gardener", 1.3f, "Character_Gardener", GardenerCalm);

        private static JunctionChamber BuildCrypt(Transform parent, Material wall)
        {
            Vessel("Gardener's Neck", parent,
                new[] { Mouth(Ileum, IleumRadius, CryptNeckDir, CryptNeckRadius), Mouth(CryptCentre, CryptRadius, -CryptNeckDir, CryptNeckRadius) },
                new[] { CryptNeckRadius, CryptNeckRadius }, wall, 0f, 0f, pulse: false);
            return Junction("Gardener's Crypt", parent, CryptCentre, CryptRadius, wall, Port(-CryptNeckDir, CryptNeckRadius, JunctionChamber.PortFlow.None));
        }

        /// <summary>Where its patches are, as directions from the middle: Squatters spread round, so one is never far.</summary>
        private static readonly (GutCrowd.Side side, Vector3 dir)[] CryptCrowds =
        {
            (GutCrowd.Side.Squatters, new Vector3(0.95f, 0.1f, 0.2f)), (GutCrowd.Side.Squatters, new Vector3(-0.85f, -0.35f, 0.4f)),
            (GutCrowd.Side.Squatters, new Vector3(-0.1f, 0.95f, 0.2f)), (GutCrowd.Side.Locals, new Vector3(0.25f, -0.85f, 0.45f)),
            (GutCrowd.Side.Locals, new Vector3(-0.55f, 0.35f, 0.76f)),
        };

        private static void BuildGardener(Transform r, Transform hosts, Palette pal)
        {
            (CellType lining, CellType goblet, CellType tuft, CellType door) = GutCellTypes();
            void Cell(string name, CellType t, float x, float y, float z)
            {
                Vector3 dir = new Vector3(x, y, z).normalized;
                HostCellObject(name, hosts, CryptCentre + dir * (CryptRadius - GutCellSunk), -dir, t, pal.Cells, 0f, 0f);
            }
            Cell("Enterocyte 7", lining, 0.6f, 0.65f, -0.45f);
            Cell("Enterocyte 8", lining, -0.65f, 0.55f, -0.5f);
            Cell("Goblet Cell 6", goblet, 0.7f, -0.5f, -0.5f);
            Cell("Tuft Cell 4", tuft, -0.6f, -0.65f, -0.45f);
            Cell("M Cell 4", door, 0.45f, 0.35f, 0.82f);
            Cell("Goblet Cell 7", goblet, -0.35f, -0.4f, 0.85f);

            Gardener boss = ImmuneCellObject<Gardener>("The Gardener", r.Find("Immune Cells"), CryptCentre, -CryptNeckDir, GardenerRadius, GardenerCalm, pal.Immune, GardenerModel);
            boss.Configure("The Gardener", new EncyclopediaEntry
            {
                id = "paneth-cell", title = "Paneth cell",
                whatItIs = "A cell at the bottom of the small intestine's crypts, packed with big grains of germ-killing proteins.",
                whatItDoes = "It lets the grains go when bacteria come near, which keeps the crypts almost clear of them and guards the stem cells beside it.",
                whatItMeansForYou = "This one is huge. When it swells, it's about to spray the whole room, and only the Squatters can take that for you.",
            }, GardenerRadius, CryptCentre, CryptRadius);

            Material mist = GetMaterial("Gut_Spray", new Color(0.75f, 1f, 0.86f, 0.22f), 0.3f);
            MakeTransparent(mist);
            GameObject cloud = Primitive(PrimitiveType.Sphere, "Spray", r, CryptCentre, Vector3.one, mist);
            Object.DestroyImmediate(cloud.GetComponent<Collider>());
            cloud.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            boss.ConfigureCloud(cloud.transform);
        }
    }
}
