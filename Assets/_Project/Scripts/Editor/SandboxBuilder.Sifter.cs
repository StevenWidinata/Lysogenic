using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 29.3: the Sifter's room, the kidney boss's arena, under the glomerulus through a neck too narrow for it.</summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 SiftNeckDir = new Vector3(0.35f, -0.9f, -0.25f).normalized;
        private const float SiftRadius = 18f, SiftNeckRadius = 3.4f, SiftNeckLength = 8f, SifterRadius = 3.8f;
        private static Vector3 SiftCentre => Glomerulus + SiftNeckDir * (GlomerulusRadius + SiftNeckLength + SiftRadius);
        private static readonly Color SifterCalm = new(0.62f, 0.58f, 0.9f);
        /// <summary>A mesangial cell: arms that hold two loops of blood vessel together, and a sieve on its head (29.5, docs/art/kidney.blend).</summary>
        private static readonly ImmuneModel SifterModel = new("CH_Sifter", 1.5f, "Character_Sifter", SifterCalm);

        private static JunctionChamber BuildSiftRoom(Transform parent, Material wall)
        {
            Vessel("Sifter's Neck", parent,
                new[] { Mouth(Glomerulus, GlomerulusRadius, SiftNeckDir, SiftNeckRadius), Mouth(SiftCentre, SiftRadius, -SiftNeckDir, SiftNeckRadius) },
                new[] { SiftNeckRadius, SiftNeckRadius }, wall, 0f, 0f, pulse: false);
            return Junction("Sifter's Room", parent, SiftCentre, SiftRadius, wall, Port(-SiftNeckDir, SiftNeckRadius, JunctionChamber.PortFlow.None));
        }

        private static void BuildSifter(Transform r, Palette pal)
        {
            Sifter boss = ImmuneCellObject<Sifter>("The Sifter", r.Find("Immune Cells"), SiftCentre, Vector3.forward, SifterRadius, SifterCalm, pal.Immune, SifterModel);
            boss.Configure("The Sifter", new EncyclopediaEntry
            {
                id = "mesangial-cell", title = "Mesangial cell",
                whatItIs = "A cell that sits between the tiny blood vessels of the kidney's filter and holds them together.",
                whatItDoes = "It can tighten like a muscle, which changes how much blood gets filtered, and it eats what gets stuck in the filter.",
                whatItMeansForYou = "This one is huge, and it sorts by size: the rings over its head show whether each wave spares the small or the big. Change with {SwapSpike}.",
            }, SifterRadius, SiftCentre, SiftRadius);

            Material skin = GetMaterial("Kidney_Wave", new Color(0.8f, 0.72f, 1f, 0.2f), 0.3f);
            MakeTransparent(skin);
            GameObject front = Primitive(PrimitiveType.Sphere, "Wave", r, SiftCentre, Vector3.one, skin);
            Object.DestroyImmediate(front.GetComponent<Collider>());
            front.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var signs = new GameObject("Its Order").transform;
            signs.SetParent(r, false);
            Material bead = GetMaterial("Kidney_Light", Color.white, 0.6f);
            var rings = new Transform[SifterMath.MostWaves];
            for (int i = 0; i < rings.Length; i++)
            {
                rings[i] = new GameObject($"Ring {i + 1}").transform;
                rings[i].SetParent(signs, false);
                for (int k = 0; k < 8; k++)
                {
                    GameObject b = Primitive(PrimitiveType.Sphere, $"Bead {k + 1}", rings[i], Vector3.zero, Vector3.one * 0.3f, bead);
                    Object.DestroyImmediate(b.GetComponent<Collider>());
                    b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
            }
            boss.ConfigureWaves(front.transform, rings);
        }
    }
}
