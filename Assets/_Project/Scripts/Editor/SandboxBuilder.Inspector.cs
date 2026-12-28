using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 28.3: the Inspector's room, the liver boss's arena, off the lobule through a neck too narrow for it. Five
    /// cells, and one of each food drifting in it to dress up in.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 CheckNeckDir = new Vector3(1f, 0.05f, 0f).normalized;
        private const float CheckRadius = 18f, CheckNeckRadius = 3.4f, CheckNeckLength = 8f, InspectorRadius = 3.8f;
        private static Vector3 CheckCentre => Lobule + CheckNeckDir * (LobuleRadius + CheckNeckLength + CheckRadius);
        private static readonly Color InspectorCalm = new(0.86f, 0.74f, 0.42f);
        /// <summary>A Kupffer cell: arms that hold on to the wall of a blood channel, old red cells inside, and a monocle (28.5, docs/art/liver.blend).</summary>
        private static readonly ImmuneModel InspectorModel = new("CH_Inspector", 1.35f, "Character_Inspector", InspectorCalm);

        private static JunctionChamber BuildCheckpoint(Transform parent, Material wall)
        {
            Vessel("Inspector's Neck", parent,
                new[] { Mouth(Lobule, LobuleRadius, CheckNeckDir, CheckNeckRadius), Mouth(CheckCentre, CheckRadius, -CheckNeckDir, CheckNeckRadius) },
                new[] { CheckNeckRadius, CheckNeckRadius }, wall, 0f, 0f, pulse: false);
            return Junction("Inspector's Room", parent, CheckCentre, CheckRadius, wall, Port(-CheckNeckDir, CheckNeckRadius, JunctionChamber.PortFlow.None));
        }

        private static void BuildInspector(Transform r, Palette pal)
        {
            Inspector boss = ImmuneCellObject<Inspector>("The Inspector", r.Find("Immune Cells"), CheckCentre, -CheckNeckDir, InspectorRadius, InspectorCalm, pal.Immune, InspectorModel);
            boss.Configure("The Inspector", new EncyclopediaEntry
            {
                id = "kupffer-cell", title = "Kupffer cell",
                whatItIs = "A macrophage that lives in the liver's blood channels and never leaves them.",
                whatItDoes = "It checks the blood coming in from the gut, and eats germs, worn-out red blood cells and other waste. Most of the body's resident macrophages are these.",
                whatItMeansForYou = "This one is huge, and it asks to see your papers: dress as the food over its head before it looks, or lose a plate.",
            }, InspectorRadius, CheckCentre, CheckRadius);

            Material beam = GetMaterial("Liver_Look", new Color(1f, 0.92f, 0.55f, 0.2f), 0.3f);
            MakeTransparent(beam);
            GameObject cloud = Primitive(PrimitiveType.Sphere, "Look", r, CheckCentre, Vector3.one, beam);
            Object.DestroyImmediate(cloud.GetComponent<Collider>());
            cloud.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            var asks = new GameObject("What It Asks For").transform;
            asks.SetParent(r, false);
            FoodLook food = LoadFoodLook();
            var signs = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                var kind = (FoodChest.Nutrient)i;
                signs[i] = NutrientView($"Asks for {FoodCoatMath.Name(kind)}", asks, CheckCentre, kind, Skin(food, kind), 1.5f);
            }
            boss.ConfigureCloud(cloud.transform, signs);
        }

        private static Material Skin(FoodLook food, FoodChest.Nutrient n) => n == FoodChest.Nutrient.Sugar ? food.Sugar : n == FoodChest.Nutrient.Fat ? food.Fat : food.Iron;
    }
}
