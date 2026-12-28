using Lysogenic.Infection;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 28.1: the way through the liver, in grey-box, laid out as one of its lobules. Blood from the gut comes in by
    /// the portal vein, squeezes between the liver's cells along the sinusoids, and leaves by the central vein. Bile
    /// goes down its own duct to the gallbladder.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 PortalVein = Vector3.zero, Lobule = new(0f, 10f, 66f), CentralVein = new(0f, 34f, 134f);
        private const float PortalRadius = 12f, LobuleRadius = 16f, CentralRadius = 12f, GallbladderRadius = 9f, Sinusoid = 3.4f, BileDuct = 3f;

        private static readonly Vector3 LiverGateIn = new Vector3(0f, -0.25f, -1f).normalized, LiverGateOut = new Vector3(0f, 0.35f, 1f).normalized;
        private static readonly Vector3 BileDir = new Vector3(0f, -0.95f, 0.2f).normalized;
        private static readonly Vector3 PortalPocketDir = new Vector3(0.1f, 0.95f, -0.2f).normalized, LobulePocketDir = new Vector3(-1f, 0.15f, 0f).normalized,
            CentralPocketDir = new Vector3(0f, -0.9f, 0.3f).normalized;

        private static Vector3 Side(float x, float y, float z, int side) => new Vector3(x * side, y, z).normalized;

        private static void BuildLiverZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material wall = GetMaterial("Greybox_Liver", Color.white, 0.7f);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            AddZoneLook(LiverLook);
            var root = new GameObject("Liver");
            Transform r = root.transform;
            // First, or the cells make a blank one of their own (26.4).
            Zone zone = root.AddComponent<Zone>();

            JunctionChamber.Port Way(Vector3 dir, float size) => Port(dir, size, JunctionChamber.PortFlow.None);
            Vector3 PortalOut(int s) => Side(0.6f, 0.1f, 0.8f, s);
            Vector3 LobuleIn(int s) => Side(0.6f, -0.1f, -0.8f, s);
            Vector3 LobuleOut(int s) => Side(0.6f, 0.3f, 0.75f, s);
            Vector3 CentralIn(int s) => Side(0.6f, -0.3f, -0.75f, s);
            Vector3 gallbladderAt = Lobule + BileDir * 40f;
            JunctionChamber portal = Junction("Portal Vein", r, PortalVein, PortalRadius, wall,
                Way(LiverGateIn, StubRadius), Way(PortalOut(-1), Sinusoid), Way(PortalOut(1), Sinusoid), PocketPort(PortalPocketDir));
            JunctionChamber lobule = Junction("Lobule", r, Lobule, LobuleRadius, wall,
                Way(LobuleIn(-1), Sinusoid), Way(LobuleIn(1), Sinusoid), Way(LobuleOut(-1), Sinusoid), Way(LobuleOut(1), Sinusoid),
                Way(BileDir, BileDuct), Way(CheckNeckDir, CheckNeckRadius), PocketPort(LobulePocketDir));
            JunctionChamber central = Junction("Central Vein", r, CentralVein, CentralRadius, wall,
                Way(CentralIn(-1), Sinusoid), Way(CentralIn(1), Sinusoid), Way(LiverGateOut, StubRadius), PocketPort(CentralPocketDir));
            JunctionChamber gallbladder = Junction("Gallbladder", r, gallbladderAt, GallbladderRadius, wall, Way(-BileDir, BileDuct));

            JunctionChamber checkpoint = BuildCheckpoint(r, wall);

            var lips = new GameObject("Lips");
            lips.transform.SetParent(r, false);
            foreach (JunctionChamber chamber in new[] { portal, lobule, central, gallbladder, checkpoint })
                PortLips(chamber, lips.transform, GetMaterial("Tissue_LiverFold", Color.white, 0.7f));

            // ---- Two ways each time, round either side ----
            ProceduralTube Narrow(string name, Vector3 a, float ra, Vector3 da, Vector3 b, float rb, Vector3 db, Vector3 bend)
            {
                Vector3[] points = { Mouth(a, ra, da, Sinusoid), a + da * (ra + 7f), (a + b) * 0.5f + bend, b + db * (rb + 7f), Mouth(b, rb, db, Sinusoid) };
                return Vessel(name, r, points, new[] { Sinusoid, Sinusoid, Sinusoid, Sinusoid, Sinusoid }, wall, 0f, 0f, pulse: false);
            }
            ProceduralTube[] ways =
            {
                Narrow("Left Sinusoid", PortalVein, PortalRadius, PortalOut(-1), Lobule, LobuleRadius, LobuleIn(-1), new Vector3(-19f, 4f, 0f)),
                Narrow("Right Sinusoid", PortalVein, PortalRadius, PortalOut(1), Lobule, LobuleRadius, LobuleIn(1), new Vector3(19f, -4f, 0f)),
                Narrow("Left Venule", Lobule, LobuleRadius, LobuleOut(-1), CentralVein, CentralRadius, CentralIn(-1), new Vector3(-20f, -3f, 0f)),
                Narrow("Right Venule", Lobule, LobuleRadius, LobuleOut(1), CentralVein, CentralRadius, CentralIn(1), new Vector3(20f, 4f, 0f)),
            };
            Passage("Bile Duct", r, Lobule, LobuleRadius, gallbladderAt, GallbladderRadius, BileDuct, wall);

            // ---- Ways in and out ----
            GateStub("Bloodstream", r, PortalVein, PortalRadius, LiverGateIn, pal, gateMat, lockedMat, BloodstreamZone, "from-liver", "the bloodstream", requires: null);
            ZoneGate exit = GateStub("Way Out", r, CentralVein, CentralRadius, LiverGateOut, pal, gateMat, lockedMat, BloodstreamZone, "from-liver", "the bloodstream", requires: null);
            var fromBlood = new GameObject("Entrance: from the Bloodstream").transform;
            fromBlood.SetParent(r, false);
            fromBlood.SetPositionAndRotation(PortalVein + LiverGateIn * (PortalRadius - 4f), Quaternion.LookRotation(-LiverGateIn));
            fromBlood.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");

            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(r, false);
            RestingCellOnChamber("Portal Vein", resting, PortalVein, PortalRadius, new Vector3(0.9f, -0.35f, -0.25f), restLook);
            RestingCellOnChamber("Gallbladder", resting, gallbladderAt, GallbladderRadius, new Vector3(0.7f, -0.6f, 0.3f), restLook);
            RestingCellOnChamber("Central Vein", resting, CentralVein, CentralRadius, new Vector3(0.95f, 0.3f, 0.1f), restLook);

            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(r, false);
            FoodPocket("Portal Vein", pockets, PortalVein, PortalRadius, PortalPocketDir, FoodChest.Nutrient.Sugar, wall, food);
            FoodPocket("Lobule", pockets, Lobule, LobuleRadius, LobulePocketDir, FoodChest.Nutrient.Fat, wall, food);
            FoodPocket("Central Vein", pockets, CentralVein, CentralRadius, CentralPocketDir, FoodChest.Nutrient.Iron, wall, food);

            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(r, false);
            routeGo.AddComponent<LiverRoute>().Configure(new[] { portal, lobule, central, gallbladder }, ways, exit.transform);

            // ---- The drops of enzyme that gather round you when you stop ----
            var detox = new GameObject("Detox").transform;
            detox.SetParent(r, false);
            Material enzyme = GetMaterial("Liver_Enzyme", new Color(0.86f, 0.93f, 0.32f), 0.85f);
            var drops = new Transform[14];
            for (int i = 0; i < drops.Length; i++)
            {
                GameObject drop = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(drop.GetComponent<Collider>());
                drop.name = $"Enzyme {i + 1}";
                drop.transform.SetParent(detox, false);
                var view = drop.GetComponent<MeshRenderer>();
                view.sharedMaterial = enzyme;
                view.shadowCastingMode = ShadowCastingMode.Off;
                drop.SetActive(false);
                drops[i] = drop.transform;
            }
            detox.gameObject.AddComponent<Detox>().Configure(drops);
            detox.gameObject.AddComponent<Lysogenic.Dev.LiverHud>();

            FillLiver(r, pal, ways);
            BuildInspector(r, pal);
            BuildLiverRun(r, zone, ways);
            DressLiver(r, portal, lobule, central, checkpoint, gallbladder, ways);

            zone.Configure("Liver", new Vector3(150f, 150f, 260f), fromBlood);
            zone.SetOrgan(true);
            zone.ConfigureAlert(0.2f, 0.045f, 0.11f, 4f);

            ShotMarker("Portal", r, PortalVein + new Vector3(0f, 3f, -8f), PortalVein + PortalOut(1) * PortalRadius);
            ShotMarker("Sinusoid", r, ways[0].Path.Evaluate(8f).Position, ways[0].Path.Evaluate(18f).Position);
            ShotMarker("Lobule", r, Lobule + new Vector3(4f, 6f, -11f), Lobule + new Vector3(-2f, -4f, 8f));
            ShotMarker("Cells", r, Lobule + new Vector3(1f, -3f, -2f), Lobule + new Vector3(-0.55f, -0.75f, 0.35f).normalized * LobuleRadius);
            ShotMarker("Inspector", r, CheckCentre - CheckNeckDir * 13f + Vector3.up * 4f, CheckCentre);
            ShotMarker("Gallbladder", r, gallbladderAt + new Vector3(-5f, 2f, -4f), gallbladderAt + new Vector3(5f, -4f, 3f));

            EditorSceneManager.SaveScene(scene, ProjectSetup.LiverScene);
            Debug.Log($"[Lysogenic] Liver: sinusoids {ways[0].Path.Length:0} and {ways[1].Path.Length:0} m, venules {ways[2].Path.Length:0} and {ways[3].Path.Length:0} m.");
        }
    }
}
