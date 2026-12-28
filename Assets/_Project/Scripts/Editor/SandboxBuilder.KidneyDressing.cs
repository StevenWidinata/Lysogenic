using System.Collections.Generic;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 29.5, the kidneys dressed as a real nephron is: a tangle of tiny blood vessels round the glomerulus with
    /// podocytes lacing their feet over them, a soft brush along the tubules, a red vessel running down beside the loop of
    /// Henle and a violet one up, and folds in the wide ends. Only looks: no colliders, and clear of everything in play.
    /// The pieces are modelled in docs/art/kidney.blend.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string KidneyKitDir = "Assets/_Project/Art/Kidney";

        private static void DressKidneys(Transform r, JunctionChamber glomerulus, JunctionChamber capsule, JunctionChamber distal, JunctionChamber vein,
            JunctionChamber pelvis, JunctionChamber siftRoom, ProceduralTube[] ways)
        {
            var root = new GameObject("Dressing").transform;
            root.SetParent(r, false);
            Material cells = GetMaterial("Tissue_KidneyCells", Color.white, 0.75f), fold = GetMaterial("Tissue_KidneyFold", Color.white, 0.7f);
            Material down = GetMaterial("Kidney_VesselRed", new Color(0.8f, 0.34f, 0.4f), 0.8f), up = GetMaterial("Kidney_VesselViolet", new Color(0.52f, 0.36f, 0.68f), 0.8f);
            var rng = new System.Random(2951);
            List<Vector3> avoid = DressingAvoidPoints();
            foreach ((JunctionChamber room, int loops, int count) in new[] { (glomerulus, 20, 30), (capsule, 8, 14), (siftRoom, 22, 44) })
            {
                List<Vector3> on = Capillaries(room, root, down, avoid, rng, loops);
                OnWalls(room, root, cells, avoid, rng, count, 4.4f, 3.5f, () => rng.Next(2) == 0 ? "SK_PodocyteA" : "SK_PodocyteB", "podocyte", on);
            }
            OnWalls(distal, root, cells, avoid, rng, 60, 3.6f, 2.4f, () => "SK_Brush", "brush");
            // The first part of the tubule has the brush; the thin loop under it doesn't.
            BrushAlong(ways[1], root, cells, rng, 3f, 26f);
            BrushAlong(ways[2], root, cells, rng, ways[2].Path.Length - 34f, ways[2].Path.Length - 13f);
            BrushAlong(ways[4], root, cells, rng, 3f, ways[4].Path.Length * 0.5f - 4f);
            VesselsAlong(ways[1], root, down, up);
            VesselsAlong(ways[2], root, down, up);
            Rugae(vein, root, fold, avoid, rng, 12);
            Rugae(pelvis, root, fold, avoid, rng, 12);
        }

        private static void OnWalls(JunctionChamber room, Transform parent, Material mat, List<Vector3> avoid, System.Random rng, int count,
            float fromPlay, float apart, System.Func<string> file, string what, List<Vector3> on = null, string kit = KidneyKitDir)
        {
            Vector3 centre = room.transform.position;
            List<Vector4> openings = Openings(room, 2.6f);
            var placed = new List<Vector3>();
            for (int tries = 0; placed.Count < count && tries < 12000; tries++)
            {
                // A podocyte sits on a vessel, so it's given places to choose from.
                Vector3 dir = on == null ? RandomDirection(rng) : (on[rng.Next(on.Count)] - centre).normalized;
                if (StrandMath.KeepClear(dir, openings) != dir) continue;
                Vector3 at = centre + dir * (room.Radius - (on == null ? 0f : 0.12f));
                if (NearAny(at, avoid, fromPlay) || NearAny(at, placed, apart)) continue;
                placed.Add(at);
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                KitPiece(file(), parent, at, rot, Vector3.one * Mathf.Lerp(0.95f, 1.2f, (float)rng.NextDouble()), mat, kit).name = $"{room.name} {what} {placed.Count}";
            }
        }

        /// <summary>A line of points with its corners cut, twice over.</summary>
        private static List<Vector3> Rounded(List<Vector3> p)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var next = new List<Vector3> { p[0] };
                for (int k = 0; k < p.Count - 1; k++)
                {
                    next.Add(Vector3.Lerp(p[k], p[k + 1], 0.25f));
                    next.Add(Vector3.Lerp(p[k], p[k + 1], 0.75f));
                }
                next.Add(p[^1]);
                p = next;
            }
            return p;
        }

        /// <summary>
        /// Loops of tiny vessels along a room's wall, their ends sunk into it. Returns points along them. With
        /// <paramref name="sunk"/> they lie that much deeper, as low ridges, and keep clear of the openings even after smoothing.
        /// </summary>
        private static List<Vector3> Capillaries(JunctionChamber room, Transform parent, Material mat, List<Vector3> avoid, System.Random rng, int count,
            float thick = 0.27f, string what = "capillaries", float sunk = 0f)
        {
            Vector3 centre = room.transform.position;
            List<Vector4> clear = Openings(room, 0.8f + (thick - 0.27f));
            foreach (Vector3 p in avoid)
                if (Mathf.Abs((p - centre).magnitude - room.Radius) < 3.5f)
                {
                    Vector3 d = (p - centre).normalized;
                    clear.Add(new Vector4(d.x, d.y, d.z, 2.8f / room.Radius * Mathf.Rad2Deg));
                }
            var all = new List<Strand>();
            var on = new List<Vector3>();
            for (int i = 0; i < count; i++)
            {
                Vector3 from = RandomDirection(rng), to = Quaternion.AngleAxis(Mathf.Lerp(70f, 140f, (float)rng.NextDouble()), Vector3.Cross(from, RandomDirection(rng)).normalized) * from;
                List<Vector3> p = StrandMath.AlongWall(centre, room.Radius - 0.1f, from, to, 0.8f, 0.5f, i * 0.9f, clear);
                for (int pass = 0; pass < 14; pass++)
                    for (int k = 1; k < p.Count - 1; k++)
                        p[k] = centre + ((p[k - 1] + p[k] * 2f + p[k + 1]) / 4f - centre).normalized * (room.Radius - 0.02f);
                if (sunk > 0f)
                    for (int k = 1; k < p.Count - 1; k++) p[k] = centre + StrandMath.KeepClear((p[k] - centre).normalized, clear) * (room.Radius + sunk);
                on.AddRange(p.GetRange(2, Mathf.Max(0, p.Count - 4)));
                foreach (int end in new[] { 0, p.Count - 1 }) p[end] = centre + (p[end] - centre).normalized * (room.Radius + thick + 0.43f + sunk);
                p = Rounded(p);
                all.Add(new Strand { points = p.ToArray(), startRadius = thick, endRadius = thick });
            }
            StrandObject($"{room.name} {what}", parent, all, mat).Configure(all.ToArray(), 7);
            return on;
        }

        private static void BrushAlong(ProceduralTube tube, Transform parent, Material mat, System.Random rng, float from, float to)
        {
            int n = 0;
            for (float d = from; d < to; d += 2.2f)
            {
                TubePath.Sample s = tube.Path.Evaluate(d);
                float turn = (float)rng.NextDouble() * 360f;
                for (int k = 0; k < 5; k++)
                {
                    if (rng.NextDouble() < 0.25) continue;
                    Vector3 dir = Quaternion.AngleAxis(turn + k * 72f, s.Tangent) * s.Normal;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir) * Quaternion.Euler(0f, (float)rng.NextDouble() * 360f, 0f);
                    KitPiece("SK_Brush", parent, s.Position + dir * (s.Radius + 0.03f), rot, Vector3.one * Mathf.Lerp(0.8f, 1f, (float)rng.NextDouble()), mat, KidneyKitDir).name = $"{tube.name} brush {++n}";
                }
            }
        }

        /// <summary>The vasa recta: a red vessel and a violet one all the way along a limb, on opposite sides of it.</summary>
        private static void VesselsAlong(ProceduralTube tube, Transform parent, Material red, Material violet)
        {
            for (int v = 0; v < 2; v++)
            {
                var p = new List<Vector3>();
                for (float d = 1f; d < tube.Path.Length - 1f; d += 1f)
                {
                    TubePath.Sample s = tube.Path.Evaluate(d);
                    Vector3 dir = Quaternion.AngleAxis(v * 180f + 35f + 22f * Mathf.Sin(d * 0.21f), s.Tangent) * s.Normal;
                    p.Add(s.Position + dir * (s.Radius - 0.02f));
                }
                var one = new List<Strand> { new() { points = p.ToArray(), startRadius = 0.27f, endRadius = 0.27f } };
                StrandObject($"{tube.name} {(v == 0 ? "vessel down" : "vessel up")}", parent, one, v == 0 ? red : violet).Configure(one.ToArray(), 7);
            }
        }
    }
}
