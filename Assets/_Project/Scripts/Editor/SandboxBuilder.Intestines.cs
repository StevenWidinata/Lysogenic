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
    /// Phase 27.1: the way through the intestines, in grey-box, laid out as in a real belly seen from the front. You come
    /// in at the duodenum; the small intestine coils down through the middle to the ileum; a tight valve lets you into
    /// the cecum, with the appendix hanging off it; and the wide large intestine frames it all: up one side, across the
    /// top, down the other, and out by the sigmoid. Rings of muscle travel along every stretch and push you on.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 Duodenum = new(0f, 24f, 0f), Ileum = new(8f, -30f, 0f), Cecum = new(41f, -36f, 0f),
            Transverse = new(3f, 57f, 0f), Sigmoid = new(-40f, -38f, 0f);
        private const float DuodenumRadius = 11f, IleumRadius = 10f, CecumRadius = 12f, TransverseRadius = 13f, SigmoidRadius = 12f;
        private const float SmallGut = 4f, LargeGut = 5.6f, GutValve = 3.2f, AppendixRadius = 6f;

        private static readonly Vector3 GutGateIn = new Vector3(-0.85f, 0.15f, -0.5f).normalized, GutGateOut = new Vector3(-0.35f, -0.75f, 0.55f).normalized;
        private static readonly Vector3 DuodenumOut = new Vector3(0.9f, -0.3f, 0.2f).normalized, IleumIn = new Vector3(-0.8f, 0.55f, -0.15f).normalized;
        private static readonly Vector3 CecumUp = new Vector3(0.45f, 0.89f, 0f).normalized, TransverseIn = new Vector3(0.96f, -0.28f, 0f).normalized;
        private static readonly Vector3 TransverseOut = new Vector3(-0.96f, -0.28f, 0f).normalized, SigmoidIn = new Vector3(-0.45f, 0.89f, 0f).normalized;
        private static readonly Vector3 AppendixDir = new Vector3(0.1f, -0.95f, 0.3f).normalized;
        private static readonly Vector3 DuodenumPocketDir = new Vector3(-0.2f, 0.35f, 0.92f).normalized, TransversePocketDir = new Vector3(0.1f, 0.35f, -0.93f).normalized,
            SigmoidPocketDir = new Vector3(0.35f, -0.4f, -0.85f).normalized;

        private static void BuildIntestinesZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material wall = GetMaterial("Greybox_Gut", Color.white, 0.7f);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            AddZoneLook(IntestinesLook);
            var root = new GameObject("Intestines");
            Transform r = root.transform;
            // First, or the cells make a blank one of their own (26.4).
            Zone zone = root.AddComponent<Zone>();

            JunctionChamber.Port Way(Vector3 dir, float size) => Port(dir, size, JunctionChamber.PortFlow.None);
            Vector3 toCecum = (Cecum - Ileum).normalized;
            JunctionChamber duodenum = Junction("Duodenum", r, Duodenum, DuodenumRadius, wall,
                Way(GutGateIn, StubRadius), Way(DuodenumOut, SmallGut), PocketPort(DuodenumPocketDir));
            JunctionChamber ileum = Junction("Ileum", r, Ileum, IleumRadius, wall, Way(IleumIn, SmallGut), Way(toCecum, GutValve), Way(CryptNeckDir, CryptNeckRadius));
            JunctionChamber cecum = Junction("Cecum", r, Cecum, CecumRadius, wall, Way(-toCecum, GutValve), Way(CecumUp, LargeGut), Way(AppendixDir, GutValve));
            JunctionChamber transverse = Junction("Transverse", r, Transverse, TransverseRadius, wall,
                Way(TransverseIn, LargeGut), Way(TransverseOut, LargeGut), PocketPort(TransversePocketDir));
            JunctionChamber sigmoid = Junction("Sigmoid", r, Sigmoid, SigmoidRadius, wall, Way(SigmoidIn, LargeGut), Way(GutGateOut, StubRadius), PocketPort(SigmoidPocketDir));
            Vector3 appendixAt = Cecum + AppendixDir * 26f;
            JunctionChamber appendix = Junction("Appendix", r, appendixAt, AppendixRadius, wall, Way(-AppendixDir, GutValve));

            JunctionChamber crypt = BuildCrypt(r, wall);

            var lips = new GameObject("Lips");
            lips.transform.SetParent(r, false);
            foreach (JunctionChamber chamber in new[] { duodenum, ileum, cecum, transverse, sigmoid, appendix, crypt })
                PortLips(chamber, lips.transform, GetMaterial("Tissue_GutFold", Color.white, 0.7f));

            // ---- The long stretches ----
            ProceduralTube Gut(string name, float size, params Vector3[] points)
            {
                var radii = new float[points.Length];
                for (int i = 0; i < radii.Length; i++) radii[i] = size;
                ProceduralTube tube = Vessel(name, r, points, radii, wall, 0f, 0f, pulse: false);
                AddPeristalsis(tube);
                return tube;
            }
            ProceduralTube jejunum = Gut("Jejunum", SmallGut,
                Mouth(Duodenum, DuodenumRadius, DuodenumOut, SmallGut), Duodenum + DuodenumOut * 19f,
                new(30f, 9f, 5f), new(20f, -2f, 8f), new(0f, 0f, 8f), new(-20f, -1f, 6f), new(-27f, -10f, 1f),
                Ileum + IleumIn * 21f, Mouth(Ileum, IleumRadius, IleumIn, SmallGut));
            ProceduralTube ascending = Gut("Ascending Colon", LargeGut,
                Mouth(Cecum, CecumRadius, CecumUp, LargeGut), Cecum + CecumUp * 21f, new(55f, 8f, 0f), new(48f, 38f, 0f),
                Transverse + TransverseIn * 24f, Mouth(Transverse, TransverseRadius, TransverseIn, LargeGut));
            ProceduralTube descending = Gut("Descending Colon", LargeGut,
                Mouth(Transverse, TransverseRadius, TransverseOut, LargeGut), Transverse + TransverseOut * 24f, new(-45f, 38f, 0f), new(-54f, 8f, 0f),
                Sigmoid + SigmoidIn * 21f, Mouth(Sigmoid, SigmoidRadius, SigmoidIn, LargeGut));
            Passage("Ileocecal Valve", r, Ileum, IleumRadius, Cecum, CecumRadius, GutValve, wall);
            Passage("Neck of the Appendix", r, Cecum, CecumRadius, appendixAt, AppendixRadius, GutValve, wall);

            // ---- Ways in and out ----
            GateStub("Bloodstream", r, Duodenum, DuodenumRadius, GutGateIn, pal, gateMat, lockedMat, BloodstreamZone, "from-intestines", "the bloodstream", requires: null);
            ZoneGate exit = GateStub("Way Out", r, Sigmoid, SigmoidRadius, GutGateOut, pal, gateMat, lockedMat, BloodstreamZone, "from-intestines", "the bloodstream", requires: null);
            var fromBlood = new GameObject("Entrance: from the Bloodstream").transform;
            fromBlood.SetParent(r, false);
            fromBlood.SetPositionAndRotation(Duodenum + GutGateIn * (DuodenumRadius - 4f), Quaternion.LookRotation(-GutGateIn));
            fromBlood.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");

            // ---- Resting cells: at the start, in the appendix (the gut's own shelter) and near the end ----
            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(r, false);
            RestingCellOnChamber("Duodenum", resting, Duodenum, DuodenumRadius, new Vector3(-0.3f, -0.9f, 0.2f), restLook);
            RestingCellOnChamber("Appendix", resting, appendixAt, AppendixRadius, new Vector3(0.7f, -0.6f, 0.3f), restLook);
            RestingCellOnChamber("Sigmoid", resting, Sigmoid, SigmoidRadius, new Vector3(0.8f, 0.3f, 0.5f), restLook);

            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(r, false);
            FoodPocket("Duodenum", pockets, Duodenum, DuodenumRadius, DuodenumPocketDir, FoodChest.Nutrient.Sugar, wall, food);
            FoodPocket("Transverse", pockets, Transverse, TransverseRadius, TransversePocketDir, FoodChest.Nutrient.Fat, wall, food);
            FoodPocket("Sigmoid", pockets, Sigmoid, SigmoidRadius, SigmoidPocketDir, FoodChest.Nutrient.Iron, wall, food);

            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(r, false);
            routeGo.AddComponent<GutRoute>().Configure(new[] { duodenum, ileum, cecum, transverse, sigmoid }, new[] { jejunum, ascending, descending }, exit.transform);

            var hosts = new GameObject("Host Cells").transform;
            hosts.SetParent(r, false);
            FillGut(r, hosts, pal);
            BuildGutCrowds(r, new[] { duodenum, ileum, cecum, transverse, sigmoid }, new[] { jejunum, ascending, descending }, appendixAt, zone, routeGo);
            GuardedCells(r, hosts, pal);
            BuildGardener(r, hosts, pal);
            DressGut(r, new[] { duodenum, ileum, crypt }, jejunum, new[] { cecum, transverse, sigmoid }, new[] { ascending, descending });

            zone.Configure("Intestines", new Vector3(170f, 190f, 120f), fromBlood);
            zone.SetOrgan(true);
            zone.ConfigureAlert(0.2f, 0.045f, 0.11f, 4f);

            ShotMarker("Duodenum", r, Duodenum + new Vector3(-6f, 3f, -5f), Duodenum + DuodenumOut * DuodenumRadius);
            // Behind a ring each, since they start at every 32 m.
            ShotMarker("Jejunum", r, jejunum.Path.Evaluate(24f).Position, jejunum.Path.Evaluate(33f).Position);
            ShotMarker("Colon", r, ascending.Path.Evaluate(21f).Position, ascending.Path.Evaluate(33f).Position);
            Transform patch = r.Find("Crowds/Locals 3"), others = r.Find("Crowds/Squatters 2");
            ShotMarker("Locals", r, patch.position + patch.up * 7f + patch.right * 3f, patch.position);
            ShotMarker("Squatters", r, others.position + others.up * 7f + others.right * 3f, others.position);
            ShotMarker("Gardener", r, CryptCentre - CryptNeckDir * 13f + Vector3.up * 4f, CryptCentre);
            ShotMarker("Cecum", r, Cecum + new Vector3(6f, 5f, -6f), Cecum + AppendixDir * CecumRadius);

            EditorSceneManager.SaveScene(scene, ProjectSetup.IntestinesScene);
            Debug.Log($"[Lysogenic] Intestines: {jejunum.Path.Length:0} m of small, {ascending.Path.Length + descending.Path.Length:0} m of large.");
        }

        /// <summary>The rings that travel along a stretch of gut, and the push ahead of each.</summary>
        private static void AddPeristalsis(ProceduralTube tube)
        {
            // Not under the tube itself: that's static, and these move.
            var group = new GameObject($"{tube.name} rings").transform;
            group.SetParent(tube.transform.parent, false);
            var rings = new Transform[PeristalsisMath.Rings(tube.Path.Length) + 1];
            Material mat = GetMaterial("Tissue_GutFold", Color.white, 0.7f);
            for (int i = 0; i < rings.Length; i++)
            {
                GameObject ring = KitPiece("BK_PortLip", group, tube.Path.Evaluate(i * PeristalsisMath.Spacing).Position, Quaternion.identity, Vector3.one, mat, BloodKitDir);
                ring.name = $"Ring {i + 1}";
                ring.isStatic = false;
                foreach (Transform t in ring.GetComponentsInChildren<Transform>()) t.gameObject.isStatic = false;
                foreach (Collider c in ring.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
                foreach (Renderer view in ring.GetComponentsInChildren<Renderer>()) view.shadowCastingMode = ShadowCastingMode.Off;
                rings[i] = ring.transform;
            }
            tube.gameObject.AddComponent<Peristalsis>().Configure(rings);
        }
    }
}
