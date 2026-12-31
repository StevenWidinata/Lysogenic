using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Game;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 22.1: the settings behind accessibility, difficulty, captions and remapping.</summary>
    public sealed class SettingsTests
    {
        [TearDown]
        public void ClearOverrides() => Bindings.ClearOverrides();

        [Test]
        public void GentleIsKinderAndFierceHarderButNeverFree()
        {
            Assert.That(DifficultyMath.Notice(ImmuneDifficulty.Gentle), Is.LessThan(1f));
            Assert.That(DifficultyMath.Notice(ImmuneDifficulty.Normal), Is.EqualTo(1f));
            Assert.That(DifficultyMath.Notice(ImmuneDifficulty.Fierce), Is.GreaterThan(1f));
            Assert.That(DifficultyMath.Speed(ImmuneDifficulty.Gentle), Is.LessThan(1f));
            Assert.That(DifficultyMath.Speed(ImmuneDifficulty.Fierce), Is.GreaterThan(1f));
            // A one-plate bump still costs a plate when gentle; a three-plate spit costs two.
            Assert.That(DifficultyMath.Plates(1, ImmuneDifficulty.Gentle), Is.EqualTo(1));
            Assert.That(DifficultyMath.Plates(3, ImmuneDifficulty.Gentle), Is.EqualTo(2));
            Assert.That(DifficultyMath.Plates(3, ImmuneDifficulty.Normal), Is.EqualTo(3));
            Assert.That(DifficultyMath.Plates(3, ImmuneDifficulty.Fierce), Is.EqualTo(4));
            Assert.That(DifficultyMath.Plates(0, ImmuneDifficulty.Fierce), Is.EqualTo(0));
            Assert.That(DifficultyMath.BreakFreeTime(4f, ImmuneDifficulty.Gentle), Is.GreaterThan(4f));
            Assert.That(DifficultyMath.BreakFreeTime(4f, ImmuneDifficulty.Fierce), Is.EqualTo(4f));
        }

        /// <summary>32.2: the bosses, the finale runs and the body clock follow the difficulty too.</summary>
        [Test]
        public void BossesAndFinalesFollowTheDifficultyAndNormalIsUnchanged()
        {
            ImmuneDifficulty gentle = ImmuneDifficulty.Gentle, normal = ImmuneDifficulty.Normal, fierce = ImmuneDifficulty.Fierce;
            foreach (System.Func<ImmuneDifficulty, float> of in new System.Func<ImmuneDifficulty, float>[] { DifficultyMath.Opening, DifficultyMath.RunTime })
            {
                Assert.That(of(normal), Is.EqualTo(1f));
                Assert.That(of(gentle), Is.GreaterThan(1f), "more time");
                Assert.That(of(fierce), Is.InRange(0.5f, 0.99f), "less, but not hopeless");
            }
            Assert.That(DifficultyMath.RunPace(normal), Is.EqualTo(1f));
            Assert.That(DifficultyMath.RunPace(gentle), Is.LessThan(1f));
            Assert.That(DifficultyMath.RunPace(fierce), Is.GreaterThan(1f));
            Assert.That(DifficultyMath.BossHeals(gentle), Is.False);
            Assert.That(DifficultyMath.BossHeals(normal) && DifficultyMath.BossHeals(fierce), Is.True);
            // What chases you stays slower than you are, even at its fiercest.
            Assert.That(StomachRunMath.Rise(5f, 5.5f * DifficultyMath.RunPace(fierce)), Is.LessThan(5.5f));
            Assert.That(KidneyRunMath.Speed(5f, 5.5f * DifficultyMath.RunPace(fierce), 0f), Is.LessThan(5.5f));
            // The clocks grow and shrink as a whole.
            Assert.That(GutRunMath.AfterPatch(100f, DifficultyMath.RunTime(gentle)), Is.EqualTo(GutRunMath.MostSeconds * DifficultyMath.RunTime(gentle)));
            Assert.That(LiverRunMath.AfterStore(0f, DifficultyMath.RunTime(fierce)), Is.EqualTo(LiverRunMath.SecondsPerStore * DifficultyMath.RunTime(fierce)).Within(1e-4f));
        }

        [Test]
        public void LookSpeedIsOneAtTheMiddleOfTheSlider()
        {
            Assert.That(GameSettings.SensitivityScale(0.5f), Is.EqualTo(1f).Within(1e-4f));
            Assert.That(GameSettings.SensitivityScale(0f), Is.EqualTo(0.25f).Within(1e-4f));
            Assert.That(GameSettings.SensitivityScale(1f), Is.EqualTo(4f).Within(1e-4f));
            Assert.That(GameSettings.SensitivityScale(0.7f), Is.GreaterThan(GameSettings.SensitivityScale(0.6f)));
        }

        [Test]
        public void ACaptionSaysWhichSideASoundIsOn()
        {
            Vector3 r = Vector3.right, u = Vector3.up, f = Vector3.forward;
            Assert.That(CaptionMath.Side(r, u, f, new Vector3(-5f, 0f, 1f)), Is.EqualTo("to your left"));
            Assert.That(CaptionMath.Side(r, u, f, new Vector3(5f, 1f, 0f)), Is.EqualTo("to your right"));
            Assert.That(CaptionMath.Side(r, u, f, new Vector3(1f, 0f, -6f)), Is.EqualTo("behind you"));
            Assert.That(CaptionMath.Side(r, u, f, new Vector3(0f, 6f, 1f)), Is.EqualTo("above you"));
            Assert.That(CaptionMath.Side(r, u, f, new Vector3(0f, -6f, 1f)), Is.EqualTo("below you"));
            Assert.That(CaptionMath.Side(r, u, f, new Vector3(0.5f, 0f, 9f)), Is.EqualTo("ahead"));
            Assert.That(CaptionMath.Line(AgentVoices.Kind.Neutrophil, false, "to your left"), Is.EqualTo("[a neutrophil ticking, to your left]"));
        }

        [Test]
        public void SomethingInTheFogOrOffScreenIsNotSeen()
        {
            // The lungs' fog (0.042): clear at 10 m, mostly hidden by 30 m.
            Assert.That(CaptionMath.Seen(new Vector3(0.5f, 0.5f, 10f), 10f, 0.042f), Is.True);
            Assert.That(CaptionMath.Seen(new Vector3(0.5f, 0.5f, 30f), 30f, 0.042f), Is.False);
            Assert.That(CaptionMath.Seen(new Vector3(1.3f, 0.5f, 5f), 5f, 0.042f), Is.False, "off to the side");
            Assert.That(CaptionMath.Seen(new Vector3(0.5f, 0.5f, -5f), 5f, 0.042f), Is.False, "behind");
            Assert.That(CaptionMath.FogVisibility(0f, 0.042f), Is.EqualTo(1f));
            Assert.That(CaptionMath.FogVisibility(20f, 0f), Is.EqualTo(1f));
        }

        [Test]
        public void CaptionsForTheSameThingUpdateInPlace()
        {
            Captions.Clear();
            Captions.Show("a", "[one]");
            Captions.Show("a", "[one, closer]");
            Captions.Show("b", "[two]");
            Assert.That(Captions.Shown.Count, Is.EqualTo(2));
            Assert.That(Captions.Shown[0].Text, Is.EqualTo("[one, closer]"));
            for (int i = 0; i < 5; i++) Captions.Show("x" + i, "[more]");
            Assert.That(Captions.Shown.Count, Is.LessThanOrEqualTo(3), "never a wall of captions");
            Captions.Clear();
        }

        [Test]
        public void EveryRemappableActionHasAControlInBothSchemes()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            foreach (Bindings.Row row in Bindings.Rows)
            {
                Assert.That(Bindings.ActionOf(row), Is.Not.Null, row.Action);
                Assert.That(Bindings.PathOf(row, Bindings.KeyboardGroup), Is.Not.Null.And.Not.Empty, row.Label + " (keyboard)");
                if (row.PadFixed == null && row.Action != "Player/Map")
                    Assert.That(Bindings.PathOf(row, Bindings.GamepadGroup), Is.Not.Null.And.Not.Empty, row.Label + " (gamepad)");
            }
            Assert.That(Bindings.Clashes(Bindings.KeyboardGroup), Is.EqualTo(0));
            Assert.That(Bindings.Clashes(Bindings.GamepadGroup), Is.EqualTo(0));
        }

        [Test]
        public void TakingAnotherActionsKeySwapsThem()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            Bindings.Row dock = Find("Player/Dock"), burst = Find("Player/Burst");
            Assert.That(Bindings.PathOf(dock, Bindings.KeyboardGroup), Is.EqualTo("<Keyboard>/e"));
            Assert.That(Bindings.PathOf(burst, Bindings.KeyboardGroup), Is.EqualTo("<Keyboard>/f"));
            Bindings.Assign(dock, Bindings.KeyboardGroup, "<Keyboard>/f");
            Assert.That(Bindings.PathOf(dock, Bindings.KeyboardGroup), Is.EqualTo("<Keyboard>/f"));
            Assert.That(Bindings.PathOf(burst, Bindings.KeyboardGroup), Is.EqualTo("<Keyboard>/e"), "burst gets dock's old key");
            Assert.That(Bindings.Clashes(Bindings.KeyboardGroup), Is.EqualTo(0));
            // A composite part (swim forward) can be moved too, and the gamepad is untouched.
            Bindings.Row forward = Find("Player/Move", "up");
            Bindings.Assign(forward, Bindings.KeyboardGroup, "<Keyboard>/i");
            Assert.That(Bindings.PathOf(forward, Bindings.KeyboardGroup), Is.EqualTo("<Keyboard>/i"));
            Assert.That(Bindings.PathOf(dock, Bindings.GamepadGroup), Is.EqualTo("<Gamepad>/rightTrigger"));
        }

        private static Bindings.Row Find(string action, string part = null)
        {
            foreach (Bindings.Row r in Bindings.Rows)
                if (r.Action == action && r.Part == part) return r;
            Assert.Fail(action);
            return null;
        }
    }
}
