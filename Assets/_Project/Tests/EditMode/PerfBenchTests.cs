using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Dev;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Lysogenic.Tests
{
    /// <summary>Phase 20.6: the framerate check sums its frames up right, and the browser drops the far focus.</summary>
    public sealed class PerfBenchTests
    {
        [Test]
        public void SteadyFramesGiveTheirOwnRate()
        {
            var ms = new List<float>();
            for (int i = 0; i < 120; i++) ms.Add(1000f / 60f);
            var r = new PerfBench.Result("steady", ms);
            Assert.That(r.Frames, Is.EqualTo(120));
            Assert.That(r.AverageFps, Is.EqualTo(60f).Within(0.01f));
            Assert.That(r.MedianMs, Is.EqualTo(16.67f).Within(0.01f));
            Assert.That(r.SlowFrames, Is.EqualTo(0));
        }

        [Test]
        public void OneHitchShowsInTheWorstAndTheLowsButBarelyInTheAverage()
        {
            var ms = new List<float>();
            for (int i = 0; i < 99; i++) ms.Add(16f);
            ms.Add(200f);
            var r = new PerfBench.Result("hitch", ms);
            Assert.That(r.WorstMs, Is.EqualTo(200f));
            Assert.That(r.P99Ms, Is.EqualTo(16f), "one frame in a hundred is the 1% itself, not under it");
            Assert.That(r.MedianMs, Is.EqualTo(16f));
            Assert.That(r.SlowFrames, Is.EqualTo(1));
            Assert.That(r.AverageFps, Is.EqualTo(1000f * 100f / (99f * 16f + 200f)).Within(0.01f));
        }

        [Test]
        public void NoFramesIsNotAnError()
        {
            var r = new PerfBench.Result("empty", new List<float>());
            Assert.That(r.Frames, Is.EqualTo(0));
            Assert.That(r.AverageFps, Is.EqualTo(0f));
            StringAssert.StartsWith("[Bench] empty", r.ToString());
        }

        [Test]
        public void TheBrowserTurnsOffTheFarFocusButKeepsTheRestOfTheLook()
        {
            Assert.That(WebQuality.Applies, Is.False, "never in the editor");
            // In whatever scene the test runner has open; the volume is the only thing added, and removed after.
            var scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
            var profile = ScriptableObject.CreateInstance<VolumeProfile>();
            var go = new GameObject("Look");
            try
            {
                var dof = profile.Add<DepthOfField>();
                var bloom = profile.Add<Bloom>();
                go.AddComponent<Volume>().sharedProfile = profile;
                Assert.That(WebQuality.Strip(scene), Is.EqualTo(1));
                Assert.That(dof.active, Is.False);
                Assert.That(bloom.active, Is.True);
                Assert.That(WebQuality.Strip(scene), Is.EqualTo(0), "once is enough");
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(profile);
            }
        }
    }
}
