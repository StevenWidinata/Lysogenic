using Lysogenic.Core;
using Lysogenic.Game;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 24.1: the feedback link, and the line about your game that the form opens with.</summary>
    public sealed class FeedbackTests
    {
        [Test]
        public void OnlyASecureWebAddressCountsAsALink()
        {
            Assert.That(Feedback.Clean(null), Is.Empty);
            Assert.That(Feedback.Clean("\r\n  \n"), Is.Empty);
            Assert.That(Feedback.Clean("paste it here"), Is.Empty);
            Assert.That(Feedback.Clean("javascript:alert(1)"), Is.Empty);
            Assert.That(Feedback.Clean("\n  https://example.com/form \r\n"), Is.EqualTo("https://example.com/form"));
        }

        [Test]
        public void TheLinkInTheProjectCanBeFilledIn()
        {
            Assert.That(Resources.Load<TextAsset>(Feedback.LinkFile), Is.Not.Null, "the file is there, even while it's empty");
            if (Feedback.Available) Assert.That(Feedback.Link, Does.Contain(Feedback.Placeholder), "use the prefilled address the form script prints");
        }

        [Test]
        public void ProgressIsReadableAndSafeInAnAddress()
        {
            string line = Feedback.Progress("0.1.0", 23.4f, 4, 15, true, true, false, 61.2f, GraphicsQuality.Balanced);
            Assert.That(line, Is.EqualTo("Version 0.1.0, 23 min this visit, level 4, 15 lung cells, dust keeper beaten, lungs taken, mouse and keyboard, 61 fps on Balanced"));
            Assert.That(Feedback.Address("https://example.com/f?entry.1=PROGRESS", "a b&c"), Is.EqualTo("https://example.com/f?entry.1=a%20b%26c"));
            Assert.That(Feedback.Progress("0.1.0", 0f, 1, 0, false, false, true, 0f, GraphicsQuality.Fast), Does.EndWith("gamepad"), "no fps before there's one to tell");
        }
    }
}
