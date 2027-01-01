using Lysogenic.Core;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Every play-mode test runs on a save slot of its own, even one that forgets to pick one: the real save is the
    /// player's, and the test runner shares its folder. They play on Normal too, whatever the player's own setting is.
    /// </summary>
    [SetUpFixture]
    public sealed class RealSaveGuard
    {
        private string slotWas;

        [OneTimeSetUp]
        public void Guard()
        {
            slotWas = SaveStore.Slot;
            // Two test runs at once share the folder too: each gets its own, or one deletes what the other is reading.
            SaveStore.Slot = $"playmode-test-{System.Diagnostics.Process.GetCurrentProcess().Id}";
            SaveStore.Delete();
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
        }

        [OneTimeTearDown]
        public void LetGo()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
        }
    }

    public sealed class RealSaveGuardTests
    {
        [Test]
        public void TestsNeverUseTheRealSave() => Assert.That(SaveStore.Slot, Is.Not.EqualTo("save"));
    }
}
