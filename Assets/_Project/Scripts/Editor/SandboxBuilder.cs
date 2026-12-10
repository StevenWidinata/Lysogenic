using Lysogenic.Body;
using Lysogenic.Cameras;
using Lysogenic.Combat;
using Lysogenic.Dev;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Builds the grey-box sandbox. Phase 3: a looping vessel with a current, rideable red blood cells and a side jet.
    /// Phase 4: a closed crawl course (walls, ceiling, pillar, tunnel, floating island, open water) with markers to touch.
    /// Phase 5: a breathing room where a gate opens on the inhale, air sacs swell, an updraft only blows while breathing
    /// in, and a heart valve opens on each beat; plus the body rhythm itself, a placeholder heartbeat and the vessel
    /// surging on every beat.
    /// Phase 6: an infection room with host cells to scan, dock with and infect.
    /// Phase 7: hide or burst, the swarm, and two basal cells that need three virions at once.
    /// Phase 8: a macrophage and two patrolling neutrophils in the infection room, the zone alert, and a reinforcement.
    /// Phase 9: the body clock (fever, antibodies, T cells), spike swapping, and two club cells with a Star receptor.
    /// The player starts in the infection room; F2/F3/F4/F6 jump between the four areas.
    /// Rebuild any time from Lysogenic > Rebuild Sandbox.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/Sandbox.unity";
        private const string GreyboxDir = "Assets/_Project/Art/Greybox";
        private const string DataDir = "Assets/_Project/Data";

        // A loop of about 280 m: wide hub, a long climb, one tight squeeze (fast water) and a big chamber.
        private static readonly Vector3[] Points =
        {
            new(0, 0, 0), new(30, 4, -2), new(55, 10, 14), new(62, 8, 44),
            new(46, 1, 70), new(20, -6, 82), new(-12, -4, 72), new(-32, 2, 46), new(-28, 5, 16)
        };
        private static readonly float[] Radii = { 5f, 4f, 3.2f, 1.9f, 2.6f, 4f, 6.5f, 4.5f, 5f };

        // The crawl course is a 40 x 24 x 40 m room well away from the vessel.
        private static readonly Vector3 Course = new(200f, 0f, 0f);
        // The breathing room is 24 x 16 x 60 m, on the other side.
        private static readonly Vector3 Breathing = new(-200f, 0f, 0f);
        // The infection room is 36 x 18 x 36 m, behind the vessel.
        private static readonly Vector3 Infection = new(0f, 0f, -200f);

        /// <summary>Command line: rebuild the sandbox, then make the WebGL build.</summary>
        public static void BuildAndExport()
        {
            Build();
            BuildGame();
            ProjectSetup.BuildWebGL();
        }

        [MenuItem("Lysogenic/Rebuild Sandbox")]
        public static void Build()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();

            ProceduralTube tube = BuildVessel(pal, out Transform vesselSpawn);
            Transform courseSpawn = BuildCrawlCourse(pal.Floor, pal.Wall, pal.Ceiling, pal.Marker, pal.MarkerOn);
            Transform infectionSpawn = BuildInfectionRoom(pal.Floor, pal.Wall, pal.Ceiling, pal.Cells, pal.Immune);
            Transform breathingSpawn = BuildBreathingRoom(pal.Floor, pal.Wall, pal.Ceiling, pal.Dark, pal.Sac, pal.Valve, pal.Jet, pal.Marker, pal.MarkerOn);

            BuildBodyRhythm();
            PlayerRig rig = BuildPlayerRig(pal, infectionSpawn);
            BuildDevUi(rig, vesselSpawn, courseSpawn, breathingSpawn, infectionSpawn);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Lysogenic] Sandbox rebuilt: vessel {tube.Path.Length:0} m long.");
        }

        /// <summary>Every grey-box material and settings asset the builders share.</summary>
        private sealed class Palette
        {
            public Material Tube, Player, Dark, Cell, Jet, Floor, Ceiling, Wall, Marker, MarkerOn, Sac, Valve;
            public CellMaterials Cells;
            public ImmuneMaterials Immune;
            public SwimSettings Swim;
            public CrawlSettings Crawl;
        }

        private static Palette LoadPalette()
        {
            EnsureFolder("Assets/_Project/Art", "Greybox");
            var p = new Palette
            {
                Tube = GetMaterial("Greybox_Tube", new Color(0.62f, 0.6f, 0.6f), 0.35f),
                Player = GetMaterial("Greybox_Player", new Color(0.92f, 0.92f, 0.9f), 0.5f),
                Dark = GetMaterial("Greybox_Dark", new Color(0.12f, 0.12f, 0.13f), 0.6f),
                Cell = GetMaterial("Greybox_Cell", new Color(0.78f, 0.74f, 0.74f), 0.45f),
                Jet = GetMaterial("Greybox_Jet", new Color(0.5f, 0.55f, 0.6f), 0.2f),
                Floor = GetMaterial("Greybox_Floor", new Color(0.46f, 0.42f, 0.4f), 0.3f),
                Ceiling = GetMaterial("Greybox_Ceiling", new Color(0.72f, 0.74f, 0.78f), 0.3f),
                Wall = GetMaterial("Greybox_Wall", new Color(0.6f, 0.58f, 0.57f), 0.3f),
                Marker = GetMaterial("Greybox_Marker", new Color(0.3f, 0.2f, 0.28f), 0.5f),
                MarkerOn = GetMaterial("Greybox_MarkerOn", new Color(0.55f, 0.95f, 0.78f), 0.5f),
                Sac = GetMaterial("Greybox_Sac", new Color(0.78f, 0.64f, 0.64f), 0.55f),
                Valve = GetMaterial("Greybox_Valve", new Color(0.45f, 0.3f, 0.34f), 0.45f),
                Swim = GetAsset<SwimSettings>("SwimSettings"),
                Crawl = GetAsset<CrawlSettings>("CrawlSettings"),
            };
            // A faint grid on the vessel wall and room surfaces so speed and direction read at a glance.
            p.Tube.SetTexture("_BaseMap", GetGridTexture());
            p.Tube.SetTextureScale("_BaseMap", new Vector2(10f, 8f));
            foreach (Material m in new[] { p.Floor, p.Ceiling, p.Wall })
            {
                m.SetTexture("_BaseMap", GetGridTexture());
                m.SetTextureScale("_BaseMap", new Vector2(8f, 8f));
            }
            p.Cells = new CellMaterials
            {
                Body = GetMaterial("Greybox_CellBody", new Color(0.8f, 0.76f, 0.72f), 0.45f),
                Infected = GetMaterial("Greybox_CellInfected", new Color(0.5f, 0.86f, 0.7f), 0.5f),
                Socket = p.Dark,
                Key = p.MarkerOn,
                Shield = GetMaterial("Greybox_Shield", new Color(0.62f, 0.8f, 1f, 0.22f), 0.8f),
                Burst = GetMaterial("Greybox_CellBurst", new Color(0.36f, 0.27f, 0.3f), 0.2f),
            };
            MakeTransparent(p.Cells.Shield);
            p.Immune = new ImmuneMaterials
            {
                Body = GetMaterial("Greybox_ImmuneBody", Color.white, 0.55f),
                Nucleus = GetMaterial("Greybox_ImmuneNucleus", new Color(0.42f, 0.36f, 0.55f), 0.3f),
                Cone = GetMaterial("Greybox_SightCone", new Color(1f, 1f, 0.9f, 0.06f), 0f, "Universal Render Pipeline/Unlit"),
                Antibody = GetMaterial("Greybox_Antibody", new Color(0.98f, 0.9f, 0.55f), 0.6f),
            };
            MakeTransparent(p.Immune.Cone);
            return p;
        }

        /// <summary>Light and atmosphere for the active scene: soft key light, flat ambient, fog so distance reads.</summary>
        private static void SetupAtmosphere()
        {
            var lightGo = new GameObject("Key Light");
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Directional;
            light.intensity = 1.1f;
            light.color = new Color(1f, 0.95f, 0.9f);
            light.shadows = LightShadows.None;
            lightGo.transform.rotation = Quaternion.Euler(55f, -30f, 0f);
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.42f, 0.4f, 0.4f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.025f;
            RenderSettings.fogColor = new Color(0.16f, 0.13f, 0.13f);
        }

        /// <summary>The vessel loop with its heartbeat surge, red blood cells to ride and an updraft jet.</summary>
        private static ProceduralTube BuildVessel(Palette pal, out Transform spawn)
        {
            var tubeGo = new GameObject("Vessel");
            tubeGo.AddComponent<MeshFilter>();
            tubeGo.AddComponent<MeshRenderer>().sharedMaterial = pal.Tube;
            tubeGo.AddComponent<MeshCollider>();
            tubeGo.AddComponent<CrawlSurface>();
            var tube = tubeGo.AddComponent<ProceduralTube>();
            tube.Configure(Points, Radii);
            // The blood surges on each beat: a bit slower than before between beats, much faster on the lub.
            var surge = tubeGo.AddComponent<RhythmCurrent>();
            surge.SetRhythm(RhythmChannel.HeartPulse);
            surge.Configure(0.8f, 0.75f);
            tubeGo.isStatic = true;

            TubePath.Sample vesselStart = tube.Path.Evaluate(2f);
            spawn = new GameObject("Spawn: Vessel").transform;
            spawn.SetPositionAndRotation(vesselStart.Position, Quaternion.LookRotation(vesselStart.Tangent));

            // Red blood cells riding the current at different depths and angles.
            var cells = new GameObject("Red Blood Cells");
            for (int i = 0; i < 10; i++)
            {
                var rbc = new GameObject($"Red Blood Cell {i + 1}");
                rbc.transform.SetParent(cells.transform, false);
                var rb = rbc.AddComponent<Rigidbody>();
                rb.isKinematic = true;
                rbc.AddComponent<PathRider>().Configure(tube, 12f + i * tube.Path.Length / 10f, i * 137f, 0.25f + 0.3f * ((i * 7) % 5) / 4f);
                rbc.AddComponent<Rideable>();
                var disc = Primitive(PrimitiveType.Cylinder, "Disc", rbc.transform, Vector3.zero, new Vector3(1.5f, 0.2f, 1.5f), pal.Cell);
                Object.DestroyImmediate(disc.GetComponent<Collider>());
                var mc = disc.AddComponent<MeshCollider>();
                mc.convex = true;
                TubePath.Sample s = tube.Path.Evaluate(12f + i * tube.Path.Length / 10f);
                rbc.transform.position = s.Position;
            }

            // A side jet in the big chamber that throws you upward: proves local currents work.
            TubePath.Sample chamber = tube.Path.Evaluate(tube.Path.Length * 6f / 9f);
            var jet = new GameObject("Updraft Jet");
            jet.transform.SetPositionAndRotation(chamber.Position - Vector3.up * 3f, Quaternion.LookRotation(Vector3.up, chamber.Tangent));
            jet.AddComponent<CurrentVolume>().Configure(new Vector3(3.5f, 3.5f, 9f), 6f);
            Primitive(PrimitiveType.Cylinder, "Vent", jet.transform, new Vector3(0f, 0f, -4.2f), new Vector3(3f, 0.25f, 3f), pal.Jet)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            return tube;
        }

        /// <summary>The body's clock, a placeholder heartbeat you can hear, and the days that bring each stage.</summary>
        private static BodyClock BuildBodyRhythm()
        {
            var bodyGo = new GameObject("Body Rhythm");
            bodyGo.AddComponent<BodyRhythm>();
            bodyGo.AddComponent<AudioSource>();
            bodyGo.AddComponent<HeartbeatSound>();
            // One body day a minute: fever on day 3, antibodies on day 5, T cells on day 7.
            BodyClock clock = bodyGo.AddComponent<BodyClock>();
            clock.Configure(60f, 3f, 5f, 7f);
            return clock;
        }

        private sealed class PlayerRig
        {
            public GameObject Player;
            public Camera Camera;
            public SwimController Swim;
            public CrawlController Crawl;
            public DockingController Docker;
            public Scanner Scanner;
            public SwarmController Swarm;
            public ShellPlates Plates;
            public ImmuneTarget Target;
            public SoftLock Lock;
            public SpikeRam Ram;
            public Dash Dash;
        }

        /// <summary>The camera and the player: sphere collider body, a visual with eyes, legs and spike, and every ability.</summary>
        private static PlayerRig BuildPlayerRig(Palette pal, Transform spawn)
        {
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.fieldOfView = 65f;
            camGo.AddComponent<AudioListener>();

            var player = new GameObject("Player") { tag = "Player" };
            player.transform.SetPositionAndRotation(spawn.position, spawn.rotation);
            var body = player.AddComponent<Rigidbody>();
            body.mass = 1f;
            var sphere = player.AddComponent<SphereCollider>();
            sphere.radius = 0.45f;
            var rig = new PlayerRig { Player = player, Camera = cam };
            rig.Swim = player.AddComponent<SwimController>();
            rig.Swim.Configure(pal.Swim, camGo.transform);
            rig.Crawl = player.AddComponent<CrawlController>();
            rig.Crawl.Configure(pal.Crawl, camGo.transform);
            rig.Docker = player.AddComponent<DockingController>();
            rig.Scanner = player.AddComponent<Scanner>();
            rig.Scanner.Configure(camGo.transform);
            rig.Swarm = player.AddComponent<SwarmController>();
            rig.Swarm.Configure(camGo.transform, pal.Cells.Infected, pal.Dark);
            rig.Plates = player.AddComponent<ShellPlates>();
            rig.Target = player.AddComponent<ImmuneTarget>();
            // Phase 14.2: your moves.
            rig.Lock = player.AddComponent<SoftLock>();
            rig.Lock.Configure(camGo.transform);
            rig.Ram = player.AddComponent<SpikeRam>();
            rig.Ram.Configure(camGo.transform);
            rig.Dash = player.AddComponent<Dash>();
            rig.Dash.Configure(camGo.transform);
            // Phase 15.1: popped immune cells burst into exp bits that drift to you.
            Material expLook = GetMaterial("Greybox_ExpBit", new Color(1f, 0.86f, 0.42f), 0f, "Universal Render Pipeline/Unlit");
            player.AddComponent<ExpDrops>().Configure(expLook);
            // Phase 15.2: slipping past an immune cell unseen pays a little.
            player.AddComponent<SneakExp>();
            // Phase 16.1: your species' skill and ultimate, and switching species at resting cells.
            player.AddComponent<Lysogenic.Species.SpeciesAbilities>();

            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            GameObject bodyMesh = Primitive(PrimitiveType.Sphere, "Body", visual.transform, Vector3.zero, Vector3.one * 0.9f, pal.Player);
            GameObject eyeL = Primitive(PrimitiveType.Sphere, "Eye L", visual.transform, new Vector3(-0.17f, 0.1f, 0.38f), Vector3.one * 0.16f, pal.Dark);
            GameObject eyeR = Primitive(PrimitiveType.Sphere, "Eye R", visual.transform, new Vector3(0.17f, 0.1f, 0.38f), Vector3.one * 0.16f, pal.Dark);
            GameObject spikeStalk = Primitive(PrimitiveType.Cylinder, "Spike", visual.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.06f, 0.15f, 0.06f), pal.Dark);
            var legs = new Transform[4];
            var fibers = new Transform[4];
            Vector3[] hips = { new(0.18f, -0.2f, -0.25f), new(-0.18f, -0.2f, -0.25f), new(0.18f, 0.12f, -0.3f), new(-0.18f, 0.12f, -0.3f) };
            for (int i = 0; i < 4; i++)
            {
                var hip = new GameObject($"Leg {i + 1}");
                hip.transform.SetParent(visual.transform, false);
                hip.transform.localPosition = hips[i];
                // capsule pointing along the hip's local +Z, so rotating the hip swings the leg
                fibers[i] = Primitive(PrimitiveType.Capsule, "Fiber", hip.transform, new Vector3(0f, 0f, 0.32f), new Vector3(0.09f, 0.32f, 0.09f), pal.Dark).transform;
                fibers[i].localRotation = Quaternion.Euler(90f, 0f, 0f);
                legs[i] = hip.transform;
            }
            visual.AddComponent<PlayerVisual>().Configure(rig.Swim, rig.Crawl, legs);
            // The spike's shape sits flat on its tip, facing the camera behind you.
            var tip = new GameObject("Spike Tip");
            tip.transform.SetParent(visual.transform, false);
            tip.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.78f, 0f), Quaternion.Euler(0f, 180f, 0f));
            tip.transform.localScale = Vector3.one * 0.13f;
            var tipFilter = tip.AddComponent<MeshFilter>();
            tip.AddComponent<MeshRenderer>().sharedMaterial = pal.MarkerOn;
            visual.AddComponent<SpikeLook>().Configure(rig.Docker, tipFilter, GetPolygonMesh(3), GetPolygonMesh(4), GetPolygonMesh(5));
            // Every mutation you grow shows on the body (Phase 13.2).
            visual.AddComponent<MutationLook>().Configure(bodyMesh.GetComponent<Renderer>(), fibers, pal.Dark, pal.MarkerOn, GetPolygonMesh(4), GetPolygonMesh(5));
            // Phase 16.2: the shape-shifter is a longer apricot bean with a coat of short nubs (flu's dense spikes).
            Material shifterLook = GetMaterial("Greybox_ShapeShifter", new Color(0.96f, 0.66f, 0.47f), 0.35f);
            // Phase 16.3: the bacterium is a blue-green rod (Pseudomonas aeruginosa's colour) with one long flagellum
            // and no spike or legs; its slime shield and its colonies are biofilm.
            Material bacteriumLook = GetMaterial("Greybox_Bacterium", new Color(0.24f, 0.6f, 0.62f), 0.45f);
            Material slimeLook = GetMaterial("Greybox_Slime", new Color(0.62f, 0.84f, 0.66f), 0.9f);
            Material colonyLook = GetMaterial("Greybox_Colony", new Color(0.32f, 0.55f, 0.5f), 0.85f);
            var virusOnly = new System.Collections.Generic.List<GameObject> { spikeStalk, tip };
            foreach (Transform leg in legs) virusOnly.Add(leg.gameObject);
            visual.AddComponent<Lysogenic.Species.SpeciesLook>().Configure(bodyMesh.GetComponent<Renderer>(), pal.Player, shifterLook, bacteriumLook,
                new[] { eyeL.transform, eyeR.transform }, virusOnly.ToArray(), pal.Dark, pal.MarkerOn, slimeLook);
            rig.Docker.ConfigureColonies(colonyLook);

            var follow = camGo.AddComponent<ThirdPersonCamera>();
            follow.Configure(player.transform, body);
            rig.Docker.Configure(follow);
            camGo.transform.SetPositionAndRotation(spawn.position - spawn.forward * 4.5f + Vector3.up, spawn.rotation);
            return rig;
        }

        /// <summary>The prototype HUDs and dev keys. Teleport targets can be null (the game has no dev teleports).</summary>
        private static GameObject BuildDevUi(PlayerRig rig, Transform vessel, Transform course, Transform breathing, Transform infection)
        {
            var dev = new GameObject("Dev Overlay");
            dev.AddComponent<DevOverlay>().Configure(rig.Swim, rig.Crawl, vessel, course, breathing, infection, rig.Docker);
            dev.AddComponent<RhythmPanel>();
            dev.AddComponent<InfectionHud>().Configure(rig.Scanner, rig.Docker, rig.Swarm);
            dev.AddComponent<ImmuneHud>().Configure(rig.Camera, rig.Target);
            dev.AddComponent<PlatesHud>().Configure(rig.Plates);
            dev.AddComponent<CombatHud>().Configure(rig.Camera, rig.Lock, rig.Ram, rig.Dash);
            dev.AddComponent<BodyHud>();
            dev.AddComponent<MucusHud>();
            dev.AddComponent<HostVoiceHud>();
            dev.AddComponent<BossHud>();
            return dev;
        }

        /// <summary>
        /// A closed room that mixes every surface angle: floor, four walls, ceiling, a ramp up to a wall shelf,
        /// a pillar with open water above it, a low tunnel, a beam hanging from the ceiling and an island
        /// floating in open water. Markers sit on the surfaces that need crawling (or swimming) to reach.
        /// </summary>
        private static Transform BuildCrawlCourse(Material floor, Material wall, Material ceiling, Material marker, Material markerOn)
        {
            var root = new GameObject("Crawl Course");
            root.transform.position = Course;
            root.AddComponent<CrawlSurface>();
            Transform r = root.transform;

            // Shell: the inside faces are at y 0 and 24, x and z +-20.
            Block("Floor", r, new Vector3(0f, -0.5f, 0f), new Vector3(42f, 1f, 42f), floor);
            Block("Ceiling", r, new Vector3(0f, 24.5f, 0f), new Vector3(42f, 1f, 42f), ceiling);
            Block("Wall East", r, new Vector3(20.5f, 12f, 0f), new Vector3(1f, 24f, 42f), wall);
            Block("Wall West", r, new Vector3(-20.5f, 12f, 0f), new Vector3(1f, 24f, 42f), wall);
            Block("Wall North", r, new Vector3(0f, 12f, 20.5f), new Vector3(42f, 24f, 1f), wall);
            Block("Wall South", r, new Vector3(0f, 12f, -20.5f), new Vector3(42f, 24f, 1f), wall);

            // Ramp up to a shelf on the east wall: floor, slope, outside edge, then the wall itself.
            Block("Ramp", r, new Vector3(10.5f, 2.3f, -10f), new Vector3(10f, 1f, 4f), floor).transform.localRotation = Quaternion.Euler(0f, 0f, 30f);
            Block("Shelf", r, new Vector3(17.5f, 5.5f, -10f), new Vector3(5f, 1f, 12f), floor);

            // Pillar that stops short of the ceiling: crawl up, then swim the gap or crawl over the top.
            Block("Pillar", r, new Vector3(-8f, 10f, -6f), new Vector3(4f, 20f, 4f), wall);

            // Low tunnel: walls and roof on the inside to try in a tight space.
            Block("Tunnel Side A", r, new Vector3(-14.5f, 1.5f, 8f), new Vector3(1f, 3f, 10f), wall);
            Block("Tunnel Side B", r, new Vector3(-9.5f, 1.5f, 8f), new Vector3(1f, 3f, 10f), wall);
            Block("Tunnel Roof", r, new Vector3(-12f, 3.5f, 8f), new Vector3(6f, 1f, 10f), ceiling);

            // Beam hanging from the ceiling: four outside edges in a row, upside down.
            Block("Ceiling Beam", r, new Vector3(-4f, 22.5f, 10f), new Vector3(20f, 3f, 2f), ceiling);

            // Island in open water: only reachable by swimming, then crawl around to its underside.
            Block("Floating Island", r, new Vector3(5f, 12f, 8f), new Vector3(8f, 3f, 8f), floor);

            var markers = new GameObject("Markers").transform;
            markers.SetParent(r, false);
            (string name, Vector3 pos, Vector3 normal)[] spots =
            {
                ("Under the tunnel roof", new Vector3(-12f, 2.95f, 8f), Vector3.down),
                ("Pillar side", new Vector3(-5.95f, 14f, -6f), Vector3.right),
                ("Pillar top", new Vector3(-8f, 20.05f, -6f), Vector3.up),
                ("Above the shelf", new Vector3(19.95f, 11f, -10f), Vector3.left),
                ("Ceiling", new Vector3(8f, 23.95f, -6f), Vector3.down),
                ("Under the beam", new Vector3(-4f, 20.95f, 10f), Vector3.down),
                ("Under the island", new Vector3(5f, 10.45f, 8f), Vector3.down),
            };
            foreach (var (name, pos, normal) in spots) Marker(name, markers, pos, normal, marker, markerOn);

            var spawn = new GameObject("Spawn: Crawl Course").transform;
            spawn.SetPositionAndRotation(Course + new Vector3(0f, 0.6f, -16f), Quaternion.identity);
            root.isStatic = true;
            return spawn;
        }

        /// <summary>
        /// A room where the body's rhythm decides the route. South to north:
        /// a membrane with a gate that opens as the lungs fill; three air sacs that swell on the inhale and squeeze
        /// the middle of the room; an updraft that lifts you to a ledge only while breathing in (and pushes you down
        /// on the exhale); and a membrane with a heart valve whose flaps open for a moment after every beat.
        /// </summary>
        private static Transform BuildBreathingRoom(Material floor, Material wall, Material ceiling, Material dark,
            Material sac, Material valve, Material jet, Material marker, Material markerOn)
        {
            var root = new GameObject("Breathing Room");
            root.transform.position = Breathing;
            root.AddComponent<CrawlSurface>();
            Transform r = root.transform;

            // Shell: inside faces at x +-12, y 0 and 16, z +-30.
            Block("Floor", r, new Vector3(0f, -0.5f, 0f), new Vector3(26f, 1f, 62f), floor);
            Block("Ceiling", r, new Vector3(0f, 16.5f, 0f), new Vector3(26f, 1f, 62f), ceiling);
            Block("Wall East", r, new Vector3(12.5f, 8f, 0f), new Vector3(1f, 16f, 62f), wall);
            Block("Wall West", r, new Vector3(-12.5f, 8f, 0f), new Vector3(1f, 16f, 62f), wall);
            Block("Wall North", r, new Vector3(0f, 8f, 30.5f), new Vector3(26f, 16f, 1f), wall);
            Block("Wall South", r, new Vector3(0f, 8f, -30.5f), new Vector3(26f, 16f, 1f), wall);

            // Membrane 1 (z -12): a 4 x 4 m hole, 1 m off the floor, closed by two doors that slide apart as the lungs fill.
            Block("Membrane 1 West", r, new Vector3(-7f, 8f, -12f), new Vector3(10f, 16f, 1f), wall);
            Block("Membrane 1 East", r, new Vector3(7f, 8f, -12f), new Vector3(10f, 16f, 1f), wall);
            Block("Membrane 1 Sill", r, new Vector3(0f, 0.5f, -12f), new Vector3(4f, 1f, 1f), wall);
            Block("Membrane 1 Top", r, new Vector3(0f, 10.5f, -12f), new Vector3(4f, 11f, 1f), wall);
            for (int side = -1; side <= 1; side += 2)
            {
                var door = Mover(side < 0 ? "Breath Gate West" : "Breath Gate East", r, new Vector3(side, 3f, -12f), new Vector3(2f, 4f, 0.6f), dark);
                var slide = door.AddComponent<RhythmSlide>();
                slide.SetRhythm(RhythmChannel.BreathFullness);
                slide.Configure(new Vector3(side, 3f, -12f), new Vector3(side * 3f, 3f, -12f));
            }

            // Air sacs: swell from 9 m to 14 m across on the inhale, one after another like a wave.
            (string name, Vector3 pos)[] sacs =
            {
                ("Air Sac West", new Vector3(-12f, 6f, -4f)),
                ("Air Sac Floor", new Vector3(0f, -1f, 2f)),
                ("Air Sac East", new Vector3(12f, 8f, 6f)),
            };
            for (int i = 0; i < sacs.Length; i++)
            {
                GameObject go = Mover(sacs[i].name, r, sacs[i].pos, Vector3.one * 9f, sac, PrimitiveType.Sphere);
                var swell = go.AddComponent<RhythmSwell>();
                swell.SetRhythm(RhythmChannel.BreathFullness, i * 0.06f);
                swell.Configure(Vector3.one * 9f, Vector3.one * 14f);
            }

            // Updraft along the west wall: lifts you while breathing in, pushes you down while breathing out.
            var draft = new GameObject("Breath Updraft");
            draft.transform.SetParent(r, false);
            draft.transform.SetLocalPositionAndRotation(new Vector3(-9f, 8f, 8f), Quaternion.LookRotation(Vector3.up, Vector3.forward));
            draft.AddComponent<CurrentVolume>().Configure(new Vector3(5f, 5f, 16f), 7f);
            var draftPulse = draft.AddComponent<RhythmCurrent>();
            draftPulse.SetRhythm(RhythmChannel.BreathFlow);
            draftPulse.Configure(0f, 1f);
            var vent = Primitive(PrimitiveType.Cylinder, "Vent", draft.transform, new Vector3(0f, 0f, -7.9f), new Vector3(4f, 0.1f, 4f), jet);
            vent.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(vent.GetComponent<Collider>());
            Block("Updraft Ledge", r, new Vector3(-10f, 13f, 3.5f), new Vector3(4f, 1f, 3f), floor);

            // Membrane 2 (z 12): a 4 x 4 m hole halfway up, with two flaps that swing open after every beat.
            Block("Membrane 2 West", r, new Vector3(-7f, 8f, 12f), new Vector3(10f, 16f, 1f), wall);
            Block("Membrane 2 East", r, new Vector3(7f, 8f, 12f), new Vector3(10f, 16f, 1f), wall);
            Block("Membrane 2 Below", r, new Vector3(0f, 2.5f, 12f), new Vector3(4f, 5f, 1f), wall);
            Block("Membrane 2 Above", r, new Vector3(0f, 12.5f, 12f), new Vector3(4f, 7f, 1f), wall);
            for (int side = -1; side <= 1; side += 2)
            {
                // The hinge sits on the hole's edge; the flap reaches to the middle and swings north (with the flow).
                var hinge = new GameObject(side < 0 ? "Heart Valve West" : "Heart Valve East");
                hinge.transform.SetParent(r, false);
                hinge.transform.localPosition = new Vector3(side * 2f, 7f, 12f);
                hinge.AddComponent<Rigidbody>().isKinematic = true;
                Primitive(PrimitiveType.Cube, "Flap", hinge.transform, new Vector3(-side * 1f, 0f, 0f), new Vector3(2f, 4f, 0.4f), valve);
                var swing = hinge.AddComponent<RhythmHinge>();
                swing.SetRhythm(RhythmChannel.HeartValve);
                swing.Configure(0f, side * 80f);
            }
            var valveJet = new GameObject("Valve Current");
            valveJet.transform.SetParent(r, false);
            valveJet.transform.localPosition = new Vector3(0f, 7f, 12f);
            valveJet.AddComponent<CurrentVolume>().Configure(new Vector3(4f, 4f, 7f), 8f);
            var valvePulse = valveJet.AddComponent<RhythmCurrent>();
            valvePulse.SetRhythm(RhythmChannel.HeartValve);
            valvePulse.Configure(0f, 1f);

            var markers = new GameObject("Markers").transform;
            markers.SetParent(r, false);
            Marker("Through the breath gate", markers, new Vector3(0f, 0.05f, -9f), Vector3.up, marker, markerOn);
            Marker("On the updraft ledge", markers, new Vector3(-10f, 13.55f, 3.5f), Vector3.up, marker, markerOn);
            Marker("Through the heart valve", markers, new Vector3(0f, 0.05f, 18f), Vector3.up, marker, markerOn);
            Marker("Far wall", markers, new Vector3(0f, 8f, 29.95f), Vector3.back, marker, markerOn);

            var spawn = new GameObject("Spawn: Breathing Room").transform;
            spawn.SetPositionAndRotation(Breathing + new Vector3(0f, 0.6f, -25f), Quaternion.identity);
            return spawn;
        }

        private struct CellMaterials
        {
            public Material Body, Infected, Socket, Key, Shield, Burst;
        }

        /// <summary>
        /// A closed room lined with host cells. Six lining cells (easy), four ciliated cells (they twitch and jolt
        /// hard on the beat) and two goblet cells whose Block receptor your Wedge spike can't open. Some sit in the
        /// walls; some float and turn, so you swim round to their receptor. Neighbours are close enough that the
        /// interferon alarm shapes the order you take them in.
        /// </summary>
        /// <summary>The airway's cell types, shared by the test room and the lungs. Saved as assets in Data/Cells.</summary>
        private static (CellType lining, CellType ciliated, CellType goblet, CellType basal, CellType club) LungCellTypes()
        {
            EnsureFolder(DataDir, "Cells");
            CellType lining = CellTypeAsset("LiningCell", "Lining cell", ReceptorShape.Wedge, 18f, 1.2f, 10f, 11f, 1.1f, 7f,
                "lining-cell", "Airway lining cell",
                "A flat cell packed tightly with its neighbours, lining the airways like tiles on a wall.",
                "Keeps the airway sealed, so dust and germs stay on the outside of the body.",
                "Its receptor is a Wedge, the same shape as your spike, and it barely moves. Easy to get into, but the cells around it will hear about it.");
            CellType ciliated = CellTypeAsset("CiliatedCell", "Ciliated cell", ReceptorShape.Wedge, 34f, 2.1f, 26f, 10f, 1.2f, 6f,
                "ciliated-cell", "Ciliated cell",
                "A lining cell covered in hundreds of tiny hairs called cilia.",
                "The cilia beat together to sweep mucus, and whatever is stuck in it, up and out of the lungs.",
                "Its receptor fits your Wedge spike, but all that beating makes it shake, and it jolts on every heartbeat. Fit your spike between the jolts.");
            CellType goblet = CellTypeAsset("GobletCell", "Goblet cell", ReceptorShape.Block, 10f, 1f, 6f, 10f, 1.2f, 7f,
                "goblet-cell", "Goblet cell",
                "A lining cell shaped like a wine glass, filled with mucus.",
                "It releases mucus onto the airway wall, where it catches dust and germs.",
                "Its receptor is a Block. Your Wedge spike can't open it: you'd need to mutate a new spike first.");
            CellType basal = CellTypeAsset("BasalCell", "Basal cell", ReceptorShape.Wedge, 14f, 1f, 8f, 11f, 1.2f, 7f,
                "basal-cell", "Basal cell",
                "A small, sturdy cell at the bottom of the airway lining.",
                "It's the lining's spare: when lining cells are lost, basal cells divide to replace them.",
                "Its receptor fits your Wedge, but it's tough: it takes three virions docking at once. Bring copies from a burst, or send three in together.");
            basal.virionsNeeded = 3;
            CellType club = CellTypeAsset("ClubCell", "Club cell", ReceptorShape.Star, 16f, 1.1f, 12f, 10f, 1.2f, 7f,
                "club-cell", "Club cell",
                "A dome-shaped cell in the smallest airways, with no cilia.",
                "It makes a protective liquid that coats the airway, and helps break down harmful things you breathe in.",
                "Its receptor is a Star. Grow a Star spike (T, inside a cell you've infected) to open it.");
            return (lining, ciliated, goblet, basal, club);
        }

        private static Transform BuildInfectionRoom(Material floor, Material wall, Material ceiling, CellMaterials mats, ImmuneMaterials immune)
        {
            (CellType lining, CellType ciliated, CellType goblet, CellType basal, CellType club) = LungCellTypes();
            Mesh wedge = GetPolygonMesh(3), block = GetPolygonMesh(4), star = GetPolygonMesh(5);

            var root = new GameObject("Infection Room");
            root.transform.position = Infection;
            root.AddComponent<CrawlSurface>();
            Transform r = root.transform;
            var spawn = new GameObject("Spawn: Infection Room").transform;
            spawn.SetPositionAndRotation(Infection + new Vector3(0f, 0.6f, -14f), Quaternion.identity);
            var zone = root.AddComponent<Zone>();
            // The box is centred on the floor, so it reaches 20 m down and up: the whole 18 m high room is inside.
            zone.Configure("Infection room", new Vector3(36f, 40f, 36f), spawn);

            // Shell: inside faces at x and z +-18, y 0 and 18.
            Block("Floor", r, new Vector3(0f, -0.5f, 0f), new Vector3(38f, 1f, 38f), floor);
            Block("Ceiling", r, new Vector3(0f, 18.5f, 0f), new Vector3(38f, 1f, 38f), ceiling);
            Block("Wall East", r, new Vector3(18.5f, 9f, 0f), new Vector3(1f, 18f, 38f), wall);
            Block("Wall West", r, new Vector3(-18.5f, 9f, 0f), new Vector3(1f, 18f, 38f), wall);
            Block("Wall North", r, new Vector3(0f, 9f, 18.5f), new Vector3(38f, 18f, 1f), wall);
            Block("Wall South", r, new Vector3(0f, 9f, -18.5f), new Vector3(38f, 18f, 1f), wall);

            var cells = new GameObject("Host Cells").transform;
            cells.SetParent(r, false);
            // Cells in the walls sit 0.6 m deep, receptor facing into the room.
            (string name, CellType type, Vector3 pos, Vector3 normal, float spin, float bob)[] layout =
            {
                ("Lining Cell 1", lining, new Vector3(-17.4f, 3f, -8f), Vector3.right, 0f, 0f),
                ("Lining Cell 2", lining, new Vector3(-17.4f, 9f, 2f), Vector3.right, 0f, 0f),
                ("Goblet Cell 1", goblet, new Vector3(-17.4f, 5f, 10f), Vector3.right, 0f, 0f),
                ("Lining Cell 3", lining, new Vector3(17.4f, 4f, 8f), Vector3.left, 0f, 0f),
                ("Ciliated Cell 1", ciliated, new Vector3(17.4f, 10f, -6f), Vector3.left, 0f, 0f),
                ("Goblet Cell 2", goblet, new Vector3(17.4f, 3f, -12f), Vector3.left, 0f, 0f),
                ("Lining Cell 4", lining, new Vector3(-6f, 6f, 17.4f), Vector3.back, 0f, 0f),
                ("Ciliated Cell 2", ciliated, new Vector3(6f, 12f, 17.4f), Vector3.back, 0f, 0f),
                ("Lining Cell 5", lining, new Vector3(8f, 7f, -17.4f), Vector3.forward, 0f, 0f),
                ("Lining Cell 6", lining, new Vector3(-4f, 8f, -2f), Vector3.forward, 14f, 0.6f),
                ("Ciliated Cell 3", ciliated, new Vector3(5f, 5f, 4f), Vector3.left, -18f, 0.8f),
                ("Ciliated Cell 4", ciliated, new Vector3(0f, 13f, 8f), Vector3.right, 22f, 1f),
                ("Basal Cell 1", basal, new Vector3(0f, 3f, 17.4f), Vector3.back, 0f, 0f),
                ("Basal Cell 2", basal, new Vector3(17.4f, 13f, 2f), Vector3.left, 0f, 0f),
                ("Club Cell 1", club, new Vector3(-17.4f, 13f, -6f), Vector3.right, 0f, 0f),
                ("Club Cell 2", club, new Vector3(-10f, 4f, -17.4f), Vector3.forward, 0f, 0f),
            };
            foreach (var c in layout)
                HostCellObject(c.name, cells, c.pos, c.normal, c.type, c.type.receptor == ReceptorShape.Block ? block : c.type.receptor == ReceptorShape.Star ? star : wedge, mats, c.spin, c.bob);

            BuildImmuneCells(r, immune, InfectionRoomImmune);
            return spawn;
        }

        private struct ImmuneMaterials
        {
            public Material Body, Nucleus, Cone, Antibody;
        }

        /// <summary>Where a room's immune cells go, in the room's local space.</summary>
        private sealed class ImmuneLayout
        {
            public Vector3 Macrophage;
            public float MacrophageWander = 8f;
            /// <summary>Phase 17.2: the macrophage is the dust keeper, a boss in an air sac this wide (0: a normal one).</summary>
            public float BossArena;
            public Vector3[] HighPatrol, LowPatrol, ExtraPatrol;
            public Vector3 Entrance;
            public Vector3 CloudCentre, CloudSize;
        }

        private static readonly ImmuneLayout InfectionRoomImmune = new()
        {
            Macrophage = new Vector3(0f, 4f, 5f),
            HighPatrol = new Vector3[] { new(-13f, 12f, -12f), new(13f, 12f, -12f), new(13f, 12f, 12f), new(-13f, 12f, 12f) },
            LowPatrol = new Vector3[] { new(12f, 3f, 12f), new(12f, 3f, 0f), new(-12f, 3f, 0f), new(-12f, 3f, 12f) },
            ExtraPatrol = new Vector3[] { new(0f, 9f, -12f), new(10f, 7f, 0f), new(0f, 9f, 12f), new(-10f, 7f, 0f) },
            Entrance = new Vector3(0f, 9f, -15f),
            CloudCentre = new Vector3(0f, 9f, 0f),
            CloudSize = new Vector3(32f, 16f, 32f),
        };

        /// <summary>
        /// One macrophage, two neutrophils on patrol loops (either can be left out), one more that comes when the room
        /// is Alarmed, antibodies from day 5 and a T cell on day 7.
        /// </summary>
        private static void BuildImmuneCells(Transform room, ImmuneMaterials mats, ImmuneLayout at)
        {
            var group = new GameObject("Immune Cells").transform;
            group.SetParent(room, false);

            var macroEntry = new EncyclopediaEntry
            {
                id = "macrophage", title = "Macrophage",
                whatItIs = "A big white blood cell. Its name means \"big eater\".",
                whatItDoes = "It wanders through tissue and swallows germs, dead cells and anything else that shouldn't be there.",
                whatItMeansForYou = "It's slower than you, but it swallows whatever it touches. It loves copies: send a few its way and it stops to eat them.",
            };
            var neutroEntry = new EncyclopediaEntry
            {
                id = "neutrophil", title = "Neutrophil",
                whatItIs = "The most common white blood cell, and usually the first to arrive.",
                whatItDoes = "It patrols, rushes toward trouble and swallows germs. More arrive when the alarm goes up.",
                whatItMeansForYou = "It follows a fixed route, so learn it. When it's sure of you it glows yellow and shakes, a line shows where it will lunge, then it shoots along it: get off the line, or dash right before it goes for a perfect dodge. After a lunge it stalls, dizzy, with its lobed nucleus showing: ram it then for double damage. Crawling on tissue makes you harder to spot.",
            };

            if (at.BossArena > 0f)
            {
                // The lungs boss: the same look, four times the size, a little dustier.
                DustKeeper keeper = ImmuneCellObject<DustKeeper>("The Dust Keeper", group, at.Macrophage, Vector3.back, DustKeeperRadius,
                    new Color(0.8f, 0.74f, 0.6f), mats, lobes: 1);
                keeper.Configure("The dust keeper", macroEntry, DustKeeperRadius, room.TransformPoint(at.Macrophage), at.BossArena);
            }
            else
            {
                Macrophage macro = ImmuneCellObject<Macrophage>("Macrophage", group, at.Macrophage, Vector3.back, 1.3f,
                    new Color(0.86f, 0.84f, 0.7f), mats, lobes: 1);
                macro.Configure("Macrophage", macroEntry, 1.3f, at.MacrophageWander);
            }

            if (at.HighPatrol != null)
            {
                Neutrophil high = ImmuneCellObject<Neutrophil>("Neutrophil 1", group, at.HighPatrol[0], Vector3.right, 0.7f,
                    new Color(0.86f, 0.82f, 0.9f), mats, lobes: 3);
                high.Configure("Neutrophil", neutroEntry, 0.7f, Route(room, at.HighPatrol));
            }
            if (at.LowPatrol != null)
            {
                Neutrophil low = ImmuneCellObject<Neutrophil>("Neutrophil 2", group, at.LowPatrol[0], Vector3.back, 0.7f,
                    new Color(0.86f, 0.82f, 0.9f), mats, lobes: 3);
                low.Configure("Neutrophil", neutroEntry, 0.7f, Route(room, at.LowPatrol));
            }

            Neutrophil extra = ImmuneCellObject<Neutrophil>("Neutrophil (template)", group, at.Entrance, Vector3.forward, 0.7f,
                new Color(0.9f, 0.74f, 0.82f), mats, lobes: 3);
            extra.Configure("Neutrophil", neutroEntry, 0.7f, Route(room, at.ExtraPatrol));
            extra.gameObject.SetActive(false);

            var entrance = new GameObject("Immune Entrance").transform;
            entrance.SetParent(room, false);
            entrance.localPosition = at.Entrance;
            room.gameObject.AddComponent<Reinforcements>().Configure(extra, entrance, 1);

            // From day 5 the room fills with antibodies; on day 7 a T cell arrives and stays.
            room.gameObject.AddComponent<AntibodyCloud>().Configure(16, at.CloudCentre, at.CloudSize, mats.Antibody);
            var tEntry = new EncyclopediaEntry
            {
                id = "killer-t-cell", title = "Killer T cell",
                whatItIs = "A white blood cell trained to recognise one particular invader.",
                whatItDoes = "It checks the body's cells and destroys any that are infected with something it has learned to recognise.",
                whatItMeansForYou = "It destroys cells you've infected, sleeping ones too, but only ones opened by a spike the body has learned, and it only fights you while you wear a learned spike. Watch for its thin aiming line and step aside. Its weak spot is open while it checks one of your cells: hit it then to save the cell.",
            };
            TCell tCell = ImmuneCellObject<TCell>("T Cell (template)", group, at.Entrance, Vector3.forward, 0.75f,
                new Color(0.7f, 0.82f, 0.95f), mats, lobes: 1);
            tCell.ConfigureBase("Killer T cell", tEntry, 0.75f);
            tCell.gameObject.SetActive(false);
            room.gameObject.AddComponent<StageArrivals>().Configure(tCell, entrance, BodyStage.TCells, 1);
        }

        private static Vector3[] Route(Transform room, params Vector3[] local)
        {
            var world = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++) world[i] = room.TransformPoint(local[i]);
            return world;
        }

        private static T ImmuneCellObject<T>(string name, Transform parent, Vector3 localPos, Vector3 facing, float radius, Color calm,
            ImmuneMaterials mats, int lobes) where T : ImmuneAgent
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetLocalPositionAndRotation(localPos, Quaternion.LookRotation(facing, Vector3.up));
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            go.AddComponent<SphereCollider>().radius = radius;

            GameObject bodyGo = Primitive(PrimitiveType.Sphere, "Body", go.transform, Vector3.zero, Vector3.one * radius * 2f, mats.Body);
            Object.DestroyImmediate(bodyGo.GetComponent<Collider>());
            // A nucleus showing through: one big blob for the macrophage, three linked lobes for the neutrophil.
            for (int i = 0; i < lobes; i++)
            {
                float x = lobes == 1 ? 0f : (i - 1) * 0.28f;
                var lobe = Primitive(PrimitiveType.Sphere, $"Nucleus {i + 1}", bodyGo.transform, new Vector3(x, 0.12f, 0.18f),
                    Vector3.one * (lobes == 1 ? 0.45f : 0.3f), mats.Nucleus);
                Object.DestroyImmediate(lobe.GetComponent<Collider>());
            }
            // Front marker so you can tell which way it faces.
            var front = Primitive(PrimitiveType.Sphere, "Front", bodyGo.transform, new Vector3(0f, 0.05f, 0.47f), new Vector3(0.22f, 0.12f, 0.08f), mats.Nucleus);
            Object.DestroyImmediate(front.GetComponent<Collider>());

            var sight = new GameObject("Sight");
            sight.transform.SetParent(go.transform, false);
            var filter = sight.AddComponent<MeshFilter>();
            var mr = sight.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mats.Cone;
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;

            if (typeof(T) == typeof(Neutrophil) || typeof(T) == typeof(TCell))
            {
                // The line its lunge (14.3) or jab (14.5) will take, shown during the warning.
                var line = Primitive(PrimitiveType.Cube, "Lunge Line", go.transform, Vector3.zero, Vector3.one * 0.1f, mats.Cone);
                Object.DestroyImmediate(line.GetComponent<Collider>());
                var lineMr = line.GetComponent<MeshRenderer>();
                lineMr.shadowCastingMode = ShadowCastingMode.Off;
                lineMr.receiveShadows = false;
                lineMr.enabled = false;
            }

            T agent = go.AddComponent<T>();
            go.AddComponent<AgentLook>().Configure(agent, bodyGo.GetComponent<Renderer>(), filter, calm);
            return agent;
        }

        private static void HostCellObject(string name, Transform parent, Vector3 localPos, Vector3 normal, CellType type, Mesh shape,
            CellMaterials mats, float spin, float bob, Material breathRing = null, Material jackpotBody = null)
        {
            bool jackpot = jackpotBody != null;
            const float radius = 1.2f;
            var cell = new GameObject(name);
            cell.transform.SetParent(parent, false);
            cell.transform.SetLocalPositionAndRotation(localPos, Quaternion.LookRotation(normal, Vector3.up));
            var rb = cell.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            GameObject body = Primitive(PrimitiveType.Sphere, "Body", cell.transform, Vector3.zero, Vector3.one * radius * 2f, mats.Body);

            var receptor = new GameObject("Receptor").transform;
            receptor.SetParent(cell.transform, false);
            receptor.localPosition = new Vector3(0f, 0f, radius);
            Transform socket = Flat("Socket", receptor, shape, 0.02f, 0.55f, mats.Socket);
            Transform key = Flat("Key", receptor, shape, 0.06f, 0.42f, mats.Key);
            var dock = new GameObject("Dock Point").transform;
            dock.SetParent(receptor, false);
            dock.localPosition = new Vector3(1.0f, 0f, 0.85f);
            // A lung cell (18.1): a ring round the socket that opens wide on every breath in. A jackpot (18.2): three.
            int rings = breathRing == null ? 0 : jackpot ? JackpotMath.Rings : 1;
            for (int i = 0; i < rings; i++)
            {
                var ringGo = new GameObject(rings == 1 ? "Breath Ring" : $"Breath Ring {i + 1}");
                ringGo.transform.SetParent(receptor, false);
                ringGo.AddComponent<MeshFilter>();
                var mr = ringGo.AddComponent<MeshRenderer>();
                mr.sharedMaterial = breathRing;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                mr.receiveShadows = false;
                BreathRing ring = ringGo.AddComponent<BreathRing>();
                // Spaced so the three never touch, even wide open.
                if (jackpot) ring.Configure(i, 1f + 0.4f * i);
            }
            if (jackpot) body.GetComponent<Renderer>().sharedMaterial = jackpotBody;

            GameObject shield = Primitive(PrimitiveType.Sphere, "Shield", cell.transform, Vector3.zero, Vector3.one * radius * 2.7f, mats.Shield);
            Object.DestroyImmediate(shield.GetComponent<Collider>());

            HostCell hc = cell.AddComponent<HostCell>();
            hc.Configure(type, receptor, socket, key, dock, body.GetComponent<Renderer>(),
                socket.GetComponent<Renderer>(), shield, mats.Infected, mats.Key, mats.Burst, spin, bob);
            if (jackpot) hc.MakeJackpot();
        }

        /// <summary>The resting cells' looks: dim pink until lit, then mint with a soft glow round it.</summary>
        private sealed class RestingLook
        {
            public Material Unlit, Lit, Glow, Door;
        }

        private static RestingLook LoadRestingLook(Palette pal)
        {
            var look = new RestingLook
            {
                Unlit = GetMaterial("Greybox_RestingUnlit", new Color(0.66f, 0.46f, 0.55f), 0.5f),
                Lit = GetMaterial("Greybox_RestingLit", new Color(0.55f, 0.95f, 0.78f), 0.6f),
                Glow = GetMaterial("Greybox_RestingGlow", new Color(0.55f, 0.95f, 0.78f, 0.16f), 0.9f),
                Door = pal.Dark,
            };
            look.Lit.EnableKeyword("_EMISSION");
            look.Lit.SetColor("_EmissionColor", new Color(0.55f, 0.95f, 0.78f) * 0.7f);
            look.Lit.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            MakeTransparent(look.Glow);
            return look;
        }

        /// <summary>
        /// A resting cell (checkpoint) set into a wall: its centre at <paramref name="position"/>, its door facing
        /// <paramref name="facing"/> (into the open). Bigger and rounder than host cells, with a hexagon door.
        /// </summary>
        private static RestingCell RestingCellObject(string name, Transform parent, Vector3 position, Vector3 facing, RestingLook look)
        {
            const float radius = 1.5f;
            facing = facing.normalized;
            var go = new GameObject($"Resting Cell: {name}");
            go.transform.SetParent(parent, false);
            Vector3 up = Mathf.Abs(Vector3.Dot(facing, Vector3.up)) > 0.95f ? Vector3.forward : Vector3.up;
            go.transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing, up));
            GameObject body = Primitive(PrimitiveType.Sphere, "Body", go.transform, Vector3.zero, Vector3.one * radius * 2f, look.Unlit);
            var door = new GameObject("Door").transform;
            door.SetParent(go.transform, false);
            door.localPosition = new Vector3(0f, 0f, radius);
            Flat("Door Mark", door, GetPolygonMesh(6), 0.03f, 0.6f, look.Door);
            GameObject glow = Primitive(PrimitiveType.Sphere, "Glow", go.transform, Vector3.zero, Vector3.one * radius * 2.7f, look.Glow);
            Object.DestroyImmediate(glow.GetComponent<Collider>());
            glow.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            RestingCell cell = go.AddComponent<RestingCell>();
            cell.Configure("Resting cell", door, body.GetComponent<Renderer>(), look.Unlit, look.Lit, glow);
            return cell;
        }

        /// <summary>A resting cell half sunk into a round chamber's wall, in direction <paramref name="dir"/> from its centre.</summary>
        private static RestingCell RestingCellOnChamber(string name, Transform parent, Vector3 centre, float chamberRadius, Vector3 dir, RestingLook look)
        {
            dir = dir.normalized;
            return RestingCellObject(name, parent, centre + dir * (chamberRadius - 0.75f), -dir, look);
        }

        /// <summary>A flat polygon facing the parent's forward: the receptor socket and the spike key.</summary>
        private static Transform Flat(string name, Transform parent, Mesh mesh, float outward, float size, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, outward);
            go.transform.localScale = Vector3.one * size;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            return go.transform;
        }

        private static CellType CellTypeAsset(string asset, string displayName, ReceptorShape receptor, float wobble, float wobbleSpeed,
            float beatKick, float tolerance, float lockTime, float suspicionTime, string id, string title, string what, string does, string forYou)
        {
            var t = GetAsset<CellType>($"Cells/{asset}");
            t.displayName = displayName;
            t.receptor = receptor;
            t.wobbleAmplitude = wobble;
            t.wobbleSpeed = wobbleSpeed;
            t.beatKick = beatKick;
            t.fitTolerance = tolerance;
            t.lockTime = lockTime;
            t.suspicionTime = suspicionTime;
            t.entry = new EncyclopediaEntry { id = id, title = title, whatItIs = what, whatItDoes = does, whatItMeansForYou = forYou };
            EditorUtility.SetDirty(t);
            return t;
        }

        /// <summary>A flat regular polygon in the XY plane, one corner pointing up, facing +Z. Saved as an asset so scenes keep it.</summary>
        private static Mesh GetPolygonMesh(int corners)
        {
            string path = $"{GreyboxDir}/Receptor_{corners}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null) return existing;
            var verts = new Vector3[corners + 1];
            var normals = new Vector3[corners + 1];
            var tris = new int[corners * 3];
            normals[0] = Vector3.forward;
            for (int i = 0; i < corners; i++)
            {
                float a = Mathf.PI * 0.5f + i * Mathf.PI * 2f / corners;
                verts[i + 1] = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f);
                normals[i + 1] = Vector3.forward;
                // Wound so the face shows to someone looking at it from +Z.
                tris[i * 3] = 0;
                tris[i * 3 + 1] = i + 1;
                tris[i * 3 + 2] = (i + 1) % corners + 1;
            }
            var mesh = new Mesh { name = $"Receptor {corners}", vertices = verts, normals = normals, triangles = tris };
            mesh.RecalculateBounds();
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        private static void MakeTransparent(Material m)
        {
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", 0f);
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(m);
        }

        /// <summary>A block that the rhythm moves: kinematic body so the physics engine treats it as moving, not static.</summary>
        private static GameObject Mover(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat,
            PrimitiveType type = PrimitiveType.Cube)
        {
            GameObject go = Primitive(type, name, parent, localPos, size, mat);
            var rb = go.AddComponent<Rigidbody>();
            rb.isKinematic = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            return go;
        }

        private static void Marker(string name, Transform parent, Vector3 localPos, Vector3 normal, Material off, Material on)
        {
            var m = new GameObject($"Marker: {name}");
            m.transform.SetParent(parent, false);
            m.transform.SetLocalPositionAndRotation(localPos, Quaternion.FromToRotation(Vector3.up, normal));
            var trigger = m.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = 0.9f;
            var disc = Primitive(PrimitiveType.Cylinder, "Disc", m.transform, Vector3.zero, new Vector3(1.3f, 0.04f, 1.3f), off);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            m.AddComponent<TouchMarker>().Configure(disc.GetComponent<Renderer>(), on);
        }

        private static GameObject Block(string name, Transform parent, Vector3 localPos, Vector3 size, Material mat)
        {
            GameObject go = Primitive(PrimitiveType.Cube, name, parent, localPos, size, mat);
            go.isStatic = true;
            return go;
        }

        private static GameObject Primitive(PrimitiveType type, string name, Transform parent, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = mat;
            // Visual-only parts of the player must not collide; callers that need a collider add their own.
            if (parent != null && parent.GetComponentInParent<SwimController>() != null)
                Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        private static Material GetMaterial(string name, Color color, float smoothness, string shader = "Universal Render Pipeline/Lit")
        {
            string path = $"{GreyboxDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null && mat.shader.name != shader) mat.shader = Shader.Find(shader);
            if (mat == null)
            {
                mat = new Material(Shader.Find(shader));
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Texture2D GetGridTexture()
        {
            string path = $"{GreyboxDir}/Greybox_Grid.png";
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (existing != null) return existing;
            const int size = 64;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool line = x < 2 || y < 2;
                bool minor = x == 32 || y == 32;
                float g = line ? 0.72f : minor ? 0.9f : 1f;
                tex.SetPixel(x, y, new Color(g, g, g, 1f));
            }
            System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.anisoLevel = 4;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static T GetAsset<T>(string name) where T : ScriptableObject
        {
            string path = $"{DataDir}/{name}.asset";
            var s = AssetDatabase.LoadAssetAtPath<T>(path);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(s, path);
            return s;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
