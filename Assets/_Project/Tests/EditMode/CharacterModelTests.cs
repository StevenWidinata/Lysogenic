using System.Linq;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Species;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 19.4a and 19.4b: the three playable species and the four immune characters are Blender models
    /// (Art/Characters), not grey-box primitives. The models carry every part the builder looks up by name, and the
    /// player and the immune cells in the game are built from them.
    /// </summary>
    public class CharacterModelTests
    {
        private const string Dir = "Assets/_Project/Art/Characters";
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";
        private const string LungsScene = "Assets/_Project/Scenes/Zone_Lungs.unity";

        private static string[] Meshes(string file) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Dir}/{file}.fbx").OfType<Mesh>().Select(m => m.name).ToArray();

        [TestCase("CH_Virus", "VR_Head", "VR_Collar", "VR_Stripes", "VR_Band", "VR_Socket", "VR_Stalk", "VR_EyeL", "VR_PupilL", "VR_ShineL", "VR_Mouth", "VR_BlushL")]
        [TestCase("CH_VirusLeg", "VR_Leg", "VR_Foot")]
        [TestCase("CH_SpikeTips", "VR_TipWedge", "VR_TipBlock", "VR_TipStar")]
        [TestCase("CH_ShapeShifter", "SS_Body", "SS_EyeL", "SS_Mouth")]
        [TestCase("CH_ShifterNub", "SS_Nub")]
        [TestCase("CH_Bacterium", "BA_Body", "BA_Hoops", "BA_Motor", "BA_Pili")]
        [TestCase("CH_Macrophage", "MA_Body", "MA_Nucleus", "MA_EyeL", "MA_PupilL", "MA_ShineL", "MA_Mouth", "MA_Tongue", "MA_BlushL")]
        [TestCase("CH_Neutrophil", "NE_Body", "NE_Nucleus", "NE_EyeL", "NE_BrowL", "NE_Mouth")]
        [TestCase("CH_TCell", "TC_Body", "TC_Nucleus", "TC_Receptors", "TC_EyeL", "TC_BrowL", "TC_Mouth")]
        [TestCase("CH_DustKeeper", "DK_Body", "DK_Nucleus", "DK_Dust", "DK_EyeL", "DK_BrowL", "DK_Mouth", "DK_Tongue")]
        [TestCase("CH_Pruner", "PR_Body", "PR_Nucleus", "PR_Shears", "PR_EyeL", "PR_BrowL", "PR_Mouth", "PR_Tongue")]
        public void EachModelHasItsParts(string file, params string[] parts)
        {
            string[] meshes = Meshes(file);
            Assert.IsNotEmpty(meshes, $"{file}.fbx is missing or has no meshes");
            foreach (string part in parts) Assert.Contains(part, meshes, $"{file} has no {part}");
        }

        [Test]
        public void ModelsAreSizedForTheGame()
        {
            // The crawl rides the body's centre 0.49 m off a surface: the virus must stand about a metre tall, the
            // bacterium about 1.3 m long, as the grey box was.
            var virus = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/CH_Virus.fbx");
            Bounds head = virus.GetComponentsInChildren<MeshFilter>().First(f => f.name == "VR_Head").sharedMesh.bounds;
            Assert.That(head.size.x, Is.InRange(0.55f, 0.8f), "head width");
            var rod = AssetDatabase.LoadAssetAtPath<GameObject>($"{Dir}/CH_Bacterium.fbx");
            Bounds body = rod.GetComponentsInChildren<MeshFilter>().First(f => f.name == "BA_Body").sharedMesh.bounds;
            Assert.That(body.size.z, Is.InRange(1.2f, 1.45f), "the rod lies front to back");
        }

        [Test]
        public void ThePlayerIsBuiltFromTheModels()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            try
            {
                GameObject player = scene.GetRootGameObjects().First(g => g.CompareTag("Player"));
                Transform visual = player.transform.Find("Visual");
                Assert.IsNotNull(visual.Find("Virus/VR_Head"), "the virus model");
                Assert.IsNotNull(visual.Find("Shape-shifter/SS_Body"), "the shape-shifter model");
                Assert.IsNotNull(visual.Find("Bacterium/BA_Body"), "the bacterium model");
                Assert.IsNotNull(visual.Find("Spike/Spike Tip"), "the spike");
                Assert.IsNotNull(visual.Find("Leg 1/Fiber/Leg Model/VR_Foot"), "legs with feet");
                Assert.IsTrue(visual.GetComponent<SpeciesLook>().UsesModels);
                Assert.IsNotNull(visual.GetComponent<SpikeLook>());
                Assert.IsNotNull(player.transform.Find("Swarm Copy Model"), "the swarm's mini virus");
                Assert.IsEmpty(visual.GetComponentsInChildren<Collider>(true), "the look must never collide");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TheImmuneCellsAreBuiltFromTheModels()
        {
            Scene scene = EditorSceneManager.OpenScene(LungsScene, OpenSceneMode.Additive);
            try
            {
                ImmuneAgent[] agents = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<ImmuneAgent>(true)).ToArray();
                Assert.That(agents.Length, Is.GreaterThanOrEqualTo(4), "the lungs' macrophage or dust keeper, neutrophils and T cell");
                foreach (ImmuneAgent agent in agents)
                {
                    Transform body = agent.transform.Find("Model/Body");
                    Assert.IsNotNull(body, $"{agent.name} has no model body");
                    // AgentLook lights the nucleus as the weak spot: it must sit right under the body.
                    Assert.IsNotNull(body.Find("Nucleus"), $"{agent.name} has no nucleus under its body");
                    Assert.IsTrue(body.GetComponentsInChildren<Renderer>(true).Any(r => r.name.EndsWith("_EyeL")), $"{agent.name} has no face");
                    Assert.IsEmpty(agent.transform.Find("Model").GetComponentsInChildren<Collider>(true), $"{agent.name}'s look must never collide");
                }
                Assert.IsTrue(agents.Any(a => a.transform.Find("Model/Body/DK_EyeL") != null), "the dust keeper wears its own model");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
