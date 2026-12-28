using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 29.2: the kidneys' cells, each with the ring of beads that shows what size it wants, and the guards in the distal tubule.</summary>
    public static partial class SandboxBuilder
    {
        private const float KidneyCellSunk = 0.6f;

        private static void FillKidneys(Transform r, Palette pal)
        {
            EnsureFolder(DataDir, "Cells");
            CellType podocyte = CellTypeAsset("Podocyte", "Podocyte", ReceptorShape.Wedge, 10f, 0.9f, 4f, 14f, 1.8f, 13f,
                "podocyte", "Podocyte",
                "A cell with many little feet, wrapped round the tiny blood vessels where the kidney filters blood.",
                "Its feet lace together and leave narrow slits between them. Water and small things slip through; blood cells and most proteins are too big. A grown-up's body can hardly replace podocytes, so lost ones are missed.",
                "Its receptor fits your Wedge spike. It wants you small first, and big halfway through. The ring of beads shows which.");
            CellType proximal = CellTypeAsset("ProximalTubuleCell", "Proximal tubule cell", ReceptorShape.Block, 11f, 1f, 5f, 14f, 1.8f, 13f,
                "proximal-tubule-cell", "Proximal tubule cell",
                "A busy cell at the start of the kidney's tubes, covered in tiny bristles like a brush.",
                "It takes back what the body wants to keep: nearly all the sugar, and about two thirds of the water and salt that were filtered out.",
                "Its receptor is a Block. It wants you big first, and small halfway through. The ring of beads shows which.");
            CellType principal = CellTypeAsset("PrincipalCell", "Principal cell", ReceptorShape.Star, 13f, 1f, 5f, 13f, 1.9f, 13f,
                "principal-cell", "Principal cell",
                "A cell in the last stretch of the kidney's tubes that decides how much water you keep.",
                "When you're short of water, a hormone from the brain tells it to open water channels and take more back. That's why your urine is darker when you haven't drunk much.",
                "Its receptor is a Star. It wants you small first, and big halfway through. The ring of beads shows which.");
            podocyte.opensTo = principal.opensTo = Size.Small;
            proximal.opensTo = Size.Big;

            var hosts = new GameObject("Host Cells").transform;
            hosts.SetParent(r, false);
            Material bead = GetMaterial("Kidney_Light", Color.white, 0.6f);
            void Cell(string name, CellType t, Vector3 centre, float radius, float x, float y, float z)
            {
                Vector3 dir = new Vector3(x, y, z).normalized;
                HostCellObject(name, hosts, centre + dir * (radius - KidneyCellSunk), -dir, t, pal.Cells, 0f, 0f);
                var cell = hosts.Find(name).GetComponent<HostCell>();
                var sign = new GameObject("What Size It Wants");
                sign.transform.SetParent(cell.Receptor, false);
                var beads = new Renderer[10];
                for (int i = 0; i < beads.Length; i++)
                {
                    GameObject b = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    Object.DestroyImmediate(b.GetComponent<Collider>());
                    b.name = $"Bead {i + 1}";
                    b.transform.SetParent(sign.transform, false);
                    beads[i] = b.GetComponent<MeshRenderer>();
                    beads[i].sharedMaterial = bead;
                    beads[i].shadowCastingMode = ShadowCastingMode.Off;
                }
                sign.AddComponent<SizeSign>().Configure(cell, beads);
            }
            Cell("Podocyte 1", podocyte, Glomerulus, GlomerulusRadius, -0.9f, -0.1f, -0.35f);
            Cell("Podocyte 2", podocyte, Glomerulus, GlomerulusRadius, 0.75f, 0.6f, 0.25f);
            Cell("Podocyte 3", podocyte, Glomerulus, GlomerulusRadius, -0.5f, -0.8f, 0.3f);
            Cell("Podocyte 4", podocyte, Capsule, CapsuleRadius, 0.3f, -0.85f, -0.4f);
            Cell("Proximal Tubule Cell 1", proximal, Capsule, CapsuleRadius, 0.9f, 0.1f, 0.3f);
            Cell("Proximal Tubule Cell 2", proximal, Capsule, CapsuleRadius, -0.3f, 0.95f, 0.1f);
            Cell("Proximal Tubule Cell 3", proximal, HenleLoop, HenleRadius, 0.85f, -0.1f, -0.5f);
            Cell("Proximal Tubule Cell 4", proximal, HenleLoop, HenleRadius, -0.85f, -0.1f, 0.5f);
            Cell("Principal Cell 1", principal, Distal, DistalRadius, 0.6f, 0.75f, -0.3f);
            Cell("Principal Cell 2", principal, Distal, DistalRadius, -0.5f, -0.7f, 0.5f);
            Cell("Principal Cell 3", principal, Distal, DistalRadius, -0.1f, 0.6f, -0.8f);
            Cell("Principal Cell 4", principal, Pelvis, PelvisRadius, 0.3f, 0.6f, 0.75f);
            Cell("Principal Cell 5", principal, Pelvis, PelvisRadius, 0.2f, 0.1f, -1f);

            // In the Sifter's room.
            Cell("Podocyte 5", podocyte, SiftCentre, SiftRadius, 0.9f, 0.3f, 0.1f);
            Cell("Podocyte 6", podocyte, SiftCentre, SiftRadius, -0.6f, -0.6f, 0.5f);
            Cell("Proximal Tubule Cell 5", proximal, SiftCentre, SiftRadius, 0.3f, -0.3f, -0.9f);
            Cell("Proximal Tubule Cell 6", proximal, SiftCentre, SiftRadius, -0.9f, 0.1f, -0.4f);
            Cell("Principal Cell 6", principal, SiftCentre, SiftRadius, 0.35f, -0.7f, 0.6f);

            Vector3 post = Distal;
            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = post + new Vector3(0f, 4.5f, -3f),
                MacrophageWander = 4.5f,
                HighPatrol = Ring(post + Vector3.up * 5f, 5.5f, 5),
                LowPatrol = Ring(post + Vector3.down * 4f, 6f, 5),
                ExtraPatrol = Ring(post, 7f, 4, Vector3.right),
                Entrance = post + Vector3.up * 8.5f,
                CloudCentre = post,
                CloudSize = Vector3.one * 14f,
            });
        }
    }
}
