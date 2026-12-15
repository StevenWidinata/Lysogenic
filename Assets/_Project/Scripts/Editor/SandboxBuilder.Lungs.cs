using Lysogenic.Body;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 12.1: the lungs as one connected airway, grey-boxed. You're breathed in at the top of the trachea, the
    /// quiet tutorial stretch with the first cells to scan and open. It runs down to the carina, which splits into the
    /// left and right bronchi, each ending in a chamber of air sacs with cells to take and immune cells to dodge. The
    /// way out to the bloodstream is in the right air sacs, shut until the lungs are taken. Air flows in on the inhale
    /// and out on the exhale. Phase 12.2 lines the bronchi with cilia stripes and creeping mucus. Phase 12.3 makes the
    /// air sacs breathe: a membrane across the right air sacs whose ways through change with each breath, and swelling
    /// alveoli in the left that crowd its cells on every inhale. The cough (12.4) comes next.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private static readonly Vector3 TracheaTop = new(0f, 62f, 0f);
        private static readonly Vector3 Carina = Vector3.zero;
        private const float CarinaRadius = 10f;
        private static readonly Vector3 RightSacs = new(52f, -30f, 14f);
        private const float RightSacsRadius = 15f;
        private static readonly Vector3 LeftSacs = new(-46f, -26f, -10f);
        private const float LeftSacsRadius = 13f;

        private const float TracheaRadius = 4.2f;
        private const float BronchusRadius = 3.4f;

        private static readonly Vector3 CarinaUp = Vector3.up;
        private static readonly Vector3 CarinaRight = new Vector3(1f, -0.5f, 0.15f).normalized;
        private static readonly Vector3 CarinaLeft = new Vector3(-1f, -0.4f, -0.1f).normalized;
        private static readonly Vector3 RightBend = new(30f, -16f, 8f);
        private static readonly Vector3 LeftBend = new(-26f, -13f, -4f);
        private static readonly Vector3 ExitDir = new Vector3(0.2f, -1f, 0.25f).normalized;

        private static void BuildLungsZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Material lockedMat = GetMaterial("Greybox_GateLocked", new Color(0.93f, 0.38f, 0.34f, 0.45f), 0.8f);
            MakeTransparent(lockedMat);
            // Zone tissue (Phase 19.2): the lungs' palette comes from the Zone Look below.
            Material airwayMat = GetMaterial("Greybox_Airway", Color.white, 0.55f);
            Material sacMat = GetMaterial("Greybox_AirSacs", Color.white, 0.6f);
            AddZoneLook(LungsLook);

            var root = new GameObject("Lungs");
            Transform r = root.transform;
            Vector3 rightIn = (RightBend - RightSacs).normalized;
            Vector3 leftIn = (LeftBend - LeftSacs).normalized;

            // ---- Chambers ----
            BreathesWithLungs(Junction("Carina", r, Carina, CarinaRadius, airwayMat,
                Port(CarinaUp, TracheaRadius, JunctionChamber.PortFlow.In),
                Port(CarinaRight, BronchusRadius, JunctionChamber.PortFlow.Out),
                Port(CarinaLeft, BronchusRadius, JunctionChamber.PortFlow.Out),
                PocketPort(CarinaPocketDir)).gameObject);
            BreathesWithLungs(Junction("Right Air Sacs", r, RightSacs, RightSacsRadius, sacMat,
                Port(rightIn, BronchusRadius, JunctionChamber.PortFlow.In),
                Port(ExitDir, StubRadius, JunctionChamber.PortFlow.None),
                PocketPort(RightSacsNearPocketDir),
                PocketPort(RightSacsFarPocketDir),
                Port(ArenaNeckDir, ArenaNeckRadius, JunctionChamber.PortFlow.None)).gameObject);
            BreathesWithLungs(Junction("Left Air Sacs", r, LeftSacs, LeftSacsRadius, sacMat,
                Port(leftIn, BronchusRadius, JunctionChamber.PortFlow.In),
                PocketPort(LeftSacsPocketDir)).gameObject);

            // ---- Airways ----
            // The trachea: a long, gentle drop with a slight wander, the tutorial's corridor.
            Vector3[] trachea =
            {
                TracheaTop,
                new(2f, 46f, 1f),
                new(-1.5f, 30f, -1f),
                Carina + CarinaUp * 20f,
                Mouth(Carina, CarinaRadius, CarinaUp, TracheaRadius),
            };
            ProceduralTube tracheaTube = Airway("Trachea", r, trachea, new[] { TracheaRadius, TracheaRadius, TracheaRadius, TracheaRadius, TracheaRadius }, airwayMat);
            Vector3[] right =
            {
                Mouth(Carina, CarinaRadius, CarinaRight, BronchusRadius),
                Carina + CarinaRight * 18f,
                RightBend,
                Mouth(RightSacs, RightSacsRadius, rightIn, BronchusRadius),
            };
            ProceduralTube rightTube = Airway("Right Bronchus", r, right, new[] { BronchusRadius, BronchusRadius, BronchusRadius, BronchusRadius }, airwayMat);
            Vector3[] left =
            {
                Mouth(Carina, CarinaRadius, CarinaLeft, BronchusRadius),
                Carina + CarinaLeft * 16f,
                LeftBend,
                Mouth(LeftSacs, LeftSacsRadius, leftIn, BronchusRadius),
            };
            ProceduralTube leftTube = Airway("Left Bronchus", r, left, new[] { BronchusRadius, BronchusRadius, BronchusRadius, BronchusRadius }, airwayMat);

            // The dust keeper's air sac (17.1), through a neck off the far side of the right air sacs.
            JunctionChamber arena = BuildArena(r, sacMat);

            // The throat end is shut for now (the cough will want it in 12.4).
            var cap = Primitive(PrimitiveType.Cylinder, "Throat (closed)", tracheaTube.transform, TracheaTop + Vector3.up * 0.3f,
                new Vector3(TracheaRadius * 2.3f, 0.4f, TracheaRadius * 2.3f), pal.Dark);
            Object.DestroyImmediate(cap.GetComponent<Collider>());
            cap.AddComponent<MeshCollider>().convex = true;
            cap.isStatic = true;

            // ---- The way out: shut until the lungs are taken ----
            ZoneGate exit = GateStub("Bloodstream", r, RightSacs, RightSacsRadius, ExitDir, pal, gateMat, lockedMat,
                BloodstreamZone, "from-lungs", "the bloodstream", requires: "Lungs");

            // ---- Cells ----
            (CellType lining, CellType ciliated, CellType goblet, CellType basal, CellType club) = LungCellTypes();
            Mesh wedge = GetPolygonMesh(3), block = GetPolygonMesh(4), star = GetPolygonMesh(5);
            var cells = new GameObject("Host Cells").transform;
            cells.SetParent(r, false);
            Mesh ShapeOf(CellType t) => t.receptor == ReceptorShape.Block ? block : t.receptor == ReceptorShape.Star ? star : wedge;
            // Every lung cell's receptor ring opens on the breath in (18.1).
            Material ringMat = GetMaterial("Greybox_BreathRing", Color.white, 0f, "Universal Render Pipeline/Unlit");
            MakeTransparent(ringMat);
            // The jackpots' gold (18.2).
            Material gold = GetMaterial("Greybox_Jackpot", new Color(0.95f, 0.74f, 0.25f), 0.8f);
            gold.EnableKeyword("_EMISSION");
            gold.SetColor("_EmissionColor", new Color(0.95f, 0.7f, 0.2f) * 0.35f);
            gold.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            void OnTube(string name, CellType t, ProceduralTube tube, float along, float angle)
            {
                TubePath.Sample s = tube.Path.Evaluate(along);
                float a = angle * Mathf.Deg2Rad;
                Vector3 dir = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
                HostCellObject(name, cells, s.Position + dir * (s.Radius - 0.6f), -dir, t, ShapeOf(t), pal.Cells, 0f, 0f, ringMat);
            }
            void OnChamber(string name, CellType t, Vector3 centre, float radius, Vector3 dir)
            {
                dir = dir.normalized;
                HostCellObject(name, cells, centre + dir * (radius - 0.6f), -dir, t, ShapeOf(t), pal.Cells, 0f, 0f, ringMat);
            }

            // The tutorial pair, low in the trachea: one that fits your spike, and one that doesn't.
            float tl = tracheaTube.Path.Length;
            OnTube("Lining Cell 1", lining, tracheaTube, tl * 0.55f, 90f);
            OnTube("Goblet Cell 1", goblet, tracheaTube, tl * 0.62f, 250f);
            OnTube("Lining Cell 2", lining, tracheaTube, tl * 0.78f, 180f);
            OnTube("Ciliated Cell 1", ciliated, tracheaTube, tl * 0.86f, 20f);
            // The jackpots (18.2): golden, three rings, a bonus that doesn't count towards the lungs. An easy one in the
            // opening airway just past the tutorial pair (so you've learned to dock first), one in the left bronchus
            // clear of its cilia and mucus, and one hidden on the far underside of the left air sacs, away from the way in.
            HostCellObject("Jackpot Cell 1", cells, TubeWall(tracheaTube, tl * 0.7f, 320f), -TubeDir(tracheaTube, tl * 0.7f, 320f), lining, ShapeOf(lining), pal.Cells, 0f, 0f, ringMat, gold);
            HostCellObject("Jackpot Cell 2", cells, TubeWall(leftTube, leftTube.Path.Length * 0.3f, 330f), -TubeDir(leftTube, leftTube.Path.Length * 0.3f, 330f), ciliated, ShapeOf(ciliated), pal.Cells, 0f, 0f, ringMat, gold);
            Vector3 hidden = new Vector3(-0.44f, -0.58f, -0.69f).normalized;
            HostCellObject("Jackpot Cell 3", cells, LeftSacs + hidden * (LeftSacsRadius - 0.6f), -hidden, basal, ShapeOf(basal), pal.Cells, 0f, 0f, ringMat, gold);
            // The bacterium's jackpots (18.3): a golden patch on the wall about 3 m from each jackpot cell.
            var patches = new GameObject("Golden Patches").transform;
            patches.SetParent(r, false);
            Vector3 OnAirwayWall(ProceduralTube tube, float along, float angle, out Vector3 outward)
            {
                TubePath.Sample s = tube.Path.Evaluate(along);
                Vector3 dir = TubeDir(tube, along, angle);
                outward = -dir;
                return s.Position + dir * (s.Radius - 0.05f);
            }
            Vector3 p1 = OnAirwayWall(tracheaTube, tl * 0.7f + 3f, 320f, out Vector3 n1);
            GoldenPatchObject("Golden Patch 1", patches, p1, n1, gold, ringMat);
            Vector3 p2 = OnAirwayWall(leftTube, leftTube.Path.Length * 0.3f + 3f, 330f, out Vector3 n2);
            GoldenPatchObject("Golden Patch 2", patches, p2, n2, gold, ringMat);
            Vector3 besideHidden = Quaternion.AngleAxis(13f, Vector3.Cross(hidden, Vector3.up).normalized) * hidden;
            GoldenPatchObject("Golden Patch 3", patches, LeftSacs + besideHidden * (LeftSacsRadius - 0.05f), -besideHidden, gold, ringMat);
            // The bronchi.
            OnTube("Lining Cell 3", lining, rightTube, rightTube.Path.Length * 0.4f, 120f);
            OnTube("Ciliated Cell 2", ciliated, rightTube, rightTube.Path.Length * 0.7f, 300f);
            OnTube("Lining Cell 4", lining, leftTube, leftTube.Path.Length * 0.45f, 60f);
            OnTube("Ciliated Cell 3", ciliated, leftTube, leftTube.Path.Length * 0.75f, 210f);
            // The right air sacs: the busiest room, and the way out.
            OnChamber("Lining Cell 5", lining, RightSacs, RightSacsRadius, new Vector3(0.3f, 0.9f, 0.2f));
            OnChamber("Lining Cell 6", lining, RightSacs, RightSacsRadius, new Vector3(0.9f, 0.1f, -0.3f));
            OnChamber("Goblet Cell 2", goblet, RightSacs, RightSacsRadius, new Vector3(0.5f, -0.6f, -0.6f));
            OnChamber("Basal Cell 1", basal, RightSacs, RightSacsRadius, new Vector3(0.6f, -0.5f, 0.6f));
            OnChamber("Club Cell 1", club, RightSacs, RightSacsRadius, new Vector3(-0.2f, 0.4f, 0.9f));
            // The left air sacs: quieter, with the other club and basal cells.
            OnChamber("Lining Cell 7", lining, LeftSacs, LeftSacsRadius, new Vector3(-0.8f, 0.5f, 0.2f));
            OnChamber("Basal Cell 2", basal, LeftSacs, LeftSacsRadius, new Vector3(-0.3f, -0.9f, 0.3f));
            OnChamber("Club Cell 2", club, LeftSacs, LeftSacsRadius, new Vector3(0.1f, 0.3f, -0.95f));
            OnChamber("Ciliated Cell 4", ciliated, LeftSacs, LeftSacsRadius, new Vector3(-0.6f, 0f, 0.8f));
            // The dust keeper's air sac: six more, one of each kind and a second lining cell.
            CellType[] arenaTypes = { lining, lining, club, ciliated, goblet, basal };
            for (int i = 0; i < ArenaCellDirs.Length; i++)
                OnChamber($"Arena Cell {i + 1}", arenaTypes[i], ArenaCentre, ArenaRadius, ArenaCellDirs[i]);

            // ---- Resting cells (14.1): checkpoints at the opening airway, where the bronchi split, and just before
            // the right air sacs. Angles keep them off the cells, cilia and mucus on those walls. ----
            RestingLook restLook = LoadRestingLook(pal);
            var resting = new GameObject("Resting Cells").transform;
            resting.SetParent(r, false);
            void RestOnTube(string name, ProceduralTube tube, float along, float angle)
            {
                TubePath.Sample s = tube.Path.Evaluate(along);
                float a = angle * Mathf.Deg2Rad;
                Vector3 dir = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
                RestingCellObject(name, resting, s.Position + dir * (s.Radius - 0.75f), -dir, restLook);
            }
            RestOnTube("Opening Airway", tracheaTube, 10f, 0f);
            RestingCellOnChamber("Bronchi", resting, Carina, CarinaRadius, new Vector3(0f, -0.35f, 1f), restLook);
            RestOnTube("Before the Right Air Sacs", rightTube, rightTube.Path.Length * 0.88f, 140f);

            // ---- Food chests (15.3), each in its own side pocket: sugar off the carina (the first one you'll find),
            // iron on the near side of the right air sacs, sugar on the far side by the macrophage, fat in the left. ----
            FoodLook food = LoadFoodLook();
            var pockets = new GameObject("Side Pockets").transform;
            pockets.SetParent(r, false);
            FoodPocket("Carina", pockets, Carina, CarinaRadius, CarinaPocketDir, FoodChest.Nutrient.Sugar, airwayMat, food);
            FoodPocket("Right Air Sacs, Near", pockets, RightSacs, RightSacsRadius, RightSacsNearPocketDir, FoodChest.Nutrient.Iron, sacMat, food);
            FoodPocket("Right Air Sacs, Far", pockets, RightSacs, RightSacsRadius, RightSacsFarPocketDir, FoodChest.Nutrient.Sugar, sacMat, food);
            FoodPocket("Left Air Sacs", pockets, LeftSacs, LeftSacsRadius, LeftSacsPocketDir, FoodChest.Nutrient.Fat, sacMat, food);

            // ---- Bronchi: cilia and mucus (12.2) ----
            BuildBronchusHazards(r, rightTube, leftTube);

            // ---- Notebook (13.3): the airways and air sacs can be scanned. Cells inside keep their own entries. ----
            ScanAs(r, "Trachea", NotebookCatalog.Trachea);
            ScanAs(r, "Carina", NotebookCatalog.Trachea);
            ScanAs(r, "Right Bronchus", NotebookCatalog.Bronchi);
            ScanAs(r, "Left Bronchus", NotebookCatalog.Bronchi);
            ScanAs(r, "Right Air Sacs", NotebookCatalog.AirSacs);
            ScanAs(r, "Left Air Sacs", NotebookCatalog.AirSacs);
            ScanAs(r, "Dust Keeper's Sac", NotebookCatalog.AirSacs);

            // ---- Air sacs that breathe (12.3) ----
            Vector3 membraneAxis = RightMembraneAxis();
            BuildRightMembrane(r.Find("Right Air Sacs"), membraneAxis, pal, sacMat);
            BuildLeftAlveoli(r.Find("Left Air Sacs"), sacMat,
                new Vector3(-0.8f, 0.5f, 0.2f), new Vector3(-0.3f, -0.9f, 0.3f), new Vector3(0.1f, 0.3f, -0.95f), new Vector3(-0.6f, 0f, 0.8f));

            // ---- Zone and immune cells ----
            var start = new GameObject("Entrance: start (breathed in)").transform;
            start.SetParent(r, false);
            start.SetPositionAndRotation(TracheaTop + Vector3.down * 3f, Quaternion.LookRotation(Vector3.down, Vector3.forward));
            start.gameObject.AddComponent<ZoneEntrance>().Configure("start");
            var fromBlood = new GameObject("Entrance: from the Bloodstream").transform;
            fromBlood.SetParent(r, false);
            fromBlood.SetPositionAndRotation(RightSacs + ExitDir * (RightSacsRadius - 4f), Quaternion.LookRotation(-ExitDir));
            fromBlood.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");

            // The root stays at the origin (cells and patrol routes are placed in world space); the box is centred on
            // it and big enough to hold everything from the throat (y 62) down to the right air sacs (y -45), and out
            // to the far wall of the dust keeper's air sac (x 109).
            Zone zone = root.AddComponent<Zone>();
            zone.Configure("Lungs", new Vector3(240f, 150f, 80f), start);
            zone.SetOrgan(true);
            // A big organ played over 20 to 40 minutes: being seen raises the alert a little slower than in the test
            // room, and it settles a little faster once you're out of sight.
            zone.ConfigureAlert(0.2f, 0.045f, 0.11f, 4f);

            // ---- The cough (12.4): once 60% of the cells are taken, a fit of three blasts towards the throat ----
            var coughGo = new GameObject("Cough");
            coughGo.transform.SetParent(r, false);
            var blast = coughGo.AddComponent<CoughBlast>();
            blast.Configure(new[] { tracheaTube, rightTube, leftTube },
                new[] { r.Find("Carina").GetComponent<JunctionChamber>(), r.Find("Right Air Sacs").GetComponent<JunctionChamber>(), r.Find("Left Air Sacs").GetComponent<JunctionChamber>() },
                new[] { Vector3.up, (RightBend - RightSacs).normalized, (LeftBend - LeftSacs).normalized });
            coughGo.AddComponent<Lysogenic.Game.LungsCough>().Configure(zone, "Lungs", 0.6f, blast);

            // No immune cells in the trachea (the tutorial is safe) or the bronchi (mucus and cilia are enough there).
            // In the right air sacs a neutrophil patrols the near side of the membrane; the macrophage has moved into the
            // dust keeper's air sac (17.1) and become the boss (17.2). Reinforcements arrive by the way out. One
            // neutrophil keeps the left.
            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = arena.transform.position,
                MacrophageWander = 8f,
                BossArena = ArenaRadius,
                HighPatrol = Ring(RightSacs - membraneAxis * 6f, 7f, 5, membraneAxis),
                LowPatrol = Ring(LeftSacs, 5.5f, 4),
                ExtraPatrol = Ring(RightSacs + membraneAxis * 6f, 6f, 4, membraneAxis),
                Entrance = RightSacs + ExitDir * (RightSacsRadius - 3f),
                CloudCentre = RightSacs,
                CloudSize = Vector3.one * 20f,
            });
            WireDustKeeper(r, arena);
            DressLungs(r, tracheaTube, rightTube, leftTube, membraneAxis);

            EditorSceneManager.SaveScene(scene, ProjectSetup.LungsScene);
            Debug.Log($"[Lysogenic] Lungs: trachea {tl:0} m, bronchi {rightTube.Path.Length:0} / {leftTube.Path.Length:0} m, " +
                      $"{HostCellCount(cells)} cells, exit: {exit.Label} (needs the lungs).");
        }

        /// <summary>
        /// Cilia stripes that sweep the walls back up, and blobs of mucus creeping up them. Angles keep them off the
        /// cells already on those walls (right: 120 and 300 degrees; left: 60 and 210).
        /// </summary>
        private static void BuildBronchusHazards(Transform parent, ProceduralTube right, ProceduralTube left)
        {
            Material cilia = GetMaterial("Greybox_Cilia", new Color(0.86f, 0.8f, 0.74f), 0.3f);
            cilia.SetTexture("_BaseMap", GetStripeTexture());
            Material mucus = GetMaterial("Greybox_Mucus", new Color(0.8f, 0.84f, 0.46f, 0.72f), 0.9f);
            MakeTransparent(mucus);

            var group = new GameObject("Bronchus Hazards").transform;
            group.SetParent(parent, false);
            float rl = right.Path.Length, ll = left.Path.Length;
            Cilia("Cilia: Right 1", group, right, 3f, rl - 3f, 30f, cilia);
            Cilia("Cilia: Right 2", group, right, 6f, rl - 6f, 210f, cilia);
            Cilia("Cilia: Left", group, left, 3f, ll - 3f, 150f, cilia);

            Mucus("Mucus: Right 1", group, right, rl * 0.55f, 250f, mucus);
            Mucus("Mucus: Right 2", group, right, rl * 0.8f, 80f, mucus);
            Mucus("Mucus: Right 3", group, right, rl * 0.95f, 340f, mucus);
            Mucus("Mucus: Left 1", group, left, ll * 0.6f, 270f, mucus);
            Mucus("Mucus: Left 2", group, left, ll * 0.9f, 20f, mucus);
        }

        private static void Cilia(string name, Transform parent, ProceduralTube airway, float from, float to, float angle, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<CiliaStrip>().Configure(airway, from, to, angle, 70f, 3.5f);
        }

        private static void Mucus(string name, Transform parent, ProceduralTube airway, float home, float angle, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            // It moves, so it gets a kinematic body: the physics engine then treats the trigger as moving, not static.
            go.AddComponent<Rigidbody>().isKinematic = true;
            var trigger = go.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 1.25f;
            // Flattened against the wall: local up faces into the airway.
            var blob = Primitive(PrimitiveType.Sphere, "Blob", go.transform, Vector3.zero, new Vector3(2.8f, 1.7f, 3.4f), mat);
            Object.DestroyImmediate(blob.GetComponent<Collider>());
            blob.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.AddComponent<MucusPatch>().Configure(airway, home, 2.5f, angle, 0.68f, 0.35f, blob.transform);
        }

        /// <summary>Soft bands across a strip, for the cilia's travelling waves.</summary>
        private static Texture2D GetStripeTexture()
        {
            string path = $"{GreyboxDir}/Greybox_Stripes.png";
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int w = 8, h = 64;
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            for (int y = 0; y < h; y++)
            {
                float v = 0.72f + 0.28f * Mathf.Max(0f, Mathf.Sin(y / (float)h * Mathf.PI * 2f));
                for (int x = 0; x < w; x++) tex.SetPixel(x, y, new Color(v, v, v, 1f));
            }
            tex.Apply();
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            UnityEditor.AssetDatabase.ImportAsset(path);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.SaveAndReimport();
            return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        /// <summary>Cells that count towards the zone (not jackpots).</summary>
        private static int HostCellCount(Transform cells)
        {
            int n = 0;
            foreach (HostCell c in cells.GetComponentsInChildren<HostCell>(true)) if (!c.IsJackpot) n++;
            return n;
        }

        /// <summary>A patrol loop of points round a centre, flat unless a facing is given.</summary>
        private static Vector3[] Ring(Vector3 centre, float radius, int points, Vector3? facing = null)
        {
            Quaternion turn = facing.HasValue ? Quaternion.FromToRotation(Vector3.up, facing.Value) : Quaternion.identity;
            var p = new Vector3[points];
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                p[i] = centre + turn * new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            }
            return p;
        }

        /// <summary>From the bronchus's opening to the way out: the membrane across the right air sacs faces along this.</summary>
        private static Vector3 RightMembraneAxis() => (ExitDir - (RightBend - RightSacs).normalized).normalized;

        /// <summary>
        /// A membrane across the right air sacs, between the bronchus and the way out, with three ways through. Two have
        /// doors that slide open as the lungs fill and shut as they empty; the third is plugged by an alveolus that
        /// swells into it on the inhale. So there's always a way through, but which one depends on the breath.
        /// Built as a grid of 5 m panels (with gaps for the holes), so it can be crawled on like the walls.
        /// </summary>
        private static void BuildRightMembrane(Transform chamber, Vector3 axis, Palette pal, Material sacMat)
        {
            const float cell = 5f, thick = 0.6f;
            var membrane = new GameObject("Membrane").transform;
            membrane.SetParent(chamber, false);
            membrane.SetPositionAndRotation(chamber.position, Quaternion.LookRotation(axis));
            (int x, int y)[] doorHoles = { (1, 3), (4, 3) };
            (int x, int y) swellHole = (2, 1);
            // The doors are tissue too (19.3), a deeper shade and outlined like the cells, so they read as moving parts.
            Material doorMat = GetMaterial("Tissue_BreathDoor", Color.white, 0.6f);
            for (int ix = 0; ix < 6; ix++)
            for (int iy = 0; iy < 6; iy++)
            {
                if (System.Array.IndexOf(doorHoles, (ix, iy)) >= 0 || (ix, iy) == swellHole) continue;
                var c = new Vector2(-12.5f + ix * cell, -12.5f + iy * cell);
                // Skip panels wholly outside the sphere (the corners).
                var nearest = new Vector2(Mathf.Max(0f, Mathf.Abs(c.x) - cell * 0.5f), Mathf.Max(0f, Mathf.Abs(c.y) - cell * 0.5f));
                if (nearest.magnitude >= RightSacsRadius) continue;
                Block($"Panel {ix},{iy}", membrane, new Vector3(c.x, c.y, 0f), new Vector3(cell, cell, thick), pal.Wall);
            }
            foreach ((int x, int y) h in doorHoles)
            {
                var c = new Vector2(-12.5f + h.x * cell, -12.5f + h.y * cell);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector3 shut = new(c.x + side * cell * 0.25f, c.y, 0f);
                    Vector3 open = new(c.x + side * cell * 0.75f, c.y, 0f);
                    var doorSize = new Vector3(cell * 0.5f, cell, thick * 0.8f);
                    GameObject door = Mover($"Breath Door {h.x},{h.y} {(side < 0 ? "A" : "B")}", membrane, shut, doorSize, doorMat);
                    // A soft pillow modelled at its real size (20.1); the collider keeps the old box.
                    UseKitMesh(door, "WK_BreathDoor");
                    door.transform.localScale = Vector3.one;
                    door.GetComponent<BoxCollider>().size = doorSize;
                    var slide = door.AddComponent<RhythmSlide>();
                    slide.SetRhythm(RhythmChannel.BreathFullness);
                    slide.Configure(shut, open);
                }
            }
            // A soft rim round each hole (20.1), so the openings read as tissue rather than square cut-outs; the
            // doors slide into it as if into a pocket.
            Material rimMat = GetMaterial("Tissue_Sphincter", Color.white, 0.7f);
            foreach ((int x, int y) h in new[] { doorHoles[0], doorHoles[1], swellHole })
            {
                Vector3 at = membrane.TransformPoint(new Vector3(-12.5f + h.x * cell, -12.5f + h.y * cell, 0f));
                KitPiece("WK_HoleRim", membrane, at, membrane.rotation, Vector3.one, rimMat, WorldKitDir).name = $"Hole Rim {h.x},{h.y}";
            }
            {
                var c = new Vector2(-12.5f + swellHole.x * cell, -12.5f + swellHole.y * cell);
                // On the far side, just behind the hole: at full size it bulges right through it.
                GameObject plug = Mover("Swelling Alveolus", membrane, new Vector3(c.x, c.y, 3f), Vector3.one * 3f, sacMat, PrimitiveType.Sphere);
                var swell = plug.AddComponent<RhythmSwell>();
                swell.SetRhythm(RhythmChannel.BreathFullness);
                swell.Configure(Vector3.one * 3f, Vector3.one * 7.6f);
            }
        }

        /// <summary>
        /// Alveoli beside each cell in the left air sacs, swelling over it on the inhale: open those cells between breaths.
        /// Each one sits a little round the wall from its cell and breathes slightly after the one before.
        /// </summary>
        /// <summary>
        /// The bacterium's golden patch (18.3): a gold disc flat on the wall at <paramref name="point"/>, facing
        /// <paramref name="outward"/> into the open, with three breathing rings that light one by one as it plants.
        /// </summary>
        private static void GoldenPatchObject(string name, Transform parent, Vector3 point, Vector3 outward, Material gold, Material ringMat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Vector3 n = outward.normalized;
            go.transform.SetPositionAndRotation(point, Quaternion.LookRotation(n, Mathf.Abs(n.y) > 0.95f ? Vector3.forward : Vector3.up));
            // Lifted a little off the wall, so the flat disc doesn't sink into a curved airway.
            GameObject disc = Primitive(PrimitiveType.Cylinder, "Disc", go.transform, new Vector3(0f, 0f, 0.15f), new Vector3(1.8f, 0.03f, 1.8f), gold);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.GetComponent<Renderer>().shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            for (int i = 0; i < JackpotMath.Rings; i++)
            {
                var ringGo = new GameObject($"Breath Ring {i + 1}");
                ringGo.transform.SetParent(go.transform, false);
                // Floating out from the wall like a cell's rings at its receptor, clear of the airway's curve.
                ringGo.transform.localPosition = new Vector3(0f, 0f, 0.55f);
                ringGo.AddComponent<MeshFilter>();
                var mr = ringGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = ringMat;
                mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                mr.receiveShadows = false;
                ringGo.AddComponent<BreathRing>().Configure(i, 0.85f + 0.32f * i);
            }
            go.AddComponent<GoldenPatch>().Configure(disc.GetComponent<Renderer>(), 2f);
        }

        /// <summary>A point on an airway's wall for a cell, <paramref name="along"/> m down it at <paramref name="angle"/> degrees round.</summary>
        private static Vector3 TubeWall(ProceduralTube tube, float along, float angle)
        {
            TubePath.Sample s = tube.Path.Evaluate(along);
            return s.Position + TubeDir(tube, along, angle) * (s.Radius - 0.6f);
        }

        /// <summary>The way out to the wall from an airway's middle at that point.</summary>
        private static Vector3 TubeDir(ProceduralTube tube, float along, float angle)
        {
            TubePath.Sample s = tube.Path.Evaluate(along);
            float a = angle * Mathf.Deg2Rad;
            return s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
        }

        private static void BuildLeftAlveoli(Transform chamber, Material sacMat, params Vector3[] cellDirs)
        {
            for (int i = 0; i < cellDirs.Length; i++)
            {
                Vector3 c = cellDirs[i].normalized;
                Vector3 aside = Vector3.Cross(c, Mathf.Abs(c.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                Vector3 dir = (c + aside * 0.42f).normalized;
                GameObject alv = Mover($"Alveolus {i + 1}", chamber, Quaternion.Inverse(chamber.rotation) * dir * (LeftSacsRadius - 1f),
                    Vector3.one * 4f, sacMat, PrimitiveType.Sphere);
                var swell = alv.AddComponent<RhythmSwell>();
                swell.SetRhythm(RhythmChannel.BreathFullness, i * 0.05f);
                swell.Configure(Vector3.one * 4f, Vector3.one * 8.5f);
            }
        }

        private static void ScanAs(Transform parent, string child, string entryId)
        {
            Transform t = parent.Find(child);
            if (t == null) throw new System.InvalidOperationException($"No {child} under {parent.name} to make scannable");
            t.gameObject.AddComponent<NotebookScanTarget>().Configure(entryId);
        }

        /// <summary>An airway: an open vessel whose air flows in on the inhale and back out on the exhale.</summary>
        private static ProceduralTube Airway(string name, Transform parent, Vector3[] points, float[] radii, Material mat)
        {
            ProceduralTube tube = Vessel(name, parent, points, radii, mat, 2.2f, 5f, pulse: false);
            BreathesWithLungs(tube.gameObject);
            return tube;
        }

        /// <summary>
        /// Air in on the inhale, out on the exhale, but more in than out: BreathFlow runs -1..1, so this pulls at up to
        /// 1.2x and pushes back at up to 0.6x.
        /// </summary>
        private static void BreathesWithLungs(GameObject go)
        {
            var breath = go.AddComponent<RhythmCurrent>();
            breath.SetRhythm(RhythmChannel.BreathFlow);
            breath.Configure(0.3f, 0.9f);
        }
    }
}
