using System.Collections.Generic;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 26.5, the stomach dressed: rugae, the thick folds that let a real one stretch, running from top to bottom
    /// over the walls, and patches of gastric pits between them, where the acid comes out. Only looks: nothing here has
    /// a collider, and it keeps clear of openings, cells, coats of mucus and everything else in play.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string StomachKitDir = "Assets/_Project/Art/Stomach";

        private static void DressStomach(Transform r, JunctionChamber body, JunctionChamber antrum, JunctionChamber pylorus, JunctionChamber fundus,
            JunctionChamber grumbler, ProceduralTube curve)
        {
            var root = new GameObject("Dressing").transform;
            root.SetParent(r, false);
            Material folds = GetMaterial("Tissue_Rugae", Color.white, 0.8f), wall = GetMaterial("Greybox_Stomach", Color.white, 0.75f);
            var rng = new System.Random(2651);
            List<Vector3> avoid = DressingAvoidPoints();
            foreach (MucusCoat c in Object.FindObjectsByType<MucusCoat>(FindObjectsInactive.Include)) avoid.Add(c.transform.position);
            foreach (FloatingCrumb c in Object.FindObjectsByType<FloatingCrumb>(FindObjectsInactive.Include)) avoid.Add(c.transform.position);
            // Most folds in the body and the fundus, few by the pylorus, as in a real one.
            Rugae(body, root, folds, avoid, rng, 24);
            Rugae(fundus, root, folds, avoid, rng, 20);
            Rugae(antrum, root, folds, avoid, rng, 12);
            Rugae(pylorus, root, folds, avoid, rng, 7);
            Rugae(grumbler, root, folds, avoid, rng, 26);
            foreach ((JunctionChamber room, int count) in new[] { (body, 9), (fundus, 6), (antrum, 10), (pylorus, 6), (grumbler, 7) })
                Pits(room, root, wall, avoid, rng, count);
            CurveFolds(curve, root, folds);
        }

        /// <summary>Long folds from high on a chamber's wall to low, side by side and wandering together, each ending at its own height.</summary>
        private static void Rugae(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid, System.Random rng, int count)
        {
            Vector3 centre = chamber.transform.position;
            float r = chamber.Radius;
            List<Vector4> clear = Openings(chamber, 1.4f);
            foreach (Vector3 p in avoid)
                if (Mathf.Abs((p - centre).magnitude - r) < 3.5f)
                {
                    Vector3 d = (p - centre).normalized;
                    clear.Add(new Vector4(d.x, d.y, d.z, 3.1f / r * Mathf.Rad2Deg));
                }
            float Between(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            Vector3 At(float around, float fromTop) =>
                Quaternion.AngleAxis(around, Vector3.up) * (Quaternion.AngleAxis(fromTop, Vector3.right) * Vector3.up);
            var all = new List<Strand>();
            for (int i = 0; i < count; i++)
            {
                float around = (i + Between(-0.2f, 0.2f)) * 360f / count;
                // Every other one starts lower: they'd crowd together at the top.
                float top = i % 2 == 0 ? Between(22f, 38f) : Between(48f, 66f), bottom = i % 2 == 0 ? Between(112f, 135f) : Between(142f, 160f);
                List<Vector3> p = StrandMath.AlongWall(centre, r + 0.14f, At(around, top), At(around + Between(-9f, 9f), bottom), 0.8f, 0.09f, i * 0.5f, clear);
                // Round corners where they were pushed aside.
                for (int pass = 0; pass < 4; pass++)
                    for (int k = 1; k < p.Count - 1; k++)
                        p[k] = centre + ((p[k - 1] + p[k] * 2f + p[k + 1]) / 4f - centre).normalized * (r + 0.14f);
                float thick = Between(0.45f, 0.7f);
                all.Add(new Strand { points = p.ToArray(), startRadius = thick, endRadius = thick * 0.8f });
            }
            StrandObject($"{chamber.name} folds", parent, all, mat).Configure(all.ToArray(), 10, true);
        }

        private static void Pits(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid, System.Random rng, int count)
        {
            Vector3 centre = chamber.transform.position;
            List<Vector4> openings = Openings(chamber, 1.8f);
            var placed = new List<Vector3>();
            for (int tries = 0; placed.Count < count && tries < 3000; tries++)
            {
                Vector3 dir = RandomDirection(rng);
                if (StrandMath.KeepClear(dir, openings) != dir) continue;
                Vector3 at = centre + dir * chamber.Radius;
                if (NearAny(at, avoid, 3f) || NearAny(at, placed, 6f)) continue;
                placed.Add(at);
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                KitPiece("SK_Pits", parent, at - dir * 0.16f, rot, new Vector3(1f, 0.8f, 1f), mat, StomachKitDir).name = $"{chamber.name} pits {placed.Count}";
            }
        }

        /// <summary>Four long folds down the lesser curve's walls, which is how a real one's run there.</summary>
        private static void CurveFolds(ProceduralTube curve, Transform parent, Material mat)
        {
            var all = new List<Strand>();
            for (int i = 0; i < 4; i++)
            {
                var p = new List<Vector3>();
                for (float d = 2.5f + i; d < curve.Path.Length - 2.5f; d += 1f)
                {
                    TubePath.Sample s = curve.Path.Evaluate(d);
                    Vector3 dir = Quaternion.AngleAxis(20f + i * 90f + Mathf.Sin(d * 0.35f + i * 2f) * 11f, s.Tangent) * s.Normal;
                    p.Add(s.Position + dir * (s.Radius + 0.08f));
                }
                all.Add(new Strand { points = p.ToArray(), startRadius = 0.42f, endRadius = 0.42f });
            }
            StrandObject("Lesser Curve folds", parent, all, mat).Configure(all.ToArray(), 10, true);
        }
    }
}
