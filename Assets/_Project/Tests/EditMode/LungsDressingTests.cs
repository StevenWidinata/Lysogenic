using System.Linq;
using Lysogenic.Infection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 19.3: the lungs' dressing (the Blender kit placed by the builder) is only something to look at. It must
    /// never be something to bump into, never cast shadows across the walls, and never sit on top of a cell.
    /// </summary>
    public class LungsDressingTests
    {
        private const string LungsScene = "Assets/_Project/Scenes/Zone_Lungs.unity";
        private Scene scene;
        private Transform dressing;

        [OneTimeSetUp]
        public void OpenLungs()
        {
            scene = EditorSceneManager.OpenScene(LungsScene, OpenSceneMode.Additive);
            dressing = scene.GetRootGameObjects().Select(g => g.transform.Find("Dressing (19.3)")).FirstOrDefault(t => t != null);
        }

        [OneTimeTearDown]
        public void CloseLungs()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void TheLungsAreDressed()
        {
            Assert.IsNotNull(dressing, "No dressing in the lungs");
            Assert.Greater(dressing.GetComponentsInChildren<MeshRenderer>().Length, 200, "Too little dressing");
            Assert.IsNotNull(dressing.Find("Larynx"), "The throat has no larynx");
        }

        [Test]
        public void DressingHasNoCollidersAndCastsNoShadows()
        {
            Assert.IsEmpty(dressing.GetComponentsInChildren<Collider>(true), "Dressing must not block movement");
            foreach (Renderer r in dressing.GetComponentsInChildren<Renderer>(true))
                Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, $"{r.name} casts shadows");
        }

        [Test]
        public void NoDressingSitsOnACell()
        {
            Vector3[] cells = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<HostCell>(true))
                .Select(c => c.transform.position).ToArray();
            Assert.IsNotEmpty(cells);
            foreach (Transform piece in dressing.GetComponentsInChildren<Transform>(true))
            {
                if (!piece.name.StartsWith("LK_Lump") && !piece.name.StartsWith("LK_AlveolusCluster")) continue;
                foreach (Vector3 c in cells)
                    Assert.Greater(Vector3.Distance(piece.position, c), 1.9f, $"{piece.name} sits on the cell at {c}");
            }
        }
    }
}
