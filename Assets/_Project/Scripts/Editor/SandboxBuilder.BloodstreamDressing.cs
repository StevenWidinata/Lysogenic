using System.Collections.Generic;
using Lysogenic.World;
using UnityEditor;
using UnityEngine;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 20.1: the bloodstream dressed with its Blender kit (Art/Bloodstream, from docs/art/lookdev-reference.blend,
    /// collection BloodstreamKit), and the world kit (Art/World, collection WorldKit) that replaces the last grey-box
    /// pieces in both zones. Soft folds ring the vessels (so riding the fast lane reads as speed), fleshy lips frame
    /// every opening into a junction, the pulmonary valve's three leaflets hang open where the artery leaves the heart
    /// junction, and lumps break up the junction walls. Like the lungs' dressing, every piece is visual only (no
    /// colliders, no shadows) and keeps clear of cells, chests, gates and entrances.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string BloodKitDir = "Assets/_Project/Art/Bloodstream";
        private const string WorldKitDir = "Assets/_Project/Art/World";

        /// <summary>Dress the bloodstream scene that has just been built. Call it after everything else is placed.</summary>
        private static void DressBloodstream(Transform root, ProceduralTube artery, ProceduralTube vein,
            JunctionChamber heart, JunctionChamber lung)
        {
            Material fold = GetMaterial("Tissue_VesselFold", Color.white, 0.7f);
            Material valve = GetMaterial("Tissue_Valve", Color.white, 0.75f);
            Material wall = GetMaterial("Greybox_Junction", Color.white, 0.55f);

            var dressing = new GameObject("Dressing (20.1)").transform;
            dressing.SetParent(root, false);
            List<Vector3> avoid = DressingAvoidPoints();
            var rng = new System.Random(2001);

            DressVessel(artery, dressing, fold, wall, avoid, rng, 5.5f, 6f, 4f);
            DressVessel(vein, dressing, fold, wall, avoid, rng, 5f, 4f, 4f);
            foreach (JunctionChamber j in new[] { heart, lung })
            {
                PortLips(j, dressing, fold);
                DressChamber(j, dressing, wall, avoid, rng, 0, null, lumps: 26);
            }

            // The pulmonary valve: three leaflets pressed open by the flow, just inside the artery's mouth.
            TubePath.Sample v = artery.Path.Evaluate(3.5f);
            KitPiece("BK_Valve", dressing, v.Position, Quaternion.LookRotation(v.Tangent, v.Normal), Vector3.one * v.Radius, valve, BloodKitDir)
                .name = "Pulmonary Valve";

            // Style-frame spots in the real bloodstream, for "Shoot Style Frames". Empty markers, nothing in play.
            TubePath.Sample a = artery.Path.Evaluate(14f);
            ShotMarker("Artery", dressing, a.Position - a.Normal * 1.2f, artery.Path.Evaluate(40f).Position);
            ShotMarker("Heart Junction", dressing, heart.transform.position + new Vector3(-6f, -4f, -7f), v.Position);
            TubePath.Sample pool = vein.Path.Evaluate(vein.Path.Length * 0.42f);
            ShotMarker("Vein Pool", dressing, pool.Position + pool.Normal * 2f, vein.Path.Evaluate(vein.Path.Length * 0.62f).Position);
        }

        /// <summary>Soft folds every <paramref name="spacing"/> m down a vessel, with a few lumps between them.</summary>
        private static void DressVessel(ProceduralTube tube, Transform parent, Material foldMat, Material lumpMat,
            List<Vector3> avoid, System.Random rng, float spacing, float skipStart, float skipEnd)
        {
            var group = new GameObject($"{tube.name} dressing").transform;
            group.SetParent(parent, false);
            TubePath path = tube.Path;
            int folds = 0, lumps = 0;
            for (float d = skipStart; d < path.Length - skipEnd; d += spacing)
            {
                TubePath.Sample s = path.Evaluate(d);
                bool clear = true;
                foreach (Vector3 q in avoid)
                {
                    Vector3 off = q - s.Position;
                    if (Mathf.Abs(Vector3.Dot(off, s.Tangent)) < 1.6f && off.magnitude < s.Radius + 2f) { clear = false; break; }
                }
                if (clear)
                {
                    float roll = (float)(rng.NextDouble() * 360.0);
                    Quaternion rot = Quaternion.LookRotation(s.Tangent, s.Normal) * Quaternion.Euler(0f, 0f, roll);
                    KitPiece("BK_WallFold", group, s.Position, rot, Vector3.one * s.Radius, foldMat, BloodKitDir);
                    folds++;
                }
                int n = 1 + rng.Next(2);
                for (int k = 0; k < n; k++)
                {
                    float along = d + spacing * (0.25f + 0.5f * (float)rng.NextDouble());
                    if (along > path.Length - skipEnd) break;
                    TubePath.Sample ls = path.Evaluate(along);
                    Vector3 dir = TubeDir(tube, along, (float)(rng.NextDouble() * 360.0));
                    Vector3 at = ls.Position + dir * (ls.Radius + 0.05f);
                    if (NearAny(at, avoid, 2f)) continue;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                    float size = 0.8f + (float)rng.NextDouble() * 1.1f;
                    KitPiece("LK_Lump", group, at, rot, new Vector3(size * 1.4f, size * 0.6f, size), lumpMat);
                    lumps++;
                }
            }
            Debug.Log($"[Lysogenic] {tube.name}: {folds} folds, {lumps} lumps.");
        }

        /// <summary>A fleshy lip round every opening in a junction's wall, so each way in or out reads as a mouth.</summary>
        private static void PortLips(JunctionChamber chamber, Transform parent, Material mat)
        {
            float r = chamber.Radius;
            foreach (JunctionChamber.Port p in chamber.Ports)
            {
                Vector3 dir = chamber.transform.TransformDirection(p.direction).normalized;
                float rv = p.vesselRadius;
                if (rv >= r) continue;
                Vector3 at = chamber.transform.position + dir * Mathf.Sqrt(r * r - rv * rv);
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir);
                KitPiece("BK_PortLip", parent, at, rot, new Vector3(rv, rv * 0.8f, rv), mat, BloodKitDir).name = $"{chamber.name} lip";
            }
        }

        /// <summary>The mesh inside a kit model file (its only one).</summary>
        private static Mesh KitMesh(string file, string dir = WorldKitDir)
        {
            string path = $"{dir}/{file}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new System.InvalidOperationException($"Missing model {path}");
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
                if (o is Mesh m) return m;
            throw new System.InvalidOperationException($"No mesh in {path}");
        }

        /// <summary>Give a grey-box shape a kit model's mesh, keeping its place, collider and behaviour.</summary>
        private static void UseKitMesh(GameObject go, string file, string dir = WorldKitDir) =>
            go.GetComponent<MeshFilter>().sharedMesh = KitMesh(file, dir);
    }
}
