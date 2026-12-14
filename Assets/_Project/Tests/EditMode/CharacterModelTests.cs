using System.Linq;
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
    /// Phase 19.4a: the three playable species are Blender models (Art/Characters), not grey-box primitives. The models
    /// carry every part the builder looks up by name, and the player in the game is built from them.
    /// </summary>
    public class CharacterModelTests
    {
        private const string Dir = "Assets/_Project/Art/Characters";
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";

        private static string[] Meshes(string file) =>
            AssetDatabase.LoadAllAssetsAtPath($"{Dir}/{file}.fbx").OfType<Mesh>().Select(m => m.name).ToArray();

        [TestCase("CH_Virus", "VR_Head", "VR_Collar", "VR_Stripes", "VR_Band", "VR_Socket", "VR_Stalk", "VR_EyeL", "VR_PupilL", "VR_ShineL", "VR_Mouth", "VR_BlushL")]
        [TestCase("CH_VirusLeg", "VR_Leg", "VR_Foot")]
        [TestCase("CH_SpikeTips", "VR_TipWedge", "VR_TipBlock", "VR_TipStar")]
        [TestCase("CH_ShapeShifter", "SS_Body", "SS_EyeL", "SS_Mouth")]
        [TestCase("CH_ShifterNub", "SS_Nub")]
        [TestCase("CH_Bacterium", "BA_Body", "BA_Hoops", "BA_Motor", "BA_Pili")]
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
    }
}
