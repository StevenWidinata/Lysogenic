using System.Collections;
using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 17.5: Phase 17's "done when" in code. In the real lungs, each species beats the dust keeper in its own way
    /// (GDD 6.12): the virus sneaks its six arena cells and storms it with copies; the shape-shifter takes the cells
    /// under its nose behind New shape; the bacterium plants colonies in its sac and blooms them. Each then finishes it
    /// with the weakest ram on its glowing nucleus during its stalls, swimming out of the sac to escape the big breath.
    /// No input is pressed: the tricks go through the real kit (<see cref="SpeciesAbilities"/>).
    /// </summary>
    public sealed class DustKeeperBeatenTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Disguise.Clear();
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-boss-beaten-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Disguise.Clear();
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheVirusSneaksItsCellsAndStormsItWithCopies()
        {
            yield return NewGame(0, SpeciesCatalog.Virus);
            DustKeeper k = Keeper();
            ImmuneTarget player = ImmuneTarget.Current;
            var swim = player.GetComponent<SwimController>();

            // Out of its sight, past the neck: its six cells, taken by copies.
            swim.Teleport(Outside);
            yield return null;
            foreach (HostCell c in ArenaCells(k)) Assert.That(c.InfectBySwarm(), Is.True);
            Assert.That(k.Sneaks, Is.EqualTo(DustKeeperMath.SneakCap));
            Assert.That(k.Stage, Is.EqualTo(3), "only the last stage left");

            // In: a cloud of copies and the Lytic storm.
            swim.Teleport(SpotNear(k));
            player.GetComponent<SwarmController>().Spawn(player.transform.position, 10);
            yield return null;
            PlayerSpecies.AddCharge(1f);
            string opened = null;
            void OnOpened(DustKeeper d, string why) => opened = why;
            DustKeeper.Opened += OnOpened;
            try
            {
                Assert.That(player.GetComponent<SpeciesAbilities>().TryUltimate(), Is.True, "the Lytic storm");
                yield return Until(() => opened != null, "the swarm makes it stall", 10f);
            }
            finally { DustKeeper.Opened -= OnOpened; }
            Assert.That(opened, Is.EqualTo(DustKeeper.ByCopies));
            yield return FightToTheEnd(k, player);
        }

        [UnityTest]
        public IEnumerator TheShapeShifterTakesTheCellsUnderItsNoseBehindNewShape()
        {
            yield return NewGame(LevelMath.TotalFor(3), SpeciesCatalog.ShapeShifter);
            DustKeeper k = Keeper();
            ImmuneTarget player = ImmuneTarget.Current;
            var swim = player.GetComponent<SwimController>();

            // In front of it, until it comes after you.
            float w = 0f, moved = -1f;
            while (!k.HuntingYou && w < 30f)
            {
                if (w - moved >= 1.5f) { swim.Teleport(InFront(k)); moved = w; }
                w += Time.deltaTime;
                yield return null;
            }
            Assert.That(k.HuntingYou, Is.True, "it comes after you");
            PlayerSpecies.AddCharge(1f);
            Assert.That(player.GetComponent<SpeciesAbilities>().TryUltimate(), Is.True, "New shape");
            yield return null;
            yield return null;
            Assert.That(k.HuntingYou, Is.False, "it lost track of you");
            foreach (HostCell c in ArenaCells(k)) Assert.That(c.InfectBySwarm(), Is.True);
            Assert.That(k.Sneaks, Is.EqualTo(DustKeeperMath.SneakCap), "all six, right in front of it");
            Assert.That(k.Stage, Is.EqualTo(3));

            // New shape wears off: now the fight.
            Disguise.Clear();
            yield return FightToTheEnd(k, player);
        }

        [UnityTest]
        public IEnumerator TheBacteriumPlantsColoniesInItsSacAndBloomsThem()
        {
            yield return NewGame(LevelMath.TotalFor(5), SpeciesCatalog.Bacterium);
            DustKeeper k = Keeper();
            ImmuneTarget player = ImmuneTarget.Current;
            var swim = player.GetComponent<SwimController>();

            swim.Teleport(Outside);
            yield return null;
            Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.forward, Vector3.back, new(0.6f, 0.6f, 0.5f), new(0.6f, -0.6f, -0.5f) };
            foreach (Vector3 d in dirs)
                Colony.Create(k.ArenaCentre + d.normalized * (k.ArenaRadius - 0.5f), -d, null, Colony.Origin.Planted, null, ColonyMath.Seedling);
            Assert.That(k.Sneaks, Is.EqualTo(DustKeeperMath.SneakCap), "six colonies planted behind its back");
            Assert.That(k.Stage, Is.EqualTo(3));

            swim.Teleport(SpotNear(k));
            yield return null;
            PlayerSpecies.AddCharge(1f);
            string opened = null;
            void OnOpened(DustKeeper d, string why) => opened = why;
            DustKeeper.Opened += OnOpened;
            try
            {
                Assert.That(player.GetComponent<SpeciesAbilities>().TryUltimate(), Is.True, "Bloom");
                Assert.That(opened, Is.EqualTo(DustKeeper.ByBloom), "spores burst at it and it stalls");
            }
            finally { DustKeeper.Opened -= OnOpened; }
            yield return FightToTheEnd(k, player);
        }

        // ---- The fight ----

        /// <summary>
        /// Ram its glowing nucleus once a stall with the weakest ram until it's beaten. Keep about 11 m from it inside
        /// its sac, and swim out of the sac while it breathes in.
        /// </summary>
        private static IEnumerator FightToTheEnd(DustKeeper k, ImmuneTarget player, float limit = 120f)
        {
            var swim = player.GetComponent<SwimController>();
            GameSession session = GameSession.Current;
            k.ConfigureLunge(25f, 0.3f, 2f, 1.5f);
            float t = 0f;
            int rams = 0;
            while (!k.IsBeaten && t < limit)
            {
                Assert.That(player.IsSwallowed, Is.False, "never swallowed in this fight");
                if (k.IsBreathing)
                {
                    swim.Teleport(Outside);
                    while (k.IsBreathing && t < limit) { t += Time.deltaTime; yield return null; }
                    swim.Teleport(SpotNear(k));
                }
                float d = Vector3.Distance(player.transform.position, k.transform.position);
                if (!k.PlayerInArena || d < 7f || d > 14f) swim.Teleport(SpotNear(k));
                if (k.WeakSpotOpen)
                {
                    k.TakeRam(1, player.transform.position, 8f, 0.5f);
                    rams++;
                }
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(k.IsBeaten, Is.True, $"beaten in {t:0} s with {rams} rams on its nucleus");
            yield return null;
            Assert.That(session.IsBossBeaten(DustKeeper.Id), Is.True, "and saved as beaten");
        }

        // ---- Helpers ----

        private static IEnumerator NewGame(int exp, string species)
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;
            Experience.Restore(exp);
            if (species != SpeciesCatalog.Virus) Assert.That(PlayerSpecies.Switch(species), Is.True, $"{species} is playable");
            yield return null;
        }

        private static DustKeeper Keeper()
        {
            DustKeeper k = DustKeeper.Current;
            Assert.That(k, Is.Not.Null);
            Assert.That(k.Health, Is.EqualTo(DustKeeperMath.Health));
            return k;
        }

        /// <summary>Just inside the right air sacs: out of the dust keeper's sac and out of its sight.</summary>
        private static Vector3 Outside => GameObject.Find("Right Air Sacs").transform.position;

        /// <summary>About 11 m from it, on the side towards the middle of its sac (out of reach of a 2 m lunge).</summary>
        private static Vector3 SpotNear(DustKeeper k)
        {
            Vector3 to = k.ArenaCentre - k.transform.position;
            Vector3 dir = to.sqrMagnitude > 1f ? to.normalized : Vector3.up;
            Vector3 spot = k.transform.position + dir * 11f;
            Vector3 off = spot - k.ArenaCentre;
            // Within 10 m of the middle: the lobes swell in from about 11.5 m.
            return off.magnitude > 10f ? k.ArenaCentre + off.normalized * 10f : spot;
        }

        /// <summary>9 m in front of it, kept within 12 m of the middle of its sac.</summary>
        private static Vector3 InFront(DustKeeper k)
        {
            Vector3 spot = k.transform.position + k.transform.forward * 9f;
            Vector3 off = spot - k.ArenaCentre;
            return off.magnitude > 12f ? k.ArenaCentre + off.normalized * 12f : spot;
        }

        private static List<HostCell> ArenaCells(DustKeeper k)
        {
            var cells = new List<HostCell>();
            foreach (HostCell c in HostCell.Cells)
                if (c.State == HostCell.CellState.Healthy && Vector3.Distance(c.transform.position, k.ArenaCentre) < k.ArenaRadius + 0.5f)
                    cells.Add(c);
            Assert.That(cells.Count, Is.EqualTo(6), "its six cells");
            return cells;
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f)
        {
            float t = 0f;
            while (!done() && t < limit) { t += Time.deltaTime; yield return null; }
            Assert.That(done(), Is.True, what);
        }
    }
}
