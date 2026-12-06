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
    /// which loads one zone at a time on top: the Bloodstream hub (built in SandboxBuilder.Hub.cs) and the Lungs
    /// (the infection room, until Phase 12). Gates join them.
    /// </summary>
    public static partial class SandboxBuilder
    {
        private const string BootScenePath = "Assets/_Project/Scenes/Boot.unity";
        private const string BloodstreamZone = "Zone_Bloodstream";
        private const string LungsZone = "Zone_Lungs";

        [MenuItem("Lysogenic/Rebuild Game Scenes")]
        public static void BuildGame()
        {
            Palette pal = LoadPalette();
            Material gateMat = GetMaterial("Greybox_Gate", new Color(0.55f, 0.95f, 0.78f, 0.28f), 0.8f);
            MakeTransparent(gateMat);

            BuildBloodstreamZone(pal, gateMat);
            BuildLungsZone(pal, gateMat);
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
                new EditorBuildSettingsScene(ScenePath, true),
            };
            EditorSceneManager.OpenScene(ProjectSetup.GameScene);
            Debug.Log("[Lysogenic] Game scenes rebuilt: Game, Zone_Bloodstream, Zone_Lungs.");
        }

        private static void BuildLungsZone(Palette pal, Material gateMat)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Transform spawn = BuildInfectionRoom(pal.Floor, pal.Wall, pal.Ceiling, pal.Cells, pal.Immune);
            spawn.gameObject.AddComponent<ZoneEntrance>().Configure("from-bloodstream");
            Zone zone = Object.FindFirstObjectByType<Zone>();
            zone.Configure("Lungs (test room)", new Vector3(36f, 40f, 36f), spawn);
            zone.SetOrgan(true);

            // The way back: a membrane in the south wall, just behind where you arrive.
            Gate("Gate: Bloodstream", Infection + new Vector3(0f, 3f, -17.7f), Quaternion.identity, 4f, gateMat,
                BloodstreamZone, "from-lungs", "the bloodstream");

            EditorSceneManager.SaveScene(scene, ProjectSetup.LungsScene);
        }

        private static void BuildGameScene(Palette pal)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            SetupAtmosphere();
            BodyClock clock = BuildBodyRhythm();
            var holding = new GameObject("Player Holding Point").transform;
            PlayerRig rig = BuildPlayerRig(pal, holding);
            Object.DestroyImmediate(holding.gameObject);
            BuildDevUi(rig, null, null, null, null);

            var sessionGo = new GameObject("Game Session");
            var session = sessionGo.AddComponent<GameSession>();
            session.Configure(rig.Player, rig.Swim, rig.Docker, rig.Swarm, rig.Target, clock, BloodstreamZone, "start");
            sessionGo.AddComponent<GameMenus>().Configure(session, rig.Player.transform);

            EditorSceneManager.SaveScene(scene, ProjectSetup.GameScene);
        }

        /// <summary>A soft membrane disc you swim through to change zone.</summary>
        private static void Gate(string name, Vector3 position, Quaternion rotation, float diameter, Material mat,
            string zone, string entrance, string label)
        {
            var go = new GameObject(name);
            go.transform.SetPositionAndRotation(position, rotation);
            var box = go.AddComponent<BoxCollider>();
            box.isTrigger = true;
            box.size = new Vector3(diameter, diameter, 1.2f);
            go.AddComponent<ZoneGate>().Configure(zone, entrance, label);
            var disc = Primitive(PrimitiveType.Cylinder, "Membrane", go.transform, Vector3.zero, new Vector3(diameter, 0.05f, diameter), mat);
            disc.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            Object.DestroyImmediate(disc.GetComponent<Collider>());
            disc.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
        }
    }
}
