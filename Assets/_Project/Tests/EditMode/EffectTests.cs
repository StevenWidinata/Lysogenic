using System;
using System.Linq;
using Lysogenic.World;
using NUnit.Framework;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>Phase 20.5: the effects' curves, the kit, and the game scene having every kind of bit ready.</summary>
    public sealed class EffectTests
    {
        [Test]
        public void AnImpactStarPopsPastItsSizeAndShutsToNothing()
        {
            Assert.That(EffectMath.Star(0f), Is.EqualTo(0f));
            Assert.That(EffectMath.Star(0.25f), Is.GreaterThan(1.1f));
            Assert.That(EffectMath.Star(0.6f), Is.EqualTo(1f).Within(0.01f));
            Assert.That(EffectMath.Star(1f), Is.EqualTo(0f));
        }

        [Test]
        public void ARingSpreadsFastAndThinsAway()
        {
            Assert.That(EffectMath.RingRadius(0.5f), Is.GreaterThan(0.8f));
            Assert.That(EffectMath.RingRadius(1f), Is.EqualTo(1f));
            Assert.That(EffectMath.RingThickness(0f), Is.EqualTo(1f));
            Assert.That(EffectMath.RingThickness(1f), Is.EqualTo(0f));
        }

        [Test]
        public void TheScanSweepsUpAndDownHuggingABall()
        {
            Assert.That(EffectMath.SweepHeight(0f), Is.EqualTo(-0.92f).Within(1e-3f), "from the bottom");
            Assert.That(EffectMath.SweepHeight(0.25f), Is.EqualTo(0.92f).Within(1e-3f), "to the top");
            Assert.That(EffectMath.SweepHeight(1f), Is.EqualTo(-0.92f).Within(1e-3f), "and back");
            Assert.That(EffectMath.SweepWidth(0f), Is.EqualTo(1f).Within(1e-3f), "widest round the middle");
            Assert.That(EffectMath.SweepWidth(0.9f), Is.LessThan(0.5f));
        }

        [Test]
        public void TheAlarmsBeadsArriveWhenTheySay()
        {
            Vector3 a = new(1f, 2f, 3f), b = new(7f, -2f, 5f);
            Assert.That(Vector3.Distance(a + EffectMath.Reach(a, b, 0.6f) * 0.6f, b), Is.LessThan(1e-3f));
        }

        [Test]
        public void ASprayStaysRoundItsDirection()
        {
            Assert.That(EffectMath.Spray(Vector3.forward, 0f, Vector3.back), Is.EqualTo(Vector3.forward));
            Assert.That(EffectMath.Spray(Vector3.forward, 1f, Vector3.right), Is.EqualTo(Vector3.right));
            Assert.That(EffectMath.Spray(Vector3.forward, 0.5f, Vector3.right).magnitude, Is.EqualTo(1f).Within(1e-3f));
        }

        [TestCase("Assets/_Project/Scenes/Game.unity")]
        [TestCase("Assets/_Project/Scenes/Sandbox.unity")]
        public void EveryKindOfBitIsReadyAndWaiting(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                Effects fx = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<Effects>(true)).Single();
                foreach (Effects.Bits kind in Enum.GetValues(typeof(Effects.Bits)))
                {
                    Transform t = fx.transform.Find(kind.ToString());
                    Assert.IsNotNull(t, $"no {kind}");
                    var s = t.GetComponent<ParticleSystem>();
                    Assert.IsFalse(s.emission.enabled, $"{kind} only goes when told");
                    var r = t.GetComponent<ParticleSystemRenderer>();
                    Assert.IsNotNull(r.mesh, $"{kind} has no model");
                    Assert.IsNotNull(r.sharedMaterial, $"{kind} has no material");
                    Assert.That(s.main.maxParticles, Is.LessThanOrEqualTo(160), $"{kind} is kept cheap");
                }
                Assert.IsEmpty(fx.GetComponentsInChildren<Collider>(true));
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
