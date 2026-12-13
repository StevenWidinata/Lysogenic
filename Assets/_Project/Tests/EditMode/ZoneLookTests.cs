using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class ZoneLookTests
    {
        [Test]
        public void HexReadsPaletteColours()
        {
            Color plum = ZoneLook.Hex(0x24122E);
            Assert.AreEqual(0x24 / 255f, plum.r, 1e-4f);
            Assert.AreEqual(0x12 / 255f, plum.g, 1e-4f);
            Assert.AreEqual(0x2E / 255f, plum.b, 1e-4f);
            Assert.AreEqual(1f, plum.a);
        }

        [Test]
        public void ApplyPushesTheZoneColoursToTheShaders()
        {
            var go = new GameObject("Look");
            try
            {
                var look = go.AddComponent<ZoneLook>();
                Color red = ZoneLook.Hex(0xC2283F), wine = ZoneLook.Hex(0x5A0F2A), amber = ZoneLook.Hex(0xFF9F45);
                look.Configure(red, wine, amber, ZoneLook.Hex(0xEE5A2C), Color.cyan, Color.red, 0.02f,
                    Color.white, Color.gray, Color.black, Color.white, 1f, Vector3.zero, 0.7f, ZoneLook.Pulse.Heart, 0.3f);
                look.Apply();

                Assert.AreEqual(red.r, Shader.GetGlobalColor("_LysoTissueLit").r, 1e-3f);
                Assert.AreEqual(wine.r, Shader.GetGlobalColor("_LysoTissueShadow").r, 1e-3f);
                Assert.AreEqual(amber.g, Shader.GetGlobalColor("_LysoBacklight").g, 1e-3f);
                Assert.AreEqual(0.7f, Shader.GetGlobalFloat("_LysoGlowPulse"), 1e-4f);
                Assert.AreSame(look, ZoneLook.Active);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
