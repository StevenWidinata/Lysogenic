using System.Collections.Generic;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 25.5, the heart dressed: muscle ridges (trabeculae) over the ventricles' walls, pillars (papillary muscles)
    /// with strings to the valves they hold shut, and the wiring the beat runs down, all the way to the Pacekeeper's
    /// room. Only looks: nothing here has a collider, and it keeps clear of openings, cells and everything else in play.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string HeartKitDir = "Assets/_Project/Art/Heart";

        /// <summary>When the signal gets to each part, as a share of a beat after it leaves the node.</summary>
        private const float WireAtrium = 0.08f, WireValve = 0.12f, WireApex = 0.24f, WirePace = 0.34f;

        private static Material WireMaterial() => GetMaterial("Heart_Wire", new Color(0.93f, 0.72f, 0.5f), 0f, "Lysogenic/HeartWire");

        private static void DressHeart(Transform r, JunctionChamber ra, JunctionChamber rv, JunctionChamber la, JunctionChamber lv, JunctionChamber pace)
        {
            var root = new GameObject("Dressing").transform;
            root.SetParent(r, false);
            Material muscle = GetMaterial("Tissue_HeartMuscle", Color.white, 0.65f);
            var rng = new System.Random(2551);
            List<Vector3> avoid = DressingAvoidPoints();

            avoid.Add(ra.transform.position + NodeDir(ra) * ra.Radius);
            // The atria are smoother than the ventricles, as they are in a real heart.
            Pillars(rv, ra.transform.position, InletRadius, 3, root, muscle, avoid);
            Pillars(lv, la.transform.position, InletRadius, 2, root, muscle, avoid);
            Ridges(ra, root, muscle, avoid, rng, 5);
            Ridges(la, root, muscle, avoid, rng, 5);
            Ridges(rv, root, muscle, avoid, rng, 16);
            Ridges(lv, root, muscle, avoid, rng, 18);
            Ridges(pace, root, muscle, avoid, rng, 12);
            BuildWiring(root, ra, rv, la, lv, pace);

            Vector3 boss = pace.transform.position;
            ShotMarker("Left Ventricle", root, LeftVentricle + new Vector3(-6f, 5f, -8f), LeftVentricle + AorticOut * LeftVentricleRadius);
            ShotMarker("Right Ventricle", root, RightVentricle + new Vector3(4f, -4f, -6f), RightVentricle + PulmonaryOut * RightVentricleRadius);
            ShotMarker("Pacekeeper", root, boss - PaceNeckDir * 10f + new Vector3(4f, 0f, 0f), boss);
            ShotMarker("The Node", root, RightAtrium + new Vector3(-4f, 3f, -2f), RightAtrium + NodeDir(ra) * RightAtriumRadius);
        }

        private static void Ridges(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid, System.Random rng, int count)
        {
            var group = new GameObject($"{chamber.name} ridges").transform;
            group.SetParent(parent, false);
            Vector3 centre = chamber.transform.position;
            float r = chamber.Radius;
            List<Vector4> openings = Openings(chamber, 2.6f);
            var placed = new List<Vector3>();
            for (int tries = 0; placed.Count < count && tries < 3000; tries++)
            {
                Vector3 dir = RandomDirection(rng);
                if (StrandMath.KeepClear(dir, openings) != dir) continue;
                Vector3 at = centre + dir * r;
                if (NearAny(at, avoid, 3.6f) || NearAny(at, placed, 5f)) continue;
                placed.Add(at);
                float size = 0.75f + (float)rng.NextDouble() * 0.45f;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                KitPiece(placed.Count % 2 == 0 ? "HK_TrabeculaA" : "HK_TrabeculaB", group, at, rot, Vector3.one * size, mat, HeartKitDir);
            }
        }

        /// <summary>Pillars round the inlet valve's mouth, leaning in from the wall, each with strings to the valve's rim.</summary>
        private static void Pillars(JunctionChamber chamber, Vector3 from, float valveRadius, int count, Transform parent, Material mat, List<Vector3> avoid)
        {
            Vector3 centre = chamber.transform.position, inlet = (from - centre).normalized;
            float r = chamber.Radius;
            List<Vector4> openings = Openings(chamber, 2.5f);
            Vector3 u = Vector3.Cross(inlet, Mathf.Abs(inlet.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            Vector3 mouth = centre + inlet * Mathf.Sqrt(r * r - valveRadius * valveRadius);
            var strings = new List<Strand>();
            var placed = new List<Vector3>();
            // Round the valve in small turns, taking spots that are clear of everything and well apart.
            for (int turn = 0; turn < 72 && placed.Count < count; turn++)
            {
                float a = turn * 5f;
                Vector3 round = Quaternion.AngleAxis(a, inlet) * u;
                Vector3 dir = Quaternion.AngleAxis(74f, Vector3.Cross(inlet, round)) * inlet;
                Vector3 at = centre + dir * r;
                if (StrandMath.KeepClear(dir, openings) != dir || NearAny(at, avoid, 4f) || NearAny(at, placed, r * 1.2f)) continue;
                placed.Add(at);
                // Leaning towards the valve they hold.
                Vector3 up = Vector3.Slerp(-dir, (mouth - at).normalized, 0.35f);
                KitPiece("HK_Papillary", parent, at, Quaternion.FromToRotation(Vector3.up, up), Vector3.one, mat, HeartKitDir).name = $"{chamber.name} pillar {placed.Count}";
                Vector3 tip = at + up * 3.4f;
                Vector3 toRim = Vector3.ProjectOnPlane(at - mouth, inlet).normalized;
                for (int s = -2; s <= 2; s++)
                {
                    Vector3 end = mouth + Quaternion.AngleAxis(s * 13f, inlet) * toRim * (valveRadius * 0.97f);
                    var p = new Vector3[7];
                    for (int i = 0; i < p.Length; i++)
                    {
                        float t = i / (p.Length - 1f);
                        // They bow towards the wall, out of the way through.
                        p[i] = Vector3.Lerp(tip, end, t) + toRim * (Mathf.Sin(t * Mathf.PI) * 0.7f);
                    }
                    strings.Add(new Strand { points = p, startRadius = 0.09f, endRadius = 0.05f });
                }
            }
            avoid.AddRange(placed);
            StrandObject($"{chamber.name} strings", parent, strings, GetMaterial("Tissue_HeartString", new Color(1f, 0.86f, 0.78f), 0.7f));
        }

        /// <summary>The node, high on the right atrium's wall by the great vein, as it is in a real heart.</summary>
        private static Vector3 NodeDir(JunctionChamber ra) => StrandMath.KeepClear(new Vector3(0.1f, 0.95f, -0.3f).normalized, Openings(ra, 2.5f));

        private static void BuildWiring(Transform parent, JunctionChamber ra, JunctionChamber rv, JunctionChamber la, JunctionChamber lv, JunctionChamber pace)
        {
            var all = new List<Strand>();
            Vector3 toRv = (rv.transform.position - ra.transform.position).normalized, toLv = (lv.transform.position - la.transform.position).normalized;

            Vector3 node = NodeDir(ra);
            Vector3 nodeAt = ra.transform.position + node * ra.Radius;
            KitPiece("HK_Node", parent, nodeAt, Quaternion.FromToRotation(Vector3.up, -node), Vector3.one * 1.1f, WireMaterial(), HeartKitDir).name = "The Node";
            Wires(all, ra, node, toRv, InletRadius, 0f, WireAtrium, new[] { 0f, 120f, 240f });

            // The left atrium's own bundle, starting a moment later from the side nearest the node.
            Vector3 bundle = StrandMath.KeepClear((ra.transform.position - la.transform.position + Vector3.up * 6f).normalized, Openings(la, 2.5f));
            Wires(all, la, bundle, toLv, InletRadius, 0.04f, WireAtrium + 0.02f, new[] { 60f, 180f, 300f });

            // Through both valves' vessels, then out over the ventricles.
            foreach ((JunctionChamber a, JunctionChamber b, float[] turns) in new[] { (ra, rv, new[] { 0f, 120f, 240f }), (la, lv, new[] { 60f, 180f, 300f }) })
                foreach (float turn in turns)
                {
                    Vector3 dir = (b.transform.position - a.transform.position).normalized;
                    Down(all, Rim(a, dir, InletRadius, turn), Rim(b, -dir, InletRadius, -turn, dir), WireAtrium, WireValve);
                }
            Fan(all, rv, -toRv, new[] { 0f, 120f, 240f }, WireValve, WireApex);
            Fan(all, lv, -toLv, new[] { 60f, 180f, 300f }, WireValve, WireApex);

            // And down the neck to the Pacekeeper's room: this is what it sits on.
            Vector3 neck = (pace.transform.position - lv.transform.position).normalized;
            for (int i = 0; i < 4; i++)
            {
                float turn = 45f + i * 90f;
                Down(all, Rim(lv, neck, PaceNeckRadius, turn), Rim(pace, -neck, PaceNeckRadius, -turn, neck), WireApex, WireApex + 0.03f);
                Vector3 start = (Rim(pace, -neck, PaceNeckRadius, -turn, neck) - pace.transform.position).normalized;
                Vector3 far = Quaternion.AngleAxis(turn, neck) * Quaternion.AngleAxis(30f, Vector3.Cross(neck, Vector3.right)) * neck;
                Along(all, pace, start, far, WireApex + 0.03f, WirePace, 0.2f, 0.12f, i);
                Along(all, pace, Vector3.Slerp(start, far, 0.45f), Quaternion.AngleAxis(42f, neck) * Vector3.Slerp(start, far, 0.8f), WireApex + 0.07f, WirePace, 0.13f, 0.05f, i + 0.5f);
            }
            StrandMesh mesh = StrandObject("The Wiring", parent, all, WireMaterial());
            mesh.gameObject.AddComponent<HeartWiring>();
        }

        /// <summary>From one spot on a chamber's wall to points round an opening's rim.</summary>
        private static void Wires(List<Strand> all, JunctionChamber room, Vector3 from, Vector3 opening, float openingRadius, float start, float end, float[] turns)
        {
            for (int i = 0; i < turns.Length; i++)
                Along(all, room, from, (Rim(room, opening, openingRadius, turns[i]) - room.transform.position).normalized, start, end, 0.17f, 0.15f, i * 2f);
        }

        /// <summary>From each point round the inlet's rim over the ventricle towards its far end, each forking once.</summary>
        private static void Fan(List<Strand> all, JunctionChamber room, Vector3 inlet, float[] turns, float start, float end)
        {
            for (int i = 0; i < turns.Length; i++)
            {
                Vector3 from = (Rim(room, inlet, InletRadius, -turns[i], -inlet) - room.transform.position).normalized;
                Vector3 round = Vector3.ProjectOnPlane(from, inlet).normalized;
                Vector3 far = (-inlet + round * 0.45f).normalized;
                Along(all, room, from, far, start, end, 0.17f, 0.07f, i * 1.7f);
                Vector3 fork = Vector3.Slerp(from, far, 0.35f);
                float at = Mathf.Lerp(start, end, 0.35f);
                Along(all, room, fork, Quaternion.AngleAxis(50f, inlet) * Vector3.Slerp(from, far, 0.75f), at, end, 0.12f, 0.05f, i + 4f);
                Along(all, room, fork, Quaternion.AngleAxis(-44f, inlet) * Vector3.Slerp(from, far, 0.6f), at, end, 0.12f, 0.05f, i + 7f);
            }
        }

        private static void Along(List<Strand> all, JunctionChamber room, Vector3 from, Vector3 to, float start, float end, float r0, float r1, float seed)
        {
            List<Vector4> openings = Openings(room, 0.5f);
            List<Vector3> p = StrandMath.AlongWall(room.transform.position, room.Radius - 0.05f, from, to, 0.7f, 0.05f, seed, openings);
            all.Add(new Strand { points = p.ToArray(), startRadius = r0, endRadius = r1, startTime = start, endTime = end });
        }

        /// <summary>Straight down the wall of a vessel, from one chamber's rim to the next one's.</summary>
        private static void Down(List<Strand> all, Vector3 a, Vector3 b, float start, float end)
        {
            var p = new Vector3[Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(a, b) / 1.2f))];
            for (int i = 0; i < p.Length; i++) p[i] = Vector3.Lerp(a, b, i / (p.Length - 1f));
            all.Add(new Strand { points = p, startRadius = 0.16f, endRadius = 0.16f, startTime = start, endTime = end });
        }

        /// <summary>
        /// A point on the rim where a vessel along <paramref name="dir"/> meets the chamber, just inside the vessel's
        /// wall. Both ends of a vessel share an axis (<paramref name="axis"/>), so the same turn lines up.
        /// </summary>
        private static Vector3 Rim(JunctionChamber room, Vector3 dir, float vessel, float turn, Vector3? axis = null)
        {
            Vector3 along = axis ?? dir;
            Vector3 u = Vector3.Cross(along, Mathf.Abs(along.y) < 0.9f ? Vector3.up : Vector3.right).normalized;
            float r = room.Radius, inside = vessel - 0.1f;
            return room.transform.position + dir * Mathf.Sqrt(r * r - vessel * vessel) + Quaternion.AngleAxis(axis.HasValue ? -turn : turn, along) * u * inside;
        }

        /// <summary>A chamber's openings, as directions with how many degrees to keep from them (the rim plus <paramref name="margin"/> m).</summary>
        private static List<Vector4> Openings(JunctionChamber room, float margin)
        {
            var list = new List<Vector4>();
            foreach (JunctionChamber.Port p in room.Ports)
            {
                Vector3 d = room.transform.TransformDirection(p.direction).normalized;
                list.Add(new Vector4(d.x, d.y, d.z, Mathf.Asin(Mathf.Clamp01((p.vesselRadius + margin) / room.Radius)) * Mathf.Rad2Deg));
            }
            return list;
        }

        private static StrandMesh StrandObject(string name, Transform parent, List<Strand> strands, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            StrandMesh mesh = go.AddComponent<StrandMesh>();
            var view = go.GetComponent<MeshRenderer>();
            view.sharedMaterial = mat;
            view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mesh.Configure(strands.ToArray());
            return mesh;
        }
    }
}
