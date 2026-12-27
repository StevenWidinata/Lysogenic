using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using Strand = Lysogenic.World.StrandMesh.Strand;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 27.2: the patches of bacteria on the gut's walls, and the phages waiting about, in grey-box.</summary>
    public static partial class SandboxBuilder
    {
        private static void BuildGutCrowds(Transform r, JunctionChamber[] rooms, ProceduralTube[] tubes, Vector3 appendixAt, Zone zone, GameObject route)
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

            foreach (var c in CryptCrowds) Add(c.side, CryptCentre + c.dir.normalized * CryptRadius, -c.dir.normalized, 5f);

            // ---- The finale (27.5): the Locals' first patch in each part of the large intestine, in order ----
            GutCrowd LocalsNear(Vector3 centre, float off)
            {
                foreach (GutCrowd c in group.GetComponentsInChildren<GutCrowd>())
                    if (c.Holds == GutCrowd.Side.Locals && Vector3.Distance(c.transform.position, centre) < off) return c;
                throw new System.InvalidOperationException("No Locals there");
            }
            Vector3 On(ProceduralTube t, float share) => t.Path.Evaluate(t.Path.Length * share).Position;
            route.AddComponent<Lysogenic.Game.GutRun>().Configure(zone, new[]
            {
                LocalsNear(rooms[2].transform.position, CecumRadius + 0.5f), LocalsNear(On(tubes[1], 0.68f), LargeGut + 0.5f),
                LocalsNear(rooms[3].transform.position, TransverseRadius + 0.5f), LocalsNear(On(tubes[2], 0.35f), LargeGut + 0.5f),
                LocalsNear(rooms[4].transform.position, SigmoidRadius + 0.5f),
            }, new[] { tubes[1].GetComponent<Peristalsis>(), tubes[2].GetComponent<Peristalsis>() });

            // ---- Phages: one by the way in, so you meet one early; two in the appendix; the rest along the way ----
            var pack = new GameObject("Phages").transform;
            pack.SetParent(r, false);
            Vector3[] homes =
            {
                rooms[0].transform.position + new Vector3(1f, -1f, 1f), rooms[1].transform.position + Vector3.up * 2f,
                appendixAt + new Vector3(1.5f, 0f, 0f), appendixAt + new Vector3(-1.5f, 0.5f, 0f),
                rooms[3].transform.position + Vector3.down * 3f, tubes[2].Path.Evaluate(tubes[2].Path.Length * 0.12f).Position,
                CryptCentre - CryptNeckDir * 12f,
            };
            var views = new Transform[GutCrowdMath.Pack + 3];
            for (int i = 0; i < views.Length; i++) views[i] = PhageObject($"Phage {i + 1}", pack, i < homes.Length ? homes[i] : appendixAt);
            pack.gameObject.AddComponent<PhagePack>().Configure(views, homes);
            pack.gameObject.AddComponent<Lysogenic.Dev.GutHud>();
        }

        private const float GutCellSunk = 0.6f;

        /// <summary>Phase 27.3: what the gut's lining is made of, and the guards, half way along in the widest room.</summary>
        private static void FillGut(Transform r, Transform hosts, Palette pal)
        {
            (CellType lining, CellType goblet, CellType tuft, CellType door) = GutCellTypes();
            void Cell(string name, CellType t, Vector3 centre, float radius, float x, float y, float z)
            {
                Vector3 dir = new Vector3(x, y, z).normalized;
                HostCellObject(name, hosts, centre + dir * (radius - GutCellSunk), -dir, t, pal.Cells, 0f, 0f);
            }
            Cell("Enterocyte 1", lining, Duodenum, DuodenumRadius, 0.35f, 0.9f, -0.2f);
            Cell("Goblet Cell 1", goblet, Duodenum, DuodenumRadius, 0.35f, -0.1f, -0.93f);
            Cell("Enterocyte 2", lining, Ileum, IleumRadius, 0.1f, 0.35f, 0.93f);
            Cell("M Cell 1", door, Ileum, IleumRadius, -0.3f, -0.9f, 0.2f);
            Cell("Tuft Cell 1", tuft, Ileum, IleumRadius, 0.25f, 0.3f, -0.92f);
            Cell("Goblet Cell 2", goblet, Cecum, CecumRadius, 0.85f, -0.2f, 0.45f);
            Cell("Enterocyte 3", lining, Cecum, CecumRadius, -0.5f, 0.75f, 0.4f);
            Cell("Goblet Cell 3", goblet, Transverse, TransverseRadius, 0.3f, 0.85f, 0.4f);
            Cell("Tuft Cell 2", tuft, Transverse, TransverseRadius, -0.35f, -0.85f, -0.35f);
            Cell("Enterocyte 4", lining, Transverse, TransverseRadius, 0.1f, 0f, 1f);
            Cell("Goblet Cell 4", goblet, Sigmoid, SigmoidRadius, 0.9f, 0.4f, -0.2f);
            Cell("M Cell 2", door, Sigmoid, SigmoidRadius, -0.8f, 0f, 0.6f);

            Vector3 post = Transverse;
            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = post + new Vector3(0f, 5f, -3f),
                MacrophageWander = 5f,
                HighPatrol = Ring(post + Vector3.up * 5f, 6f, 5),
                LowPatrol = Ring(post + Vector3.down * 4f, 7f, 5),
                ExtraPatrol = Ring(post, 7f, 4, TransverseOut),
                Entrance = post + Vector3.up * 9f,
                CloudCentre = post,
                CloudSize = Vector3.one * 16f,
            });
        }

        /// <summary>A cell at the edge of five of the Locals' patches: yours once a phage has cleared them, or in a hurry.</summary>
        private static void GuardedCells(Transform r, Transform hosts, Palette pal)
        {
            (CellType lining, CellType goblet, CellType tuft, CellType door) = GutCellTypes();
            (string room, Vector3 centre, float radius, string name, CellType type)[] wanted =
            {
                ("Duodenum", Duodenum, DuodenumRadius, "Enterocyte 5", lining), ("Ileum", Ileum, IleumRadius, "Goblet Cell 5", goblet),
                ("Cecum", Cecum, CecumRadius, "M Cell 3", door), ("Transverse", Transverse, TransverseRadius, "Tuft Cell 3", tuft),
                ("Sigmoid", Sigmoid, SigmoidRadius, "Enterocyte 6", lining),
            };
            foreach (var w in wanted)
            {
                List<Vector3> avoid = DressingAvoidPoints();
                bool done = false;
                foreach (GutCrowd c in r.GetComponentsInChildren<GutCrowd>())
                {
                    Vector3 dir = (c.transform.position - w.centre) / w.radius;
                    if (done || c.Holds != GutCrowd.Side.Locals || Mathf.Abs(dir.magnitude - 1f) > 0.02f) continue;
                    for (int turn = 0; turn < 360 && !done; turn += 15)
                    {
                        Vector3 side = Vector3.ProjectOnPlane(Quaternion.AngleAxis(turn, dir) * Vector3.Cross(dir, Mathf.Abs(dir.y) < 0.9f ? Vector3.up : Vector3.right), dir).normalized;
                        Vector3 to = Vector3.RotateTowards(dir, side, 3.9f / w.radius, 0f).normalized;
                        Vector3 at = w.centre + to * (w.radius - GutCellSunk);
                        if (NearAny(at, avoid, 6f)) continue;
                        HostCellObject(w.name, hosts, at, -to, w.type, pal.Cells, 0f, 0f);
                        done = true;
                    }
                }
                if (!done) throw new System.InvalidOperationException($"No room for a cell among the Locals in {w.room}");
            }
        }

        private static (CellType lining, CellType goblet, CellType tuft, CellType door) GutCellTypes()
        {
            EnsureFolder(DataDir, "Cells");
            CellType lining = CellTypeAsset("Enterocyte", "Enterocyte", ReceptorShape.Wedge, 9f, 1f, 4f, 13f, 2f, 9f,
                "enterocyte", "Enterocyte",
                "The commonest cell of the gut's lining, with a brush of tiny fingers on top.",
                "The fingers give it a huge surface to take food in through. The whole lining is replaced every few days.",
                "Its receptor fits your Wedge spike. If the Locals sit on it, bring a phage first.");
            CellType goblet = CellTypeAsset("GutGobletCell", "Gut goblet cell", ReceptorShape.Block, 11f, 1.1f, 5f, 12f, 2.1f, 9f,
                "gut-goblet-cell", "Gut goblet cell",
                "A cousin of the airways' goblet cells: shaped like a wine glass and filled with packets of mucus.",
                "Its mucus lets food slide by, and keeps the gut's bacteria a little way off the lining. The large intestine has the most of them.",
                "Its receptor is a Block. Grow a Block spike, or borrow a gene from the Squatters.");
            CellType tuft = CellTypeAsset("TuftCell", "Tuft cell", ReceptorShape.Star, 15f, 1.3f, 6f, 12f, 2.2f, 9f,
                "tuft-cell", "Tuft cell",
                "A rare cell with a stiff tuft on top, tasting what goes by.",
                "It uses some of the same parts as the taste cells on your tongue, and warns the immune system when it tastes parasites.",
                "Its receptor is a Star. Grow a Star spike, or borrow a gene from the Squatters.");
            CellType door = CellTypeAsset("MCell", "M cell", ReceptorShape.Wedge, 9f, 0.6f, 3f, 16f, 1.4f, 5f,
                "m-cell", "M cell",
                "A cell that picks up samples from the gut and passes them to the immune cells waiting below.",
                "The body uses it to keep an eye on what's in the gut. Some germs use the same door to get in.",
                "Its receptor fits your Wedge spike and it opens fast, but it gets suspicious fast too.");
            return (lining, goblet, tuft, door);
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
