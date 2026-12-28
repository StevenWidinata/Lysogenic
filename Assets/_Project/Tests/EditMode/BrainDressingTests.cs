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
    /// <summary>Phase 30.5: the brain's dressing is only something to look at, and leaves everything in play in the clear.</summary>
    public sealed class BrainDressingTests
    {
        private Scene scene;
        private Transform dressing;

        [OneTimeSetUp]
        public void Open()
        {
            scene = EditorSceneManager.OpenScene("Assets/_Project/Scenes/Zone_Brain.unity", OpenSceneMode.Additive);
            dressing = scene.GetRootGameObjects().Select(g => g.transform.Find("Dressing")).FirstOrDefault(t => t != null);
        }

        [OneTimeTearDown]
        public void Close()
        {
            if (scene.IsValid()) EditorSceneManager.CloseScene(scene, true);
        }

        private T[] All<T>() where T : Component => scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<T>(true)).ToArray();

        [Test]
        public void ItsOnlyLooks()
        {
            Assert.That(dressing, Is.Not.Null);
            Renderer[] all = dressing.GetComponentsInChildren<Renderer>(true);
            Assert.That(all.Length, Is.GreaterThan(80));
            Assert.That(dressing.GetComponentsInChildren<Collider>(true), Is.Empty);
            foreach (Renderer r in all) Assert.That(r.shadowCastingMode, Is.EqualTo(ShadowCastingMode.Off), r.name);
        }

        [Test]
        public void NothingSitsOnACellOrACheckpoint()
        {
            Vector3[] keep = All<HostCell>().Select(c => c.transform.position).Concat(All<RestingCell>().Select(c => c.transform.position)).ToArray();
            Assert.That(keep.Length, Is.EqualTo(24));
            foreach (Transform t in dressing)
                if (t.name.Contains(" astrocyte ") || t.name.Contains(" granule "))
                    foreach (Vector3 k in keep) Assert.That(Vector3.Distance(t.position, k), Is.GreaterThan(3f), t.name);
        }

        [Test]
        public void EveryNeuronHasBranches()
        {
            Vector3[] starts = dressing.GetComponentsInChildren<StrandMesh>(true).Where(s => s.name.EndsWith(" branches"))
                .SelectMany(s => s.Strands).Select(s => s.points[0]).ToArray();
            foreach (HostCell c in All<HostCell>())
                Assert.That(starts.Count(p => Vector3.Distance(p, c.transform.position) < 2.5f), Is.GreaterThanOrEqualTo(5), c.name);
        }
    }
}
