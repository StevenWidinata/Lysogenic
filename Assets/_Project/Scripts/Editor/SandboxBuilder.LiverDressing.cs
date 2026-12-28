using System.Collections.Generic;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 28.5, the liver dressed as a real one is: its cells stand side by side like paving along every channel, thin
    /// green threads of bile run between them down to the bile duct, and the gallbladder is folded. Only
    /// looks: no colliders, and clear of everything in play. The cells are modelled in docs/art/liver.blend.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string LiverKitDir = "Assets/_Project/Art/Liver";

        private static void DressLiver(Transform r, JunctionChamber portal, JunctionChamber lobule, JunctionChamber central, JunctionChamber checkpoint,
            JunctionChamber gallbladder, ProceduralTube[] ways)
        {
            var root = new GameObject("Dressing").transform;
            root.SetParent(r, false);
            Material cells = GetMaterial("Tissue_LiverCells", Color.white, 0.75f), bile = GetMaterial("Liver_Bile", new Color(0.6f, 0.68f, 0.16f), 0.95f);
            var rng = new System.Random(2851);
            List<Vector3> avoid = DressingAvoidPoints();
            foreach (EnzymeStore s in r.GetComponentsInChildren<EnzymeStore>()) avoid.Add(s.transform.position);
            foreach ((JunctionChamber room, int count) in new[] { (portal, 75), (lobule, 130), (central, 75), (checkpoint, 130) }) Paving(room, root, cells, avoid, rng, count);
            foreach (ProceduralTube way in ways) PavingAlong(way, root, cells, rng);
            BileThreads(lobule, root, bile, avoid, rng);
            Rugae(gallbladder, root, GetMaterial("Tissue_LiverFold", Color.white, 0.7f), avoid, rng, 15);
        }

        private static void Patch(Transform parent, Vector3 at, Vector3 inward, float size, Material mat, System.Random rng, string name)
        {
            Quaternion rot = Quaternion.FromToRotation(Vector3.up, inward) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
            KitPiece(rng.Next(3) > 0 ? "SK_LiverCellsA" : "SK_LiverCellsB", parent, at, rot, Vector3.one * size, mat, LiverKitDir).name = name;
        }

        private static void Paving(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid, System.Random rng, int count)
        {
            Vector3 centre = chamber.transform.position;
            List<Vector4> openings = Openings(chamber, 2.2f);
            var placed = new List<Vector3>();
            for (int tries = 0; placed.Count < count && tries < 12000; tries++)
            {
                Vector3 dir = RandomDirection(rng);
                if (StrandMath.KeepClear(dir, openings) != dir) continue;
                Vector3 at = centre + dir * chamber.Radius;
                if (NearAny(at, avoid, 4f) || NearAny(at, placed, 2.95f)) continue;
                placed.Add(at);
                Patch(parent, at + dir * 0.02f, -dir, Mathf.Lerp(0.85f, 1f, (float)rng.NextDouble()), mat, rng, $"{chamber.name} cells {placed.Count}");
            }
        }

        private static void PavingAlong(ProceduralTube tube, Transform parent, Material mat, System.Random rng)
        {
            int n = 0;
            for (float d = 3f; d < tube.Path.Length - 3f; d += 2.5f)
            {
                TubePath.Sample s = tube.Path.Evaluate(d);
                float turn = (float)rng.NextDouble() * 360f;
                for (int k = 0; k < 5; k++)
                {
                    // A gap here and there, where the channel's lining shows.
                    if (rng.NextDouble() < 0.2) continue;
                    Vector3 dir = Quaternion.AngleAxis(turn + k * 72f, s.Tangent) * s.Normal;
                    Patch(parent, s.Position + dir * (s.Radius + 0.03f), -dir, 0.62f, mat, rng, $"{tube.name} cells {++n}");
                }
            }
        }

        /// <summary>From all round the lobule's walls down to the bile duct.</summary>
        private static void BileThreads(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid, System.Random rng)
        {
            Vector3 centre = chamber.transform.position;
            List<Vector4> clear = Openings(chamber, 0.2f);
            foreach (Vector3 p in avoid)
                if (Mathf.Abs((p - centre).magnitude - chamber.Radius) < 3.5f)
                {
                    Vector3 d = (p - centre).normalized;
                    clear.Add(new Vector4(d.x, d.y, d.z, 2.6f / chamber.Radius * Mathf.Rad2Deg));
                }
            Vector3 side = Vector3.Cross(BileDir, Vector3.right).normalized;
            var all = new List<Strand>();
            const int threads = 14;
            for (int i = 0; i < threads; i++)
            {
                Vector3 axis = Quaternion.AngleAxis(i * 360f / threads + (float)rng.NextDouble() * 10f, BileDir) * side;
                Vector3 near = Quaternion.AngleAxis(13f, axis) * BileDir, far = Quaternion.AngleAxis(Mathf.Lerp(85f, 150f, (float)rng.NextDouble()), axis) * BileDir;
                List<Vector3> p = StrandMath.AlongWall(centre, chamber.Radius - 0.3f, near, far, 0.8f, 0.12f, i * 0.7f, clear);
                // Soft bends where they were pushed aside.
                for (int pass = 0; pass < 10; pass++)
                    for (int k = 1; k < p.Count - 1; k++)
                        p[k] = centre + ((p[k - 1] + p[k] * 2f + p[k + 1]) / 4f - centre).normalized * (chamber.Radius - 0.15f);
                all.Add(new Strand { points = p.ToArray(), startRadius = 0.2f, endRadius = 0.07f });
            }
            StrandObject("Bile", parent, all, mat).Configure(all.ToArray(), 6, true);
        }
    }
}
