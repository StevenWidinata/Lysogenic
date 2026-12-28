using System.IO;
using Lysogenic.Core;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// One-time project setup (Phase 2) and the WebGL build used to check every phase.
    /// Menu: Lysogenic > ...  Command line: -executeMethod Lysogenic.EditorTools.ProjectSetup.RunFromCommandLine
    /// </summary>
    public static class ProjectSetup
    {
        private const string Root = "Assets/_Project";
        private const string ScenesDir = Root + "/Scenes";
        private const string BootScene = ScenesDir + "/Boot.unity";
        private const string SandboxScene = ScenesDir + "/Sandbox.unity";
        public const string GameScene = ScenesDir + "/Game.unity";
        public const string BloodstreamScene = ScenesDir + "/Zone_Bloodstream.unity";
        public const string LungsScene = ScenesDir + "/Zone_Lungs.unity";
        public const string HeartScene = ScenesDir + "/Zone_Heart.unity";
        public const string StomachScene = ScenesDir + "/Zone_Stomach.unity";
        public const string IntestinesScene = ScenesDir + "/Zone_Intestines.unity";
        public const string LiverScene = ScenesDir + "/Zone_Liver.unity";
        public const string KidneysScene = ScenesDir + "/Zone_Kidneys.unity";
        public const string BrainScene = ScenesDir + "/Zone_Brain.unity";
        public const string TitleScene = ScenesDir + "/Title.unity";
        private const string InputAsset = Root + "/Settings/Input/LysogenicInput.inputactions";
        private const string WebGLBuildDir = "Builds/WebGL";
        /// <summary>The most the browser build should ask a player to download, in MB.</summary>
        private const float DownloadBudget = 15f;

        private static readonly string[] Folders =
        {
            "Scripts", "Prefabs", "Scenes", "Art", "Audio", "Data", "Settings"
        };

        [MenuItem("Lysogenic/Run Project Setup")]
        public static void Run()
        {
            CreateFolders();
            MoveTemplateAssets();
            ApplyEditorSettings();
            ApplyInputSettings();
            CreateScenes();
            ApplyPlayerSettings();
            AssetDatabase.SaveAssets();
            Debug.Log("[Lysogenic] Project setup finished.");
        }

        [MenuItem("Lysogenic/Build WebGL")]
        public static void BuildWebGL()
        {
            ApplyWebReleaseSettings();
            var options = new BuildPlayerOptions
            {
                // The game: boot, the persistent Game scene and its zones. The Sandbox stays editor-only.
                scenes = new[] { BootScene, GameScene, BloodstreamScene, LungsScene, HeartScene, StomachScene, IntestinesScene, LiverScene, KidneysScene, BrainScene, TitleScene },
                locationPathName = WebGLBuildDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            BuildSummary s = report.summary;
            Debug.Log($"[Lysogenic] WebGL build {s.result}: {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, {s.totalTime.TotalSeconds:0}s");
            ReportDownload();
            if (Application.isBatchMode && s.result != BuildResult.Succeeded)
                EditorApplication.Exit(1);
        }

        /// <summary>
        /// The browser build's release settings (Phase 23.1), set by every release build so nothing left over from a dev
        /// build ships: until then the game went out with full stack-trace exceptions. The code optimization lives in
        /// Library, not in the project, so it has to be set here too. LYSO_WASM (RuntimeSpeedLTO, DiskSize...) tries another.
        /// </summary>
        public static void ApplyWebReleaseSettings()
        {
            if (!Lysogenic.Game.Feedback.Available)
                Debug.LogWarning("[Lysogenic] No feedback form: Resources/feedback-link.txt has no address, so the feedback buttons are hidden (docs/playtest/README.md).");
            NamedBuildTarget web = NamedBuildTarget.WebGL;
            // Damaged saves and key bindings are caught, so exceptions the game throws have to work; nothing more.
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            // Chrome 95, Firefox 100, Safari 16.4 and up (what Unity hands the linker): smaller, faster code with cheap exceptions and SIMD.
            PlayerSettings.WebGL.wasm2023 = true;
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.SetManagedStrippingLevel(web, ManagedStrippingLevel.High);
            PlayerSettings.stripUnusedMeshComponents = true;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            // The page's own loading drawing does this job (Phase 23.2). Unity Personal may turn the splash off since Unity 6.
            PlayerSettings.SplashScreen.show = false;
            PlayerSettings.SplashScreen.showUnityLogo = false;
            string pick = System.Environment.GetEnvironmentVariable("LYSO_WASM");
            bool speed = pick != null && pick.StartsWith("Runtime");
            PlayerSettings.SetIl2CppCodeGeneration(web, speed ? Il2CppCodeGeneration.OptimizeSpeed : Il2CppCodeGeneration.OptimizeSize);
#if UNITY_WEBGL
            var wasm = UnityEditor.WebGL.WasmCodeOptimization.DiskSizeLTO;
            if (!string.IsNullOrEmpty(pick)) System.Enum.TryParse(pick, out wasm);
            UnityEditor.WebGL.UserBuildSettings.codeOptimization = wasm;
            Debug.Log($"[Lysogenic] Web code optimization: {UnityEditor.WebGL.UserBuildSettings.codeOptimization}");
#endif
            AssetDatabase.SaveAssets();
        }

        /// <summary>What a player downloads, file by file, against the budget.</summary>
        private static void ReportDownload()
        {
            string dir = WebGLBuildDir + "/Build";
            if (!Directory.Exists(dir)) return;
            long total = 0;
            foreach (string f in Directory.GetFiles(dir))
            {
                long size = new FileInfo(f).Length;
                total += size;
                Debug.Log($"[Lysogenic] download {Path.GetFileName(f)}: {size / (1024f * 1024f):0.00} MB");
            }
            float mb = total / (1024f * 1024f);
            if (mb > DownloadBudget) Debug.LogWarning($"[Lysogenic] download {mb:0.0} MB is over the {DownloadBudget:0} MB budget.");
            else Debug.Log($"[Lysogenic] download {mb:0.0} MB, inside the {DownloadBudget:0} MB budget.");
        }

        /// <summary>A development build with stack traces, for chasing browser-only errors.</summary>
        public static void BuildWebGLDev()
        {
            WebGLExceptionSupport was = PlayerSettings.WebGL.exceptionSupport;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.FullWithStacktrace;
            BuildReport report;
            try
            {
                report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
                {
                    scenes = new[] { BootScene, GameScene, BloodstreamScene, LungsScene, HeartScene, StomachScene, IntestinesScene, LiverScene, KidneysScene, BrainScene, TitleScene },
                    locationPathName = "Builds/WebGLDev",
                    target = BuildTarget.WebGL,
                    options = BuildOptions.Development
                });
            }
            finally { PlayerSettings.WebGL.exceptionSupport = was; }
            Debug.Log($"[Lysogenic] WebGL dev build {report.summary.result}");
        }

        public static void RunFromCommandLine()
        {
            Run();
            BuildWebGL();
        }

        private static void CreateFolders()
        {
            if (!AssetDatabase.IsValidFolder(Root))
                AssetDatabase.CreateFolder("Assets", "_Project");
            foreach (string f in Folders)
                if (!AssetDatabase.IsValidFolder($"{Root}/{f}"))
                    AssetDatabase.CreateFolder(Root, f);
        }

        // The URP template ships its render settings in Assets/Settings and a sample scene.
        // Moving with AssetDatabase keeps GUIDs, so the graphics settings keep pointing at them.
        private static void MoveTemplateAssets()
        {
            if (AssetDatabase.IsValidFolder("Assets/Settings") && !AssetDatabase.IsValidFolder(Root + "/Settings/Rendering"))
            {
                string err = AssetDatabase.MoveAsset("Assets/Settings", Root + "/Settings/Rendering");
                if (!string.IsNullOrEmpty(err)) Debug.LogError("[Lysogenic] Move render settings: " + err);
            }
            if (AssetDatabase.IsValidFolder("Assets/Scenes"))
                AssetDatabase.DeleteAsset("Assets/Scenes");
            if (File.Exists("Assets/InputSystem_Actions.inputactions"))
                AssetDatabase.DeleteAsset("Assets/InputSystem_Actions.inputactions");
        }

        private static void ApplyEditorSettings()
        {
            EditorSettings.serializationMode = SerializationMode.ForceText;
            VersionControlSettings.mode = "Visible Meta Files";
            EditorSettings.enterPlayModeOptionsEnabled = true;
            EditorSettings.enterPlayModeOptions = EnterPlayModeOptions.DisableDomainReload;
        }

        private static void ApplyInputSettings()
        {
            AssetDatabase.ImportAsset(InputAsset, ImportAssetOptions.ForceUpdate);
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputAsset);
            if (actions == null)
            {
                Debug.LogError("[Lysogenic] Input actions not found at " + InputAsset);
                return;
            }
            InputSystem.actions = actions;
        }

        private static void CreateScenes()
        {
            // Boot: empty except the loader.
            Scene boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Boot").AddComponent<Boot>();
            EditorSceneManager.SaveScene(boot, BootScene);

            // Sandbox: grey-box test space for the prototype phases.
            Scene sandbox = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            Camera cam = Camera.main;
            if (cam != null)
            {
                cam.transform.SetPositionAndRotation(new Vector3(0f, 3f, -8f), Quaternion.Euler(15f, 0f, 0f));
                cam.clearFlags = CameraClearFlags.SolidColor;
                cam.backgroundColor = new Color(0.16f, 0.07f, 0.07f); // deep body red, a nod to the backlit art rule
            }
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Floor";
            floor.transform.localScale = new Vector3(4f, 1f, 4f);
            var virus = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            virus.name = "Virus (placeholder)";
            virus.transform.position = new Vector3(0f, 0.5f, 0f);
            var cell = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cell.name = "Cell (placeholder)";
            cell.transform.position = new Vector3(3f, 1.5f, 4f);
            cell.transform.localScale = Vector3.one * 3f;
            EditorSceneManager.SaveScene(sandbox, SandboxScene);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScene, true),
                new EditorBuildSettingsScene(SandboxScene, true)
            };
            EditorSceneManager.OpenScene(SandboxScene);
        }

        private static void ApplyPlayerSettings()
        {
            PlayerSettings.companyName = "Lysogenic";
            PlayerSettings.productName = "Lysogenic";

            // Gzip with a JS fallback runs on any static host (local server, itch.io) without special headers.
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.initialMemorySize = 128;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.template = "PROJECT:Lysogenic";
            PlayerSettings.runInBackground = false;
        }
    }
}
