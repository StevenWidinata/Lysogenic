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
    /// and out on the exhale. Phase 12.2 lines the bronchi with cilia stripes and creeping mucus. Breathing air sacs
    /// (12.3) and the cough (12.4) come next.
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
            Material airwayMat = GetMaterial("Greybox_Airway", new Color(0.74f, 0.66f, 0.68f), 0.4f);
            airwayMat.SetTexture("_BaseMap", GetGridTexture());
            airwayMat.SetTextureScale("_BaseMap", new Vector2(10f, 8f));
            Material sacMat = GetMaterial("Greybox_AirSacs", new Color(0.8f, 0.68f, 0.7f), 0.45f);
            sacMat.SetTexture("_BaseMap", GetGridTexture());

            var root = new GameObject("Lungs");
            Transform r = root.transform;
            Vector3 rightIn = (RightBend - RightSacs).normalized;
            Vector3 leftIn = (LeftBend - LeftSacs).normalized;

            // ---- Chambers ----
            BreathesWithLungs(Junction("Carina", r, Carina, CarinaRadius, airwayMat,
                Port(CarinaUp, TracheaRadius, JunctionChamber.PortFlow.In),
                Port(CarinaRight, BronchusRadius, JunctionChamber.PortFlow.Out),
                Port(CarinaLeft, BronchusRadius, JunctionChamber.PortFlow.Out)).gameObject);
            BreathesWithLungs(Junction("Right Air Sacs", r, RightSacs, RightSacsRadius, sacMat,
                Port(rightIn, BronchusRadius, JunctionChamber.PortFlow.In),
                Port(ExitDir, StubRadius, JunctionChamber.PortFlow.None)).gameObject);
            BreathesWithLungs(Junction("Left Air Sacs", r, LeftSacs, LeftSacsRadius, sacMat,
                Port(leftIn, BronchusRadius, JunctionChamber.PortFlow.In)).gameObject);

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
            void OnTube(string name, CellType t, ProceduralTube tube, float along, float angle)
            {
                TubePath.Sample s = tube.Path.Evaluate(along);
                float a = angle * Mathf.Deg2Rad;
                Vector3 dir = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
                HostCellObject(name, cells, s.Position + dir * (s.Radius - 0.6f), -dir, t, ShapeOf(t), pal.Cells, 0f, 0f);
            }
            void OnChamber(string name, CellType t, Vector3 centre, float radius, Vector3 dir)
            {
                dir = dir.normalized;
                HostCellObject(name, cells, centre + dir * (radius - 0.6f), -dir, t, ShapeOf(t), pal.Cells, 0f, 0f);
            }

            // The tutorial pair, low in the trachea: one that fits your spike, and one that doesn't.
            float tl = tracheaTube.Path.Length;
            OnTube("Lining Cell 1", lining, tracheaTube, tl * 0.55f, 90f);
            OnTube("Goblet Cell 1", goblet, tracheaTube, tl * 0.62f, 250f);
            OnTube("Lining Cell 2", lining, tracheaTube, tl * 0.78f, 180f);
            OnTube("Ciliated Cell 1", ciliated, tracheaTube, tl * 0.86f, 20f);
            // The bronchi.
            OnTube("Lining Cell 3", lining, rightTube, rightTube.Path.Length * 0.4f, 120f);
            OnTube("Ciliated Cell 2", ciliated, rightTube, rightTube.Path.Length * 0.7f, 300f);
            OnTube("Lining Cell 4", lining, leftTube, leftTube.Path.Length * 0.45f, 60f);
            OnTube("Ciliated Cell 3", ciliated, leftTube, leftTube.Path.Length * 0.75f, 210f);
            // The right air sacs: the busiest room, and the way out.
            OnChamber("Lining Cell 5", lining, RightSacs, RightSacsRadius, new Vector3(0.3f, 0.9f, 0.2f));
            OnChamber("Lining Cell 6", lining, RightSacs, RightSacsRadius, new Vector3(0.9f, 0.1f, -0.3f));
            OnChamber("Goblet Cell 2", goblet, RightSacs, RightSacsRadius, new Vector3(0.2f, -0.2f, -1f));
            OnChamber("Basal Cell 1", basal, RightSacs, RightSacsRadius, new Vector3(0.6f, -0.5f, 0.6f));
            OnChamber("Club Cell 1", club, RightSacs, RightSacsRadius, new Vector3(-0.2f, 0.4f, 0.9f));
            // The left air sacs: quieter, with the other club and basal cells.
            OnChamber("Lining Cell 7", lining, LeftSacs, LeftSacsRadius, new Vector3(-0.8f, 0.5f, 0.2f));
            OnChamber("Basal Cell 2", basal, LeftSacs, LeftSacsRadius, new Vector3(-0.3f, -0.9f, 0.3f));
            OnChamber("Club Cell 2", club, LeftSacs, LeftSacsRadius, new Vector3(0.1f, 0.3f, -0.95f));
            OnChamber("Ciliated Cell 4", ciliated, LeftSacs, LeftSacsRadius, new Vector3(-0.6f, 0f, 0.8f));

            // ---- Bronchi: cilia and mucus (12.2) ----
            BuildBronchusHazards(r, rightTube, leftTube);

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
            // it and big enough to hold everything from the throat (y 62) down to the right air sacs (y -45).
            Zone zone = root.AddComponent<Zone>();
            zone.Configure("Lungs", new Vector3(160f, 150f, 80f), start);
            zone.SetOrgan(true);

            // No immune cells in the trachea: the tutorial is safe. The right air sacs are patrolled; reinforcements and
            // antibodies gather there too. One neutrophil keeps an eye on the left.
            BuildImmuneCells(r, pal.Immune, new ImmuneLayout
            {
                Macrophage = RightSacs + new Vector3(-3f, -4f, 2f),
                HighPatrol = Ring(RightSacs + Vector3.up * 5f, 9f, 4),
                LowPatrol = Ring(LeftSacs, 7f, 4),
                ExtraPatrol = Ring(RightSacs + Vector3.down * 4f, 8f, 4),
                Entrance = RightSacs + ExitDir * (RightSacsRadius - 3f),
                CloudCentre = RightSacs,
                CloudSize = Vector3.one * 20f,
            });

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

        private static int HostCellCount(Transform cells) => cells.GetComponentsInChildren<HostCell>(true).Length;

        /// <summary>A flat patrol loop of points round a centre.</summary>
        private static Vector3[] Ring(Vector3 centre, float radius, int points)
        {
            var p = new Vector3[points];
            for (int i = 0; i < points; i++)
            {
                float a = i / (float)points * Mathf.PI * 2f;
                p[i] = centre + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * radius;
            }
            return p;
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
