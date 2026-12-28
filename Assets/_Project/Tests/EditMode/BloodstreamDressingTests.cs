using System.Linq;
using Lysogenic.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 20.1: the bloodstream's dressing (its Blender kit, placed by the builder) is only something to look at,
    /// like the lungs'. The kit models that replaced grey-box shapes keep the colliders the game relies on.
    /// </summary>
    public class BloodstreamDressingTests
    {
        private const string BloodstreamScene = "Assets/_Project/Scenes/Zone_Bloodstream.unity";
        private Scene scene;
        private Transform dressing;

        [OneTimeSetUp]
        public void OpenBloodstream()
        {
            scene = EditorSceneManager.OpenScene(BloodstreamScene, OpenSceneMode.Additive);
            dressing = scene.GetRootGameObjects().Select(g => g.transform.Find("Dressing (20.1)")).FirstOrDefault(t => t != null);
        }

        [OneTimeTearDown]
        public void CloseBloodstream()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        private T[] All<T>() where T : Component =>
            scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void TheBloodstreamIsDressed()
        {
            Assert.IsNotNull(dressing, "No dressing in the bloodstream");
            Assert.Greater(dressing.GetComponentsInChildren<MeshRenderer>().Length, 150, "Too little dressing");
            Assert.IsNotNull(dressing.Find("Pulmonary Valve"), "The artery has no valve");
        }

        [Test]
        public void DressingHasNoCollidersAndCastsNoShadows()
        {
            Assert.IsEmpty(dressing.GetComponentsInChildren<Collider>(true), "Dressing must not block movement");
            foreach (Renderer r in dressing.GetComponentsInChildren<Renderer>(true))
                Assert.AreEqual(ShadowCastingMode.Off, r.shadowCastingMode, $"{r.name} casts shadows");
        }

        [Test]
        public void NoLumpSitsOnACheckpointChestGateOrEntrance()
        {
            Vector3[] keep = All<RestingCell>().Select(c => c.transform.position)
                .Concat(All<FoodChest>().Select(c => c.transform.position))
                .Concat(All<ZoneGate>().Select(c => c.transform.position))
                .Concat(All<ZoneEntrance>().Select(c => c.transform.position)).ToArray();
            Assert.IsNotEmpty(keep);
            foreach (Transform piece in dressing.GetComponentsInChildren<Transform>(true))
            {
                if (!piece.name.StartsWith("LK_Lump")) continue;
                foreach (Vector3 k in keep)
                    Assert.Greater(Vector3.Distance(piece.position, k), 1.9f, $"{piece.name} sits on something at {k}");
            }
        }

        [Test]
        public void RedBloodCellsAreTheKitDiscAndStillRideable()
        {
            Rideable[] cells = All<Rideable>();
            Assert.AreEqual(26, cells.Length);
            foreach (Rideable c in cells)
            {
                MeshFilter disc = c.GetComponentsInChildren<MeshFilter>().First(f => f.name == "Disc");
                Assert.AreEqual("BK_RedBloodCell", disc.sharedMesh.name);
                MeshCollider hull = c.GetComponentInChildren<MeshCollider>();
                Assert.IsNotNull(hull, $"{c.name} has nothing to grab");
                Assert.IsTrue(hull.convex, "A moving collider has to be convex");
            }
        }

        [Test]
        public void EveryGateHasItsRing()
        {
            ZoneGate[] gates = All<ZoneGate>();
            Assert.AreEqual(7, gates.Length, "the lungs, the heart, the stomach, the intestines, the liver, the kidneys and the brain (30.1)");
            foreach (ZoneGate g in gates)
                Assert.IsNotNull(g.transform.Find("Gate Ring"), $"{g.name} has no ring");
        }
    }
}
