using Lysogenic.Core;
using NUnit.Framework;
using UnityEditor;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lysogenic.Tests
{
    /// <summary>Phase 32.3: the browser draws less while it's slow, and "no glow" really is no glow.</summary>
    public sealed class SteadyPictureTests
    {
        private static SteadyPicture Balanced()
        {
            var p = new SteadyPicture();
            p.Reset(0.8f, 0.6f);
            return p;
        }

        private static void Run(SteadyPicture p, float seconds, System.Func<float, float> msAt)
        {
            for (float t = 0f; t < seconds * 1000f;)
            {
                float ms = msAt(p.Scale);
                p.Frame(ms);
                t += ms;
            }
        }

        [Test]
        public void SlowFramesFromDrawingBringTheResolutionDownUntilItsSmooth()
        {
            SteadyPicture p = Balanced();
            // 23 ms a frame for each whole share of the resolution: 18.4 at 0.8, 17.25 at 0.75.
            Run(p, 20f, s => 23f * s);
            Assert.That(p.Scale, Is.EqualTo(0.75f).Within(0.001f), "one step was enough, and it stays put");
        }

        [Test]
        public void ItNeverDropsBelowTheLeast()
        {
            SteadyPicture p = Balanced();
            Run(p, 30f, s => 40f * s);
            Assert.That(p.Scale, Is.EqualTo(0.6f).Within(0.001f));
        }

        [Test]
        public void ASmoothGameStaysAtFull()
        {
            SteadyPicture p = Balanced();
            Run(p, 30f, s => 1000f / 60f);
            Assert.That(p.Scale, Is.EqualTo(0.8f));
        }

        [Test]
        public void ItComesBackUpWhenTheBusyPartIsOver()
        {
            SteadyPicture p = Balanced();
            Run(p, 15f, s => 28f * s);
            Assert.That(p.Scale, Is.LessThan(0.7f));
            Run(p, 60f, s => 1000f / 60f);
            Assert.That(p.Scale, Is.EqualTo(0.8f).Within(0.001f));
        }

        [Test]
        public void ASlowProcessorDoesntCostYouThePicture()
        {
            SteadyPicture p = Balanced();
            Run(p, 25f, s => 25f);
            Assert.That(p.Scale, Is.EqualTo(0.8f), "drawing less didn't help, so it went back");
        }

        [Test]
        public void ItDoesntFlickerBetweenTwoSizes()
        {
            SteadyPicture p = Balanced();
            int changes = 0;
            float last = p.Scale;
            // Smooth at 0.7, too slow at 0.75: it may try again, but less and less often.
            Run(p, 120f, s => { if (s != last) { changes++; last = s; } return s > 0.72f ? 19f : 16f; });
            Assert.That(changes, Is.LessThanOrEqualTo(12), "over two minutes");
        }

        [Test]
        public void LoadingDoesntCount()
        {
            SteadyPicture p = Balanced();
            for (int i = 0; i < 40; i++) { p.Frame(900f); p.Frame(16f); }
            Assert.That(p.Scale, Is.EqualTo(0.8f));
        }

        [Test]
        public void NothingLeftOverFromTheTemplateIsUnderTheLooks()
        {
            foreach (string name in new[] { "Mobile_RPAsset", "PC_RPAsset" })
            {
                var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>($"Assets/_Project/Settings/Rendering/{name}.asset");
                Assert.That(urp, Is.Not.Null, name);
                Assert.That(urp.volumeProfile, Is.Null, $"{name}: turning an effect off falls back to this, and Unity's sample had its own glow");
            }
            var basic = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/_Project/Settings/Rendering/DefaultVolumeProfile.asset");
            Assert.That(basic.TryGet(out Bloom bloom), Is.True);
            Assert.That(bloom.intensity.value, Is.EqualTo(0f));
            Assert.That(basic.TryGet(out DepthOfField focus), Is.True);
            Assert.That(focus.mode.value, Is.EqualTo(DepthOfFieldMode.Off));
        }
    }
}
