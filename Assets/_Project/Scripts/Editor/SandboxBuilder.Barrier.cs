using Lysogenic.Game;
using Lysogenic.Infection;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 30.4: the blood-brain barrier across the vein out of the cortex, its seams and the microglia in front, in grey-box.</summary>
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

            Material thread = GetMaterial("Brain_Seam", new Color(1f, 0.85f, 0.45f), 0.9f);
            var seams = new GameObject[BrainRunMath.Seams];
            for (int i = 0; i < seams.Length; i++)
            {
                Vector3 side = wall.transform.right * ((i - 1) * 2.4f);
                seams[i] = Primitive(PrimitiveType.Capsule, $"Seam {i + 1}", root.transform, at - dir * 0.35f + side, new Vector3(0.45f, i == 1 ? 4f : 3.2f, 0.45f), thread);
                seams[i].transform.rotation = Quaternion.LookRotation(dir, wall.transform.forward);
                Object.DestroyImmediate(seams[i].GetComponent<Collider>());
            }

            // Small microglia: a round body with thin branches every way.
            Material body = GetMaterial("Character_Pruner", PrunerCalm, 0.55f);
            var guards = new Transform[BrainRunMath.MostGuards];
            for (int i = 0; i < guards.Length; i++)
            {
                guards[i] = new GameObject($"Microglia {i + 1}").transform;
                guards[i].SetParent(root.transform, false);
                guards[i].position = at - dir * BrainRunMath.GuardsOff;
                void Part(PrimitiveType type, string name, Vector3 off, Vector3 size, Quaternion turn)
                {
                    GameObject p = Primitive(type, name, guards[i], Vector3.zero, size, body);
                    p.transform.SetLocalPositionAndRotation(off, turn);
                    Object.DestroyImmediate(p.GetComponent<Collider>());
                    p.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                Part(PrimitiveType.Sphere, "Body", Vector3.zero, Vector3.one * 1.1f, Quaternion.identity);
                Vector3[] ways = { Vector3.right, Vector3.up, Vector3.forward, new Vector3(1f, 1f, 1f).normalized, new Vector3(-1f, 1f, 1f).normalized };
                foreach (Vector3 way in ways) Part(PrimitiveType.Capsule, "Branch", Vector3.zero, new Vector3(0.16f, 1.2f, 0.16f), Quaternion.FromToRotation(Vector3.up, way));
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
