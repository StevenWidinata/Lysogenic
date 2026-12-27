using System.Collections.Generic;
using Lysogenic.Body;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 25.1: the way through the heart, grey-boxed in the blood's own order. You come in from the bloodstream at
    /// the top of the right atrium. The tricuspid valve lets you down into the right ventricle, the pulmonary valve out
    /// into a fast vessel that loops through the lungs, and that brings you to the left atrium; the mitral valve and the
    /// left ventricle follow, and the aortic valve lets you out into the aorta and back to the bloodstream. The valves
    /// open on the beat (HeartValve). Phase 25.2 puts cells in the chambers that open to the beat, resting cells in both
    /// atria, food chests off three chambers, and immune cells from the right ventricle on. Phase 25.3 adds
    /// the Pacekeeper's room under the left ventricle, 25.4 the finale (HeartRun). Its art (25.5) comes later.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 RightAtrium = Vector3.zero;
        private const float RightAtriumRadius = 12f;
        private static readonly Vector3 RightVentricle = new(16f, -28f, 24f);
        private const float RightVentricleRadius = 14f;
        private static readonly Vector3 LeftAtrium = new(60f, 2f, 4f);
        private const float LeftAtriumRadius = 12f;
        private static readonly Vector3 LeftVentricle = new(50f, -27f, 30f);
        private const float LeftVentricleRadius = 15f;

        /// <summary>The valves into the ventricles are wider than the ones out of them, as they are in a real heart.</summary>
        private const float InletRadius = 4.5f, OutletRadius = 4f;
        /// <summary>From a ventricle's wall to the end of its outlet valve's own short vessel, m.</summary>
        private const float OutletVessel = 11f;

        private static readonly Vector3 VenaCavaDir = new Vector3(-0.7f, 0.55f, -0.45f).normalized;
        private static readonly Vector3 PulmonaryOut = new Vector3(-0.35f, 0.25f, 1f).normalized;
        private static readonly Vector3 LungVesselIn = new Vector3(-0.15f, 0.3f, 1f).normalized;
        private static readonly Vector3 AorticOut = new Vector3(1f, 0.1f, 0.1f).normalized;

        private static void BuildHeartZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material wall = GetMaterial("Greybox_Heart", Color.white, 0.6f);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            AddZoneLook(HeartLook);
            var root = new GameObject("Heart");
            Transform r = root.transform;

            // ---- Chambers ----
            Vector3 rightDown = (RightVentricle - RightAtrium).normalized, leftDown = (LeftVentricle - LeftAtrium).normalized;
            JunctionChamber ra = HeartChamber("Right Atrium", r, RightAtrium, RightAtriumRadius, wall,
                Port(VenaCavaDir, StubRadius, JunctionChamber.PortFlow.In),
                Port(rightDown, InletRadius, JunctionChamber.PortFlow.Out));
            JunctionChamber rv = HeartChamber("Right Ventricle", r, RightVentricle, RightVentricleRadius, wall,
                Port(-rightDown, InletRadius, JunctionChamber.PortFlow.In),
                Port(PulmonaryOut, OutletRadius, JunctionChamber.PortFlow.Out),
                PocketPort(RightVentriclePocketDir));
            JunctionChamber la = HeartChamber("Left Atrium", r, LeftAtrium, LeftAtriumRadius, wall,
                Port(LungVesselIn, OutletRadius, JunctionChamber.PortFlow.In),
                Port(leftDown, InletRadius, JunctionChamber.PortFlow.Out),
                PocketPort(LeftAtriumPocketDir));
            JunctionChamber lv = HeartChamber("Left Ventricle", r, LeftVentricle, LeftVentricleRadius, wall,
                Port(-leftDown, InletRadius, JunctionChamber.PortFlow.In),
                Port(AorticOut, OutletRadius, JunctionChamber.PortFlow.Out),
                PocketPort(LeftVentriclePocketDir),
                Port(PaceNeckDir, PaceNeckRadius, JunctionChamber.PortFlow.None));
            JunctionChamber paceRoom = BuildPaceArena(r, wall);

            // A lip round every opening, so each way in or out can be picked out from across the chamber.
            var lips = new GameObject("Lips");
            lips.transform.SetParent(r, false);
            foreach (JunctionChamber chamber in new[] { ra, rv, la, lv }) PortLips(chamber, lips.transform, GetMaterial("Tissue_VesselFold", Color.white, 0.7f));

            // ---- Valves, each in a short vessel of its own that has no current but the valve's ----
            // Dark, so a shut valve reads as shut and the light shows on it, with pale free edges like a real one's.
            var valveMat = new[]
            {
                GetMaterial("Greybox_HeartValve", new Color(0.42f, 0.09f, 0.2f), 0.7f),
                GetMaterial("Greybox_HeartValveEdge", new Color(1f, 0.8f, 0.72f), 0.6f),
            };
            Material light = GetMaterial("Greybox_ValveLight", Color.white, 0f, "Universal Render Pipeline/Unlit");
            MakeTransparent(light);
            HeartValve tricuspid = InletValve("Tricuspid Valve", r, RightAtrium, RightAtriumRadius, RightVentricle, RightVentricleRadius, 3, wall, valveMat, light);
            HeartValve pulmonary = OutletValve("Pulmonary Valve", r, RightVentricle, RightVentricleRadius, PulmonaryOut, wall, valveMat, light, out Vector3 lungStart);
            HeartValve mitral = InletValve("Mitral Valve", r, LeftAtrium, LeftAtriumRadius, LeftVentricle, LeftVentricleRadius, 2, wall, valveMat, light);
            HeartValve aortic = OutletValve("Aortic Valve", r, LeftVentricle, LeftVentricleRadius, AorticOut, wall, valveMat, light, out Vector3 aortaStart);

            // ---- The lung vessel: one fast ride round from the right side to the left ----
            Vector3[] lung =
            {
                lungStart,
                lungStart + PulmonaryOut * 8f,
                new(10f, -2f, 68f),
                new(34f, 10f, 68f),
                LeftAtrium + LungVesselIn * 24f,
                Mouth(LeftAtrium, LeftAtriumRadius, LungVesselIn, OutletRadius),
            };
            float[] lungR = { OutletRadius, OutletRadius, OutletRadius, OutletRadius, OutletRadius, OutletRadius };
            ProceduralTube lungTube = Vessel("Lung Vessel", r, lung, lungR, wall, 11f, 15f, pulse: true);
            // It bends most of the way round: without a pull to the middle you'd be left scraping along the outside wall.
            lungTube.ConfigureFlow(11f, 15f, inward: 6f);

            var laneGo = new GameObject("Lung Vessel Lane");
            laneGo.transform.SetParent(r, false);
            RideLane lane = laneGo.AddComponent<RideLane>();
            var laneR = new float[lungR.Length];
            for (int i = 0; i < laneR.Length; i++) laneR[i] = lungR[i] * 0.7f;
            lane.Configure(lung, laneR, 1.5f, 6f, closed: false);
            RedBloodCells(r, lane, new TubePath(lung, laneR, 16, closed: false), 9, GetMaterial("Blood_RedCell", ZoneLook.Hex(0xE8473F), 0.7f));

            // ---- The aorta, and the way out at the end of it ----
            Vector3 aortaEnd = new(98f, 10f, 34f);
            Vector3[] aorta = { aortaStart, aortaStart + AorticOut * 8f, new(96f, -10f, 35f), aortaEnd };
            ProceduralTube aortaTube = Vessel("Aorta", r, aorta, new[] { OutletRadius, OutletRadius, OutletRadius, OutletRadius }, wall, 6f, 10f, pulse: true);
            ZoneGate exit = GateAtEnd("Way Out", r, aortaTube, pal, gateMat, BloodstreamZone, "from-heart", "the bloodstream");

            // ---- The way in, which is also a way back ----
            ZoneGate back = GateStub("Bloodstream", r, RightAtrium, RightAtriumRadius, VenaCavaDir, pal, gateMat, lockedMat,
                BloodstreamZone, "from-heart", "the bloodstream", requires: null);
            var fromBlood = new GameObject("Entrance: from the Bloodstream").transform;
            fromBlood.SetParent(r, false);
            fromBlood.SetPositionAndRotation(RightAtrium + VenaCavaDir * (RightAtriumRadius - 4f), Quaternion.LookRotation(-VenaCavaDir));
            fromBlood.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");

            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(r, false);
            routeGo.AddComponent<HeartRoute>().Configure(new[] { ra, rv, la, lv }, new[] { tricuspid, pulmonary, mitral, aortic }, lungTube, aortaTube, exit.transform);

            // The root stays at the origin (what's in it is placed in world space); the box is centred on it and holds
            // everything from the vena cava (x -23) to the aorta (x 102) and the far side of the lung vessel (z 72), and
            // down to the floor of the Pacekeeper's room (y -76).
            Zone zone = root.AddComponent<Zone>();
            zone.Configure("Heart", new Vector3(230f, 170f, 170f), fromBlood);
            zone.SetOrgan(true);
            zone.ConfigureAlert(0.2f, 0.045f, 0.11f, 4f);

            routeGo.AddComponent<Lysogenic.Game.HeartRun>().Configure(zone, routeGo.GetComponent<HeartRoute>());
            routeGo.AddComponent<Lysogenic.Dev.HeartRunHud>();

            FillHeart(r, pal, wall);
            BuildPacekeeper(r, paceRoom, pal.Immune);
            DressHeart(r, ra, rv, la, lv, paceRoom);

            // Spots for "Shoot Style Frames": looking at each kind of valve from where you'd wait for it.
            ShotMarker("Tricuspid", r, RightAtrium - rightDown * 5f + Vector3.up * 2f, tricuspid.transform.position);
            ShotMarker("Pulmonary", r, RightVentricle + PulmonaryOut * 2f + Vector3.up, pulmonary.transform.position);

            EditorSceneManager.SaveScene(scene, ProjectSetup.HeartScene);
            Debug.Log($"[Lysogenic] Heart: lung vessel {lungTube.Path.Length:0} m, aorta {aortaTube.Path.Length:0} m, gates: {back.name}, {exit.name}.");
        }

        /// <summary>
        /// Phase 25.2: what lives in the heart. The right atrium is quiet, to learn the beat in; a neutrophil keeps the
        /// right ventricle; the left atrium is a breather with the second resting cell; the left ventricle, the last
        /// room, has the most cells, a macrophage and a neutrophil.
        /// </summary>
        private static void FillHeart(Transform r, Palette pal, Material wall)
        {
            (CellType muscle, CellType lining, CellType fibroblast, CellType purkinje) = HeartCellTypes();
            Material ringMat = GetMaterial("Greybox_BreathRing", Color.white, 0f, "Universal Render Pipeline/Unlit");
            MakeTransparent(ringMat);
            var cells = new GameObject("Host Cells").transform;
            cells.SetParent(r, false);
            void Cell(string name, CellType t, Vector3 centre, float radius, Vector3 dir)
            {
                dir = dir.normalized;
                HostCellObject(name, cells, centre + dir * (radius - 0.6f), -dir, t, pal.Cells, 0f, 0f, beatRing: ringMat);
            }
            Cell("Heart Lining Cell 1", lining, RightAtrium, RightAtriumRadius, new Vector3(-0.06f, -0.14f, 0.99f));
            Cell("Heart Muscle Cell 1", muscle, RightAtrium, RightAtriumRadius, new Vector3(0.8f, -0.59f, -0.05f));
            Cell("Heart Lining Cell 2", lining, RightAtrium, RightAtriumRadius, new Vector3(0.58f, 0.8f, 0.13f));

            Cell("Heart Muscle Cell 2", muscle, RightVentricle, RightVentricleRadius, new Vector3(0.8f, -0.39f, -0.45f));
            Cell("Heart Lining Cell 3", lining, RightVentricle, RightVentricleRadius, new Vector3(-0.8f, 0.41f, 0.45f));
            Cell("Heart Muscle Cell 3", muscle, RightVentricle, RightVentricleRadius, new Vector3(-0.11f, -0.83f, 0.55f));
            Cell("Purkinje Cell 1", purkinje, RightVentricle, RightVentricleRadius, new Vector3(-0.57f, -0.27f, -0.77f));
            Cell("Fibroblast 1", fibroblast, RightVentricle, RightVentricleRadius, new Vector3(0.6f, 0.59f, 0.54f));

            Cell("Heart Muscle Cell 4", muscle, LeftAtrium, LeftAtriumRadius, new Vector3(0.78f, 0.22f, -0.58f));
            Cell("Fibroblast 2", fibroblast, LeftAtrium, LeftAtriumRadius, new Vector3(-0.79f, -0.21f, 0.58f));
            Cell("Heart Lining Cell 4", lining, LeftAtrium, LeftAtriumRadius, new Vector3(0.52f, 0.26f, 0.81f));
            Cell("Heart Muscle Cell 5", muscle, LeftAtrium, LeftAtriumRadius, new Vector3(-0.61f, 0.09f, -0.79f));

            Cell("Heart Muscle Cell 6", muscle, LeftVentricle, LeftVentricleRadius, new Vector3(0.71f, 0.67f, -0.23f));
            Cell("Heart Lining Cell 5", lining, LeftVentricle, LeftVentricleRadius, new Vector3(-0.68f, -0.69f, 0.24f));
            Cell("Heart Muscle Cell 7", muscle, LeftVentricle, LeftVentricleRadius, new Vector3(-0.7f, 0.58f, -0.41f));
            Cell("Purkinje Cell 2", purkinje, LeftVentricle, LeftVentricleRadius, new Vector3(-0.15f, 0.45f, 0.88f));
            Cell("Heart Muscle Cell 8", muscle, LeftVentricle, LeftVentricleRadius, new Vector3(0.15f, -0.47f, -0.87f));
            Cell("Fibroblast 3", fibroblast, LeftVentricle, LeftVentricleRadius, new Vector3(0.72f, -0.57f, 0.39f));
            PaceCells(Cell, muscle, lining, fibroblast, purkinje);

            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(r, false);
            RestingCellOnChamber("Right Atrium", resting, RightAtrium, RightAtriumRadius, new Vector3(-0.6f, -0.79f, -0.15f), restLook);
            RestingCellOnChamber("Left Atrium", resting, LeftAtrium, LeftAtriumRadius, new Vector3(0.16f, -0.98f, -0.14f), restLook);

            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(r, false);
            FoodPocket("Right Ventricle", pockets, RightVentricle, RightVentricleRadius, RightVentriclePocketDir, FoodChest.Nutrient.Sugar, wall, food);
            FoodPocket("Left Atrium", pockets, LeftAtrium, LeftAtriumRadius, LeftAtriumPocketDir, FoodChest.Nutrient.Iron, wall, food);
            FoodPocket("Left Ventricle", pockets, LeftVentricle, LeftVentricleRadius, LeftVentriclePocketDir, FoodChest.Nutrient.Fat, wall, food);

            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = LeftVentricle + new Vector3(-3f, -4f, -4f),
                MacrophageWander = 7f,
                HighPatrol = Ring(RightVentricle, 8f, 5),
                LowPatrol = Ring(LeftVentricle, 8.5f, 5),
                ExtraPatrol = Ring(LeftVentricle, 6f, 4, AorticOut),
                Entrance = LeftVentricle + AorticOut * (LeftVentricleRadius - 4f),
                CloudCentre = LeftVentricle,
                CloudSize = Vector3.one * 20f,
            });
        }

        /// <summary>The heart's cell types (25.2). They all open to the beat; what differs is the receptor and how it moves.</summary>
        private static (CellType muscle, CellType lining, CellType fibroblast, CellType purkinje) HeartCellTypes()
        {
            EnsureFolder(DataDir, "Cells");
            CellType lining = CellTypeAsset("HeartLiningCell", "Heart lining cell", ReceptorShape.Wedge, 8f, 1f, 3f, 15f, 1.1f, 12f,
                "heart-lining-cell", "Heart lining cell",
                "A thin, flat cell. A single smooth layer of them, called the endocardium, covers the inside of the heart and its valves.",
                "It keeps the inside of the heart slippery, so blood slides past without sticking or clotting.",
                "Its receptor fits your Wedge spike and hardly moves. Line up, then press {Dock} on three heartbeats.");
            CellType muscle = CellTypeAsset("HeartMuscleCell", "Heart muscle cell", ReceptorShape.Wedge, 14f, 1.3f, 9f, 14f, 1.2f, 11f,
                "heart-muscle-cell", "Heart muscle cell",
                "A branching, stripy cell, joined end to end with its neighbours. Doctors call it a cardiomyocyte.",
                "It shortens on every beat, and because the cells are wired together they squeeze as one. It never gets to rest for longer than the gap between beats.",
                "Its receptor fits your Wedge spike, but every beat jolts it. Press {Dock} on three beats, and line up again in between.");
            CellType fibroblast = CellTypeAsset("Fibroblast", "Fibroblast", ReceptorShape.Block, 10f, 1f, 5f, 13f, 1.2f, 11f,
                "fibroblast", "Fibroblast",
                "A long, spindly cell that lives in the gaps between muscle cells.",
                "It makes collagen, the tough protein mesh that holds the heart in shape, and patches damage with scar tissue.",
                "Its receptor is a Block. Grow a Block spike to open it, then press {Dock} on three heartbeats.");
            CellType purkinje = CellTypeAsset("PurkinjeCell", "Purkinje cell", ReceptorShape.Star, 16f, 1.4f, 6f, 13f, 1.2f, 11f,
                "purkinje-cell", "Purkinje cell",
                "A large, pale heart cell that has given up squeezing to carry signals instead.",
                "It's part of the heart's wiring: it passes the signal to beat through the ventricles in a fraction of a second, so they squeeze together.",
                "Its receptor is a Star. Grow a Star spike to open it, then press {Dock} on three heartbeats.");
            foreach (CellType t in new[] { lining, muscle, fibroblast, purkinje }) t.dockOnBeat = true;
            return (muscle, lining, fibroblast, purkinje);
        }

        /// <summary>A chamber whose blood stirs between beats and is thrown at the way out as it squeezes.</summary>
        private static JunctionChamber HeartChamber(string name, Transform parent, Vector3 centre, float radius, Material mat, params JunctionChamber.Port[] ports)
        {
            JunctionChamber chamber = Junction(name, parent, centre, radius, mat, ports);
            var surge = chamber.gameObject.AddComponent<RhythmCurrent>();
            surge.SetRhythm(RhythmChannel.HeartPulse);
            surge.Configure(0.8f, 1.2f);
            return chamber;
        }

        /// <summary>The valve between an atrium and its ventricle, halfway down the vessel that joins them.</summary>
        private static HeartValve InletValve(string name, Transform parent, Vector3 from, float fromRadius, Vector3 to, float toRadius,
            int leaflets, Material wall, Material[] leaf, Material light)
        {
            Vector3 dir = (to - from).normalized;
            Vector3 a = Mouth(from, fromRadius, dir, InletRadius), b = Mouth(to, toRadius, -dir, InletRadius);
            Vessel($"{name} Vessel", parent, new[] { a, b }, new[] { InletRadius, InletRadius }, wall, 0f, 0f, pulse: false);
            return Valve(name, parent, ValveKind.Inlet, (a + b) * 0.5f, dir, InletRadius, leaflets, leaf, light);
        }

        /// <summary>The valve out of a ventricle, in a short straight vessel; the next vessel starts at <paramref name="end"/>.</summary>
        private static HeartValve OutletValve(string name, Transform parent, Vector3 from, float fromRadius, Vector3 dir,
            Material wall, Material[] leaf, Material light, out Vector3 end)
        {
            Vector3 a = Mouth(from, fromRadius, dir, OutletRadius);
            end = from + dir * (fromRadius + OutletVessel);
            // A little overlap, so the two vessels' walls meet without a gap.
            Vessel($"{name} Vessel", parent, new[] { a, end + dir * 0.4f }, new[] { OutletRadius, OutletRadius }, wall, 0f, 0f, pulse: false);
            return Valve(name, parent, ValveKind.Outlet, from + dir * (fromRadius + 5f), dir, OutletRadius, 3, leaf, light);
        }

        private static HeartValve Valve(string name, Transform parent, ValveKind kind, Vector3 at, Vector3 dir, float radius, int leaflets,
            Material[] leafMat, Material light)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.LookRotation(dir, Mathf.Abs(dir.y) > 0.95f ? Vector3.forward : Vector3.up));

            // The solid disc: a flat cylinder across the vessel, on only while it's shut.
            var door = new GameObject("Door (while shut)");
            door.transform.SetParent(go.transform, false);
            door.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            door.transform.localScale = new Vector3(radius * 2.1f, 0.2f, radius * 2.1f);
            var solid = door.AddComponent<MeshCollider>();
            solid.sharedMesh = Resources.GetBuiltinResource<Mesh>("Cylinder.fbx");
            solid.convex = true;

            var leaves = new Transform[leaflets];
            for (int i = 0; i < leaflets; i++)
            {
                float a = (90f + i * 360f / leaflets) * Mathf.Deg2Rad;
                var leaf = new GameObject($"Leaflet {i + 1}");
                leaf.transform.SetParent(go.transform, false);
                var outward = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                leaf.transform.localPosition = outward * radius;
                leaf.transform.localRotation = Quaternion.LookRotation(Vector3.forward, -outward);
                leaf.transform.localScale = Vector3.one * radius;
                leaf.AddComponent<MeshFilter>();
                var view = leaf.AddComponent<MeshRenderer>();
                view.sharedMaterials = leafMat;
                view.shadowCastingMode = ShadowCastingMode.Off;
                leaves[i] = leaf.transform;
            }

            // The ring of light, just in front of the leaflets' belly.
            var ringGo = new GameObject("Ring of Light");
            ringGo.transform.SetParent(go.transform, false);
            ringGo.transform.localPosition = new Vector3(0f, 0f, -0.16f * radius);
            ringGo.AddComponent<MeshFilter>();
            var ring = ringGo.AddComponent<MeshRenderer>();
            ring.sharedMaterial = light;
            ring.shadowCastingMode = ShadowCastingMode.Off;

            HeartValve valve = go.AddComponent<HeartValve>();
            valve.Configure(kind, radius, solid, leaves, ring);
            return valve;
        }

        /// <summary>An open gate across the far end of a vessel, with a cap behind it.</summary>
        private static ZoneGate GateAtEnd(string name, Transform parent, ProceduralTube tube, Palette pal, Material openMat,
            string zone, string entrance, string label)
        {
            IReadOnlyList<TubePath.Sample> samples = tube.Path.Samples;
            TubePath.Sample end = samples[samples.Count - 1];
            TubePath.Sample at = tube.Path.Evaluate(tube.Path.Length - 5f);
            float across = at.Radius * 2f;

            var cap = Primitive(PrimitiveType.Cylinder, $"{name} Cap", tube.transform, end.Position, new Vector3(across * 1.1f, 0.4f, across * 1.1f), pal.Dark);
            cap.transform.rotation = Quaternion.FromToRotation(Vector3.up, end.Tangent);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.AddComponent<MeshCollider>().convex = true;
            cap.isStatic = true;

            var go = new GameObject($"Gate: {name}");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at.Position, Quaternion.LookRotation(at.Tangent));
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(across, across, 1.2f);
            ZoneGate gate = go.AddComponent<ZoneGate>();
            gate.Configure(zone, entrance, label);

            var disc = Primitive(PrimitiveType.Cylinder, "Membrane", go.transform, Vector3.zero, Vector3.one * across, openMat);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            UseKitMesh(disc, "WK_GateMembrane");
            KitPiece("WK_GateRing", go.transform, go.transform.position, go.transform.rotation, Vector3.one * at.Radius,
                GetMaterial("Tissue_Sphincter", Color.white, 0.7f), WorldKitDir).name = "Gate Ring";
            Renderer look = disc.GetComponent<Renderer>();
            look.shadowCastingMode = ShadowCastingMode.Off;
            gate.ConfigureLock(null, 0, null, look, openMat, openMat);
            return gate;
        }
    }
}
