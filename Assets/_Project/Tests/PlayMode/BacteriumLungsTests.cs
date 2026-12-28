using System.Collections;
using Lysogenic.Body;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 18.3 in the real lungs (decided 2026-12-10, GDD 6.12): the bacterium plants 1.5 times as fast on the breath
    /// in, and a golden patch beside each jackpot cell takes three held breaths in, grows a full-grown colony and pays
    /// like a jackpot.
    /// </summary>
    public sealed class BacteriumLungsTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-bacterium-lungs-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            if (BodyRhythm.Current != null) BodyRhythm.Current.ClearBreathOverride();
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator AGoldenPatchSitsBesideEachJackpotCell()
        {
            yield return NewGame();
            Zone lungs = Zone.At(GameObject.Find("Lining Cell 1").transform.position);
            Assert.That(GoldenPatch.All.Count, Is.EqualTo(3));
            for (int i = 1; i <= 3; i++)
            {
                GoldenPatch p = GameObject.Find($"Golden Patch {i}").GetComponent<GoldenPatch>();
                Transform cell = GameObject.Find($"Jackpot Cell {i}").transform;
                Assert.That(Vector3.Distance(p.Point, cell.position), Is.LessThan(5f), $"patch {i} beside jackpot {i}");
                Assert.That(Zone.At(p.Point), Is.EqualTo(lungs));
                Assert.That(p.IsUsed, Is.False);
                Assert.That(p.GetComponentsInChildren<BreathRing>().Length, Is.EqualTo(JackpotMath.Rings));
            }
            Assert.That(lungs.Breathes, Is.True, "the lungs' walls breathe");
        }

        [UnityTest]
        public IEnumerator PlantingIsFasterOnTheBreathIn()
        {
            yield return NewGame();
            BodyRhythm rhythm = BodyRhythm.Current;
            DockingController dock = Dock();

            rhythm.SetBreathOverride(0.5f, 1f);
            float open = 0f;
            yield return Plant(dock, NearCell("Lining Cell 1"), t => open = t);
            rhythm.SetBreathOverride(0.5f, -1f);
            float shut = 0f;
            yield return Plant(dock, NearCell("Lining Cell 2"), t => shut = t);
            Assert.That(open, Is.EqualTo(Colony.PlantSeconds / InhaleMath.LockBonus).Within(0.25f), "1.5 times as fast breathing in");
            Assert.That(shut, Is.EqualTo(Colony.PlantSeconds).Within(0.25f), "as usual breathing out");
        }

        [UnityTest]
        public IEnumerator AGoldenPatchTakesThreeHeldBreathsInGrowsAMatAndPays()
        {
            yield return NewGame();
            BodyRhythm rhythm = BodyRhythm.Current;
            DockingController dock = Dock();
            ImmuneTarget player = dock.GetComponent<ImmuneTarget>();
            GoldenPatch patch = GameObject.Find("Golden Patch 1").GetComponent<GoldenPatch>();
            int material = Genome.Material, exp = Experience.Exp;

            rhythm.SetBreathOverride(0.5f, -1f);
            dock.KeepPlanting = true;
            Assert.That(dock.StartPlanting(patch.Point, patch.Normal), Is.True);
            yield return null;
            Assert.That(dock.IsGoldenPlanting, Is.True, "on the golden patch");
            Assert.That(player.Unnoticed, Is.True, "nothing notices you while you plant here");
            yield return new WaitForSeconds(1f);
            Assert.That(dock.PlantRingsLit, Is.EqualTo(0), "only the breath in counts");

            for (int breath = 1; breath <= JackpotMath.Rings; breath++)
            {
                rhythm.SetBreathOverride(0.5f, 1f);
                yield return new WaitForSeconds(JackpotMath.RingHold + 0.3f);
                if (breath == JackpotMath.Rings) break;
                Assert.That(dock.PlantRingsLit, Is.EqualTo(breath), $"a ring for breath {breath}");
                Assert.That(patch.RingsLit, Is.EqualTo(breath), "the patch shows it");
                rhythm.SetBreathOverride(0.5f, -1f);
                yield return new WaitForSeconds(0.5f);
            }
            dock.KeepPlanting = false;
            Assert.That(dock.IsPlanting, Is.False, "three in a row: it took");
            Colony c = Colony.Nearest(patch.Point, 1f, out _);
            Assert.That(c, Is.Not.Null, "a colony on the patch");
            Assert.That(c.IsMat, Is.True, "full-grown");
            Assert.That(c.Golden, Is.True);
            Assert.That(patch.IsUsed, Is.True, "the patch goes plain");
            Assert.That(player.Unnoticed, Is.False);
            Assert.That(Genome.Material - material, Is.EqualTo(JackpotMath.Material));
            Assert.That(Experience.Exp - exp, Is.EqualTo(JackpotMath.Exp));
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.JackpotPage), Is.True);
            Assert.That(GameSession.Current.IsPatchUsed(patch), Is.True, "saved as used");
        }

        private static IEnumerator Plant(DockingController dock, (Vector3 point, Vector3 normal) at, System.Action<float> done)
        {
            dock.KeepPlanting = true;
            Assert.That(dock.StartPlanting(at.point, at.normal), Is.True);
            float t = 0f;
            while (dock.IsPlanting && t < 5f) { t += Time.deltaTime; yield return null; }
            dock.KeepPlanting = false;
            Assert.That(dock.IsPlanting, Is.False, "planted");
            done(t);
            yield return new WaitForSeconds(0.2f);
        }

        /// <summary>A spot on the wall 3 m beside a cell.</summary>
        private static (Vector3, Vector3) NearCell(string name)
        {
            HostCell c = GameObject.Find(name).GetComponent<HostCell>();
            Vector3 n = c.Receptor.forward;
            Vector3 aside = Vector3.Cross(n, Vector3.up).normalized;
            return (c.transform.position + aside * 3f, n);
        }

        private static DockingController Dock() => GameObject.FindWithTag("Player").GetComponent<DockingController>();

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;
            // The opening holds the breath, and lets go of it (and of any these tests set) as soon as you plant.
            BreathedIn.Current?.Stop();
            yield return null;
            Experience.Restore(LevelMath.TotalFor(5));
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            yield return null;
        }
    }
}
