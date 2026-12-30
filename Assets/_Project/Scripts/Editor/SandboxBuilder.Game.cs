using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.EditorTools
{
    /// <summary>
    /// Phase 10: the game proper, split into scenes. Boot loads Game (player, camera, body clock, HUD, menus),
    /// which loads one zone at a time on top: the Lungs, where a new game starts (SandboxBuilder.Lungs.cs), the
    /// Bloodstream hub (SandboxBuilder.Hub.cs) and the Heart (SandboxBuilder.Heart.cs). Gates join them.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string BloodstreamZone = "Zone_Bloodstream";
        private const string LungsZone = "Zone_Lungs";
        private const string HeartZone = "Zone_Heart";
        private const string StomachZone = "Zone_Stomach";
        private const string IntestinesZone = "Zone_Intestines";
        private const string LiverZone = "Zone_Liver";
        private const string KidneysZone = "Zone_Kidneys";
        private const string BrainZone = "Zone_Brain";

        [MenuItem("Lysogenic/Rebuild Game Scenes")]
        public static void BuildGame()
        {
            Palette pal = LoadPalette();
            Material gateMat = GetMaterial("Greybox_Gate", new Color(0.55f, 0.95f, 0.78f, 0.28f), 0.8f);
            MakeTransparent(gateMat);

            BuildBloodstreamZone(pal, gateMat);
            BuildLungsZone(pal, gateMat);
            BuildHeartZone(pal, gateMat);
            BuildStomachZone(pal, gateMat);
            BuildIntestinesZone(pal, gateMat);
            BuildLiverZone(pal, gateMat);
            BuildKidneyZone(pal, gateMat);
            BuildBrainZone(pal, gateMat);
            BuildTitleScene();
            BuildGameScene(pal);

            Scene boot = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            new GameObject("Boot").AddComponent<Boot>();
            EditorSceneManager.SaveScene(boot, BootScenePath);

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(BootScenePath, true),
                new EditorBuildSettingsScene(ProjectSetup.GameScene, true),
                new EditorBuildSettingsScene(ProjectSetup.BloodstreamScene, true),
                new EditorBuildSettingsScene(ProjectSetup.LungsScene, true),
                new EditorBuildSettingsScene(ProjectSetup.HeartScene, true),
                new EditorBuildSettingsScene(ProjectSetup.StomachScene, true),
                new EditorBuildSettingsScene(ProjectSetup.IntestinesScene, true),
                new EditorBuildSettingsScene(ProjectSetup.LiverScene, true),
                new EditorBuildSettingsScene(ProjectSetup.KidneysScene, true),
                new EditorBuildSettingsScene(ProjectSetup.BrainScene, true),
                new EditorBuildSettingsScene(ProjectSetup.TitleScene, true),
                new EditorBuildSettingsScene(ScenePath, true),
            };
            EditorSceneManager.OpenScene(ProjectSetup.GameScene);
            Debug.Log("[Lysogenic] Game scenes rebuilt: Game, Zone_Bloodstream, Zone_Lungs, Zone_Heart, Zone_Stomach, Zone_Intestines, Zone_Liver, Zone_Kidneys, Zone_Brain, Title.");
        }

        private static void BuildGameScene(Palette pal)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BodyClock clock = BuildBodyRhythm();
            var holding = new GameObject("Player Holding Point").transform;
            PlayerRig rig = BuildPlayerRig(pal, holding);
            BuildEffects(rig, pal);
            Object.DestroyImmediate(holding.gameObject);
            BuildDevUi(rig, null, null, null, null);
            // The tutorial teaches the controls here, so the dev readout starts hidden (F1 shows it).
            Object.FindAnyObjectByType<Lysogenic.Dev.DevOverlay>().SetStartVisible(false);

            var sessionGo = new GameObject("Game Session");
            var session = sessionGo.AddComponent<GameSession>();
            session.Configure(rig.Player, rig.Swim, rig.Docker, rig.Swarm, rig.Target, clock, LungsZone, "start");
            sessionGo.AddComponent<GameMenus>().Configure(session, rig.Player.transform);
            sessionGo.AddComponent<TutorialHints>().Configure(session, rig.Swim, rig.Crawl, rig.Docker);
            // The opening breath and the goal line (Phase 22.4).
            sessionGo.AddComponent<BreathedIn>().Configure(session, rig.Swim, rig.Docker);
            sessionGo.AddComponent<GoalLine>().Configure(session, rig.Swim, rig.Docker);
            sessionGo.AddComponent<MutationScreen>().Configure(rig.Docker);
            sessionGo.AddComponent<NotebookScreen>();
            sessionGo.AddComponent<NotebookEvents>();
            sessionGo.AddComponent<BodyMapScreen>();
            sessionGo.AddComponent<EndingScreen>();

            EditorSceneManager.SaveScene(scene, ProjectSetup.GameScene);
        }
    }
}
