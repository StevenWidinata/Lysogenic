using Lysogenic.Combat;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 16.3: the bacterium's catalogue entry, the tail lash's arc, the slime shield and saved colonies (GDD 3.3).</summary>
    public sealed class BacteriumTests
    {
        [TearDown]
        public void TearDown()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
        }

        [Test]
        public void TheBacteriumIsPlayableFromLevelFive()
        {
            SpeciesInfo b = SpeciesCatalog.Find(SpeciesCatalog.Bacterium);
            Assert.That(b.Built, Is.True);
            Assert.That(b.Attack, Is.EqualTo(BasicAttack.TailLash));
            Assert.That(b.AttackName, Is.EqualTo("Tail lash"));
            Assert.That(SpeciesCatalog.CanPlay(SpeciesCatalog.Bacterium, 4), Is.False);
            Assert.That(SpeciesCatalog.Next(SpeciesCatalog.ShapeShifter, 5), Is.EqualTo(SpeciesCatalog.Bacterium));
            Assert.That(SpeciesCatalog.Next(SpeciesCatalog.Bacterium, 5), Is.EqualTo(SpeciesCatalog.Virus), "back round to the virus");

            Experience.Restore(LevelMath.TotalFor(5));
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            Assert.That(PlayerSpecies.BuildsColonies, Is.True);
            Assert.That(PlayerSpecies.PlateBonus, Is.EqualTo(1), "6 plates against the virus's 5");
            Assert.That(PlayerSpecies.SpeedFactor, Is.EqualTo(0.85f));
            Assert.That(SpikeRam.TailLash, Is.True);
            PlayerSpecies.Restore(null, 0f);
            Assert.That(PlayerSpecies.BuildsColonies, Is.False, "the viruses get inside cells");
        }

        [Test]
        public void TheLashSweepsAWideArcInFrontWithShortReach()
        {
            Vector3 o = Vector3.zero, f = Vector3.forward;
            const float r = 0.7f, reach = CombatMath.LashReach, half = CombatMath.LashHalfAngle;
            Assert.That(CombatMath.InArc(o, f, new Vector3(0f, 0f, 2f), r, reach, half), Is.True, "straight ahead");
            Assert.That(CombatMath.InArc(o, f, new Vector3(2f, 0f, 1f), r, reach, half), Is.True, "well off to the side, inside 70 degrees");
            Assert.That(CombatMath.InArc(o, f, new Vector3(2f, 0f, -0.2f), r, reach, half), Is.False, "beside and a little behind");
            Assert.That(CombatMath.InArc(o, f, new Vector3(0f, 0f, -2f), r, reach, half), Is.False, "behind");
            Assert.That(CombatMath.InArc(o, f, new Vector3(0f, 0f, 3.5f), r, reach, half), Is.False, "too far");
            Assert.That(CombatMath.InArc(o, f, new Vector3(0f, 0f, -0.5f), r, reach, half), Is.True, "touching you counts from any side");

            Assert.That(CombatMath.Lash.Damage, Is.EqualTo(1));
            Assert.That(CombatMath.Lash.Knockback, Is.GreaterThan(CombatMath.Jab.Knockback), "a big shove");
        }

        [Test]
        public void TheShieldStopsWhatComesFromTheFront()
        {
            Assert.That(CombatMath.ShieldBlocks(Vector3.forward, Vector3.zero, new Vector3(0f, 0f, 3f)), Is.True);
            Assert.That(CombatMath.ShieldBlocks(Vector3.forward, Vector3.zero, new Vector3(3f, 0f, 0.2f)), Is.True, "the whole front half");
            Assert.That(CombatMath.ShieldBlocks(Vector3.forward, Vector3.zero, new Vector3(0f, 0f, -3f)), Is.False, "behind lands");
            Assert.That(CombatMath.ShieldBlocks(Vector3.forward, Vector3.zero, new Vector3(3f, 0f, -0.2f)), Is.False);
        }

        [Test]
        public void TheCoatIsLearnedLikeASpike()
        {
            var memory = new SpikeMemory();
            memory.Expose(ReceptorShape.Coat, 0.4f);
            Assert.That(memory.IsLearned(ReceptorShape.Coat), Is.True);
            Assert.That(memory.IsLearned(ReceptorShape.Wedge), Is.False, "the viruses' spikes are their own");
            memory.Step(10f, ReceptorShape.Wedge, true, 1f);
            Assert.That(memory[ReceptorShape.Coat], Is.LessThan(0.4f), "forgotten slowly while you play a virus");
        }

        [Test]
        public void ColoniesAreSavedWithTheOneYouRestedInLast()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            string a = s.AddColony("Zone_Lungs", new Vector3(1f, 2f, 3f), Vector3.up);
            string b = s.AddColony("Zone_Lungs", new Vector3(9f, 2f, 3f), Vector3.right);
            Assert.That(a, Is.Not.EqualTo(b));
            s.lastColony = b;
            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back.colonies.Count, Is.EqualTo(2));
            Assert.That(back.colonies[1].normal, Is.EqualTo(Vector3.right));
            Assert.That(back.colonies[0].position, Is.EqualTo(new Vector3(1f, 2f, 3f)));
            Assert.That(back.lastColony, Is.EqualTo(b));
            Assert.That(back.AddColony("Zone_Lungs", Vector3.zero, Vector3.up), Is.Not.EqualTo(a), "keys never repeat");

            GameState old = GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\"}");
            Assert.That(old.colonies, Is.Empty);
            Assert.That(old.nextColony, Is.EqualTo(1));
        }
    }
}
