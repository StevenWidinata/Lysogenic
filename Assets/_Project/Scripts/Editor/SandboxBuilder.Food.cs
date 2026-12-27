using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 15.3: food chests in side pockets. A pocket is a narrow dead-end passage off a round chamber, ending in a
    /// small round room with one chest set into its far wall. Every chamber that has a pocket gets an extra port for
    /// it (see <see cref="PocketPort"/>), so its wall opens onto the passage.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const float PocketRadius = 2.2f;
        private const float PocketLength = 10f;
        private const float PocketRoomRadius = 3.5f;
        private const float ChestRadius = 0.9f;

        // Directions from each chamber's centre, picked to stay clear of its cells, ports, alveoli and the membrane,
        // and of every other airway or vessel.
        private static readonly Vector3 CarinaPocketDir = new Vector3(0.17f, 0f, -0.98f).normalized;
        private static readonly Vector3 RightSacsNearPocketDir = new Vector3(0f, 0.34f, -0.94f).normalized;
        private static readonly Vector3 RightSacsFarPocketDir = new Vector3(-0.21f, -0.87f, -0.45f).normalized;
        private static readonly Vector3 LeftSacsPocketDir = new Vector3(0.75f, -0.64f, -0.13f).normalized;
        private static readonly Vector3 HeartPocketDir = new Vector3(0.3f, 0.6f, -0.74f).normalized;
        private static readonly Vector3 LungJunctionPocketDir = new Vector3(0.17f, 0.94f, -0.3f).normalized;

        // The heart (25.2): clear of its valves, vessels and other chambers.
        private static readonly Vector3 StomachBodyPocketDir = new Vector3(-0.05f, -0.21f, 0.98f).normalized;
        private static readonly Vector3 AntrumPocketDir = new Vector3(-0.88f, -0.19f, -0.44f).normalized;
        private static readonly Vector3 FundusPocketDir = new Vector3(0.38f, 0.22f, -0.9f).normalized;
        private static readonly Vector3 RightVentriclePocketDir = new Vector3(-0.64f, -0.74f, -0.19f).normalized;
        private static readonly Vector3 LeftAtriumPocketDir = new Vector3(1f, -0.07f, 0.02f).normalized;
        private static readonly Vector3 LeftVentriclePocketDir = new Vector3(0.26f, -0.75f, -0.61f).normalized;

        private sealed class FoodLook
        {
            public Material Sugar, Iron, Fat, Husk, Empty;
        }

        private static FoodLook LoadFoodLook()
        {
            var look = new FoodLook
            {
                Sugar = GetMaterial("Greybox_FoodSugar", new Color(0.96f, 0.93f, 0.84f), 0.75f),
                Iron = GetMaterial("Greybox_FoodIron", new Color(0.6f, 0.26f, 0.2f), 0.55f),
                Fat = GetMaterial("Greybox_FoodFat", new Color(0.97f, 0.83f, 0.45f), 0.85f),
                Husk = GetMaterial("Greybox_FoodHusk", new Color(0.72f, 0.6f, 0.52f), 0.45f),
                Empty = GetMaterial("Greybox_FoodEmpty", new Color(0.42f, 0.38f, 0.38f), 0.2f),
            };
            // A faint glint, so a chest can be spotted down its passage.
            foreach ((Material m, float k) in new[] { (look.Sugar, 0.25f), (look.Iron, 0.3f), (look.Fat, 0.25f) })
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", m.GetColor("_BaseColor") * k);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return look;
        }

        private static JunctionChamber.Port PocketPort(Vector3 dir) => Port(dir, PocketRadius, JunctionChamber.PortFlow.None);

        /// <summary>
        /// A side pocket off the chamber at <paramref name="centre"/> (which needs a <see cref="PocketPort"/> in
        /// <paramref name="dir"/>), with a <paramref name="kind"/> chest at its end.
        /// </summary>
        private static FoodChest FoodPocket(string name, Transform parent, Vector3 centre, float chamberRadius, Vector3 dir,
            FoodChest.Nutrient kind, Material wallMat, FoodLook look)
        {
            dir = dir.normalized;
            var group = new GameObject($"Side Pocket: {name}").transform;
            group.SetParent(parent, false);
            Vector3 room = centre + dir * (chamberRadius + PocketLength + PocketRoomRadius);
            Vessel($"{name} Passage", group,
                new[] { Mouth(centre, chamberRadius, dir, PocketRadius), Mouth(room, PocketRoomRadius, -dir, PocketRadius) },
                new[] { PocketRadius, PocketRadius }, wallMat, 0f, 0f, pulse: false);
            Junction($"{name} Room", group, room, PocketRoomRadius, wallMat, Port(-dir, PocketRadius, JunctionChamber.PortFlow.None));
            return FoodChestObject($"Food Chest: {name}", group, room + dir * (PocketRoomRadius - ChestRadius * 0.9f), -dir, kind, look);
        }

        /// <summary>A chest half sunk into a wall, facing <paramref name="facing"/>, its nutrient bulging out of it.</summary>
        private static FoodChest FoodChestObject(string name, Transform parent, Vector3 position, Vector3 facing, FoodChest.Nutrient kind, FoodLook look)
        {
            facing = facing.normalized;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 up = Mathf.Abs(Vector3.Dot(facing, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing, up));

            Material full = kind == FoodChest.Nutrient.Sugar ? look.Sugar : kind == FoodChest.Nutrient.Iron ? look.Iron : look.Fat;
            GameObject husk = Primitive(PrimitiveType.Sphere, "Husk", go.transform, Vector3.zero, Vector3.one * ChestRadius * 2f, look.Husk);
            UseKitMesh(husk, "WK_ChestHusk");
            var mouth = new GameObject("Mouth").transform;
            mouth.SetParent(go.transform, false);
            mouth.localPosition = new Vector3(0f, 0f, ChestRadius);

            // The nutrient: sugar as little crystals, iron as dark angular lumps, fat as soft droplets.
            var food = new GameObject("Food").transform;
            food.SetParent(go.transform, false);
            food.localPosition = new Vector3(0f, 0f, ChestRadius * 0.75f);
            switch (kind)
            {
                case FoodChest.Nutrient.Sugar:
                    for (int i = 0; i < 5; i++)
                    {
                        float a = i * 72f * Mathf.Deg2Rad;
                        Bit(PrimitiveType.Cube, food, new Vector3(Mathf.Cos(a) * 0.3f, Mathf.Sin(a) * 0.3f, 0.05f * (i % 2)),
                            Vector3.one * (0.26f + 0.04f * (i % 3)), Quaternion.Euler(i * 31f, i * 47f, i * 19f), full);
                    }
                    Bit(PrimitiveType.Cube, food, new Vector3(0f, 0f, 0.15f), Vector3.one * 0.34f, Quaternion.Euler(35f, 45f, 0f), full);
                    break;
                case FoodChest.Nutrient.Iron:
                    for (int i = 0; i < 3; i++)
                    {
                        float a = (i * 120f + 30f) * Mathf.Deg2Rad;
                        Bit(PrimitiveType.Cube, food, new Vector3(Mathf.Cos(a) * 0.22f, Mathf.Sin(a) * 0.22f, 0f),
                            new Vector3(0.4f, 0.4f, 0.55f), Quaternion.Euler(45f, 45f + i * 20f, 0f), full);
                    }
                    break;
                default:
                    Bit(PrimitiveType.Sphere, food, new Vector3(0f, 0f, 0.1f), Vector3.one * 0.7f, Quaternion.identity, full);
                    Bit(PrimitiveType.Sphere, food, new Vector3(0.38f, 0.2f, -0.05f), Vector3.one * 0.42f, Quaternion.identity, full);
                    Bit(PrimitiveType.Sphere, food, new Vector3(-0.3f, -0.28f, -0.05f), Vector3.one * 0.36f, Quaternion.identity, full);
                    break;
            }

            FoodChest chest = go.AddComponent<FoodChest>();
            chest.Configure(kind, mouth, food, husk.GetComponent<Renderer>(), look.Husk, look.Empty);
            return chest;
        }

        private static void Bit(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Quaternion rotation, Material mat)
        {
            GameObject bit = Primitive(type, type == PrimitiveType.Cube ? "Crystal" : "Droplet", parent, Vector3.zero, scale, mat);
            Object.DestroyImmediate(bit.GetComponent<Collider>());
            bit.transform.localPosition = localPos;
            bit.transform.localRotation = rotation;
            bit.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            // Sugar as hexagonal crystals and iron as angular nuggets from the kit (20.1); fat stays round.
            if (type == PrimitiveType.Cube)
                UseKitMesh(bit, mat.name == "Greybox_FoodIron" ? "WK_IronNugget" : "WK_SugarCrystal");
        }
    }
}
