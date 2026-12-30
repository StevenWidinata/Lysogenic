using System.Collections.Generic;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEditor;
using UnityEngine;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 19.3: the lungs dressed with the Blender kit (Art/Lungs, from docs/art/lookdev-reference.blend).
    /// C-shaped cartilage rings run down the trachea and bronchi, soft lumps break up the walls between them, bubbly
    /// alveolus clusters cover the air sacs, and a larynx with a glowing slit closes the throat. Every piece is
    /// visual only (no colliders), so the tubes and chambers still decide where you can swim and crawl, and nothing
    /// is placed over a cell, a chest, a golden patch, a resting cell, a gate or a port.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string LungsKitDir = "Assets/_Project/Art/Lungs";

        /// <summary>Dress the lungs scene that has just been built. Call it after everything else is placed.</summary>
        private static void DressLungs(Transform root, ProceduralTube trachea, ProceduralTube right, ProceduralTube left,
            Vector3 membraneAxis)
        {
            Material cartilage = GetMaterial("Tissue_Cartilage", Color.white, 0.7f);
            Material wall = GetMaterial("Greybox_Airway", Color.white, 0.55f);
            Material alveoli = GetMaterial("Tissue_Alveoli", Color.white, 0.65f);
            Material throatLight = GetMaterial("Lungs_ThroatLight", new Color(0.85f, 0.95f, 1f), 0f, "Universal Render Pipeline/Unlit");
            throatLight.SetColor("_BaseColor", new Color(0.85f, 0.95f, 1f) * 4f);

            var dressing = new GameObject("Dressing (19.3)").transform;
            dressing.SetParent(root, false);
            List<Vector3> avoid = DressingAvoidPoints();
            var rng = new System.Random(1903);

            DressAirway(trachea, dressing, cartilage, wall, avoid, rng, 2.6f, 5f, 2f);
            DressAirway(right, dressing, cartilage, wall, avoid, rng, 2.4f, 2f, 2f);
            DressAirway(left, dressing, cartilage, wall, avoid, rng, 2.4f, 2f, 2f);

            DressChamber(root.Find("Right Air Sacs")?.GetComponent<JunctionChamber>(), dressing, alveoli, avoid, rng, 46, membraneAxis);
            DressChamber(root.Find("Left Air Sacs")?.GetComponent<JunctionChamber>(), dressing, alveoli, avoid, rng, 34, null);
            DressChamber(root.Find("Carina")?.GetComponent<JunctionChamber>(), dressing, wall, avoid, rng, 0, null, lumps: 22);

            DressMembrane(root.Find("Right Air Sacs/Membrane"), dressing, alveoli, rng);
            BuildLarynx(trachea, dressing, wall, throatLight);

            // Style-frame spots in the real lungs (19.3), for "Shoot Style Frames". Empty markers, nothing in play.
            TubePath.Sample t8 = trachea.Path.Evaluate(8f);
            ShotMarker("Trachea", dressing, t8.Position + t8.Normal * 1.2f, trachea.Path.Evaluate(24f).Position - t8.Normal * 1.5f);
            // From the side away from the opening airway's resting cell, so the larynx isn't hidden behind it.
            ShotMarker("Throat", dressing, trachea.Path.Evaluate(20f).Position + new Vector3(-1.8f, 0f, -1.8f), trachea.Path.Evaluate(0f).Position);
            TubePath.Sample rEnd = right.Path.Evaluate(right.Path.Length - 1.5f);
            ShotMarker("Air Sacs", dressing, rEnd.Position + Vector3.up * 1f, RightSacs + Vector3.down * 4f);
        }

        /// <summary>Everything the dressing must keep clear of.</summary>
        private static List<Vector3> DressingAvoidPoints()
        {
            var points = new List<Vector3>();
            void Add<T>() where T : Component
            {
                foreach (T c in Object.FindObjectsByType<T>(FindObjectsInactive.Include)) points.Add(c.transform.position);
            }
            Add<HostCell>();
            Add<RestingCell>();
            Add<FoodChest>();
            Add<GoldenPatch>();
            Add<ZoneGate>();
            Add<ZoneEntrance>();
            return points;
        }

        private static bool NearAny(Vector3 p, List<Vector3> points, float distance)
        {
            float d2 = distance * distance;
            foreach (Vector3 q in points) if ((p - q).sqrMagnitude < d2) return true;
            return false;
        }

        /// <summary>Rings every <paramref name="spacing"/> m down an airway, with lumps scattered between them.</summary>
        private static void DressAirway(ProceduralTube tube, Transform parent, Material ringMat, Material lumpMat,
            List<Vector3> avoid, System.Random rng, float spacing, float skipStart, float skipEnd)
        {
            var group = new GameObject($"{tube.name} dressing").transform;
            group.SetParent(parent, false);
            TubePath path = tube.Path;
            int rings = 0, lumps = 0;
            for (float d = skipStart; d < path.Length - skipEnd; d += spacing)
            {
                TubePath.Sample s = path.Evaluate(d);
                // A ring passing within reach of a cell would cut through it: leave that one out.
                bool clear = true;
                foreach (Vector3 q in avoid)
                {
                    Vector3 off = q - s.Position;
                    if (Mathf.Abs(Vector3.Dot(off, s.Tangent)) < 1.4f && off.magnitude < s.Radius + 2f) { clear = false; break; }
                }
                if (clear)
                {
                    float roll = (float)(rng.NextDouble() * 16.0 - 8.0);
                    Quaternion rot = Quaternion.LookRotation(s.Tangent, s.Normal) * Quaternion.Euler(0f, 0f, roll);
                    KitPiece("LK_CartilageRing", group, s.Position, rot, Vector3.one * (s.Radius * 1.01f), ringMat);
                    rings++;
                }

                // Two or three lumps between this ring and the next.
                int n = 2 + rng.Next(2);
                for (int k = 0; k < n; k++)
                {
                    float along = d + spacing * (0.25f + 0.5f * (float)rng.NextDouble());
                    if (along > path.Length - skipEnd) break;
                    float angle = (float)(rng.NextDouble() * 360.0);
                    TubePath.Sample ls = path.Evaluate(along);
                    Vector3 dir = TubeDir(tube, along, angle);
                    Vector3 at = ls.Position + dir * (ls.Radius + 0.05f);
                    if (NearAny(at, avoid, 2f)) continue;
                    Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir) *
                                     Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                    float size = 0.6f + (float)rng.NextDouble() * 0.9f;
                    KitPiece("LK_Lump", group, at, rot, new Vector3(size * 1.3f, size * 0.7f, size), lumpMat);
                    lumps++;
                }
            }
            Debug.Log($"[Lysogenic] {tube.name}: {rings} cartilage rings, {lumps} lumps.");
        }

        /// <summary>Bubble clusters (and lumps) over a chamber's wall, clear of its ports, its cells and any membrane.</summary>
        private static void DressChamber(JunctionChamber chamber, Transform parent, Material mat, List<Vector3> avoid,
            System.Random rng, int clusters, Vector3? membraneAxis, int lumps = 0)
        {
            if (chamber == null) return;
            var group = new GameObject($"{chamber.name} dressing").transform;
            group.SetParent(parent, false);
            float r = chamber.Radius;
            int placed = 0, tries = 0, wantLumps = lumps;
            while ((clusters > 0 || lumps > 0) && tries++ < 4000)
            {
                Vector3 dir = RandomDirection(rng);
                Vector3 local = chamber.transform.InverseTransformDirection(dir) * (r / chamber.transform.lossyScale.x);
                if (JunctionChamber.InPort(local * 1.02f, chamber.Ports)) continue;
                // Keep a margin round each port's mouth too.
                if (JunctionChamber.InPort(local * 0.9f, chamber.Ports)) continue;
                if (membraneAxis.HasValue && Mathf.Abs(Vector3.Dot(dir, membraneAxis.Value.normalized)) < 0.25f) continue;
                Vector3 at = chamber.transform.position + dir * (r + 0.1f);
                if (NearAny(at, avoid, clusters > 0 ? 4f : 2.5f)) continue;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, -dir) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                if (clusters > 0)
                {
                    float size = 1.8f + (float)rng.NextDouble() * 1.8f;
                    KitPiece("LK_AlveolusCluster", group, at, rot, Vector3.one * size, mat);
                    clusters--;
                }
                else
                {
                    float size = 0.9f + (float)rng.NextDouble() * 1.4f;
                    KitPiece("LK_Lump", group, at, rot, new Vector3(size * 1.3f, size * 0.7f, size), mat);
                    lumps--;
                }
                placed++;
            }
            Debug.Log($"[Lysogenic] {chamber.name}: {placed} pieces of dressing ({wantLumps} lumps wanted).");
        }

        /// <summary>
        /// Soft lumps on both faces of the right air sacs' membrane panels, so the sheet reads as tissue rather than a
        /// grid of blocks. They sit outside the plane the doors slide in, so a sliding door never meets one.
        /// </summary>
        private static void DressMembrane(Transform membrane, Transform parent, Material mat, System.Random rng)
        {
            if (membrane == null) return;
            var group = new GameObject("Membrane dressing").transform;
            group.SetParent(parent, false);
            int placed = 0;
            foreach (Transform panel in membrane)
            {
                if (!panel.name.StartsWith("Panel")) continue;
                Vector3 size = panel.localScale;
                for (int face = -1; face <= 1; face += 2)
                {
                    int n = 1 + rng.Next(2);
                    for (int k = 0; k < n; k++)
                    {
                        var local = new Vector3(((float)rng.NextDouble() - 0.5f) * size.x * 0.7f,
                            ((float)rng.NextDouble() - 0.5f) * size.y * 0.7f, face * size.z * 0.5f);
                        Vector3 at = membrane.TransformPoint(panel.localPosition + local);
                        if (Vector3.Distance(at, RightSacs) > RightSacsRadius - 1.5f) continue;
                        Vector3 outward = membrane.TransformDirection(new Vector3(0f, 0f, face));
                        float s = 1.2f + (float)rng.NextDouble() * 1.4f;
                        Quaternion rot = Quaternion.FromToRotation(Vector3.up, outward) * Quaternion.Euler(0f, (float)(rng.NextDouble() * 360.0), 0f);
                        KitPiece(rng.Next(3) == 0 ? "LK_AlveolusCluster" : "LK_Lump", group, at, rot,
                            new Vector3(s, s * 0.6f, s) * 0.8f, mat);
                        placed++;
                    }
                }
            }
            Debug.Log($"[Lysogenic] Membrane: {placed} pieces of dressing.");
        }

        private static Vector3 RandomDirection(System.Random rng)
        {
            float z = (float)(rng.NextDouble() * 2.0 - 1.0);
            float a = (float)(rng.NextDouble() * Mathf.PI * 2.0);
            float s = Mathf.Sqrt(1f - z * z);
            return new Vector3(s * Mathf.Cos(a), z, s * Mathf.Sin(a));
        }

        /// <summary>
        /// The throat: a dome closing the top of the trachea with an almond slit (the vocal folds), and cold light
        /// from the outside air glowing through it, so looking up reads as "the way out" rather than a hole.
        /// </summary>
        private static void BuildLarynx(ProceduralTube trachea, Transform parent, Material wall, Material light)
        {
            TubePath.Sample top = trachea.Path.Evaluate(0f);
            Vector3 up = -top.Tangent;
            var group = new GameObject("Larynx").transform;
            group.SetParent(parent, false);
            group.SetPositionAndRotation(top.Position, Quaternion.LookRotation(Vector3.ProjectOnPlane(Vector3.forward, up), up));
            GameObject folds = KitPiece("LK_Larynx", group, top.Position - up * 0.4f, group.rotation, new Vector3(1f, 1.4f, 1f) * (top.Radius * 1.04f), wall);
            var glow = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            glow.name = "Outside Air (glow)";
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.transform.SetParent(group, false);
            // Just above the slit (the dome's opening is 0.8 of its height, which is 1.4 x 1.04 x the radius).
            float slitHeight = top.Radius * 1.04f * 1.4f * 0.8f - 0.4f;
            glow.transform.position = top.Position + up * (slitHeight + 0.7f);
            glow.transform.localScale = new Vector3(top.Radius * 1.3f, 0.5f, top.Radius * 0.7f);
            glow.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            glow.GetComponent<Renderer>().sharedMaterial = light;

            // The sneeze blows the folds open (31.3), so neither can be part of the static batch: then the light fills the
            // end of the trachea.
            foreach (Transform t in folds.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
            float wide = top.Radius * 2.5f;
            Object.FindAnyObjectByType<Game.SneezeRun>().SetThroat(folds.transform, glow.transform, Vector3.up * 0.6f, new Vector3(wide, 0.5f, wide));

            // The old flat cap stays as the throat's collider, but is no longer drawn.
            Transform cap = trachea.transform.Find("Throat (closed)");
            if (cap != null && cap.TryGetComponent(out MeshRenderer capRenderer)) Object.DestroyImmediate(capRenderer);
        }

        /// <summary>A visual piece from a model file: no collider, static, the builder's material.</summary>
        private static GameObject KitPiece(string file, Transform parent, Vector3 pos, Quaternion rot, Vector3 scale, Material mat,
            string dir = LungsKitDir)
        {
            string path = $"{dir}/{file}.fbx";
            var importer = (ModelImporter)AssetImporter.GetAtPath(path);
            if (importer == null) throw new System.InvalidOperationException($"Missing model {path}");
            if (importer.materialImportMode != ModelImporterMaterialImportMode.None)
            {
                importer.materialImportMode = ModelImporterMaterialImportMode.None;
                importer.SaveAndReimport();
            }
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, parent);
            go.transform.SetPositionAndRotation(pos, rot);
            go.transform.localScale = scale;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>())
            {
                r.sharedMaterial = mat;
                // The walls don't cast shadows (the key light would leave a closed tube all in shadow), so their
                // dressing mustn't either, or every lump throws a blot across the wall.
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            foreach (Transform t in go.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = true;
            return go;
        }
    }
}
