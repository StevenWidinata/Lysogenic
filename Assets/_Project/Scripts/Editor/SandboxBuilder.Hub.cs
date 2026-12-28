using System.Collections.Generic;
using Lysogenic.Body;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 11: the bloodstream hub, grey-boxed as the real pulmonary circuit. The heart junction sends blood up the
    /// pulmonary artery (a fast lane) to the lung junction, and the pulmonary vein brings it back by another way: a
    /// slow, wide pool, then a narrow rush. One stream of red blood cells rides the whole loop, so hitching a ride
    /// always gets you round. The lungs gate opens off the lung junction; the heart gate, off the heart junction,
    /// stays shut until the lungs are taken.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 HeartJunction = Vector3.zero;
        private const float HeartJunctionRadius = 14f;
        private static readonly Vector3 LungJunction = new(10f, 14f, 170f);
        private const float LungJunctionRadius = 12f;

        private static readonly Vector3 HeartArteryOut = new Vector3(0.15f, 0.3f, 1f).normalized;
        private static readonly Vector3 HeartVeinIn = new Vector3(1f, -0.35f, 0.25f).normalized;
        private static readonly Vector3 HeartGateDir = new Vector3(-1f, 0.1f, -0.2f).normalized;
        private static readonly Vector3 StomachGateDir = new Vector3(0.05f, -0.45f, -0.9f).normalized;
        private static readonly Vector3 GutGateDir = new Vector3(-0.55f, 0.8f, 0.1f).normalized;
        private static readonly Vector3 LiverGateDir = new Vector3(0.75f, 0.62f, 0.15f).normalized;
        private static readonly Vector3 KidneyGateDir = new Vector3(-0.65f, -0.55f, 0.55f).normalized;
        private static readonly Vector3 BrainGateDir = new Vector3(0.14f, -0.99f, 0.01f).normalized;
        private static readonly Vector3 LungArteryIn = new Vector3(-0.1f, -0.25f, -1f).normalized;
        private static readonly Vector3 LungVeinOut = new Vector3(1f, -0.2f, 0.1f).normalized;
        private static readonly Vector3 LungGateDir = new Vector3(-0.4f, 0.35f, 0.85f).normalized;

        private const float ArteryRadius = 4.5f;
        private const float VeinRadius = 4f;
        private const float StubRadius = 4f;

        private static void BuildBloodstreamZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Zone tissue (Phase 19.2): the bloodstream's palette comes from the Zone Look below.
            Material junctionMat = GetMaterial("Greybox_Junction", Color.white, 0.55f);
            AddZoneLook(BloodstreamLook);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            var root = new GameObject("Bloodstream").transform;

            // ---- Junctions ----
            JunctionChamber heartJ = Junction("Heart Junction", root, HeartJunction, HeartJunctionRadius, junctionMat,
                Port(HeartArteryOut, ArteryRadius, JunctionChamber.PortFlow.Out),
                Port(HeartVeinIn, VeinRadius, JunctionChamber.PortFlow.In),
                Port(HeartGateDir, StubRadius, JunctionChamber.PortFlow.None),
                Port(StomachGateDir, StubRadius, JunctionChamber.PortFlow.None),
                Port(GutGateDir, StubRadius, JunctionChamber.PortFlow.None),
                Port(LiverGateDir, StubRadius, JunctionChamber.PortFlow.None),
                Port(KidneyGateDir, StubRadius, JunctionChamber.PortFlow.None),
                Port(BrainGateDir, StubRadius, JunctionChamber.PortFlow.None),
                PocketPort(HeartPocketDir));
            JunctionChamber lungJ = Junction("Lung Junction", root, LungJunction, LungJunctionRadius, junctionMat,
                Port(LungArteryIn, ArteryRadius, JunctionChamber.PortFlow.In),
                Port(LungVeinOut, VeinRadius, JunctionChamber.PortFlow.Out),
                Port(LungGateDir, StubRadius, JunctionChamber.PortFlow.None),
                PocketPort(LungJunctionPocketDir));

            // ---- Vessels ----
            // The artery climbs and swings left: one long, steady fast lane.
            Vector3[] artery =
            {
                Mouth(HeartJunction, HeartJunctionRadius, HeartArteryOut, ArteryRadius),
                HeartJunction + HeartArteryOut * 26f,
                new(-18f, 20f, 60f),
                new(-12f, 28f, 105f),
                LungJunction + LungArteryIn * 24f,
                Mouth(LungJunction, LungJunctionRadius, LungArteryIn, ArteryRadius),
            };
            float[] arteryR = { ArteryRadius, ArteryRadius, 5f, 4.2f, ArteryRadius, ArteryRadius };
            ProceduralTube arteryTube = Vessel("Pulmonary Artery", root, artery, arteryR, pal.Tube, 4.5f, 9f, pulse: true);

            // The vein drops away the other side: out wide into a slow pool, then through a narrow rush home.
            Vector3[] vein =
            {
                Mouth(LungJunction, LungJunctionRadius, LungVeinOut, VeinRadius),
                LungJunction + LungVeinOut * 22f,
                new(65f, 0f, 130f),
                new(72f, -10f, 85f),
                new(55f, -14f, 45f),
                HeartJunction + HeartVeinIn * 26f,
                Mouth(HeartJunction, HeartJunctionRadius, HeartVeinIn, VeinRadius),
            };
            float[] veinR = { VeinRadius, VeinRadius, 4.5f, 9f, 2.6f, VeinRadius, VeinRadius };
            ProceduralTube veinTube = Vessel("Pulmonary Vein", root, vein, veinR, pal.Tube, 3f, 8f, pulse: true);

            // ---- Gates ----
            ZoneGate lungsGate = GateStub("Lungs", root, LungJunction, LungJunctionRadius, LungGateDir, pal, gateMat, lockedMat,
                LungsZone, "from-bloodstream", "the lungs", requires: null);
            ZoneGate heartGate = GateStub("Heart", root, HeartJunction, HeartJunctionRadius, HeartGateDir, pal, gateMat, lockedMat,
                HeartZone, "from-bloodstream", "the heart", requires: "Lungs", level: Progression.LevelMath.HeartGateLevel);

            // Phase 26.1: the stomach, off the heart junction too, once the heart is yours.
            ZoneGate stomachGate = GateStub("Stomach", root, HeartJunction, HeartJunctionRadius, StomachGateDir, pal, gateMat, lockedMat,
                StomachZone, "from-bloodstream", "the stomach", requires: "Heart", level: Progression.LevelMath.StomachGateLevel);

            // Phase 27.1: the intestines, once the stomach is yours.
            ZoneGate gutGate = GateStub("Intestines", root, HeartJunction, HeartJunctionRadius, GutGateDir, pal, gateMat, lockedMat,
                IntestinesZone, "from-bloodstream", "the intestines", requires: "Stomach", level: Progression.LevelMath.IntestinesGateLevel);

            // Phase 28.1: the liver, once the intestines are yours.
            ZoneGate liverGate = GateStub("Liver", root, HeartJunction, HeartJunctionRadius, LiverGateDir, pal, gateMat, lockedMat,
                LiverZone, "from-bloodstream", "the liver", requires: "Intestines", level: Progression.LevelMath.LiverGateLevel);

            // Phase 29.1: the kidneys, once the liver is yours.
            ZoneGate kidneyGate = GateStub("Kidneys", root, HeartJunction, HeartJunctionRadius, KidneyGateDir, pal, gateMat, lockedMat,
                KidneysZone, "from-bloodstream", "the kidneys", requires: "Liver", level: Progression.LevelMath.KidneysGateLevel);

            // Phase 30.1: the brain, once the kidneys are yours.
            ZoneGate brainGate = GateStub("Brain", root, HeartJunction, HeartJunctionRadius, BrainGateDir, pal, gateMat, lockedMat,
                BrainZone, "from-bloodstream", "the brain", requires: "Kidneys", level: Progression.LevelMath.BrainGateLevel);

            // ---- The fast lane: red blood cells riding the whole loop ----
            var lane = new List<Vector3>();
            var laneR = new List<float>();
            for (int i = 0; i < artery.Length; i++) { lane.Add(artery[i]); laneR.Add(arteryR[i] * 0.7f); }
            lane.Add(LungJunction); laneR.Add(4f);
            for (int i = 0; i < vein.Length; i++) { lane.Add(vein[i]); laneR.Add(veinR[i] * 0.7f); }
            lane.Add(HeartJunction); laneR.Add(4f);
            var laneGo = new GameObject("Fast Lane");
            laneGo.transform.SetParent(root, false);
            RideLane rideLane = laneGo.AddComponent<RideLane>();
            rideLane.Configure(lane.ToArray(), laneR.ToArray(), 1.8f, 3f);
            var path = new TubePath(lane.ToArray(), laneR.ToArray(), 16);
            RedBloodCells(root, rideLane, path, 26, GetMaterial("Blood_RedCell", ZoneLook.Hex(0xE8473F), 0.7f));

            // ---- Resting cells (14.1): one by the start, one by the lungs gate ----
            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(root, false);
            RestingCellOnChamber("Heart Junction", resting, HeartJunction, HeartJunctionRadius, new Vector3(0.1f, -1f, 0.3f), restLook);
            RestingCellOnChamber("Lung Junction", resting, LungJunction, LungJunctionRadius, new Vector3(-0.7f, -0.6f, 0.3f), restLook);

            // ---- Food chests (15.3): iron off the heart junction, sugar off the lung junction ----
            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(root, false);
            FoodPocket("Heart Junction", pockets, HeartJunction, HeartJunctionRadius, HeartPocketDir, FoodChest.Nutrient.Iron, junctionMat, food);
            FoodPocket("Lung Junction", pockets, LungJunction, LungJunctionRadius, LungJunctionPocketDir, FoodChest.Nutrient.Sugar, junctionMat, food);

            // ---- Where you arrive ----
            var start = new GameObject("Entrance: start").transform;
            start.SetParent(root, false);
            start.SetPositionAndRotation(HeartJunction + HeartArteryOut * 5f, Quaternion.LookRotation(HeartArteryOut));
            start.gameObject.AddComponent<ZoneEntrance>().Configure("start");
            Vector3 lungsMouth = LungJunction + LungGateDir * (LungJunctionRadius - 4f);
            var fromLungs = new GameObject("Entrance: from the Lungs").transform;
            fromLungs.SetParent(root, false);
            fromLungs.SetPositionAndRotation(lungsMouth, Quaternion.LookRotation(-LungGateDir));
            fromLungs.gameObject.AddComponent<ZoneEntrance>().Configure("from-lungs");
            var fromHeart = new GameObject("Entrance: from the Heart").transform;
            fromHeart.SetParent(root, false);
            fromHeart.SetPositionAndRotation(HeartJunction + HeartGateDir * (HeartJunctionRadius - 4f), Quaternion.LookRotation(-HeartGateDir));
            fromHeart.gameObject.AddComponent<ZoneEntrance>().Configure("from-heart");

            var fromStomach = new GameObject("Entrance: from the Stomach").transform;
            fromStomach.SetParent(root, false);
            fromStomach.SetPositionAndRotation(HeartJunction + StomachGateDir * (HeartJunctionRadius - 4f), Quaternion.LookRotation(-StomachGateDir));
            fromStomach.gameObject.AddComponent<ZoneEntrance>().Configure("from-stomach");

            var fromGut = new GameObject("Entrance: from the Intestines").transform;
            fromGut.SetParent(root, false);
            fromGut.SetPositionAndRotation(HeartJunction + GutGateDir * (HeartJunctionRadius - 4f), Quaternion.LookRotation(-GutGateDir));
            fromGut.gameObject.AddComponent<ZoneEntrance>().Configure("from-intestines");

            var fromLiver = new GameObject("Entrance: from the Liver").transform;
            fromLiver.SetParent(root, false);
            fromLiver.SetPositionAndRotation(HeartJunction + LiverGateDir * (HeartJunctionRadius - 4f), Quaternion.LookRotation(-LiverGateDir));
            fromLiver.gameObject.AddComponent<ZoneEntrance>().Configure("from-liver");

            var fromKidneys = new GameObject("Entrance: from the Kidneys").transform;
            fromKidneys.SetParent(root, false);
            fromKidneys.SetPositionAndRotation(HeartJunction + KidneyGateDir * (HeartJunctionRadius - 4f), Quaternion.LookRotation(-KidneyGateDir));
            fromKidneys.gameObject.AddComponent<ZoneEntrance>().Configure("from-kidneys");

            var fromBrain = new GameObject("Entrance: from the Brain").transform;
            fromBrain.SetParent(root, false);
            fromBrain.SetPositionAndRotation(HeartJunction + BrainGateDir * (HeartJunctionRadius - 4f), Quaternion.LookRotation(-BrainGateDir));
            fromBrain.gameObject.AddComponent<ZoneEntrance>().Configure("from-brain");

            // ---- Dressing (20.1): folds, lips, the valve and lumps from the Blender kit ----
            DressBloodstream(root, arteryTube, veinTube, heartJ, lungJ);

            var zoneGo = new GameObject("Zone: Bloodstream");
            zoneGo.transform.position = new Vector3(25f, 6f, 85f);
            zoneGo.AddComponent<Zone>().Configure("Bloodstream", new Vector3(170f, 90f, 250f), start);

            EditorSceneManager.SaveScene(scene, ProjectSetup.BloodstreamScene);
            Debug.Log($"[Lysogenic] Bloodstream hub: loop {path.Length:0} m, gates: {lungsGate.Label}, {heartGate.Label} (needs the lungs and level {heartGate.RequiresLevel}), {stomachGate.Label} (needs the heart and level {stomachGate.RequiresLevel}), {gutGate.Label} (needs the stomach and level {gutGate.RequiresLevel}), {liverGate.Label} (needs the intestines and level {liverGate.RequiresLevel}), {kidneyGate.Label} (needs the liver and level {kidneyGate.RequiresLevel}), {brainGate.Label} (needs the kidneys and level {brainGate.RequiresLevel}).");
        }

        private static JunctionChamber.Port Port(Vector3 dir, float vesselRadius, JunctionChamber.PortFlow flow) =>
            new() { direction = dir, vesselRadius = vesselRadius, flow = flow };

        /// <summary>The end of a vessel plugged into a junction: far enough in that its wall pierces the sphere all round.</summary>
        private static Vector3 Mouth(Vector3 centre, float chamberRadius, Vector3 dir, float vesselRadius) =>
            centre + dir * JunctionChamber.MouthDistance(chamberRadius, vesselRadius);

        private static JunctionChamber Junction(string name, Transform parent, Vector3 centre, float radius, Material mat,
            params JunctionChamber.Port[] ports)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = centre;
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>();
            go.AddComponent<CrawlSurface>();
            JunctionChamber j = go.AddComponent<JunctionChamber>();
            j.Configure(radius, ports, 1.6f);
            go.isStatic = true;
            return j;
        }

        private static ProceduralTube Vessel(string name, Transform parent, Vector3[] points, float[] radii, Material mat,
            float baseFlow, float maxFlow, bool pulse)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>();
            go.AddComponent<CrawlSurface>();
            ProceduralTube tube = go.AddComponent<ProceduralTube>();
            tube.ConfigureFlow(baseFlow, maxFlow);
            tube.Configure(points, radii, loop: false);
            if (pulse)
            {
                // The blood surges on each beat, like the old test vessel.
                var surge = go.AddComponent<RhythmCurrent>();
                surge.SetRhythm(RhythmChannel.HeartPulse);
                surge.Configure(0.8f, 0.75f);
            }
            go.isStatic = true;
            return tube;
        }

        /// <summary>
        /// A short dead-end vessel off a junction with a gate membrane across it and a cap at the far end. A gate
        /// that needs an organ gets a solid barrier and the locked look until that organ is taken.
        /// </summary>
        private static ZoneGate GateStub(string name, Transform parent, Vector3 centre, float chamberRadius, Vector3 dir,
            Palette pal, Material openMat, Material lockedMat, string zone, string entrance, string label, string requires, int level = 0)
        {
            Vector3 mouth = Mouth(centre, chamberRadius, dir, StubRadius);
            Vector3 end = centre + dir * (chamberRadius + 14f);
            ProceduralTube stub = Vessel($"{name} Gate Vessel", parent, new[] { mouth, end }, new[] { StubRadius, StubRadius }, pal.Tube, 0f, 0f, pulse: false);

            var cap = Primitive(PrimitiveType.Cylinder, $"{name} Gate Cap", stub.transform, end, new Vector3(StubRadius * 2.2f, 0.4f, StubRadius * 2.2f), pal.Dark);
            cap.transform.rotation = Quaternion.FromToRotation(Vector3.up, dir);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            var capCol = cap.AddComponent<MeshCollider>();
            capCol.convex = true;
            cap.isStatic = true;

            float diameter = StubRadius * 2f;
            var go = new GameObject($"Gate: {name}");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(centre + dir * (chamberRadius + 6f), Quaternion.LookRotation(dir));
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(diameter, diameter, 1.2f);
            ZoneGate gate = go.AddComponent<ZoneGate>();
            gate.Configure(zone, entrance, label);

            var disc = Primitive(PrimitiveType.Cylinder, "Membrane", go.transform, Vector3.zero, Vector3.one * diameter, openMat);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            UseKitMesh(disc, "WK_GateMembrane");
            // A puckered ring of tissue round the gate (20.1), so it reads as a way through, not a floating disc.
            KitPiece("WK_GateRing", go.transform, go.transform.position, go.transform.rotation, Vector3.one * StubRadius,
                GetMaterial("Tissue_Sphincter", Color.white, 0.7f), WorldKitDir).name = "Gate Ring";
            Renderer look = disc.GetComponent<Renderer>();
            look.shadowCastingMode = ShadowCastingMode.Off;

            Collider barrier = null;
            if (!string.IsNullOrEmpty(requires) || level > 1)
            {
                // Just in front of the trigger, so a locked gate stops you before you touch it.
                var block = new GameObject("Barrier (while locked)");
                block.transform.SetParent(go.transform, false);
                block.transform.localPosition = new Vector3(0f, 0f, -0.9f);
                var bc = block.AddComponent<BoxCollider>();
                bc.size = new Vector3(diameter, diameter, 0.4f);
                barrier = bc;
            }
            gate.ConfigureLock(requires, level, barrier, look, openMat, lockedMat);
            return gate;
        }

        private static void RedBloodCells(Transform parent, RideLane lane, TubePath path, int count, Material mat)
        {
            var cells = new GameObject("Red Blood Cells");
            cells.transform.SetParent(parent, false);
            for (int i = 0; i < count; i++)
            {
                float at = i * path.Length / count;
                var rbc = new GameObject($"Red Blood Cell {i + 1}");
                rbc.transform.SetParent(cells.transform, false);
                var rb = rbc.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rbc.AddComponent<PathRider>().Configure(lane, at, i * 137f, 0.2f + 0.35f * ((i * 7) % 5) / 4f);
                rbc.AddComponent<Rideable>();
                rbc.AddComponent<NotebookScanTarget>().Configure(NotebookCatalog.RedBloodCell);
                // The dimpled disc from the kit (20.1), 1.5 m across; its collider is the disc's convex hull.
                var disc = Primitive(PrimitiveType.Cylinder, "Disc", rbc.transform, Vector3.zero, Vector3.one * 1.5f, mat);
                Object.DestroyImmediate(disc.GetComponent<Collider>());
                UseKitMesh(disc, "BK_RedBloodCell", BloodKitDir);
                // The collider stays the old flat cylinder (1.5 m across, 0.4 m thick): the dimpled mesh has too many
                // faces for a convex hull.
                var hull = new GameObject("Hull");
                hull.transform.SetParent(disc.transform, false);
                hull.transform.localScale = new Vector3(1f, 0.135f, 1f);
                var mc = hull.AddComponent<MeshCollider>();
                mc.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
                mc.convex = true;
                rbc.transform.position = path.Evaluate(at).Position;
            }
        }
    }
}
