using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace Lysogenic.EditorTools
{
    /// <summary>Phase 28.4: the liver's finale. Three enzyme stores, one in each big room, and the beads of medicine.</summary>
    public static partial class SandboxBuilder
    {
        private const int MedicineBeads = 10;

        private static void BuildLiverRun(Transform r, Zone zone, ProceduralTube[] ways)
        {
            var group = new GameObject("Medicine").transform;
            group.SetParent(r, false);
            FoodLook food = LoadFoodLook();
            Material idle = GetMaterial("Liver_Store", new Color(0.62f, 0.66f, 0.3f), 0.8f);
            Material busy = GetMaterial("Liver_StoreFed", new Color(0.72f, 0.95f, 0.35f), 0.9f);

            EnzymeStore Store(string name, LiverPart part, Vector3 centre, float radius, Vector3 towards, FoodChest.Nutrient wants)
            {
                Vector3 dir = towards.normalized;
                var go = new GameObject(name).transform;
                go.SetParent(group, false);
                go.SetPositionAndRotation(centre + dir * (radius - 0.8f), Quaternion.FromToRotation(Vector3.up, -dir));
                var body = new GameObject("Body").transform;
                body.SetParent(go, false);
                Transform Blob(Transform under, Vector3 at, float size, Material mat)
                {
                    GameObject b = Primitive(PrimitiveType.Sphere, "Blob", under, Vector3.zero, Vector3.one * size, mat);
                    b.transform.localPosition = at;
                    Object.DestroyImmediate(b.GetComponent<Collider>());
                    b.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                    return b.transform;
                }
                Blob(body, Vector3.zero, 2.6f, idle);
                for (int i = 0; i < 6; i++) Blob(body, Quaternion.Euler(0f, i * 60f, 0f) * new Vector3(1.25f, 0.1f, 0f), 1.3f, idle);
                var work = new GameObject("At Work").transform;
                work.SetParent(body, false);
                for (int i = 0; i < 6; i++) Blob(work, Quaternion.Euler(0f, 30f + i * 60f, 0f) * new Vector3(0.75f, 1.1f, 0f), 0.6f, busy);
                Blob(work, Vector3.up * 1.35f, 0.9f, busy);
                Transform sign = NutrientView($"Wants {FoodCoatMath.Name(wants)}", go, go.position - dir * 3.2f, wants, Skin(food, wants), 1.1f);
                var store = go.gameObject.AddComponent<EnzymeStore>();
                store.Configure(wants, part, body, sign, work.gameObject);
                return store;
            }
            EnzymeStore[] stores =
            {
                Store("Lobule Store", LiverPart.Lobule, Lobule, LobuleRadius, new Vector3(0f, -0.5f, -0.85f), FoodChest.Nutrient.Iron),
                Store("Central Vein Store", LiverPart.CentralVein, CentralVein, CentralRadius, new Vector3(0.6f, -0.5f, 0.65f), FoodChest.Nutrient.Sugar),
                Store("Portal Vein Store", LiverPart.PortalVein, PortalVein, PortalRadius, new Vector3(0.5f, 0.45f, -0.7f), FoodChest.Nutrient.Fat),
            };

            // ---- Hard, pale and too regular: the one thing in here that isn't alive ----
            Material pill = GetMaterial("Medicine_Bead", new Color(0.9f, 0.95f, 1f), 0.95f), band = GetMaterial("Medicine_Band", new Color(0.25f, 0.5f, 0.9f), 0.95f);
            var beads = new Transform[MedicineBeads];
            for (int i = 0; i < beads.Length; i++)
            {
                var bead = new GameObject($"Bead {i + 1}").transform;
                bead.SetParent(group, false);
                void Part(PrimitiveType shape, Vector3 at, Vector3 size, Material mat)
                {
                    GameObject p = Primitive(shape, "Part", bead, Vector3.zero, size, mat);
                    p.transform.localPosition = at;
                    Object.DestroyImmediate(p.GetComponent<Collider>());
                    p.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                }
                Part(PrimitiveType.Capsule, Vector3.zero, new Vector3(0.9f, 0.9f, 0.9f), pill);
                Part(PrimitiveType.Cylinder, Vector3.zero, new Vector3(0.94f, 0.16f, 0.94f), band);
                beads[i] = bead;
            }
            Vector3[] Through(ProceduralTube first, ProceduralTube second)
            {
                var points = new System.Collections.Generic.List<Vector3> { PortalVein + LiverGateIn * (PortalRadius - 2f), PortalVein };
                foreach (ProceduralTube tube in new[] { first, second })
                {
                    for (float d = 0f; d < tube.Path.Length; d += 4f) points.Add(tube.Path.Evaluate(d).Position);
                    points.Add(tube.Path.Evaluate(tube.Path.Length).Position);
                    points.Add(tube == first ? Lobule : CentralVein);
                }
                points.Add(CentralVein + LiverGateOut * (CentralRadius - 2f));
                return points.ToArray();
            }
            var flow = group.gameObject.AddComponent<MedicineFlow>();
            flow.Configure(beads, Through(ways[0], ways[2]), Through(ways[1], ways[3]));
            group.gameObject.AddComponent<LiverRun>().Configure(zone, stores, flow);

            ShotMarker("Store", r, Lobule + new Vector3(3f, 1f, 1f), stores[0].transform.position);
        }
    }
}
