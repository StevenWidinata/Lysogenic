using System.Collections.Generic;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 29.1: the way through the kidneys, in grey-box, laid out as one of their million filters, a nephron. The
    /// blood is pressed through slits in the glomerulus; what gets through runs down the loop of Henle and up again, and
    /// what the body wants to keep goes back to the blood. The rest goes down the collecting duct.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 Glomerulus = Vector3.zero, Capsule = new(0f, -4f, 48f), HenleLoop = new(0f, -62f, 88f), Distal = new(0f, -4f, 128f),
            RenalVein = new(0f, 12f, 176f), Pelvis = new(44f, -34f, 134f);
        private const float GlomerulusRadius = 14f, CapsuleRadius = 10f, HenleRadius = 9f, DistalRadius = 13f, RenalRadius = 12f, PelvisRadius = 10f, Tubule = 3.8f;

        private static readonly Vector3 KidneyGateIn = new Vector3(0f, 0.2f, -1f).normalized, KidneyGateOut = new Vector3(0f, 0.3f, 1f).normalized;
        private static readonly Vector3 CapsuleOut = new Vector3(-0.45f, -0.75f, 0.5f).normalized, HenleIn = new Vector3(-0.45f, 0.75f, -0.45f).normalized,
            HenleOut = new Vector3(0.45f, 0.75f, 0.45f).normalized, DistalIn = new Vector3(0.1f, -0.8f, -0.6f).normalized;
        private static readonly Vector3 GlomerulusPocketDir = new Vector3(-0.2f, 0.95f, -0.1f).normalized, DistalPocketDir = new Vector3(-0.9f, 0.4f, 0.1f).normalized,
            RenalPocketDir = new Vector3(-0.95f, -0.2f, 0f).normalized;

        private static void BuildKidneyZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material wall = GetMaterial("Greybox_Kidney", Color.white, 0.7f);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            AddZoneLook(KidneyLook);
            var root = new GameObject("Kidneys");
            Transform r = root.transform;
            // First, or the cells make a blank one of their own (26.4).
            Zone zone = root.AddComponent<Zone>();

            JunctionChamber.Port Way(Vector3 dir, float size = Tubule) => Port(dir, size, JunctionChamber.PortFlow.None);
            Vector3 toCapsule = (Capsule - Glomerulus).normalized, toVein = (RenalVein - Distal).normalized, toPelvis = (Pelvis - Distal).normalized;
            JunctionChamber glomerulus = Junction("Glomerulus", r, Glomerulus, GlomerulusRadius, wall, Way(KidneyGateIn, StubRadius), Way(toCapsule), Way(SiftNeckDir, SiftNeckRadius), PocketPort(GlomerulusPocketDir));
            JunctionChamber capsule = Junction("Bowman's Capsule", r, Capsule, CapsuleRadius, wall, Way(-toCapsule), Way(CapsuleOut));
            JunctionChamber loop = Junction("Loop of Henle", r, HenleLoop, HenleRadius, wall, Way(HenleIn), Way(HenleOut));
            JunctionChamber distal = Junction("Distal Tubule", r, Distal, DistalRadius, wall, Way(DistalIn), Way(toVein), Way(toPelvis), PocketPort(DistalPocketDir));
            JunctionChamber vein = Junction("Renal Vein", r, RenalVein, RenalRadius, wall, Way(-toVein), Way(KidneyGateOut, StubRadius), PocketPort(RenalPocketDir));
            JunctionChamber pelvis = Junction("Renal Pelvis", r, Pelvis, PelvisRadius, wall, Way(-toPelvis));

            JunctionChamber siftRoom = BuildSiftRoom(r, wall);

            var lips = new GameObject("Lips");
            lips.transform.SetParent(r, false);
            foreach (JunctionChamber chamber in new[] { glomerulus, capsule, loop, distal, vein, pelvis, siftRoom })
                PortLips(chamber, lips.transform, GetMaterial("Tissue_KidneyFold", Color.white, 0.7f));

            // ---- The tubules: the filtrate runs along them, down one limb and up the other ----
            ProceduralTube Limb(string name, Vector3 a, float ra, Vector3 da, Vector3 b, float rb, Vector3 db, params Vector3[] between)
            {
                var points = new List<Vector3> { Mouth(a, ra, da, Tubule), a + da * (ra + 7f) };
                points.AddRange(between);
                points.Add(b + db * (rb + 7f));
                points.Add(Mouth(b, rb, db, Tubule));
                var radii = new float[points.Count];
                for (int i = 0; i < radii.Length; i++) radii[i] = Tubule;
                return Vessel(name, r, points.ToArray(), radii, wall, 1.4f, 2.6f, pulse: false);
            }
            ProceduralTube[] ways =
            {
                Passage("Filtration Slits", r, Glomerulus, GlomerulusRadius, Capsule, CapsuleRadius, Tubule, wall),
                Limb("Descending Limb", Capsule, CapsuleRadius, CapsuleOut, HenleLoop, HenleRadius, HenleIn, new Vector3(-20f, -30f, 58f), new Vector3(-9f, -38f, 74f)),
                Limb("Ascending Limb", HenleLoop, HenleRadius, HenleOut, Distal, DistalRadius, DistalIn, new Vector3(16f, -40f, 106f), new Vector3(9f, -31f, 113f)),
                Passage("Reabsorption", r, Distal, DistalRadius, RenalVein, RenalRadius, Tubule, wall),
                Passage("Collecting Duct", r, Distal, DistalRadius, Pelvis, PelvisRadius, Tubule, wall),
            };

            // ---- The filters ----
            var filters = new GameObject("Filters").transform;
            filters.SetParent(r, false);
            Filter("Filtration Slits", filters, ways[0].Path.Evaluate(ways[0].Path.Length * 0.5f), Size.Small);
            Filter("Ascending Flaps", filters, ways[2].Path.Evaluate(ways[2].Path.Length - 9f), Size.Big);
            Filter("Reabsorption Slits", filters, ways[3].Path.Evaluate(ways[3].Path.Length * 0.5f), Size.Small);
            Filter("Collecting Flaps", filters, ways[4].Path.Evaluate(ways[4].Path.Length * 0.5f), Size.Big);

            // Only there for the chase (29.4), so that every filter on the way wants the other size from the last.
            SizeFilter[] chaseOnly =
            {
                Filter("Descending Flaps (the chase)", filters, ways[1].Path.Evaluate(ways[1].Path.Length * 0.5f), Size.Big),
                Filter("Ascending Slits (the chase)", filters, ways[2].Path.Evaluate(9f), Size.Small),
            };
            Material water = GetMaterial("Kidney_Flood", new Color(1f, 0.84f, 0.42f, 0.55f), 0.85f);
            MakeTransparent(water);
            var flood = new GameObject("The Flood");
            flood.transform.SetParent(r, false);
            var balls = new Transform[8];
            for (int i = 0; i < balls.Length; i++)
            {
                GameObject ball = Primitive(PrimitiveType.Sphere, $"Water {i + 1}", flood.transform, Glomerulus, Vector3.one, water);
                Object.DestroyImmediate(ball.GetComponent<Collider>());
                ball.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
                balls[i] = ball.transform;
            }
            flood.AddComponent<Lysogenic.Game.KidneyRun>().Configure(zone, chaseOnly, balls);

            // ---- Ways in and out ----
            GateStub("Bloodstream", r, Glomerulus, GlomerulusRadius, KidneyGateIn, pal, gateMat, lockedMat, BloodstreamZone, "from-kidneys", "the bloodstream", requires: null);
            ZoneGate exit = GateStub("Way Out", r, RenalVein, RenalRadius, KidneyGateOut, pal, gateMat, lockedMat, BloodstreamZone, "from-kidneys", "the bloodstream", requires: null);
            var fromBlood = new GameObject("Entrance: from the Bloodstream").transform;
            fromBlood.SetParent(r, false);
            fromBlood.SetPositionAndRotation(Glomerulus + KidneyGateIn * (GlomerulusRadius - 4f), Quaternion.LookRotation(-KidneyGateIn));
            fromBlood.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");

            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(r, false);
            RestingCellOnChamber("Glomerulus", resting, Glomerulus, GlomerulusRadius, new Vector3(0.9f, -0.35f, -0.25f), restLook);
            RestingCellOnChamber("Loop of Henle", resting, HenleLoop, HenleRadius, new Vector3(0.1f, -1f, 0.1f), restLook);
            RestingCellOnChamber("Renal Pelvis", resting, Pelvis, PelvisRadius, new Vector3(0.5f, -0.8f, 0.2f), restLook);
            RestingCellOnChamber("Renal Vein", resting, RenalVein, RenalRadius, new Vector3(0.95f, 0.2f, 0.1f), restLook);

            FillKidneys(r, pal);
            BuildSifter(r, pal);

            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(r, false);
            FoodPocket("Glomerulus", pockets, Glomerulus, GlomerulusRadius, GlomerulusPocketDir, FoodChest.Nutrient.Iron, wall, food);
            FoodPocket("Distal Tubule", pockets, Distal, DistalRadius, DistalPocketDir, FoodChest.Nutrient.Sugar, wall, food);
            FoodPocket("Renal Vein", pockets, RenalVein, RenalRadius, RenalPocketDir, FoodChest.Nutrient.Fat, wall, food);

            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(r, false);
            routeGo.AddComponent<KidneyRoute>().Configure(new[] { glomerulus, capsule, loop, distal, vein, pelvis }, ways, exit.transform);
            routeGo.AddComponent<Lysogenic.Dev.KidneyHud>();

            zone.Configure("Kidneys", new Vector3(170f, 200f, 460f), fromBlood);
            zone.SetOrgan(true);
            zone.ConfigureAlert(0.2f, 0.045f, 0.11f, 4f);

            ShotMarker("Glomerulus", r, Glomerulus + new Vector3(0f, 4f, -9f), Capsule);
            ShotMarker("Slits", r, ways[0].Path.Evaluate(3f).Position, ways[0].Path.Evaluate(20f).Position);
            ShotMarker("Descending", r, ways[1].Path.Evaluate(14f).Position, ways[1].Path.Evaluate(26f).Position);
            ShotMarker("Flaps", r, ways[2].Path.Evaluate(ways[2].Path.Length - 17f).Position, ways[2].Path.Evaluate(ways[2].Path.Length - 9f).Position);
            ShotMarker("Distal", r, Distal + new Vector3(4f, 5f, -9f), Distal + new Vector3(-1f, 0f, 9f));
            Vector3 cellDir = new Vector3(-0.9f, -0.1f, -0.35f).normalized;
            ShotMarker("Cell", r, Glomerulus + cellDir * (GlomerulusRadius - 8f) + Vector3.up * 1.5f, Glomerulus + cellDir * GlomerulusRadius);
            ShotMarker("Sifter", r, SiftCentre + new Vector3(-6f, 4f, 12f), SiftCentre);
            ShotMarker("Pelvis", r, Pelvis + new Vector3(-6f, 3f, -4f), Pelvis + new Vector3(5f, -4f, 3f));

            EditorSceneManager.SaveScene(scene, ProjectSetup.KidneysScene);
            Debug.Log($"[Lysogenic] Kidneys: descending limb {ways[1].Path.Length:0} m, ascending {ways[2].Path.Length:0} m.");
        }

        /// <summary>A filter right across a tube: slits the small slip through, or flaps something big can push open.</summary>
        private static SizeFilter Filter(string name, Transform parent, TubePath.Sample at, Size lets)
        {
            float radius = at.Radius;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at.Position, Quaternion.LookRotation(at.Tangent, at.Normal));

            // On only while you're near and the wrong size.
            var door = new GameObject("Door (when you don't fit)");
            door.transform.SetParent(go.transform, false);
            door.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            door.transform.localScale = new Vector3(radius * 2.1f, 0.2f, radius * 2.1f);
            var solid = door.AddComponent<MeshCollider>();
            solid.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            solid.convex = true;
            solid.enabled = false;

            GameObject Piece(PrimitiveType shape, string pieceName, Transform under, Material mat)
            {
                GameObject piece = GameObject.CreatePrimitive(shape);
                Object.DestroyImmediate(piece.GetComponent<Collider>());
                piece.name = pieceName;
                piece.transform.SetParent(under, false);
                var view = piece.GetComponent<MeshRenderer>();
                view.sharedMaterial = mat;
                view.shadowCastingMode = ShadowCastingMode.Off;
                return piece;
            }

            var petals = new List<Transform>();
            if (lets == Size.Small)
            {
                // The feet of the podocytes, laced across the hole with slits between them.
                Material finger = GetMaterial("Kidney_Slit", new Color(0.97f, 0.8f, 0.72f), 0.8f);
                const int bars = 7;
                for (int i = 0; i < bars; i++)
                {
                    float x = (i - (bars - 1) * 0.5f) * (2f * radius / bars), half = Mathf.Sqrt(Mathf.Max(0.2f, radius * radius - x * x));
                    Transform bar = Piece(PrimitiveType.Capsule, $"Foot {i + 1}", go.transform, finger).transform;
                    bar.localPosition = new Vector3(x, 0f, 0f);
                    bar.localScale = new Vector3(0.34f, half + 0.15f, 0.34f);
                }
            }
            else
            {
                Material flap = GetMaterial("Kidney_Flap", new Color(0.78f, 0.5f, 0.72f), 0.8f);
                const int count = 6;
                for (int i = 0; i < count; i++)
                {
                    float a = i * Mathf.PI * 2f / count;
                    var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                    var hinge = new GameObject($"Flap {i + 1}").transform;
                    hinge.SetParent(go.transform, false);
                    hinge.localPosition = outward * radius;
                    hinge.localRotation = Quaternion.LookRotation(Vector3.forward, -outward);
                    Transform petal = Piece(PrimitiveType.Sphere, "Petal", hinge, flap).transform;
                    petal.localPosition = new Vector3(0f, radius * 0.48f, 0f);
                    petal.localScale = new Vector3(radius * 1.05f, radius * 1.02f, 0.35f);
                    petals.Add(hinge);
                }
            }

            Material glow = GetMaterial("Kidney_Light", Color.white, 0.6f);
            const int lamps = 12;
            var rim = new Renderer[lamps];
            for (int i = 0; i < lamps; i++)
            {
                float a = i * Mathf.PI * 2f / lamps;
                GameObject lamp = Piece(PrimitiveType.Sphere, $"Light {i + 1}", go.transform, glow);
                lamp.transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (radius - 0.12f) + Vector3.back * 0.5f;
                lamp.transform.localScale = Vector3.one * 0.34f;
                rim[i] = lamp.GetComponent<Renderer>();
            }
            var filter = go.AddComponent<SizeFilter>();
            filter.Configure(lets, radius, solid, petals.ToArray(), rim);
            return filter;
        }
    }
}
