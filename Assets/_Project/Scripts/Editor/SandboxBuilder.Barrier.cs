using Lysogenic.Game;
using Lysogenic.Infection;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 30.4: the blood-brain barrier across the vein out of the cortex, its seams and the microglia in front. Its pieces are modelled in docs/art/brain.blend.</summary>
    public static partial class SandboxBuilder
    {
        private static void BuildBarrier(Transform r, Zone zone)
        {
            Vector3 dir = (Sinus - Cortex).normalized, at = Mouth(Cortex, CortexRadius, dir, Nerve) + dir * 1f;
            var root = new GameObject("The Barrier");
            root.transform.SetParent(r, false);

            Material skin = GetMaterial("Brain_Barrier", new Color(0.86f, 0.36f, 0.42f), 0.5f);
            GameObject wall = Primitive(PrimitiveType.Cylinder, "Blood-Brain Barrier", root.transform, at, new Vector3(Nerve * 2.3f, 0.25f, Nerve * 2.3f), skin);
            wall.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            // A cylinder's own collider is a capsule, which would bulge.
            Object.DestroyImmediate(wall.GetComponent<Collider>());
            wall.AddComponent<MeshCollider>().convex = true;
            // Four flat cells side by side: the cylinder is only there to swim into.
            Object.DestroyImmediate(wall.GetComponent<MeshRenderer>());
            GameObject cells = KitPiece("SK_BarrierCells", wall.transform, at, wall.transform.rotation, Vector3.one, skin, BrainKitDir);
            cells.transform.localRotation = Quaternion.identity;
            cells.transform.localScale = new Vector3(0.5f, 13f, 0.5f);

            Material thread = GetMaterial("Brain_Seam", new Color(1f, 0.85f, 0.45f), 0.9f);
            var seams = new GameObject[BrainRunMath.Seams];
            for (int i = 0; i < seams.Length; i++)
            {
                Vector3 side = wall.transform.right * ((i - 1) * 2.4f);
                seams[i] = KitPiece("SK_Seam", root.transform, at - dir * 0.25f + side, Quaternion.LookRotation(wall.transform.forward, dir),
                    new Vector3(1.1f, 1.1f, i == 1 ? 8.2f : 6.8f), thread, BrainKitDir);
                seams[i].name = $"Seam {i + 1}";
            }

            // Small microglia: round, with thin branches every way.
            Material body = GetMaterial("Character_Pruner", PrunerCalm, 0.55f);
            var guards = new Transform[BrainRunMath.MostGuards];
            for (int i = 0; i < guards.Length; i++)
            {
                guards[i] = new GameObject($"Microglia {i + 1}").transform;
                guards[i].SetParent(root.transform, false);
                guards[i].position = at - dir * BrainRunMath.GuardsOff;
                KitPiece("SK_Microglia", guards[i], guards[i].position, Quaternion.identity, Vector3.one, body, BrainKitDir);
            }

            Material light = GetMaterial("Brain_Signal", new Color(0.93f, 0.97f, 1f, 0.6f), 0.9f);
            MakeTransparent(light);
            GameObject halo = Primitive(PrimitiveType.Sphere, "Your Spark", root.transform, at, Vector3.one * 2f, light);
            Object.DestroyImmediate(halo.GetComponent<Collider>());
            halo.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;

            root.AddComponent<BrainRun>().Configure(zone, wall.transform, seams, guards, halo.transform);
        }
    }
}
