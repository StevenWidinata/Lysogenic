using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 27.2: the patches of bacteria on the gut's walls, and the phages waiting about, in grey-box.</summary>
    public static partial class SandboxBuilder
    {
        private static void BuildGutCrowds(Transform r, JunctionChamber[] rooms, ProceduralTube[] tubes, Vector3 appendixAt)
        {
            var group = new GameObject("Crowds").transform;
            group.SetParent(r, false);
            Material localsMat = GetMaterial("Gut_Locals", ZoneLook.Hex(0x6F8FE3), 0.6f), squattersMat = GetMaterial("Gut_Squatters", ZoneLook.Hex(0xB9A63B), 0.6f);
            var rng = new System.Random(2721);
            List<Vector3> avoid = DressingAvoidPoints(), placed = new();
            int locals = 0, squatters = 0;

            void Add(GutCrowd.Side side, Vector3 at, Vector3 inward, float size)
            {
                placed.Add(at);
                string name = side == GutCrowd.Side.Locals ? $"Locals {++locals}" : $"Squatters {++squatters}";
                var go = new GameObject(name);
                go.transform.SetParent(group, false);
                go.transform.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, inward));
                // Both live here from the start, one of them hidden, so the patch can change hands.
                Transform a = Rods("Locals", go.transform, localsMat, size, rng, 46, 0.95f, 0.13f, 0.1f);
                Transform b = Rods("Squatters", go.transform, squattersMat, size, rng, 34, 0.7f, 0.24f, 0.7f);
                go.AddComponent<GutCrowd>().Configure(side, size, a, b);
            }

            void InRoom(JunctionChamber room, int ofLocals, int ofSquatters)
            {
                List<Vector4> openings = Openings(room, 3.2f);
                int total = ofLocals + ofSquatters, done = 0;
                for (int tries = 0; done < total && tries < 6000; tries++)
                {
                    Vector3 dir = RandomDirection(rng);
                    if (StrandMath.KeepClear(dir, openings) != dir) continue;
                    Vector3 at = room.transform.position + dir * room.Radius;
                    if (NearAny(at, avoid, 6f) || NearAny(at, placed, 9f)) continue;
                    Add(done < ofLocals ? GutCrowd.Side.Locals : GutCrowd.Side.Squatters, at, -dir, 5f);
                    done++;
                }
                if (done < total) throw new System.InvalidOperationException($"No room for {total} crowds in {room.name}: {done}");
            }

            void InTube(ProceduralTube tube, float share, GutCrowd.Side side)
            {
                TubePath.Sample s = tube.Path.Evaluate(tube.Path.Length * share);
                Vector3 dir = Quaternion.AngleAxis((float)rng.NextDouble() * 360f, s.Tangent) * s.Normal;
                Add(side, s.Position + dir * s.Radius, -dir, 4f);
            }

            // Duodenum, ileum, cecum, transverse, sigmoid.
            InRoom(rooms[0], 1, 0);
            InRoom(rooms[1], 1, 1);
            InRoom(rooms[2], 2, 1);
            InRoom(rooms[3], 2, 1);
            InRoom(rooms[4], 2, 0);
            // Jejunum, ascending, descending.
            InTube(tubes[0], 0.3f, GutCrowd.Side.Locals);
            InTube(tubes[0], 0.52f, GutCrowd.Side.Squatters);
            InTube(tubes[0], 0.74f, GutCrowd.Side.Locals);
            InTube(tubes[1], 0.35f, GutCrowd.Side.Squatters);
            InTube(tubes[1], 0.68f, GutCrowd.Side.Locals);
            InTube(tubes[2], 0.35f, GutCrowd.Side.Locals);
            InTube(tubes[2], 0.68f, GutCrowd.Side.Squatters);

            // ---- Phages: one by the way in, so you meet one early; two in the appendix; the rest along the way ----
            var pack = new GameObject("Phages").transform;
            pack.SetParent(r, false);
            Vector3[] homes =
            {
                rooms[0].transform.position + new Vector3(1f, -1f, 1f), rooms[1].transform.position + Vector3.up * 2f,
                appendixAt + new Vector3(1.5f, 0f, 0f), appendixAt + new Vector3(-1.5f, 0.5f, 0f),
                rooms[3].transform.position + Vector3.down * 3f, tubes[2].Path.Evaluate(tubes[2].Path.Length * 0.12f).Position,
            };
            var views = new Transform[GutCrowdMath.Pack + 2];
            for (int i = 0; i < views.Length; i++) views[i] = PhageObject($"Phage {i + 1}", pack, i < homes.Length ? homes[i] : appendixAt);
            pack.gameObject.AddComponent<PhagePack>().Configure(views, homes);
            pack.gameObject.AddComponent<Lysogenic.Dev.GutHud>();
        }

        /// <summary>A lawn of little rods standing on a patch of wall; the more they lean, the messier the crowd.</summary>
        private static Transform Rods(string name, Transform parent, Material mat, float size, System.Random rng, int count, float length, float thick, float lean)
        {
            var all = new List<Strand>();
            float R(float a, float b) => Mathf.Lerp(a, b, (float)rng.NextDouble());
            for (int i = 0; i < count; i++)
            {
                float turn = i * 137.5f * Mathf.Deg2Rad, off = size * 0.72f * Mathf.Sqrt((i + 0.5f) / count);
                // The wall curves up towards you round the patch.
                var foot = new Vector3(Mathf.Cos(turn) * off, off * off / 24f - 0.1f, Mathf.Sin(turn) * off);
                Vector3 up = (Vector3.up + new Vector3(R(-lean, lean), 0f, R(-lean, lean))).normalized * (length * R(0.75f, 1.25f));
                Vector3 bend = new Vector3(R(-lean, lean), 0f, R(-lean, lean)) * 0.3f;
                all.Add(new Strand
                {
                    points = new[] { foot, foot + up * 0.12f, foot + up * 0.35f + bend * 0.6f, foot + up * 0.65f + bend, foot + up * 0.88f + bend * 0.6f, foot + up },
                    startRadius = thick, endRadius = thick,
                });
            }
            StrandMesh mesh = StrandObject(name, parent, all, mat);
            mesh.Configure(all.ToArray(), 8, true);
            mesh.gameObject.isStatic = false;
            mesh.transform.localPosition = Vector3.zero;
            mesh.transform.localRotation = Quaternion.identity;
            return mesh.transform;
        }

        /// <summary>A phage as everyone draws it: a faceted head on a tail with thin legs.</summary>
        private static Transform PhageObject(string name, Transform parent, Vector3 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            Material head = GetMaterial("Gut_PhageHead", ZoneLook.Hex(0xE8E4F5), 0.7f), leg = GetMaterial("Gut_PhageLeg", ZoneLook.Hex(0x4A3E78), 0.4f);
            GameObject Part(PrimitiveType type, string part, Vector3 pos, Vector3 scale, Material mat, Quaternion rot)
            {
                GameObject p = Primitive(type, part, go.transform, pos, scale, mat);
                p.transform.localRotation = rot;
                Object.DestroyImmediate(p.GetComponent<Collider>());
                return p;
            }
            // Two boxes turned through each other make a many-sided head.
            Part(PrimitiveType.Cube, "Head A", new Vector3(0f, 0.42f, 0f), Vector3.one * 0.36f, head, Quaternion.Euler(45f, 0f, 35f));
            Part(PrimitiveType.Cube, "Head B", new Vector3(0f, 0.42f, 0f), Vector3.one * 0.36f, head, Quaternion.Euler(0f, 45f, 35f));
            Part(PrimitiveType.Cylinder, "Tail", Vector3.zero, new Vector3(0.1f, 0.2f, 0.1f), leg, Quaternion.identity);
            for (int i = 0; i < 6; i++)
            {
                Quaternion round = Quaternion.Euler(0f, i * 60f, 0f);
                Part(PrimitiveType.Cylinder, $"Leg {i + 1}", round * new Vector3(0.18f, -0.2f, 0f), new Vector3(0.035f, 0.21f, 0.035f), leg, round * Quaternion.Euler(0f, 0f, 62f));
            }
            return go.transform;
        }
    }
}
