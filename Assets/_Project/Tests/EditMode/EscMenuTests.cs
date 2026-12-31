using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Progression;
using NUnit.Framework;

namespace Lysogenic.Tests
{
    /// <summary>The Esc menu's own pages say everything there is: every named combo, and every germ's kit.</summary>
    public sealed class EscMenuTests
    {
        [TearDown]
        public void TearDown() => Prompts.Forced = null;

        [Test]
        public void EveryNamedComboIsListedOnceWithItsKeys()
        {
            Assume.That(UnityEngine.InputSystem.InputSystem.actions, Is.Not.Null);
            var listed = new List<ComboMove>();
            foreach (Prompts.Device d in new[] { Prompts.Device.Keyboard, Prompts.Device.Gamepad })
            {
                Prompts.Forced = d;
                listed.Clear();
                foreach ((ComboMove move, string keys, string what) in EscMenu.Combos)
                {
                    listed.Add(move);
                    Assert.That(ComboMath.Name(move), Is.Not.Null.And.Not.Empty);
                    Assert.That(Prompts.Fill(keys), Does.Not.Contain("{").And.Not.Contain("(unbound)"), $"{move} on {d}");
                    Assert.That(what, Is.Not.Empty);
                }
            }
            Assert.That(listed, Is.Unique);
            foreach (ComboMove move in System.Enum.GetValues(typeof(ComboMove)))
                if (ComboMath.Name(move) != null) Assert.That(listed, Does.Contain(move), $"{move} isn't on the page");
        }

        [Test]
        public void TheListedKeysMakeThoseMoves()
        {
            Assert.That(ComboMath.Next(3, false, false, false), Is.EqualTo(ComboMove.Flurry), "four clicks");
            Assert.That(ComboMath.Next(0, true, false, false), Is.EqualTo(ComboMove.Heavy), "a hold");
            Assert.That(ComboMath.Next(1, true, false, false), Is.EqualTo(ComboMove.Uppercut), "a click, then a hold");
            Assert.That(ComboMath.Next(2, true, false, false), Is.EqualTo(ComboMove.Skewer), "two clicks, then a hold");
            Assert.That(ComboMath.Next(3, true, false, false), Is.EqualTo(ComboMove.Slam), "three clicks, then a hold");
            Assert.That(ComboMath.Next(0, false, true, false), Is.EqualTo(ComboMove.DashStrike), "a dodge, then a click");
            Assert.That(ComboMath.Next(0, false, false, true), Is.EqualTo(ComboMove.Dive), "a rise, then a click");
            Assert.That(ComboMath.CellBurstFrom, Is.EqualTo(3), "three hits, then burst");
            Assert.That(ComboMath.BonusDamage(5), Is.EqualTo(1));
            Assert.That(ComboMath.BonusDamage(10), Is.EqualTo(2));
            Assert.That(ComboMath.BonusDamage(20), Is.EqualTo(3));
        }

        [Test]
        public void EveryGermSaysWhatItsAttackSkillAndUltimateDo()
        {
            foreach (SpeciesInfo s in SpeciesCatalog.All)
            {
                Assert.That(s.AttackText, Is.Not.Null.And.Not.Empty, s.Id);
                Assert.That(s.SkillText, Is.Not.Null.And.Not.Empty, s.Id);
                Assert.That(s.UltimateText, Is.Not.Null.And.Not.Empty, s.Id);
            }
        }
    }
}
