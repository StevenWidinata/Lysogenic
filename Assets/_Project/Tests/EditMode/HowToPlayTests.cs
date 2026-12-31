using Lysogenic.Core;
using Lysogenic.Game;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>Phase 22.6a: the how-to-play sheet names every control as it's bound, on keyboard and gamepad.</summary>
    public sealed class HowToPlayTests
    {
        [TearDown]
        public void TearDown()
        {
            Prompts.Forced = null;
            Bindings.ClearOverrides();
        }

        [Test]
        public void EveryDifficultySaysWhatItChanges()
        {
            Assert.That(DifficultyScreen.Names.Length, Is.EqualTo(System.Enum.GetValues(typeof(ImmuneDifficulty)).Length));
            for (int i = 0; i < DifficultyScreen.Names.Length; i++)
            {
                Assert.That(DifficultyScreen.Names[i], Is.EqualTo(((ImmuneDifficulty)i).ToString()), "in the setting's own order");
                Assert.That(DifficultyScreen.About((ImmuneDifficulty)i), Is.Not.Empty);
            }
        }

        [Test]
        public void EveryControlOnTheSheetIsFilledIn()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            foreach (Prompts.Device d in new[] { Prompts.Device.Keyboard, Prompts.Device.Gamepad })
            {
                Prompts.Forced = d;
                foreach ((string keys, string what) in HowToPlay.Rows)
                {
                    string shown = Prompts.Fill(keys);
                    Assert.That(shown, Does.Not.Contain("{"), $"{keys} on {d}");
                    Assert.That(shown, Does.Not.Contain("?").And.Not.Contain("(unbound)"), $"{keys} on {d}");
                    Assert.That(what, Is.Not.Empty);
                    Assert.That(Prompts.Fill(what), Does.Not.Contain("{"), $"{what} on {d}");
                }
                Assert.That(Prompts.Fill(HowToPlay.Footer), Does.Not.Contain("{"));
            }
        }

        /// <summary>Phase 22.6b: the guided start's five steps name their controls, on keyboard and gamepad.</summary>
        [Test]
        public void EveryGuidedStepIsFilledIn()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            Assert.That(GuidedStart.Steps.Length, Is.EqualTo(GuidedStart.StepCount));
            foreach (Prompts.Device d in new[] { Prompts.Device.Keyboard, Prompts.Device.Gamepad })
            {
                Prompts.Forced = d;
                for (int i = 0; i < GuidedStart.StepCount; i++)
                {
                    string step = GuidedStart.Words(i);
                    string shown = Prompts.Fill(step);
                    Assert.That(shown, Does.Not.Contain("["), $"{step} on {d}");
                    Assert.That(shown, Does.Not.Contain("{"), $"{step} on {d}");
                    Assert.That(shown, Does.Not.Contain("(unbound)"), $"{step} on {d}");
                }
            }
        }

        [Test]
        public void TheSheetShowsTheKeysYouKnow()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            Prompts.Forced = Prompts.Device.Keyboard;
            string all = "";
            foreach ((string keys, string what) in HowToPlay.Rows) all += Prompts.Fill(keys) + " = " + what + "\n";
            Assert.That(all, Does.Contain("<b>W A S D</b> = swim"));
            Assert.That(all, Does.Contain("<b>E</b> = dock"));
            Assert.That(all, Does.Contain("<b>Esc</b> = pause"));
            Assert.That(HowToPlay.Goal, Does.Contain("cells").And.Contain("lungs"));
        }
    }
}
