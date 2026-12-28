using System.Collections.Generic;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 30.5, the brain dressed as the living web it is: every neuron spreads its branches over the wall, star-shaped
    /// astrocytes sit between them, the cortex has its folds and the hippocampus its bands of little granule cells. Along
    /// each nerve runs a bright ring at every gap in its insulation, where a real signal jumps from one to the next. Only
    /// looks: no colliders, and clear of everything in play. The pieces are modelled in docs/art/brain.blend.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string BrainKitDir = "Assets/_Project/Art/Brain";
        private const float NodeGap = 8f;

        private static void DressBrain(Transform r, JunctionChamber postrema, JunctionChamber thalamus, JunctionChamber cortex, JunctionChamber sinus,
            JunctionChamber hippocampus, JunctionChamber pruneRoom, ProceduralTube[] nerves)
        {
            var root = new GameObject("Dressing").transform;
            root.SetParent(r, false);
            Material branch = GetMaterial("Brain_Branch", new Color(0.62f, 0.68f, 0.92f), 0.7f), star = GetMaterial("Brain_Astrocyte", new Color(0.66f, 0.5f, 0.74f), 0.6f);
            Material grain = GetMaterial("Brain_Granule", new Color(0.78f, 0.58f, 0.74f), 0.6f), node = GetMaterial("Brain_Node", new Color(0.74f, 0.86f, 1f), 0.9f);
            Material blood = GetMaterial("Brain_Vessel", new Color(0.62f, 0.34f, 0.48f), 0.8f), fold = GetMaterial("Tissue_BrainFold", Color.white, 0.7f);
            var rng = new System.Random(3051);
            List<Vector3> avoid = DressingAvoidPoints();

            // The area postrema is where blood vessels leak, so it's full of them.
            Capillaries(postrema, root, blood, avoid, rng, 14, 0.2f, "vessels", 0.02f);
            CortexFolds(cortex, root, fold, avoid);
            Rugae(sinus, root, fold, avoid, rng, 12);
            foreach (JunctionChamber room in new[] { postrema, thalamus, cortex, hippocampus, pruneRoom }) NeuronBranches(room, root, branch, avoid, rng);
            foreach ((JunctionChamber room, int count) in new[] { (postrema, 10), (thalamus, 26), (hippocampus, 10), (pruneRoom, 26) })
                OnWalls(room, root, star, avoid, rng, count, 4.6f, 5f, () => rng.Next(2) == 0 ? "SK_AstrocyteA" : "SK_AstrocyteB", "astrocyte", null, BrainKitDir);
            GranuleBands(hippocampus, root, grain, avoid);
            foreach (ProceduralTube nerve in nerves) DressNerve(nerve, root, branch, node);
        }

        /// <summary>The cortex's folds: rows of low ridges winding along together with a groove between, open round cells and ways out.</summary>
        private static void CortexFolds(JunctionChamber room, Transform parent, Material mat, List<Vector3> avoid)
        {
            const float Thick = 1.6f, Sunk = 0.95f, Apart = 3.1f, Longest = 34f;
            Vector3 centre = room.transform.position;
            float radius = room.Radius + Sunk;
            List<Vector4> clear = Openings(room, 2.4f);
            foreach (Vector3 p in avoid)
            {
                Vector3 to = p - centre;
                if (Mathf.Abs(to.magnitude - room.Radius) < 3.5f)
                    clear.Add(new Vector4(to.x / to.magnitude, to.y / to.magnitude, to.z / to.magnitude, 5f / room.Radius * Mathf.Rad2Deg));
            }
            var all = new List<Strand>();
            Quaternion tilt = Quaternion.Euler(24f, 0f, 31f);
            float step = Apart / room.Radius;
            for (int row = 1; row * step < Mathf.PI; row++)
            {
                float down = row * step, round = Mathf.Sin(down) * radius;
                int n = Mathf.CeilToInt(round * Mathf.PI * 2f / 0.6f);
                var run = new List<Vector3>();
                void End()
                {
                    if (run.Count > 6) all.Add(new Strand { points = run.ToArray(), startRadius = Thick, endRadius = Thick });
                    run.Clear();
                }
                for (int k = 0; k <= n; k++)
                {
                    float a = k * Mathf.PI * 2f / n;
                    // The same bends in every row, sliding a little from one to the next, so they never meet.
                    float bend = 0.085f * Mathf.Sin(a * 7f + row * 0.5f) + 0.06f * Mathf.Sin(a * 4f - row * 0.35f);
                    float at = down + bend * Mathf.Sin(down);
                    Vector3 d = tilt * new Vector3(Mathf.Sin(at) * Mathf.Cos(a), Mathf.Cos(at), Mathf.Sin(at) * Mathf.Sin(a));
                    if (StrandMath.KeepClear(d, clear) != d) { End(); continue; }
                    run.Add(centre + d * radius);
                    if (run.Count * 0.6f > Longest * (0.7f + 0.3f * Mathf.Sin(row * 2.4f + all.Count))) End();
                }
                End();
            }
            StrandObject($"{room.name} folds", parent, all, mat).Configure(all.ToArray(), 12, true);
        }

        /// <summary>From every neuron in a room, branches that run out along the wall, fork, and thin to nothing.</summary>
        private static void NeuronBranches(JunctionChamber room, Transform parent, Material mat, List<Vector3> avoid, System.Random rng)
        {
            Vector3 centre = room.transform.position;
            var all = new List<Strand>();
            foreach (HostCell cell in Object.FindObjectsByType<HostCell>(FindObjectsInactive.Include))
            {
                Vector3 off = cell.transform.position - centre;
                if (Mathf.Abs(off.magnitude - room.Radius) > 2f) continue;
                Vector3 home = off.normalized;
                List<Vector4> clear = Openings(room, 0.8f);
                foreach (Vector3 p in avoid)
                {
                    Vector3 to = p - centre;
                    if (Mathf.Abs(to.magnitude - room.Radius) > 3.5f || (p - cell.transform.position).sqrMagnitude < 0.01f) continue;
                    clear.Add(new Vector4(to.x / to.magnitude, to.y / to.magnitude, to.z / to.magnitude, 2.6f / room.Radius * Mathf.Rad2Deg));
                }
                float turn = (float)rng.NextDouble() * 360f;
                const int Arms = 7;
                for (int k = 0; k < Arms; k++)
                {
                    float length = Mathf.Lerp(5f, 8f, (float)rng.NextDouble());
                    List<Vector3> main = Run(home, turn + k * 360f / Arms, 1.2f, length, k * 1.7f);
                    all.Add(new Strand { points = main.ToArray(), startRadius = 0.3f, endRadius = 0.05f });
                    foreach ((float from, float lean) in new[] { (0.4f, 34f), (0.62f, -38f) })
                    {
                        int at = Mathf.RoundToInt((main.Count - 1) * from);
                        Vector3 here = (main[at] - centre).normalized, on = Vector3.ProjectOnPlane(main[at + 1] - main[at], here).normalized;
                        Vector3 way = Quaternion.AngleAxis(lean, here) * on;
                        Vector3 end = Quaternion.AngleAxis(length * 0.4f / room.Radius * Mathf.Rad2Deg, Vector3.Cross(here, way)) * here;
                        List<Vector3> twig = StrandMath.AlongWall(centre, room.Radius - 0.03f, here, end, 0.7f, 0.02f, k, clear);
                        all.Add(new Strand { points = twig.ToArray(), startRadius = Mathf.Lerp(0.3f, 0.05f, from), endRadius = 0.04f });
                    }
                }

                List<Vector3> Run(Vector3 from, float angle, float skip, float length, float seed)
                {
                    Vector3 across = Vector3.Cross(from, Mathf.Abs(from.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
                    Vector3 axis = Quaternion.AngleAxis(angle, from) * across;
                    Vector3 Dir(float d) => Quaternion.AngleAxis(d / room.Radius * Mathf.Rad2Deg, axis) * from;
                    return StrandMath.AlongWall(centre, room.Radius - 0.03f, Dir(skip), Dir(skip + length), 0.7f, 0.05f, seed, clear);
                }
            }
            StrandObject($"{room.name} branches", parent, all, mat).Configure(all.ToArray(), 5);
        }

        /// <summary>The hippocampus's granule cells: two curled bands round the room, one inside the other.</summary>
        private static void GranuleBands(JunctionChamber room, Transform parent, Material mat, List<Vector3> avoid)
        {
            Vector3 centre = room.transform.position;
            List<Vector4> openings = Openings(room, 1.6f);
            int n = 0;
            foreach (float up in new[] { -0.3f, 0.12f })
                for (float a = 0f; a < 300f; a += 2.9f / room.Radius * Mathf.Rad2Deg)
                {
                    Vector3 At(float angle) => (Quaternion.AngleAxis(angle, Vector3.up) * Vector3.forward + Vector3.up * (up + 0.16f * Mathf.Sin(angle * Mathf.Deg2Rad * 1.5f))).normalized;
                    Vector3 dir = At(a), at = centre + dir * room.Radius;
                    if (StrandMath.KeepClear(dir, openings) != dir || NearAny(at, avoid, 3.6f)) continue;
                    Vector3 along = Vector3.ProjectOnPlane(At(a + 2f) - dir, dir);
                    // The piece runs along its x and stands out of the wall along its z, as Blender's z comes in as Unity's y.
                    Quaternion rot = Quaternion.LookRotation(Vector3.Cross(along, -dir), -dir);
                    KitPiece("SK_GranuleCells", parent, at, rot, Vector3.one, mat, BrainKitDir).name = $"{room.name} granule {++n}";
                }
        }

        /// <summary>Inside a nerve: fine rails all the way along it, and a bright ring at every gap in its insulation.</summary>
        private static void DressNerve(ProceduralTube nerve, Transform parent, Material rail, Material node)
        {
            var rails = new List<Strand>();
            for (int k = 0; k < 5; k++)
            {
                var p = new List<Vector3>();
                for (float d = 1f; d < nerve.Path.Length - 1f; d += 1.2f)
                {
                    TubePath.Sample s = nerve.Path.Evaluate(d);
                    p.Add(s.Position + Quaternion.AngleAxis(k * 72f + d * 1.5f, s.Tangent) * s.Normal * (s.Radius - 0.02f));
                }
                rails.Add(new Strand { points = p.ToArray(), startRadius = 0.1f, endRadius = 0.1f });
            }
            StrandObject($"{nerve.name} rails", parent, rails, rail).Configure(rails.ToArray(), 5);

            var rings = new List<Strand>();
            int count = Mathf.Max(1, Mathf.FloorToInt((nerve.Path.Length - 8f) / NodeGap));
            for (int i = 0; i <= count; i++)
            {
                TubePath.Sample s = nerve.Path.Evaluate(Mathf.Lerp(4f, nerve.Path.Length - 4f, i / (float)count));
                var p = new Vector3[37];
                for (int k = 0; k < p.Length; k++) p[k] = s.Position + Quaternion.AngleAxis(k * 10f, s.Tangent) * s.Normal * (s.Radius - 0.04f);
                rings.Add(new Strand { points = p, startRadius = 0.2f, endRadius = 0.2f });
            }
            StrandObject($"{nerve.name} nodes", parent, rings, node).Configure(rings.ToArray(), 6);
        }
    }
}
