using System.Collections.Generic;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 27.6, the intestines dressed as real ones are, so you can tell which you're in: the small intestine is
    /// covered in villi, soft fingers that take food in; the large one has none, but three long bands of muscle that
    /// gather it into pouches, with a fold between each. Only looks: no colliders, and clear of everything in play.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string GutKitDir = "Assets/_Project/Art/Gut";

        private static void DressGut(Transform r, JunctionChamber[] small, ProceduralTube smallTube, JunctionChamber[] large, ProceduralTube[] largeTubes)
        {
            var root = new GameObject("Dressing").transform;
            root.SetParent(r, false);
            Material villi = GetMaterial("Tissue_Villi", Color.white, 0.75f), folds = GetMaterial("Tissue_GutFold", Color.white, 0.7f);
            var rng = new System.Random(2761);
            List<Vector3> avoid = DressingAvoidPoints(), crowds = new();
            foreach (GutCrowd c in r.GetComponentsInChildren<GutCrowd>()) crowds.Add(c.transform.position);
            int[] counts = { 100, 80, 110 };
            for (int i = 0; i < small.Length; i++) Villi(small[i], root, villi, avoid, crowds, rng, counts[i]);
            VilliAlong(smallTube, root, villi, crowds, rng);
            foreach (JunctionChamber room in large) Pouches(room, root, folds, avoid, crowds, rng);
            foreach (ProceduralTube tube in largeTubes) Bands(tube, root, folds, crowds);
        }

        private static void Tuft(Transform parent, Vector3 at, Vector3 inward, Material mat, System.Random rng, string name)
        {
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, inward) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            float size = Mathf.Lerp(0.85f, 1.2f, (float)rng.NextDouble());
            KitPiece(rng.Next(2) == 0 ? "SK_VilliA" : "SK_VilliB", parent, at, rot, Vector3.one * size, mat, GutKitDir).name = name;
        }

        private static void Villi(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid, List<Vector3> crowds, System.Random rng, int count)
        {
            Vector3 centre = chamber.transform.position;
            List<Vector4> openings = Openings(chamber, 1.6f);
            var placed = new List<Vector3>();
            for (int tries = 0; placed.Count < count && tries < 12000; tries++)
            {
                Vector3 dir = RandomDirection(rng);
                if (StrandMath.KeepClear(dir, openings) != dir) continue;
                Vector3 at = centre + dir * chamber.Radius;
                if (NearAny(at, avoid, 3f) || NearAny(at, crowds, 4.8f) || NearAny(at, placed, 2f)) continue;
                placed.Add(at);
                Tuft(parent, at - dir * 0.04f, -dir, mat, rng, $"{chamber.name} villi {placed.Count}");
            }
        }

        private static void VilliAlong(ProceduralTube tube, Transform parent, Material mat, List<Vector3> crowds, System.Random rng)
        {
            int n = 0;
            for (float d = 3f; d < tube.Path.Length - 3f; d += 2.2f)
            {
                TubePath.Sample s = tube.Path.Evaluate(d);
                float turn = (float)rng.NextDouble() * 360f;
                for (int k = 0; k < 6; k++)
                {
                    Vector3 dir = Quaternion.AngleAxis(turn + k * 60f, s.Tangent) * s.Normal;
                    Vector3 at = s.Position + dir * (s.Radius - 0.04f);
                    if (NearAny(at, crowds, 4.2f)) continue;
                    Tuft(parent, at, -dir, mat, rng, $"{tube.name} villi {++n}");
                }
            }
        }

        /// <summary>Folds from high to low round a large room, like the gathers of a curtain.</summary>
        private static void Pouches(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid, List<Vector3> crowds, System.Random rng)
        {
            var clear = new List<Vector3>(avoid);
            clear.AddRange(crowds);
            Rugae(chamber, parent, mat, clear, rng, 12);
        }

        /// <summary>Three long bands down a stretch of large intestine, and between them a fold every few metres.</summary>
        private static void Bands(ProceduralTube tube, Transform parent, Material mat, List<Vector3> crowds)
        {
            var all = new List<Strand>();
            Vector3 On(float d, float turn, float proud)
            {
                TubePath.Sample s = tube.Path.Evaluate(d);
                return s.Position + Quaternion.AngleAxis(turn, s.Tangent) * s.Normal * (s.Radius + proud);
            }
            void AddRun(List<Vector3> run, float thick)
            {
                if (run.Count >= 4) all.Add(new Strand { points = run.ToArray(), startRadius = thick, endRadius = thick });
                run.Clear();
            }
            var p = new List<Vector3>();
            for (int band = 0; band < 3; band++)
            {
                for (float d = 2.5f; d < tube.Path.Length - 2.5f; d += 1.2f)
                {
                    Vector3 at = On(d, band * 120f + 30f, 0.12f);
                    // Broken where a crowd sits, so nothing stands in it.
                    if (NearAny(at, crowds, 4.4f)) AddRun(p, 0.5f); else p.Add(at);
                }
                AddRun(p, 0.5f);
            }
            int row = 0;
            for (float d = 6f; d < tube.Path.Length - 6f; d += 6.5f, row++)
                for (int band = 0; band < 3; band++)
                {
                    for (int k = 0; k <= 10; k++)
                    {
                        Vector3 at = On(d + band * 2.1f, band * 120f + 38f + k * 10.4f, 0.1f);
                        if (NearAny(at, crowds, 4.4f)) { p.Clear(); break; }
                        p.Add(at);
                    }
                    AddRun(p, 0.42f);
                }
            StrandObject($"{tube.name} bands", parent, all, mat).Configure(all.ToArray(), 8, true);
        }
    }
}
