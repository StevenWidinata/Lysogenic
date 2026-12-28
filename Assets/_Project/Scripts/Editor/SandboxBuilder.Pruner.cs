using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 30.3: the Pruner's room, the brain boss's arena, over the cortex through a neck too narrow for it.</summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 PruneNeckDir = new Vector3(-0.26f, 0.95f, -0.16f).normalized;
        private const float PruneRadius = 18f, PruneNeckRadius = 3.4f, PruneNeckLength = 8f, PrunerRadius = 3.8f;
        private static Vector3 PruneCentre => Cortex + PruneNeckDir * (CortexRadius + PruneNeckLength + PruneRadius);
        private static readonly Color PrunerCalm = new(0.95f, 0.72f, 0.5f);
        /// <summary>A microglia grown huge: branches all over, and two arms that end in shears (30.5).</summary>
        private static readonly ImmuneModel PrunerModel = new("CH_Pruner", 1.7f, "Character_Pruner", PrunerCalm);

        private static JunctionChamber BuildPruneRoom(Transform parent, Material wall)
        {
            Vessel("Pruner's Neck", parent,
                new[] { Mouth(Cortex, CortexRadius, PruneNeckDir, PruneNeckRadius), Mouth(PruneCentre, PruneRadius, -PruneNeckDir, PruneNeckRadius) },
                new[] { PruneNeckRadius, PruneNeckRadius }, wall, 0f, 0f, pulse: false);
            return Junction("Pruner's Room", parent, PruneCentre, PruneRadius, wall, Port(-PruneNeckDir, PruneNeckRadius, JunctionChamber.PortFlow.None));
        }

        private static void BuildPruner(Transform r, Palette pal)
        {
            Pruner boss = ImmuneCellObject<Pruner>("The Pruner", r.Find("Immune Cells"), PruneCentre, Vector3.forward, PrunerRadius, PrunerCalm, pal.Immune, PrunerModel);
            boss.Configure("The Pruner", new EncyclopediaEntry
            {
                id = "microglia", title = "Microglia",
                whatItIs = "The brain's own immune cell. It lives in there for good and feels about all the time with thin branches.",
                whatItDoes = "It eats germs and dead cells. As a brain grows, it also prunes connections between neurons, mostly the ones that stay quiet.",
                whatItMeansForYou = "This one is huge, and it prunes whatever doesn't fire. Watch the beads over its head, then tap the same pattern with {Dock}.",
            }, PrunerRadius, PruneCentre, PruneRadius);

            Material skin = GetMaterial("Brain_Prune", new Color(1f, 0.7f, 0.45f, 0.2f), 0.3f);
            MakeTransparent(skin);
            GameObject front = Primitive(PrimitiveType.Sphere, "Pruning", r, PruneCentre, Vector3.one, skin);
            Object.DestroyImmediate(front.GetComponent<Collider>());
            front.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            var sign = new GameObject("What It Fires").transform;
            sign.SetParent(r, false);
            Material bead = GetMaterial("Kidney_Light", Color.white, 0.6f);
            var beads = new Renderer[PrunerMath.MostSpikes];
            for (int i = 0; i < beads.Length; i++)
            {
                GameObject b = Primitive(PrimitiveType.Sphere, $"Spike {i + 1}", sign, Vector3.zero, Vector3.one, bead);
                Object.DestroyImmediate(b.GetComponent<Collider>());
                beads[i] = b.GetComponent<Renderer>();
                beads[i].shadowCastingMode = ShadowCastingMode.Off;
            }
            boss.ConfigureListening(front.transform, sign, beads);
        }
    }
}
