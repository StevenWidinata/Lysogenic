using System.Collections.Generic;
using System.IO;
using Lysogenic.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 19.3: style frames. Two staged scenes, an airway and an air sac, made only to be looked at: real scale and
    /// the real kit and materials, but laid out like a shot, with the virus, host cells and a threat in frame. The real
    /// lungs carry shot markers too, so the same look can be checked where it's played. "Shoot Style Frames" renders
    /// every "Shot:" marker in these scenes to docs/art/frames at 1920x1080. Not part of the game build.
    /// </summary>
    public static partial class SandboxBuilder
    {
        public const string StyleAirwayScene = "Assets/_Project/Scenes/StyleFrame_Airway.unity";
        public const string StyleAirSacsScene = "Assets/_Project/Scenes/StyleFrame_AirSacs.unity";
        private const string FramesDir = "docs/art/frames";
        private const string ShotPrefix = "Shot: ";
        private const float ShotFov = 55f;

        [MenuItem("Lysogenic/Rebuild Style Frames")]
        public static void BuildStyleFrames()
        {
            BuildAirwayFrame();
            BuildAirSacsFrame();
            BuildCharactersFrame();
        }

        // ---------------------------------------------------------------- the airway

        private static void BuildAirwayFrame()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BuildBodyRhythm();
            AddZoneLook(LungsLook);

            var root = new GameObject("Style Frame: Airway").transform;
            Material airway = GetMaterial("Greybox_Airway", Color.white, 0.55f);
            Material cartilage = GetMaterial("Tissue_Cartilage", Color.white, 0.7f);
            Material cilia = GetMaterial("Greybox_Cilia", new Color(0.86f, 0.8f, 0.74f), 0.3f);
            cilia.SetTexture("_BaseMap", GetStripeTexture());
            Material mucus = GetMaterial("Greybox_Mucus", new Color(0.8f, 0.84f, 0.46f, 0.72f), 0.9f);
            MakeTransparent(mucus);

            // A stretch of trachea at its real width that bends away and down, so the far end sinks into the fog.
            Vector3[] points = { new(0f, 0f, 6f), new(0f, 0f, -12f), new(2.5f, -3f, -26f), new(7f, -9f, -38f), new(10f, -16f, -48f) };
            ProceduralTube tube = StagedTube("Trachea", root, points, TracheaRadius, airway);

            // The cast: the virus just ahead of the camera, cells on the floor, mucus creeping up from beyond them.
            var avoid = new List<Vector3>();
            Vector3 down = Vector3.down, right = Vector3.right;
            Vector3 virus = TubeInside(tube, 10f, (down * 0.35f - right * 0.5f), 1.6f);
            Vector3 cellA = TubeWallToward(tube, 15f, down + right * 0.7f, 0.35f);
            Vector3 cellB = TubeWallToward(tube, 19.5f, down - right * 0.4f, 0.35f);
            Vector3 infected = TubeWallToward(tube, 24f, down + right * 0.15f, 0.35f);
            avoid.AddRange(new[] { virus, cellA, cellB, infected });

            // Swimming up towards the camera, turned a little so its face and its trailing legs both show.
            Vector3 airwayCamera = tube.Path.Evaluate(3.5f).Position + Vector3.up * 1.4f - right * 0.6f;
            DisplayVirus(root, virus, airwayCamera, Quaternion.Euler(-12f, -32f, 8f), 1.6f, pal);
            WallCell("Host Cell", root, tube, 15f, cellA, pal.Cells.Body, 1.7f, 20f);
            WallCell("Host Cell (2)", root, tube, 19.5f, cellB, pal.Cells.Body, 1.5f, -35f);
            WallCell("Infected Cell", root, tube, 24f, infected, pal.Cells.Infected, 1.6f, 60f);

            var hazards = new GameObject("Hazards").transform;
            hazards.SetParent(root, false);
            Cilia("Cilia", hazards, tube, 8f, 40f, TubeAngle(tube, 20f, down - right * 0.9f), cilia);
            Cilia("Cilia (2)", hazards, tube, 12f, 40f, TubeAngle(tube, 20f, -down + right * 0.4f), cilia);
            Mucus("Mucus", hazards, tube, 27.5f, TubeAngle(tube, 27.5f, down - right * 0.75f), mucus);
            avoid.Add(TubeWallToward(tube, 27.5f, down - right * 0.75f, 0f));

            var dressing = new GameObject("Dressing").transform;
            dressing.SetParent(root, false);
            DressAirway(tube, dressing, cartilage, airway, avoid, new System.Random(1931), 2.6f, 1f, 3f);

            TubePath.Sample from = tube.Path.Evaluate(3.5f);
            ShotMarker("Airway", root, from.Position + Vector3.up * 1.4f - right * 0.6f,
                tube.Path.Evaluate(17f).Position + Vector3.down * 1.8f);
            ShotMarker("Airway Low", root, TubeInside(tube, 6f, down + right * 0.2f, 2.6f),
                tube.Path.Evaluate(22f).Position + Vector3.down * 0.5f);

            EditorSceneManager.SaveScene(scene, StyleAirwayScene);
            Debug.Log("[Lysogenic] Style frame scene rebuilt: airway.");
        }

        // ---------------------------------------------------------------- the air sacs

        private static void BuildAirSacsFrame()
        {
            Palette pal = LoadPalette();
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BuildBodyRhythm();
            AddZoneLook(LungsLook);

            var root = new GameObject("Style Frame: Air Sacs").transform;
            Material sacMat = GetMaterial("Greybox_AirSacs", Color.white, 0.6f);
            Material airway = GetMaterial("Greybox_Airway", Color.white, 0.55f);
            Material alveoli = GetMaterial("Tissue_Alveoli", Color.white, 0.65f);
            Material cartilage = GetMaterial("Tissue_Cartilage", Color.white, 0.7f);
            Material bacterium = GetMaterial("Greybox_Bacterium", ZoneLook.Hex(0x3D999E), 0.6f);

            // A chamber the size of the right air sacs, entered from a bronchus behind the camera.
            const float radius = 13f;
            Vector3 entry = new Vector3(0f, 0.25f, 1f).normalized;
            JunctionChamber chamber = Junction("Air Sacs", root, Vector3.zero, radius, sacMat,
                Port(entry, BronchusRadius, JunctionChamber.PortFlow.In));
            ProceduralTube bronchus = StagedTube("Bronchus", root,
                new[] { entry * 26f, entry * 18f, Mouth(Vector3.zero, radius, entry, BronchusRadius) }, BronchusRadius, airway);

            // The cast: the virus coming in, three cells on the floor, and the macrophage between them and the virus,
            // reaching for a bacterium.
            Vector3 virus = entry * (radius - 3f) + Vector3.down * 0.9f + Vector3.left * 2.4f;
            Vector3 cellA = SacWall(radius, new Vector3(-0.35f, -1f, -0.2f));
            Vector3 cellB = SacWall(radius, new Vector3(0.45f, -1f, -0.45f));
            Vector3 cellC = SacWall(radius, new Vector3(-0.1f, -0.75f, -0.9f));
            Vector3 macrophage = new Vector3(3f, -3.2f, 0.5f);
            var avoid = new List<Vector3> { virus, cellA, cellB, cellC, macrophage, entry * radius };

            Vector3 sacsCamera = entry * (radius + 0.5f) + Vector3.up * 1.2f + Vector3.left * 0.5f;
            DisplayVirus(root, virus, sacsCamera, Quaternion.Euler(-8f, 38f, -6f), 1.6f, pal);
            SacCell("Host Cell", root, cellA, pal.Cells.Body, 2f, 10f);
            SacCell("Host Cell (2)", root, cellB, pal.Cells.Body, 1.8f, 80f);
            SacCell("Infected Cell", root, cellC, pal.Cells.Infected, 2.1f, 140f);
            Macrophage(root, macrophage, cellB + Vector3.up * 1.5f, pal, bacterium);

            var dressing = new GameObject("Dressing").transform;
            dressing.SetParent(root, false);
            DressChamber(chamber, dressing, alveoli, avoid, new System.Random(1932), 60, null);
            DressAirway(bronchus, dressing, cartilage, airway, avoid, new System.Random(1933), 2.4f, 1f, 1f);

            ShotMarker("Air Sacs", root, entry * (radius + 0.5f) + Vector3.up * 1.2f + Vector3.left * 0.5f, new Vector3(1f, -4f, -3f));

            EditorSceneManager.SaveScene(scene, StyleAirSacsScene);
            Debug.Log("[Lysogenic] Style frame scene rebuilt: air sacs.");
        }

        /// <summary>
        /// A macrophage in grey-box: a big soft body with its nucleus, and three thick arms (pseudopods), one of them
        /// stretched out towards <paramref name="reachFor"/> where a bacterium is about to be swallowed.
        /// </summary>
        private static void Macrophage(Transform parent, Vector3 at, Vector3 reachFor, Palette pal, Material bacterium)
        {
            var go = new GameObject("Macrophage").transform;
            go.SetParent(parent, false);
            go.position = at;
            // A big, ruffled body (about twice the virus's height), its nucleus showing through on the near side.
            Shape(PrimitiveType.Sphere, "Body", go, at, new Vector3(6.2f, 5f, 5.8f), pal.Immune.Body);
            var rng = new System.Random(17);
            for (int i = 0; i < 9; i++)
            {
                Vector3 d = RandomDirection(rng);
                float s = 1.4f + (float)rng.NextDouble() * 1.4f;
                Shape(PrimitiveType.Sphere, $"Ruffle {i + 1}", go, at + Vector3.Scale(d, new Vector3(2.8f, 2.2f, 2.6f)),
                    new Vector3(s, s * 0.8f, s), pal.Immune.Body);
            }
            Shape(PrimitiveType.Sphere, "Nucleus", go, at + new Vector3(-0.9f, 0.6f, 1.6f), new Vector3(2.2f, 1.6f, 1.9f), pal.Immune.Nucleus);

            // Pseudopods: the longest stretched at its prey, the rest splayed low and wide, feeling along the floor.
            Vector3 toPrey = reachFor - at;
            Vector3[] arms =
            {
                toPrey.normalized, new Vector3(-0.9f, -0.35f, 0.3f).normalized, new Vector3(0.85f, -0.4f, 0.4f).normalized,
                new Vector3(-0.3f, -0.5f, -0.9f).normalized, new Vector3(0.6f, 0.1f, -0.8f).normalized,
            };
            float[] lengths = { toPrey.magnitude - 1.5f, 4.2f, 3.6f, 3.8f, 3f };
            for (int i = 0; i < arms.Length; i++)
            {
                float len = Mathf.Max(2.5f, lengths[i]);
                float w = i == 0 ? 1.3f : 1f;
                GameObject arm = Shape(PrimitiveType.Capsule, $"Arm {i + 1}", go, at + arms[i] * (len * 0.5f + 1.8f),
                    new Vector3(w, len * 0.5f + 0.8f, w * 0.9f), pal.Immune.Body);
                arm.transform.rotation = Quaternion.FromToRotation(Vector3.up, arms[i]);
                // A blunt, splayed tip.
                Shape(PrimitiveType.Sphere, $"Arm {i + 1} Tip", go, at + arms[i] * (len + 2.2f), Vector3.one * (w * 1.35f), pal.Immune.Body);
            }
            Vector3 prey = at + toPrey.normalized * (toPrey.magnitude + 0.9f);
            Shape(PrimitiveType.Capsule, "Bacterium", go, prey, new Vector3(0.7f, 0.9f, 0.7f), bacterium)
                .transform.rotation = Quaternion.Euler(20f, 0f, 70f);
            Shape(PrimitiveType.Capsule, "Bacterium (2)", go, prey + new Vector3(1.6f, 0.9f, 0.4f), new Vector3(0.6f, 0.8f, 0.6f), bacterium)
                .transform.rotation = Quaternion.Euler(-30f, 40f, 15f);
        }

        // ---------------------------------------------------------------- helpers

        /// <summary>A tube for a staged scene: the real mesh and material, nothing that moves you.</summary>
        private static ProceduralTube StagedTube(string name, Transform parent, Vector3[] points, float radius, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            go.AddComponent<MeshCollider>();
            var radii = new float[points.Length];
            for (int i = 0; i < radii.Length; i++) radii[i] = radius;
            ProceduralTube tube = go.AddComponent<ProceduralTube>();
            tube.Configure(points, radii, loop: false);
            go.isStatic = true;
            return tube;
        }

        private static Vector3 TubeAcross(ProceduralTube tube, float along, Vector3 toward)
        {
            Vector3 t = tube.Path.Evaluate(along).Tangent;
            Vector3 d = Vector3.ProjectOnPlane(toward, t);
            return d.sqrMagnitude < 1e-4f ? tube.Path.Evaluate(along).Normal : d.normalized;
        }

        /// <summary>A point on the wall <paramref name="along"/> m down the tube, on the side facing <paramref name="toward"/>.</summary>
        private static Vector3 TubeWallToward(ProceduralTube tube, float along, Vector3 toward, float inset)
        {
            TubePath.Sample s = tube.Path.Evaluate(along);
            return s.Position + TubeAcross(tube, along, toward) * (s.Radius - inset);
        }

        /// <summary>A point inside the tube, <paramref name="fromWall"/> m in from the wall on that side.</summary>
        private static Vector3 TubeInside(ProceduralTube tube, float along, Vector3 toward, float fromWall)
        {
            TubePath.Sample s = tube.Path.Evaluate(along);
            return s.Position + TubeAcross(tube, along, toward) * (s.Radius - fromWall);
        }

        /// <summary>The angle round the tube (as <see cref="TubeDir"/> measures it) of the side facing <paramref name="toward"/>.</summary>
        private static float TubeAngle(ProceduralTube tube, float along, Vector3 toward)
        {
            TubePath.Sample s = tube.Path.Evaluate(along);
            Vector3 d = TubeAcross(tube, along, toward);
            return Mathf.Atan2(Vector3.Dot(d, s.Binormal), Vector3.Dot(d, s.Normal)) * Mathf.Rad2Deg;
        }

        private static void WallCell(string name, Transform parent, ProceduralTube tube, float along, Vector3 at, Material mat,
            float size, float spin)
        {
            Vector3 inward = (tube.Path.Evaluate(along).Position - at).normalized;
            GameObject cell = Model("LD_CellBlob", parent, at, Quaternion.FromToRotation(Vector3.up, inward) * Quaternion.Euler(0f, spin, 0f), mat);
            cell.name = name;
            cell.transform.localScale = Vector3.one * size;
        }

        private static Vector3 SacWall(float radius, Vector3 dir) => dir.normalized * (radius - 0.4f);

        private static void SacCell(string name, Transform parent, Vector3 at, Material mat, float size, float spin)
        {
            Vector3 inward = -at.normalized;
            GameObject cell = Model("LD_CellBlob", parent, at, Quaternion.FromToRotation(Vector3.up, inward) * Quaternion.Euler(0f, spin, 0f), mat);
            cell.name = name;
            cell.transform.localScale = Vector3.one * size;
        }

        /// <summary>A named camera spot for the shooter: an empty object looking at <paramref name="lookAt"/>.</summary>
        private static void ShotMarker(string name, Transform parent, Vector3 pos, Vector3 lookAt)
        {
            var go = new GameObject(ShotPrefix + name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(lookAt - pos, Vector3.up));
        }

        // ---------------------------------------------------------------- the shooter

        [MenuItem("Lysogenic/Shoot Style Frames")]
        public static void ShootStyleFrames()
        {
            Directory.CreateDirectory(FramesDir);
            var written = new List<string>();
            foreach (string path in new[] { StyleAirwayScene, StyleAirSacsScene, StyleCharactersScene, ProjectSetup.LungsScene })
                written.AddRange(ShootScene(path, 1920, 1080));
            Debug.Log($"[Lysogenic] Style frames written: {string.Join(", ", written)}");
        }

        /// <summary>Render every shot marker in one scene. The scene is opened fresh and never saved.</summary>
        public static List<string> ShootScene(string scenePath, int width, int height)
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            var written = new List<string>();
            // A zone scene has no light of its own: in play it lies on top of the Game scene, whose key light the zone's
            // look then sets. Shot alone, it gets the same light here (in the open scene only, which is never saved).
            bool hasKey = false;
            foreach (Light l in Object.FindObjectsByType<Light>(FindObjectsInactive.Exclude)) hasKey |= l.type == LightType.Directional;
            if (!hasKey) SetupAtmosphere();
            ZoneLook look = Object.FindAnyObjectByType<ZoneLook>();
            if (look != null)
            {
                look.Apply();
                look.ApplySceneSettings();
            }

            var camGo = new GameObject("Style Frame Camera") { hideFlags = HideFlags.DontSave };
            var cam = camGo.AddComponent<Camera>();
            cam.enabled = false;
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = ShotFov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            EnablePostProcessing(cam);

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            string sceneName = Path.GetFileNameWithoutExtension(scenePath).Replace("StyleFrame_", "").Replace("Zone_", "game-");
            foreach (GameObject go in scene.GetRootGameObjects())
            {
                foreach (Transform t in go.GetComponentsInChildren<Transform>(true))
                {
                    if (!t.name.StartsWith(ShotPrefix)) continue;
                    cam.transform.SetPositionAndRotation(t.position, t.rotation);
                    cam.targetTexture = rt;
                    cam.Render();
                    RenderTexture.active = rt;
                    tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                    tex.Apply();
                    RenderTexture.active = null;
                    string file = $"{FramesDir}/{sceneName.ToLowerInvariant()}-{t.name.Substring(ShotPrefix.Length).ToLowerInvariant().Replace(' ', '-')}.png";
                    File.WriteAllBytes(file, tex.EncodeToPNG());
                    written.Add(file);
                }
            }
            cam.targetTexture = null;
            Object.DestroyImmediate(camGo);
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
            return written;
        }
    }
}
