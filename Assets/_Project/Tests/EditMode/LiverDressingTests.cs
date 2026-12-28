using System.Linq;
using Lysogenic.Infection;
using Lysogenic.World;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>Phase 28.5: the liver's paving is only something to look at, and leaves everything in play in the clear.</summary>
    public sealed class LiverDressingTests
    {
        private Scene scene;
        private Transform dressing;

        [OneTimeSetUp]
        public void Open()
        {
            scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zone_Liver.unity", OpenSceneMode.Additive);
            dressing = scene.GetRootGameObjects().Select(g => g.transform.Find("Dressing")).FirstOrDefault(t => t != null);
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        [Test]
        public void ItsOnlyLooks()
        {
            Assert.That(dressing, Is.Not.Null);
            Renderer[] all = dressing.GetComponentsInChildren<Renderer>(true);
            Assert.That(all.Length, Is.GreaterThan(400));
            Assert.That(dressing.GetComponentsInChildren<Collider>(true), Is.Empty);
            foreach (Renderer r in all) Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), r.name);
        }

        [Test]
        public void NoPavingOnACellAStoreOrACheckpoint()
        {
            T[] All<T>() where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();
            Vector3[] keep = All<HostCell>().Select(c => c.transform.position).Concat(All<RestingCell>().Select(c => c.transform.position))
                .Concat(All<EnzymeStore>().Select(c => c.transform.position)).ToArray();
            Assert.That(keep.Length, Is.GreaterThan(20));
            foreach (Transform t in dressing)
                if (t.name.Contains(" cells "))
                    foreach (Vector3 k in keep) Assert.That(Vector3.Distance(t.position, k), Is.GreaterThan(3f), t.name);
        }
    }
}
