using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 28.2: the liver's cells, each kind with the nutrient it takes in hanging over it, the nutrients drifting
    /// through to dress up in, and the guards in the lobule.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const float LiverCellSunk = 0.6f;

        private static void FillLiver(Transform r, Palette pal, ProceduralTube[] ways)
        {
            EnsureFolder(DataDir, "Cells");
            CellType hepatocyte = CellTypeAsset("Hepatocyte", "Hepatocyte", ReceptorShape.Block, 10f, 1.1f, 5f, 14f, 2f, 9f,
                "hepatocyte", "Hepatocyte",
                "The liver's worker cell. It does hundreds of jobs, from making bile to breaking down medicines.",
                "It takes sugar out of the blood after a meal, stores it, and lets it back out when you're hungry. If part of a liver is cut away, these cells can grow it back.",
                "It takes in sugar. Dress as sugar and it opens whatever your spike; otherwise its receptor is a Block.");
            CellType stellate = CellTypeAsset("StellateCell", "Stellate cell", ReceptorShape.Star, 14f, 1.2f, 6f, 12f, 2.1f, 9f,
                "stellate-cell", "Stellate cell",
                "A star-shaped cell tucked in behind the liver's blood channels, full of small drops of fat.",
                "Most of the body's vitamin A is kept in those drops. When the liver is hurt again and again, these cells are the ones that make scars.",
                "It takes in fat. Dress as fat and it opens whatever your spike; otherwise its receptor is a Star.");
            CellType lining = CellTypeAsset("SinusoidLiningCell", "Sinusoid lining cell", ReceptorShape.Wedge, 9f, 0.8f, 4f, 13f, 1.8f, 7f,
                "sinusoid-lining-cell", "Sinusoid lining cell",
                "A thin cell lining the liver's blood channels, full of tiny holes, like a sieve.",
                "It lets food through to the cells behind and clears waste out of the blood. It also tells the rest of the liver how much iron the body has.",
                "It takes in iron, and its receptor fits your Wedge spike.");

            var hosts = new GameObject("Host Cells").transform;
            hosts.SetParent(r, false);
            var signs = new GameObject("What They Take").transform;
            signs.SetParent(r, false);
            FoodLook food = LoadFoodLook();
            void Cell(string name, CellType t, Vector3 centre, float radius, float x, float y, float z)
            {
                Vector3 dir = new Vector3(x, y, z).normalized, at = centre + dir * (radius - LiverCellSunk);
                HostCellObject(name, hosts, at, -dir, t, pal.Cells, 0f, 0f);
                // Off to one side of its receptor, so it doesn't sit where you dock.
                FoodChest.Nutrient n = FoodCoatMath.Wants(t.entry.id).Value;
                Vector3 across = Vector3.ProjectOnPlane(Mathf.Abs(dir.y) < 0.8f ? Vector3.up : Vector3.forward, dir).normalized;
                NutrientView($"{name} takes {FoodCoatMath.Name(n)}", signs, at - dir * 1.2f + across * 2.5f, n, Skin(food, n), 0.42f);
            }
            Cell("Hepatocyte 1", hepatocyte, PortalVein, PortalRadius, -0.9f, 0.15f, -0.35f);
            Cell("Sinusoid Lining Cell 1", lining, PortalVein, PortalRadius, -0.35f, -0.9f, 0.3f);
            Cell("Hepatocyte 2", hepatocyte, PortalVein, PortalRadius, 0.05f, -0.35f, 0.94f);
            Cell("Hepatocyte 3", hepatocyte, Lobule, LobuleRadius, 0.5f, -0.86f, -0.1f);
            Cell("Stellate Cell 1", stellate, Lobule, LobuleRadius, -0.55f, -0.75f, 0.35f);
            Cell("Hepatocyte 4", hepatocyte, Lobule, LobuleRadius, 0.35f, 0.92f, 0.15f);
            Cell("Sinusoid Lining Cell 2", lining, Lobule, LobuleRadius, -0.5f, 0.85f, -0.15f);
            Cell("Hepatocyte 5", hepatocyte, Lobule, LobuleRadius, 0f, 0.35f, -0.94f);
            Cell("Stellate Cell 2", stellate, Lobule, LobuleRadius, 0f, -0.1f, 1f);
            Cell("Hepatocyte 6", hepatocyte, CentralVein, CentralRadius, -0.85f, 0.5f, 0.15f);
            Cell("Sinusoid Lining Cell 3", lining, CentralVein, CentralRadius, 0.35f, 0.9f, -0.25f);
            Cell("Stellate Cell 3", stellate, CentralVein, CentralRadius, -0.7f, -0.45f, 0.55f);
            Cell("Sinusoid Lining Cell 4", lining, Lobule + BileDir * 40f, GallbladderRadius, -0.75f, -0.5f, -0.4f);
            // In the Inspector's room.
            Cell("Hepatocyte 7", hepatocyte, CheckCentre, CheckRadius, 0.45f, 0.65f, 0.6f);
            Cell("Hepatocyte 8", hepatocyte, CheckCentre, CheckRadius, 0.5f, -0.6f, -0.6f);
            Cell("Stellate Cell 4", stellate, CheckCentre, CheckRadius, 0.45f, 0.6f, -0.65f);
            Cell("Sinusoid Lining Cell 5", lining, CheckCentre, CheckRadius, 0.45f, -0.65f, 0.6f);
            Cell("Sinusoid Lining Cell 6", lining, CheckCentre, CheckRadius, 0.98f, 0f, 0.05f);

            // ---- Food to dress up in ----
            var group = new GameObject("Disguises").transform;
            group.SetParent(r, false);
            Vector3 On(int way, float share) => ways[way].Path.Evaluate(ways[way].Path.Length * share).Position;
            (FoodChest.Nutrient kind, Vector3 at)[] loose =
            {
                // The sugar is clear of the line from the left sinusoid to the store: that one is for fat (28.4).
                (FoodChest.Nutrient.Sugar, PortalVein + new Vector3(6f, -5f, 3f)), (FoodChest.Nutrient.Iron, PortalVein + new Vector3(-5f, -5f, 0f)),
                (FoodChest.Nutrient.Fat, On(0, 0.7f)), (FoodChest.Nutrient.Sugar, On(1, 0.7f)),
                (FoodChest.Nutrient.Sugar, Lobule + new Vector3(6f, 3f, 2f)), (FoodChest.Nutrient.Fat, Lobule + new Vector3(-6f, -3f, 3f)), (FoodChest.Nutrient.Iron, Lobule + new Vector3(-3f, 7f, -3f)),
                (FoodChest.Nutrient.Fat, On(2, 0.6f)), (FoodChest.Nutrient.Sugar, On(3, 0.6f)), (FoodChest.Nutrient.Iron, CentralVein + new Vector3(3f, 3f, -2f)),
                (FoodChest.Nutrient.Sugar, CheckCentre + new Vector3(2f, 9f, -5f)), (FoodChest.Nutrient.Iron, CheckCentre + new Vector3(3f, -9f, -4f)), (FoodChest.Nutrient.Fat, CheckCentre + new Vector3(-2f, 1f, 11f)),
            };
            var motes = new Transform[loose.Length];
            var kinds = new FoodChest.Nutrient[loose.Length];
            for (int i = 0; i < loose.Length; i++)
            {
                kinds[i] = loose[i].kind;
                motes[i] = NutrientView($"Loose {FoodCoatMath.Name(kinds[i])} {i + 1}", group, loose[i].at, kinds[i], Skin(food, kinds[i]), 0.8f);
            }
            var coats = new GameObject[3];
            for (int k = 0; k < coats.Length; k++)
            {
                var kind = (FoodChest.Nutrient)k;
                var coat = new GameObject($"Dressed as {FoodCoatMath.Name(kind)}").transform;
                coat.SetParent(group, false);
                // A loose shell of pieces, so you can still see yourself inside it.
                for (int i = 0; i < 16; i++)
                {
                    float up = 1f - 2f * (i + 0.5f) / 16f, around = i * 2.39996f, flat = Mathf.Sqrt(1f - up * up);
                    Transform piece = NutrientView($"Piece {i + 1}", coat, Vector3.zero, kind, Skin(food, kind), 0.34f);
                    piece.localPosition = new Vector3(Mathf.Cos(around) * flat, up, Mathf.Sin(around) * flat) * 1.25f;
                }
                coat.gameObject.SetActive(false);
                coats[k] = coat.gameObject;
            }
            group.gameObject.AddComponent<FoodCoat>().Configure(motes, kinds, coats);

            Vector3 post = Lobule;
            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = post + new Vector3(0f, 6f, -4f),
                MacrophageWander = 6f,
                HighPatrol = Ring(post + Vector3.up * 6f, 7f, 5),
                LowPatrol = Ring(post + Vector3.down * 5f, 8f, 5),
                ExtraPatrol = Ring(post, 9f, 4, Vector3.right),
                Entrance = post + Vector3.up * 11f,
                CloudCentre = post,
                CloudSize = Vector3.one * 18f,
            });
        }

        /// <summary>One lump of a nutrient, told apart by shape as well as colour: sugar a cube, fat a ball, iron a spiky block.</summary>
        private static Transform NutrientView(string name, Transform parent, Vector3 at, FoodChest.Nutrient kind, Material mat, float size)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.position = at;
            void Part(PrimitiveType shape, Vector3 scale, Quaternion turn)
            {
                GameObject p = GameObject.CreatePrimitive(shape);
                Object.DestroyImmediate(p.GetComponent<Collider>());
                p.transform.SetParent(go, false);
                p.transform.localScale = scale * size;
                p.transform.localRotation = turn;
                var view = p.GetComponent<MeshRenderer>();
                view.sharedMaterial = mat;
                view.shadowCastingMode = ShadowCastingMode.Off;
            }
            switch (kind)
            {
                case FoodChest.Nutrient.Sugar:
                    Part(PrimitiveType.Cube, Vector3.one, Quaternion.Euler(20f, 30f, 10f));
                    break;
                case FoodChest.Nutrient.Fat:
                    Part(PrimitiveType.Sphere, Vector3.one * 1.2f, Quaternion.identity);
                    break;
                default:
                    Part(PrimitiveType.Cube, Vector3.one * 0.85f, Quaternion.identity);
                    Part(PrimitiveType.Cube, Vector3.one * 0.85f, Quaternion.Euler(45f, 45f, 0f));
                    break;
            }
            return go;
        }
    }
}
