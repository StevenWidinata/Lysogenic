using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Every zone's scene has one Zone and no more. A second, blank one (the immune cells make one if there's none yet)
    /// takes the cells for itself, and then the organ can never be taken (found in the stomach, 26.4).
    /// </summary>
    public sealed class ZoneSceneTests
    {
        [Test]
        public void EachHasExactlyOneZone()
        {
            string[] scenes = Directory.GetFiles("Assets/_Project/Scenes", "Zone_*.unity");
            Assert.That(scenes.Length, Is.GreaterThanOrEqualTo(4));
            foreach (string scene in scenes)
                Assert.That(Regex.Matches(File.ReadAllText(scene), @"Lysogenic\.Runtime::Lysogenic\.Infection\.Zone\r?\n").Count, Is.EqualTo(1), scene);
        }
    }
}
