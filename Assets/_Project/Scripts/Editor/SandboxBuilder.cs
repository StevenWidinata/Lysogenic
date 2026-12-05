using Lysogenic.Cameras;
using Lysogenic.Dev;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Builds the Phase 3 grey-box: a looping vessel with a current, a swimming player, rideable red blood cells
    /// and one side jet. Rebuild any time from Lysogenic > Rebuild Sandbox; the tube's shape lives in Points/Radii below.
    /// </summary>
    public static class SandboxBuilder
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

        /// <summary>Command line: rebuild the sandbox, then make the WebGL build.</summary>
        public static void BuildAndExport()
        {
            Build();
            ProjectSetup.BuildWebGL();
        }

        [MenuItem("Lysogenic/Rebuild Sandbox")]
        public static void Build()
        {
            EnsureFolder("Assets/_Project/Art", "Greybox");
            Material tubeMat = GetMaterial("Greybox_Tube", new Color(0.62f, 0.6f, 0.6f), 0.35f);
            // A faint grid on the vessel wall so speed and direction read at a glance.
            tubeMat.SetTexture("_BaseMap", GetGridTexture());
            tubeMat.SetTextureScale("_BaseMap", new Vector2(10f, 8f));
            Material playerMat = GetMaterial("Greybox_Player", new Color(0.92f, 0.92f, 0.9f), 0.5f);
            Material darkMat = GetMaterial("Greybox_Dark", new Color(0.12f, 0.12f, 0.13f), 0.6f);
            Material cellMat = GetMaterial("Greybox_Cell", new Color(0.78f, 0.74f, 0.74f), 0.45f);
            Material jetMat = GetMaterial("Greybox_Jet", new Color(0.5f, 0.55f, 0.6f), 0.2f);
            SwimSettings swim = GetSwimSettings();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Light and atmosphere: soft key light, flat ambient, fog so distance reads inside the tube.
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

            // The vessel.
            var tubeGo = new GameObject("Vessel");
            tubeGo.AddComponent<MeshFilter>();
            tubeGo.AddComponent<MeshRenderer>().sharedMaterial = tubeMat;
            tubeGo.AddComponent<MeshCollider>();
            var tube = tubeGo.AddComponent<ProceduralTube>();
            tube.Configure(Points, Radii);
            tubeGo.isStatic = true;

            // Camera first, so the player can be pointed at it.
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 200f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = RenderSettings.fogColor;
            cam.fieldOfView = 65f;
            camGo.AddComponent<AudioListener>();

            // Player: sphere collider body, visual child with eyes for facing and four legs.
            TubePath.Sample start = tube.Path.Evaluate(2f);
            var player = new GameObject("Player");
            player.transform.SetPositionAndRotation(start.Position, Quaternion.LookRotation(start.Tangent));
            var body = player.AddComponent<Rigidbody>();
            body.mass = 1f;
            var sphere = player.AddComponent<SphereCollider>();
            sphere.radius = 0.45f;
            var controller = player.AddComponent<SwimController>();
            controller.Configure(swim, camGo.transform);

            var visual = new GameObject("Visual");
            visual.transform.SetParent(player.transform, false);
            Primitive(PrimitiveType.Sphere, "Body", visual.transform, Vector3.zero, Vector3.one * 0.9f, playerMat);
            Primitive(PrimitiveType.Sphere, "Eye L", visual.transform, new Vector3(-0.17f, 0.1f, 0.38f), Vector3.one * 0.16f, darkMat);
            Primitive(PrimitiveType.Sphere, "Eye R", visual.transform, new Vector3(0.17f, 0.1f, 0.38f), Vector3.one * 0.16f, darkMat);
            Primitive(PrimitiveType.Cylinder, "Spike", visual.transform, new Vector3(0f, 0.55f, 0f), new Vector3(0.06f, 0.15f, 0.06f), darkMat);
            var legs = new Transform[4];
            Vector3[] hips = { new(0.18f, -0.2f, -0.25f), new(-0.18f, -0.2f, -0.25f), new(0.18f, 0.12f, -0.3f), new(-0.18f, 0.12f, -0.3f) };
            for (int i = 0; i < 4; i++)
            {
                var hip = new GameObject($"Leg {i + 1}");
                hip.transform.SetParent(visual.transform, false);
                hip.transform.localPosition = hips[i];
                // capsule pointing along the hip's local +Z, so rotating the hip swings the leg
                Primitive(PrimitiveType.Capsule, "Fiber", hip.transform, new Vector3(0f, 0f, 0.32f), new Vector3(0.09f, 0.32f, 0.09f), darkMat)
                    .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                legs[i] = hip.transform;
            }
            visual.AddComponent<SwimmerVisual>().Configure(controller, legs);

            camGo.AddComponent<ThirdPersonCamera>().Configure(player.transform, body);
            camGo.transform.SetPositionAndRotation(start.Position - start.Tangent * 4.5f + Vector3.up, Quaternion.LookRotation(start.Tangent));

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
                var disc = Primitive(PrimitiveType.Cylinder, "Disc", rbc.transform, Vector3.zero, new Vector3(1.5f, 0.2f, 1.5f), cellMat);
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
            Primitive(PrimitiveType.Cylinder, "Vent", jet.transform, new Vector3(0f, 0f, -4.2f), new Vector3(3f, 0.25f, 3f), jetMat)
                .transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            new GameObject("Dev Overlay").AddComponent<DevOverlay>().Configure(controller);

            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[Lysogenic] Sandbox rebuilt: vessel {tube.Path.Length:0} m long.");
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

        private static Material GetMaterial(string name, Color color, float smoothness)
        {
            string path = $"{GreyboxDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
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

        private static SwimSettings GetSwimSettings()
        {
            string path = $"{DataDir}/SwimSettings.asset";
            var s = AssetDatabase.LoadAssetAtPath<SwimSettings>(path);
            if (s != null) return s;
            s = ScriptableObject.CreateInstance<SwimSettings>();
            AssetDatabase.CreateAsset(s, path);
            return s;
        }

        private static void EnsureFolder(string parent, string name)
        {
            if (!AssetDatabase.IsValidFolder($"{parent}/{name}")) AssetDatabase.CreateFolder(parent, name);
        }
    }
}
