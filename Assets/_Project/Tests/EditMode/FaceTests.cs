using System.Linq;
using Lysogenic.Movement;
using Lysogenic.Species;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>Phase 20.3b: which face goes with what, the blink and the pupils, and every species having every face.</summary>
    public sealed class FaceTests
    {
        private const string Dir = "Assets/_Project/Art/Characters";
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";

        [TestCase(BodyMove.Enter, Mood.Grin)]
        [TestCase(BodyMove.WindUp, Mood.Determined)]
        [TestCase(BodyMove.Dash, Mood.Determined)]
        [TestCase(BodyMove.Hit, Mood.Hurt)]
        [TestCase(BodyMove.Swallowed, Mood.Scared)]
        [TestCase(BodyMove.Freeze, Mood.Scared)]
        [TestCase(BodyMove.Dock, Mood.Focused)]
        [TestCase(BodyMove.None, Mood.Calm)]
        public void EachMoveHasItsFace(BodyMove move, Mood mood) => Assert.That(FaceMath.For(move, false), Is.EqualTo(mood));

        [Test]
        public void BeingPleasedOnlyShowsWhenNothingElseIsGoingOn()
        {
            Assert.That(FaceMath.For(BodyMove.None, true), Is.EqualTo(Mood.Grin));
            Assert.That(FaceMath.For(BodyMove.Hit, true), Is.EqualTo(Mood.Hurt));
        }

        [Test]
        public void ABlinkShutsTheEyesAndOpensThemAgain()
        {
            Assert.That(FaceMath.Blink(0f), Is.EqualTo(0f));
            Assert.That(FaceMath.Blink(FaceMath.BlinkTime * 0.4f), Is.EqualTo(1f).Within(1e-3f));
            Assert.That(FaceMath.Blink(FaceMath.BlinkTime), Is.EqualTo(0f));
            Assert.That(FaceMath.LidAngle(1f), Is.GreaterThan(45f), "right down over the eye");
            Assert.That(FaceMath.LidAngle(0f), Is.LessThan(-45f), "folded away");
            Assert.That(FaceMath.Blinks(Mood.Scared), Is.False);
        }

        [Test]
        public void ThePupilsTurnTowardsThingsAndStayOnTheEye()
        {
            Assert.That(FaceMath.Look(Vector3.forward).magnitude, Is.EqualTo(0f).Within(1e-3f));
            Assert.That(FaceMath.Look(new Vector3(1f, 0f, 1f)).x, Is.GreaterThan(0.5f));
            Assert.That(FaceMath.Look(new Vector3(-0.2f, 0f, -1f)).x, Is.EqualTo(-1f).Within(1e-3f), "behind you: hard to that side");
            var radii = new Vector3(0.09f, 0.1f, 0.055f);
            var rest = new Vector3(0f, 0f, 0.04f);
            Vector3 at = FaceMath.PupilAt(rest, radii, new Vector2(1f, 0f));
            Assert.That(at.x, Is.GreaterThan(0.02f).And.LessThan(radii.x * 0.5f));
            Assert.That(at.z, Is.LessThan(rest.z), "it follows the ball round");
        }

        [TestCase("CH_Virus", "VR")]
        [TestCase("CH_ShapeShifter", "SS")]
        [TestCase("CH_Bacterium", "BA")]
        public void EverySpeciesHasEveryFace(string file, string prefix)
        {
            string[] meshes = AssetDatabase.LoadAllAssetsAtPath($"{Dir}/{file}.fbx").OfType<Mesh>().Select(m => m.name).ToArray();
            foreach (Mood m in System.Enum.GetValues(typeof(Mood)))
                Assert.Contains($"{prefix}_{FaceMath.Mouth(m)}", meshes, $"{file} can't pull {m}");
            Assert.Contains($"{prefix}_ShutL", meshes);
            Assert.Contains($"{prefix}_ShutR", meshes);
        }

        [Test]
        public void ThePlayerStartsWithASmallSmileAndLidsOnBothEyes()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            try
            {
                GameObject player = scene.GetRootGameObjects().First(g => g.CompareTag("Player"));
                Transform visual = player.transform.Find("Visual");
                Assert.IsNotNull(visual.GetComponent<FaceLook>());
                foreach (string model in new[] { "Virus", "Shape-shifter", "Bacterium" })
                {
                    Transform m = visual.Find(model);
                    Assert.IsNotNull(m.Find("Lid L/Lid Skin/Lid Edge"), $"{model} has a left eyelid");
                    Assert.IsNotNull(m.Find("Lid R/Lid Skin/Lid Edge"), $"{model} has a right eyelid");
                    foreach (Transform t in m.GetComponentsInChildren<Transform>(true))
                        if (FaceLook.IsMoodPart(t.name)) Assert.IsFalse(t.gameObject.activeSelf, $"{model}'s {t.name} starts hidden");
                        else if (t.name.EndsWith("_Mouth")) Assert.IsTrue(t.gameObject.activeSelf, $"{model} smiles");
                }
                foreach (Transform t in player.transform.Find("Swarm Copy Model").GetComponentsInChildren<Transform>(true))
                    if (FaceLook.IsMoodPart(t.name)) Assert.IsFalse(t.gameObject.activeSelf, $"a copy's {t.name} stays hidden");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
