using System.Collections.Generic;
using System.Linq;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 20.2: every mutation is a Blender part on every body that can wear it, and the cells' receptor locks are
    /// modelled in the spike colours.
    /// </summary>
    public class MutationArtTests
    {
        private const string Dir = "Assets/_Project/Art/Characters";
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";
        private const string LungsScene = "Assets/_Project/Scenes/Zone_Lungs.unity";

        private static HashSet<string> PartsIn(string file) =>
            new(AssetDatabase.LoadAllAssetsAtPath($"{Dir}/{file}.fbx").OfType<GameObject>()
                .Select(g => MutationLook.ModelPartId(g.name)).Where(id => id != null));

        [Test]
        public void PieceNamesSayWhichMutationTheyBelongTo()
        {
            Assert.That(MutationLook.ModelPartId("MU_VR_quick-lock_Gold_1"), Is.EqualTo(MutationTree.QuickLock));
            Assert.That(MutationLook.ModelPartId("MU_BA_strong-tail_Gold_1"), Is.EqualTo(MutationTree.StrongTail));
            Assert.That(MutationLook.ModelPartId("MU_VR_strong-tail_MintDark_1_copy"), Is.EqualTo(MutationTree.StrongTail));
            Assert.That(MutationLook.ModelPartId("VR_Head"), Is.Null);
            Assert.That(MutationLook.ModelPartId("MU_VR_not-a-mutation_Gold_1"), Is.Null);
        }

        [TestCase("CH_Virus")]
        [TestCase("CH_ShapeShifter")]
        [TestCase("CH_Bacterium")]
        public void EveryBodyWearsEveryMutation(string file)
        {
            HashSet<string> parts = PartsIn(file);
            foreach (Mutation m in MutationTree.All)
            {
                // Faint fades the shell rather than adding a part; the legs carry Sure grip and Strong tail for both
                // viruses, and Quick lock's clamp rides the spike the virus model carries.
                if (m.Id == MutationTree.Faint) continue;
                // A germ's own powers are made in code (MutationStuds), only when they're grown.
                if (m.Own != null) continue;
                if (m.Id == MutationTree.SureGrip && file != "CH_Bacterium") continue;
                if (m.Id == MutationTree.StrongTail && file == "CH_ShapeShifter") continue;
                if (m.Id == MutationTree.QuickLock && file != "CH_Virus") continue;
                Assert.That(parts, Does.Contain(m.Id), $"{file} has no part for {m.Name}");
            }
            Assert.That(PartsIn("CH_VirusLeg"), Does.Contain(MutationTree.SureGrip), "grip pads on the feet");
        }

        [Test]
        public void ThePlayersPartsStartHiddenAndHaveTheirColours()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            try
            {
                GameObject player = scene.GetRootGameObjects().First(g => g.CompareTag("Player"));
                Transform visual = player.transform.Find("Visual");
                Renderer[] parts = visual.GetComponentsInChildren<Renderer>(true).Where(r => MutationLook.ModelPartId(r.name) != null).ToArray();
                Assert.That(parts.Length, Is.GreaterThan(100), "the three bodies' parts and the leg pads");
                foreach (Renderer r in parts)
                {
                    Assert.IsFalse(r.gameObject.activeSelf, $"{r.name} shows before it's grown");
                    Assert.IsNotNull(r.sharedMaterial, $"{r.name} has no material");
                    Assert.That(r.sharedMaterial.name, Does.StartWith("Character_"), $"{r.name} is not in a character colour");
                    Assert.That(r.shadowCastingMode, Is.EqualTo(UnityEngine.Rendering.ShadowCastingMode.Off), $"{r.name} would speckle the body with shadow");
                }
                // The clamp goes where the spike goes.
                Transform spike = visual.Find("Spike");
                Assert.IsTrue(spike.GetComponentsInChildren<Transform>(true).Any(t => MutationLook.ModelPartId(t.name) == MutationTree.QuickLock),
                    "Quick lock's clamp rides on the spike");
                Assert.IsEmpty(visual.GetComponentsInChildren<Collider>(true), "the parts must never collide");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void EveryCellsLockIsInItsSpikesColour()
        {
            Scene scene = EditorSceneManager.OpenScene(LungsScene, OpenSceneMode.Additive);
            try
            {
                HostCell[] cells = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HostCell>(true)).ToArray();
                Assert.That(cells.Length, Is.GreaterThan(10));
                var colours = new Dictionary<ReceptorShape, string>
                {
                    { ReceptorShape.Wedge, "Receptor_Wedge" }, { ReceptorShape.Block, "Receptor_Block" }, { ReceptorShape.Star, "Receptor_Star" },
                };
                foreach (HostCell cell in cells)
                {
                    Transform receptor = cell.transform.Find("Receptor");
                    ReceptorShape shape = cell.Type.receptor;
                    Transform socket = receptor.Find("Socket");
                    Assert.That(socket.GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("WK_Lock" + shape), cell.name);
                    Assert.That(socket.GetComponent<MeshRenderer>().sharedMaterial.name, Is.EqualTo(colours[shape]), cell.name);
                    Assert.That(receptor.Find("Key").GetComponent<MeshFilter>().sharedMesh.name, Is.EqualTo("WK_Key" + shape), cell.name);
                    Assert.IsNotNull(receptor.Find("Rim"), $"{cell.name} has no rim");
                    Assert.IsNull(receptor.GetComponentInChildren<Collider>(true), $"{cell.name}'s lock must not collide");
                }
                Assert.That(cells.Select(c => c.Type.receptor).Distinct().Count(), Is.EqualTo(3), "the lungs have all three locks");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
