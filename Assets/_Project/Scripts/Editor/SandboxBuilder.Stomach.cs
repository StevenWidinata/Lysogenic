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
    /// Phase 26.1: the way round the stomach, in grey-box. You come in from the bloodstream at the side of its body,
    /// above the acid's high mark. Straight below is the antrum, the lowest part, which the acid fills; a canal runs from
    /// it to the pylorus, and the lesser curve climbs from there to the fundus, the dry top, with the way out. A shaft
    /// drops from the fundus back into the body, so it's a loop. Coats of mucus on the low walls give shelter, and
    /// crumbs float up on the acid.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 StomachBody = Vector3.zero;
        private const float StomachBodyRadius = 17f;
        private static readonly Vector3 Antrum = new(4f, -36f, 6f);
        private const float AntrumRadius = 13f;
        private static readonly Vector3 Pylorus = new(40f, -34f, 20f);
        private const float PylorusRadius = 10f;
        private static readonly Vector3 Fundus = new(16f, 38f, -6f);
        private const float FundusRadius = 14f;

        private const float StomachShaft = 5.5f, StomachCanal = 4.2f;
        /// <summary>The acid's surface: a puddle in the antrum, then up over the body's floor.</summary>
        private const float AcidLow = -45f, AcidHigh = -6f;

        private static readonly Vector3 StomachGateIn = new Vector3(-0.9f, 0.32f, -0.3f).normalized;
        private static readonly Vector3 StomachGateOut = new Vector3(-0.45f, 0.6f, 0.6f).normalized;
        private static readonly Vector3 CurveOut = new Vector3(0.55f, 0.78f, -0.3f).normalized;
        private static readonly Vector3 CurveIn = new Vector3(0.94f, -0.34f, 0f).normalized;

        private static void BuildStomachZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material wall = GetMaterial("Greybox_Stomach", Color.white, 0.75f);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            AddZoneLook(StomachLook);
            var root = new GameObject("Stomach");
            Transform r = root.transform;
            // First: the cells and the immune cells look for it, and would make a blank one of their own.
            Zone zone = root.AddComponent<Zone>();

            // ---- Chambers ----
            Vector3 down = (Antrum - StomachBody).normalized, up = (Fundus - StomachBody).normalized, along = (Pylorus - Antrum).normalized;
            JunctionChamber body = Junction("Body", r, StomachBody, StomachBodyRadius, wall,
                Port(StomachGateIn, StubRadius, JunctionChamber.PortFlow.None), Port(down, StomachShaft, JunctionChamber.PortFlow.None),
                Port(up, StomachShaft, JunctionChamber.PortFlow.None), PocketPort(StomachBodyPocketDir),
                Port(GrumbleNeckDir, GrumbleNeckRadius, JunctionChamber.PortFlow.None));
            JunctionChamber antrum = Junction("Antrum", r, Antrum, AntrumRadius, wall,
                Port(-down, StomachShaft, JunctionChamber.PortFlow.None), Port(along, StomachCanal, JunctionChamber.PortFlow.None),
                PocketPort(AntrumPocketDir));
            JunctionChamber pylorus = Junction("Pylorus", r, Pylorus, PylorusRadius, wall,
                Port(-along, StomachCanal, JunctionChamber.PortFlow.None), Port(CurveOut, StomachCanal, JunctionChamber.PortFlow.None));
            JunctionChamber fundus = Junction("Fundus", r, Fundus, FundusRadius, wall,
                Port(CurveIn, StomachCanal, JunctionChamber.PortFlow.None), Port(-up, StomachShaft, JunctionChamber.PortFlow.None),
                Port(StomachGateOut, StubRadius, JunctionChamber.PortFlow.None), PocketPort(FundusPocketDir));

            var lips = new GameObject("Lips");
            lips.transform.SetParent(r, false);
            foreach (JunctionChamber chamber in new[] { body, antrum, pylorus, fundus }) PortLips(chamber, lips.transform, GetMaterial("Tissue_VesselFold", Color.white, 0.7f));

            // ---- The ways between them. No current of their own: only the squeeze moves you here. ----
            Passage("Body to Antrum", r, StomachBody, StomachBodyRadius, Antrum, AntrumRadius, StomachShaft, wall);
            Passage("Pyloric Canal", r, Antrum, AntrumRadius, Pylorus, PylorusRadius, StomachCanal, wall);
            Passage("Fundus to Body", r, Fundus, FundusRadius, StomachBody, StomachBodyRadius, StomachShaft, wall);
            Vector3[] curve =
            {
                Mouth(Pylorus, PylorusRadius, CurveOut, StomachCanal),
                Pylorus + CurveOut * 20f,
                new(54f, 2f, 8f),
                Fundus + CurveIn * 26f,
                Mouth(Fundus, FundusRadius, CurveIn, StomachCanal),
            };
            ProceduralTube curveTube = Vessel("Lesser Curve", r, curve, new[] { StomachCanal, StomachCanal, StomachCanal, StomachCanal, StomachCanal }, wall, 0f, 0f, pulse: false);

            // ---- Ways in and out ----
            GateStub("Bloodstream", r, StomachBody, StomachBodyRadius, StomachGateIn, pal, gateMat, lockedMat, BloodstreamZone, "from-stomach", "the bloodstream", requires: null);
            ZoneGate exit = GateStub("Way Out", r, Fundus, FundusRadius, StomachGateOut, pal, gateMat, lockedMat, BloodstreamZone, "from-stomach", "the bloodstream", requires: null);
            var fromBlood = new GameObject("Entrance: from the Bloodstream").transform;
            fromBlood.SetParent(r, false);
            fromBlood.SetPositionAndRotation(StomachBody + StomachGateIn * (StomachBodyRadius - 4f), Quaternion.LookRotation(-StomachGateIn));
            fromBlood.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");

            // ---- The acid ----
            var acidGo = new GameObject("Acid");
            acidGo.transform.SetParent(r, false);
            var flat = GameObject.CreatePrimitive(PrimitiveType.Quad);
            flat.name = "Surface";
            Object.DestroyImmediate(flat.GetComponent<Collider>());
            flat.transform.SetParent(acidGo.transform, false);
            flat.transform.SetPositionAndRotation(new Vector3(20f, AcidLow, -5f), Quaternion.Euler(90f, 0f, 0f));
            flat.transform.localScale = new Vector3(120f, 125f, 1f);
            var flatView = flat.GetComponent<MeshRenderer>();
            flatView.sharedMaterial = GetMaterial("Stomach_Acid", new Color(0.62f, 0.8f, 0.16f, 0.72f), 0f, "Lysogenic/StomachAcid");
            flatView.shadowCastingMode = ShadowCastingMode.Off;
            acidGo.AddComponent<AcidTide>().Configure(AcidLow, AcidHigh, flat.transform);
            acidGo.AddComponent<Lysogenic.Dev.AcidHud>();

            // ---- Shelter: three coats in the antrum, two by the pylorus, one at the foot of the lesser curve ----
            Material mucus = GetMaterial("Stomach_Mucus", new Color(0.86f, 0.95f, 0.78f, 0.42f), 0.95f);
            MakeTransparent(mucus);
            var coats = new GameObject("Mucus Coats").transform;
            coats.SetParent(r, false);
            Coat("Antrum 1", coats, Antrum, AntrumRadius, new Vector3(-0.9f, -0.15f, 0.4f), mucus);
            Coat("Antrum 2", coats, Antrum, AntrumRadius, new Vector3(0.35f, -0.35f, -0.87f), mucus);
            Coat("Antrum 3", coats, Antrum, AntrumRadius, new Vector3(0.1f, -0.2f, 0.97f), mucus);
            Coat("Pylorus 1", coats, Pylorus, PylorusRadius, new Vector3(0.2f, -0.3f, 0.93f), mucus);
            Coat("Pylorus 2", coats, Pylorus, PylorusRadius, new Vector3(0.6f, -0.5f, -0.62f), mucus);
            TubePath.Sample foot = curveTube.Path.Evaluate(8f);
            CoatAt("Lesser Curve", coats, foot.Position + foot.Normal * (foot.Radius - 0.3f), -foot.Normal, mucus);

            BuildGrumbleRoom(r, wall, mucus, coats);

            // ---- Crumbs that ride the acid up ----
            Material crust = GetMaterial("Stomach_Crumb", ZoneLook.Hex(0xD9A35B), 0.25f);
            var crumbs = new GameObject("Crumbs").transform;
            crumbs.SetParent(r, false);
            Vector3 shaftTop = StomachBody + down * (17f / Mathf.Abs(down.y));
            // Off to the side of the floor: in the middle it would lie right under the way up.
            Crumb("Crumb 1", crumbs, new[] { Antrum + new Vector3(-4.5f, -10.2f, 0f), Antrum, shaftTop, StomachBody + down * 4f }, crust);
            // Up the lesser curve, down its middle, to a little above the high mark.
            var climb = new List<Vector3> { Pylorus + Vector3.down * 8.2f, Pylorus };
            for (float d = 0f; climb[climb.Count - 1].y < AcidHigh + 3f; d += 2f) climb.Add(curveTube.Path.Evaluate(d).Position);
            Crumb("Crumb 2", crumbs, climb.ToArray(), crust);
            Crumb("Crumb 3", crumbs, new[] { new Vector3(8f, -12.4f, -4f), new Vector3(6f, -2f, -3f) }, crust);

            // ---- Resting cells, both above the high mark ----
            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(r, false);
            RestingCellOnChamber("Body", resting, StomachBody, StomachBodyRadius, new Vector3(0.75f, 0.1f, 0.65f), restLook);
            RestingCellOnChamber("Fundus", resting, Fundus, FundusRadius, new Vector3(-0.2f, -0.35f, -0.9f), restLook);

            FillStomach(r, pal, wall);
            DressStomach(r, body, antrum, pylorus, fundus, r.Find("Grumbler's Room").GetComponent<JunctionChamber>(), curveTube);

            var routeGo = new GameObject("Route");
            routeGo.transform.SetParent(r, false);
            routeGo.AddComponent<StomachRoute>().Configure(new[] { body, antrum, pylorus, fundus }, curveTube, exit.transform);

            zone.Configure("Stomach", new Vector3(150f, 150f, 150f), fromBlood);
            zone.SetOrgan(true);

            // ---- The finale (26.4): meal time ----
            routeGo.AddComponent<Lysogenic.Game.StomachRun>().Configure(zone);
            routeGo.AddComponent<Lysogenic.Dev.StomachRunHud>();
            BuildMeal(r, crust);
            zone.ConfigureAlert(0.2f, 0.045f, 0.11f, 4f);

            ShotMarker("Body", r, StomachBody + new Vector3(-9f, 7f, -8f), StomachBody + new Vector3(3f, -10f, 3f));
            ShotMarker("Grumbler", r, GrumbleCentre - GrumbleNeckDir * 13f + Vector3.up * 5f, GrumbleCentre);
            ShotMarker("Antrum", r, Antrum + new Vector3(-7f, 5f, -6f), Antrum + new Vector3(5f, -5f, 6f));
            ShotMarker("Fundus", r, Fundus + new Vector3(6f, 2f, -7f), Fundus + StomachGateOut * FundusRadius);

            EditorSceneManager.SaveScene(scene, ProjectSetup.StomachScene);
            Debug.Log($"[Lysogenic] Stomach: lesser curve {curveTube.Path.Length:0} m, acid from {AcidLow} to {AcidHigh} m, {coats.childCount} coats of mucus.");
        }

        /// <summary>
        /// Phase 26.2: what lives in the stomach, each kind where it's found in a real one (acid makers in the body and the
        /// fundus, gastrin makers by the antrum). Most of it is low, where the acid reaches; the immune cells keep to the
        /// dry fundus, round the way out.
        /// </summary>
        private static void FillStomach(Transform r, Palette pal, Material wall)
        {
            (CellType mucous, CellType chief, CellType parietal, CellType gastrin) = StomachCellTypes();
            var cells = new GameObject("Host Cells").transform;
            cells.SetParent(r, false);
            void Cell(string name, CellType t, Vector3 centre, float radius, float x, float y, float z)
            {
                Vector3 dir = new Vector3(x, y, z).normalized;
                HostCellObject(name, cells, centre + dir * (radius - 0.6f), -dir, t, pal.Cells, 0f, 0f);
            }
            Cell("Mucous Cell 1", mucous, StomachBody, StomachBodyRadius, -0.85f, -0.49f, 0.18f);
            Cell("Mucous Cell 2", mucous, StomachBody, StomachBodyRadius, 0.22f, -0.51f, -0.83f);
            Cell("Parietal Cell 1", parietal, StomachBody, StomachBodyRadius, -0.6f, -0.49f, -0.63f);
            Cell("Chief Cell 1", chief, StomachBody, StomachBodyRadius, 0.89f, -0.43f, 0.14f);
            Cell("Mucous Cell 3", mucous, StomachBody, StomachBodyRadius, -0.12f, 0.36f, -0.92f);
            Cell("Parietal Cell 2", parietal, StomachBody, StomachBodyRadius, -0.47f, 0.76f, 0.44f);

            Cell("Mucous Cell 4", mucous, Antrum, AntrumRadius, -0.39f, -0.6f, -0.7f);
            Cell("G Cell 1", gastrin, Antrum, AntrumRadius, 0.47f, -0.66f, 0.58f);
            Cell("Mucous Cell 5", mucous, Antrum, AntrumRadius, 0.82f, -0.52f, -0.23f);
            Cell("G Cell 2", gastrin, Antrum, AntrumRadius, -0.32f, 0.55f, 0.77f);
            Cell("Mucous Cell 6", mucous, Antrum, AntrumRadius, -0.3f, 0.26f, -0.92f);

            Cell("G Cell 3", gastrin, Pylorus, PylorusRadius, 0.93f, -0.16f, 0.32f);
            Cell("Mucous Cell 7", mucous, Pylorus, PylorusRadius, -0.56f, 0.52f, 0.65f);
            Cell("Mucous Cell 8", mucous, Pylorus, PylorusRadius, -0.63f, -0.56f, 0.54f);

            Cell("Chief Cell 2", chief, Fundus, FundusRadius, 0.35f, -0.28f, 0.89f);
            Cell("Mucous Cell 9", mucous, Fundus, FundusRadius, -1f, 0.05f, 0f);
            Cell("Parietal Cell 3", parietal, Fundus, FundusRadius, -0.43f, 0.6f, -0.67f);
            Cell("Chief Cell 3", chief, Fundus, FundusRadius, 0.63f, 0.78f, 0f);

            GrumbleCells(Cell, mucous, chief, parietal);

            // The best chest (iron) is the one the acid floods.
            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(r, false);
            FoodPocket("Stomach Body", pockets, StomachBody, StomachBodyRadius, StomachBodyPocketDir, FoodChest.Nutrient.Sugar, wall, food);
            FoodPocket("Antrum", pockets, Antrum, AntrumRadius, AntrumPocketDir, FoodChest.Nutrient.Iron, wall, food);
            FoodPocket("Fundus", pockets, Fundus, FundusRadius, FundusPocketDir, FoodChest.Nutrient.Fat, wall, food);

            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = Fundus + new Vector3(3f, 3f, 4f),
                MacrophageWander = 6f,
                HighPatrol = Ring(Fundus + Vector3.up * 3f, 8f, 5),
                LowPatrol = Ring(Fundus, 8.5f, 5),
                ExtraPatrol = Ring(Fundus, 6f, 4, StomachGateOut),
                Entrance = Fundus + StomachGateOut * (FundusRadius - 4f),
                CloudCentre = Fundus,
                CloudSize = Vector3.one * 18f,
            });
            BuildGrumbler(r, pal.Immune);
        }

        /// <summary>The stomach's cell types (26.2). Acid under them loosens every one; what differs is the receptor.</summary>
        private static (CellType mucous, CellType chief, CellType parietal, CellType gastrin) StomachCellTypes()
        {
            EnsureFolder(DataDir, "Cells");
            CellType mucous = CellTypeAsset("StomachMucousCell", "Mucous cell", ReceptorShape.Wedge, 9f, 1f, 4f, 13f, 2f, 9f,
                "stomach-mucous-cell", "Mucous cell",
                "A cell of the stomach's surface, packed side by side with others like it.",
                "It makes the thick mucus that keeps the acid off the stomach's own wall. The layer of cells is replaced every few days.",
                "Its receptor fits your Wedge spike. Acid close below loosens it, so dock as the acid rises, and be inside before it's covered.");
            CellType chief = CellTypeAsset("ChiefCell", "Chief cell", ReceptorShape.Block, 11f, 1.1f, 5f, 12f, 2.1f, 9f,
                "chief-cell", "Chief cell",
                "A cell deep in the stomach's glands, full of small packets waiting to be let out.",
                "It makes pepsinogen. Acid turns that into pepsin, an enzyme that cuts proteins into pieces.",
                "Its receptor is a Block. Grow a Block spike to open it, and use the acid: the closer it is below, the looser the lock.");
            CellType parietal = CellTypeAsset("ParietalCell", "Parietal cell", ReceptorShape.Star, 15f, 1.3f, 6f, 12f, 2.2f, 9f,
                "parietal-cell", "Parietal cell",
                "A big, round cell crammed with mitochondria, because making acid takes a lot of energy.",
                "It pumps out the stomach's acid, which kills most germs and helps to break down food.",
                "Its receptor is a Star. Grow a Star spike to open it. Inside the cell that makes the acid, the acid can't touch you.");
            CellType gastrin = CellTypeAsset("GCell", "G cell", ReceptorShape.Block, 10f, 1f, 5f, 13f, 2f, 9f,
                "g-cell", "G cell",
                "A small cell, found mostly in the antrum, that tastes what's in the stomach.",
                "When food arrives it lets out gastrin, a hormone that tells the stomach to make more acid.",
                "Its receptor is a Block. Most of them sit low, where the acid comes first: be quick, or wait inside until it drains.");
            foreach (CellType t in new[] { mucous, chief, parietal, gastrin }) t.loosenedByAcid = true;
            return (mucous, chief, parietal, gastrin);
        }

        /// <summary>A straight way between two chambers.</summary>
        private static ProceduralTube Passage(string name, Transform parent, Vector3 from, float fromRadius, Vector3 to, float toRadius, float radius, Material wall)
        {
            Vector3 dir = (to - from).normalized;
            return Vessel(name, parent, new[] { Mouth(from, fromRadius, dir, radius), Mouth(to, toRadius, -dir, radius) }, new[] { radius, radius }, wall, 0f, 0f, pulse: false);
        }

        private const float CoatRadius = 3f;

        private static void Coat(string name, Transform parent, Vector3 centre, float radius, Vector3 dir, Material mat)
        {
            dir = dir.normalized;
            CoatAt(name, parent, centre + dir * (radius - 0.3f), -dir, mat);
        }

        /// <summary>A low, see-through dome of mucus on a wall. Nothing to bump into: you crawl in under it.</summary>
        private static void CoatAt(string name, Transform parent, Vector3 at, Vector3 inward, Material mat)
        {
            var go = new GameObject($"Mucus Coat: {name}");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(at, Quaternion.FromToRotation(Vector3.up, inward));
            go.AddComponent<MucusCoat>().Configure(CoatRadius);
            GameObject dome = Primitive(PrimitiveType.Sphere, "Dome", go.transform, Vector3.zero, new Vector3(2f, 1.7f, 2f) * CoatRadius, mat);
            Object.DestroyImmediate(dome.GetComponent<Collider>());
            dome.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>The meal that lands in the finale: lumps that sink from the fundus to the antrum. Off until then.</summary>
        private static void BuildMeal(Transform parent, Material crust)
        {
            var go = new GameObject("The Meal");
            go.transform.SetParent(parent, false);
            Material[] foods =
            {
                crust, GetMaterial("Stomach_Tomato", ZoneLook.Hex(0xE4573D), 0.6f), GetMaterial("Stomach_Lettuce", ZoneLook.Hex(0x8CC152), 0.4f),
            };
            Vector3[] shapes = { new(3.6f, 2.6f, 3.2f), new(3.4f, 3.2f, 3.4f), new(4f, 1.5f, 3.4f) };
            var lumps = new Transform[9];
            for (int i = 0; i < lumps.Length; i++)
            {
                GameObject lump = Primitive(PrimitiveType.Sphere, $"Lump {i + 1}", go.transform, Fundus, shapes[i % 3], foods[i % 3]);
                Object.DestroyImmediate(lump.GetComponent<Collider>());
                lump.SetActive(false);
                lumps[i] = lump.transform;
            }
            go.AddComponent<Lysogenic.Game.SinkingMeal>().Configure(lumps, new[] { Fundus + Vector3.up * 6f, Fundus, StomachBody, Antrum });
        }

        private static void Crumb(string name, Transform parent, Vector3[] climb, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<FloatingCrumb>().Configure(climb);
            go.AddComponent<Rideable>().SetLatch(new Vector3(0f, 1.15f, 0f));
            Primitive(PrimitiveType.Sphere, "Crust", go.transform, Vector3.zero, new Vector3(2.6f, 1.3f, 2.3f), mat);
        }
    }
}
