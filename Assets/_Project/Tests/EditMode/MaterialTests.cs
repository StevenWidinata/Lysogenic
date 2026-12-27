using System.Collections.Generic;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class MaterialTests
    {
        /// <summary>
        /// "SRPDefaultUnlit" is the outline pass of the toon shader but the only colour pass of URP's Unlit. With it off,
        /// the breath rings, sight cones and shock ring were invisible from 19.2 until 25.1.
        /// </summary>
        [Test]
        public void EveryUnlitMaterialStillDraws()
        {
            var hidden = new List<string>();
            int seen = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Material", new[] { "Assets/_Project" }))
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>(AssetDatabase.GUIDToAssetPath(guid));
                if (m == null || m.shader.name != "Universal Render Pipeline/Unlit") continue;
                seen++;
                if (!m.GetShaderPassEnabled("SRPDefaultUnlit")) hidden.Add(m.name);
            }
            Assert.That(seen, Is.GreaterThan(3));
            Assert.That(hidden, Is.Empty, "their only colour pass is switched off, so they don't draw");
        }
    }
}
