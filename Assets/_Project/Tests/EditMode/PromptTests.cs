using System.IO;
using System.Text.RegularExpressions;
using Lysogenic.Core;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 22.2: prompts name the control you'd press now, for the device you're using, after any remap.</summary>
    public sealed class PromptTests
    {
        [TearDown]
        public void TearDown()
        {
            Prompts.Forced = null;
            Bindings.ClearOverrides();
        }

        [Test]
        public void ATokenBecomesTheKeyOrTheButton()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            Prompts.Forced = Prompts.Device.Keyboard;
            Assert.That(Prompts.Fill("Press {Dock} to dock."), Is.EqualTo("Press <b>E</b> to dock."));
            Assert.That(Prompts.Fill("{Scan}"), Is.EqualTo("<b>right mouse</b>"));
            Assert.That(Prompts.Fill("{Move}"), Is.EqualTo("<b>W A S D</b>"));
            Assert.That(Prompts.Fill("{Turn}"), Is.EqualTo("<b>A / D</b>"));
            Assert.That(Prompts.Fill("{Vertical+} up, {Vertical-} down"), Is.EqualTo("<b>Space</b> up, <b>Ctrl</b> down"));
            Assert.That(Prompts.Fill("{Back}"), Is.EqualTo("<b>Esc</b>"));
            Prompts.Forced = Prompts.Device.Gamepad;
            Assert.That(Prompts.Fill("Press {Dock} to dock."), Is.EqualTo("Press <b>RT</b> to dock."));
            Assert.That(Prompts.Fill("{Ram}"), Is.EqualTo("<b>X</b>"));
            Assert.That(Prompts.Fill("{Move}"), Is.EqualTo("<b>the left stick</b>"));
            Assert.That(Prompts.Fill("{Notebook}"), Is.EqualTo("<b>View</b>"));
            Assert.That(Prompts.Fill("{Back}"), Is.EqualTo("<b>B</b>"));
        }

        [Test]
        public void ARemapShowsInEveryPrompt()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            Prompts.Forced = Prompts.Device.Keyboard;
            Bindings.Row dock = null;
            foreach (Bindings.Row r in Bindings.Rows) if (r.Action == "Player/Dock") dock = r;
            Bindings.Assign(dock, Bindings.KeyboardGroup, "<Keyboard>/f");
            Assert.That(Prompts.Fill("{Dock} dock, {Burst} burst"), Is.EqualTo("<b>F</b> dock, <b>E</b> burst"));
        }

        [Test]
        public void TextWithoutTokensIsLeftAlone()
        {
            Assert.That(Prompts.Fill("Nothing to fill."), Is.EqualTo("Nothing to fill."));
            Assert.That(Prompts.Fill("{NoSuchAction} and {"), Is.EqualTo("{NoSuchAction} and {"));
            Assert.That(Prompts.Fill(null), Is.Null);
        }

        [Test]
        public void PadButtonsUseThePadsOwnNames()
        {
            Assert.That(Prompts.Pad("<Gamepad>/buttonSouth"), Is.EqualTo("A").Or.EqualTo("Cross"));
            Assert.That(Prompts.Pad("<Gamepad>/dpad/up"), Is.EqualTo("D-pad up"));
            Assert.That(Prompts.Control("<Mouse>/leftButton"), Is.EqualTo("left click"));
            Assert.That(Prompts.Control("<Keyboard>/leftShift"), Is.EqualTo("Shift"));
        }

        /// <summary>No text the player reads names a key outright: each goes through a token, so remaps and gamepads show.</summary>
        [Test]
        public void NoPlayerTextNamesAKeyOutright()
        {
            string root = Path.Combine(Application.dataPath, "_Project/Scripts/Runtime");
            var key = new Regex(@"<b>(E|F|G|Q|R|T|C|V|M|X|Tab|Esc|Space|Ctrl|Shift|W A S D|right mouse|left click)</b>|\((click|Shift|left click|right mouse)\)|M\(.*(\([A-Z]\)|with [A-Z] |holding [A-Z],)");
            foreach (string file in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
            {
                string name = Path.GetFileName(file);
                // The developer overlay (F1) and the benchmark aren't for players.
                if (name == "DevOverlay.cs" || name == "PerfBench.cs" || name == "LookDevRoom.cs" || name == "RhythmPanel.cs") continue;
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                {
                    string l = lines[i].Trim();
                    if (l.StartsWith("//") || l.StartsWith("///")) continue;
                    Assert.That(key.IsMatch(l), Is.False, $"{name}:{i + 1} names a key: {l}");
                }
            }
        }
    }
}
