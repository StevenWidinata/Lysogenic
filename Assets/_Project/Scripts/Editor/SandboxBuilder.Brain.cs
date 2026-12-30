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
    /// Phase 30.1: the way through the brain, in grey-box. Four long nerves join five rooms, and a signal runs down each of
    /// them over and over, one way only.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 AreaPostrema = Vector3.zero, Thalamus = new(0f, 26f, 78f), Cortex = new(-8f, 78f, 132f),
            Sinus = new(-8f, 98f, 184f), Hippocampus = new(62f, 30f, 122f);
        private const float PostremaRadius = 13f, ThalamusRadius = 15f, CortexRadius = 17f, SinusRadius = 12f, HippocampusRadius = 13f, Nerve = 4.2f;

        private static readonly Vector3 BrainGateIn = new Vector3(0f, -0.2f, -1f).normalized, BrainGateOut = new Vector3(0f, 0.1f, 1f).normalized;
        private static readonly Vector3 TractOut = new Vector3(0f, 0.5f, 1f).normalized, TractIn = new Vector3(0f, -0.35f, -1f).normalized,
            RadiationOut = new Vector3(-0.5f, 0.85f, 0.25f).normalized, RadiationIn = new Vector3(-0.35f, -0.9f, -0.35f).normalized,
            PerforantOut = new Vector3(1f, -0.25f, -0.1f).normalized, PerforantIn = new Vector3(0.2f, 1f, 0.15f).normalized,
            FornixOut = new Vector3(-0.35f, -0.35f, -0.9f).normalized, FornixIn = new Vector3(1f, -0.05f, 0.1f).normalized;
        private static readonly Vector3 PostremaPocketDir = new Vector3(-0.95f, 0.1f, 0.05f).normalized, HippocampusPocketDir = new Vector3(0.85f, -0.3f, 0.45f).normalized,
            CortexPocketDir = new Vector3(-0.95f, 0.3f, 0.05f).normalized;

        private static void BuildBrainZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material wall = GetMaterial("Greybox_Brain", Color.white, 0.7f);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            AddZoneLook(BrainLook);
            var root = new GameObject("Brain");
            Transform r = root.transform;
            // First, or the cells make a blank one of their own (26.4).
            Zone zone = root.AddComponent<Zone>();

            JunctionChamber.Port Way(Vector3 dir, float size = Nerve) => Port(dir, size, JunctionChamber.PortFlow.None);
            Vector3 toSinus = (Sinus - Cortex).normalized;
            JunctionChamber postrema = Junction("Area Postrema", r, AreaPostrema, PostremaRadius, wall, Way(BrainGateIn, StubRadius), Way(TractOut), PocketPort(PostremaPocketDir));
            JunctionChamber thalamus = Junction("Thalamus", r, Thalamus, ThalamusRadius, wall, Way(TractIn), Way(RadiationOut), Way(FornixIn));
            JunctionChamber cortex = Junction("Cortex", r, Cortex, CortexRadius, wall, Way(RadiationIn), Way(toSinus), Way(PerforantOut), PocketPort(CortexPocketDir),
                Way(PruneNeckDir, PruneNeckRadius));
            JunctionChamber sinus = Junction("Great Sinus", r, Sinus, SinusRadius, wall, Way(-toSinus), Way(BrainGateOut, StubRadius));
            JunctionChamber hippocampus = Junction("Hippocampus", r, Hippocampus, HippocampusRadius, wall, Way(PerforantIn), Way(FornixOut), PocketPort(HippocampusPocketDir));

            JunctionChamber pruneRoom = BuildPruneRoom(r, wall);

            var lips = new GameObject("Lips");
            lips.transform.SetParent(r, false);
            foreach (JunctionChamber chamber in new[] { postrema, thalamus, cortex, sinus, hippocampus, pruneRoom })
                PortLips(chamber, lips.transform, GetMaterial("Tissue_BrainFold", Color.white, 0.7f));

            // ---- The nerves ----
            ProceduralTube Axon(string name, Vector3 a, float ra, Vector3 da, Vector3 b, float rb, Vector3 db, params Vector3[] between)
            {
                var points = new List<Vector3> { Mouth(a, ra, da, Nerve), a + da * (ra + 8f) };
                points.AddRange(between);
                points.Add(b + db * (rb + 8f));
                points.Add(Mouth(b, rb, db, Nerve));
                var radii = new float[points.Count];
                for (int i = 0; i < radii.Length; i++) radii[i] = Nerve;
                return Vessel(name, r, points.ToArray(), radii, wall, 0f, 0f, pulse: false);
            }
            ProceduralTube[] ways =
            {
                Axon("Sensory Tract", AreaPostrema, PostremaRadius, TractOut, Thalamus, ThalamusRadius, TractIn),
                Axon("Radiation", Thalamus, ThalamusRadius, RadiationOut, Cortex, CortexRadius, RadiationIn, new Vector3(-20f, 52f, 98f)),
                Passage("Bridging Vein", r, Cortex, CortexRadius, Sinus, SinusRadius, Nerve, wall),
                Axon("Perforant Path", Cortex, CortexRadius, PerforantOut, Hippocampus, HippocampusRadius, PerforantIn, new Vector3(48f, 70f, 129f)),
                Axon("Fornix", Hippocampus, HippocampusRadius, FornixOut, Thalamus, ThalamusRadius, FornixIn, new Vector3(42f, 18f, 88f)),
            };

            // ---- A signal down each nerve, out of step with the others ----
            var signals = new GameObject("Signals").transform;
            signals.SetParent(r, false);
            Material light = GetMaterial("Brain_Signal", new Color(0.93f, 0.97f, 1f, 0.6f), 0.9f);
            MakeTransparent(light);
            Material core = GetMaterial("Brain_SignalCore", Color.white, 0.9f);
            Signal("Sensory Tract", signals, ways[0], 0f, light, core);
            Signal("Radiation", signals, ways[1], 0.7f, light, core);
            Signal("Perforant Path", signals, ways[3], 1.4f, light, core);
            Signal("Fornix", signals, ways[4], 0.4f, light, core);

            // ---- Ways in and out ----
            GateStub("Bloodstream", r, AreaPostrema, PostremaRadius, BrainGateIn, pal, gateMat, lockedMat, BloodstreamZone, "from-brain", "the bloodstream", requires: null);
            ZoneGate exit = GateStub("Way Out", r, Sinus, SinusRadius, BrainGateOut, pal, gateMat, lockedMat, BloodstreamZone, "from-brain", "the bloodstream", requires: null);
            var fromBlood = new GameObject("Entrance: from the Bloodstream").transform;
            fromBlood.SetParent(r, false);
            fromBlood.SetPositionAndRotation(AreaPostrema + BrainGateIn * (PostremaRadius - 4f), Quaternion.LookRotation(-BrainGateIn));
            fromBlood.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");

            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(r, false);
            RestingCellOnChamber("Area Postrema", resting, AreaPostrema, PostremaRadius, new Vector3(0.9f, -0.35f, -0.1f), restLook);
            RestingCellOnChamber("Thalamus", resting, Thalamus, ThalamusRadius, new Vector3(-0.8f, -0.5f, 0.3f), restLook);
            RestingCellOnChamber("Hippocampus", resting, Hippocampus, HippocampusRadius, new Vector3(-0.2f, -0.7f, 0.7f), restLook);
            RestingCellOnChamber("Great Sinus", resting, Sinus, SinusRadius, new Vector3(0.95f, 0.1f, 0.1f), restLook);

            FillBrain(r, pal);
            BuildPruner(r, pal);
            BuildBarrier(r, zone);
            BuildHide(r, postrema, thalamus, cortex, hippocampus, fromBlood);

            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(r, false);
            FoodPocket("Area Postrema", pockets, AreaPostrema, PostremaRadius, PostremaPocketDir, FoodChest.Nutrient.Iron, wall, food);
            FoodPocket("Cortex", pockets, Cortex, CortexRadius, CortexPocketDir, FoodChest.Nutrient.Sugar, wall, food);
            FoodPocket("Hippocampus", pockets, Hippocampus, HippocampusRadius, HippocampusPocketDir, FoodChest.Nutrient.Fat, wall, food);

            DressBrain(r, postrema, thalamus, cortex, sinus, hippocampus, pruneRoom, new[] { ways[0], ways[1], ways[3], ways[4] });

            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(r, false);
            routeGo.AddComponent<BrainRoute>().Configure(new[] { postrema, thalamus, cortex, sinus, hippocampus }, ways, exit.transform);
            routeGo.AddComponent<Lysogenic.Dev.BrainHud>();

            zone.Configure("Brain", new Vector3(260f, 320f, 480f), fromBlood);
            zone.SetOrgan(true);
            zone.ConfigureAlert(0.2f, 0.045f, 0.11f, 4f);

            ShotMarker("Postrema", r, AreaPostrema + new Vector3(3f, 2f, -9f), Mouth(AreaPostrema, PostremaRadius, TractOut, Nerve));
            ShotMarker("Tract", r, ways[0].Path.Evaluate(14f).Position, ways[0].Path.Evaluate(28f).Position);
            ShotMarker("Thalamus", r, Thalamus + new Vector3(5f, -4f, -10f), Thalamus + new Vector3(-4f, 7f, 5f));
            ShotMarker("Radiation", r, ways[1].Path.Evaluate(12f).Position, ways[1].Path.Evaluate(26f).Position);
            ShotMarker("Cortex", r, Cortex + new Vector3(-5f, -5f, -11f), Cortex + new Vector3(4f, 3f, 10f));
            ShotMarker("Hippocampus", r, Hippocampus + new Vector3(4f, 5f, 8f), Hippocampus + new Vector3(-4f, -4f, -9f));
            Vector3 cellDir = new Vector3(0.11f, 0.01f, 0.99f).normalized;
            ShotMarker("Cell", r, Thalamus + cellDir * (ThalamusRadius - 8f) + Vector3.up * 1f, Thalamus + cellDir * ThalamusRadius);
            ShotMarker("Pruner", r, PruneCentre + new Vector3(-6f, 4f, 12f), PruneCentre);
            ShotMarker("Sinus", r, Sinus + new Vector3(3f, 2f, -8f), Sinus + new Vector3(0f, 1f, 10f));

            EditorSceneManager.SaveScene(scene, ProjectSetup.BrainScene);
            Debug.Log($"[Lysogenic] Brain: tract {ways[0].Path.Length:0} m, radiation {ways[1].Path.Length:0} m, perforant path {ways[3].Path.Length:0} m, fornix {ways[4].Path.Length:0} m.");
        }

        private static NerveSignal Signal(string name, Transform parent, ProceduralTube nerve, float startAt, Material light, Material core)
        {
            var go = new GameObject($"Signal: {name}");
            go.transform.SetParent(parent, false);
            TubePath.Sample start = nerve.Path.Evaluate(0f);
            go.transform.SetPositionAndRotation(start.Position, Quaternion.LookRotation(start.Tangent, start.Normal));
            var glow = new GameObject("Glow").transform;
            glow.SetParent(go.transform, false);
            foreach ((string part, float size, Material mat) in new[] { ("Halo", 1f, light), ("Core", 0.4f, core) })
            {
                GameObject ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                Object.DestroyImmediate(ball.GetComponent<Collider>());
                ball.name = part;
                ball.transform.SetParent(glow, false);
                ball.transform.localScale = Vector3.one * size;
                var view = ball.GetComponent<MeshRenderer>();
                view.sharedMaterial = mat;
                view.shadowCastingMode = ShadowCastingMode.Off;
            }
            var ride = go.AddComponent<Rideable>();
            ride.SetLatch(Vector3.zero);
            var signal = go.AddComponent<NerveSignal>();
            signal.Configure(nerve, ride, glow, startAt);
            return signal;
        }
    }
}
