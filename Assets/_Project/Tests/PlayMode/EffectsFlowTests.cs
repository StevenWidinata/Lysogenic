using System.Collections;
using System.Linq;
using Lysogenic.Combat;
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
    /// <summary>Phase 20.5: in the real lungs, each thing that happens throws off its own bits, and they all clear away.</summary>
    public sealed class EffectsFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-effects-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.timeScale = 1f;
            Experience.Restore(0);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator BurstsAlarmsHitsPopsAndGemsAllShowAndClearAway()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            Effects fx = Effects.Current;
            Assert.That(fx, Is.Not.Null);
            GameObject player = GameObject.FindWithTag("Player");
            var target = player.GetComponent<ImmuneTarget>();

            // A cell bursts; its alarm then flies to its neighbours.
            HostCell cell = HostCell.Cells.First(c => c.name == "Lining Cell 1");
            int warned = 0;
            void OnWarned(HostCell a, HostCell b) => warned++;
            HostCell.Warned += OnWarned;
            int beads = 0;
            try
            {
                Assert.That(cell.InfectBySwarm(), Is.True);
                Assert.That(cell.Burst(), Is.True);
                yield return null;
                Assert.That(fx.Alive(Effects.Bits.Shreds), Is.GreaterThan(5), "the membrane tears");
                Assert.That(fx.Alive(Effects.Bits.TissueDrops), Is.GreaterThan(10));
                Assert.That(fx.PopsShowing, Is.GreaterThan(0), "and a ring");
                for (float t = 0f; t < 4.5f; t += Time.deltaTime) { yield return null; beads = Mathf.Max(beads, fx.Alive(Effects.Bits.Beads)); }
            }
            finally
            {
                HostCell.Warned -= OnWarned;
            }
            Assert.That(warned, Is.GreaterThan(0), "a neighbour in reach was warned");
            Assert.That(beads, Is.GreaterThan(2), "and you see it being warned");

            // You're hit: chips of shell.
            Assert.That(target.Strike(1, "Test", player.transform.position + Vector3.forward, 4f), Is.True);
            yield return null;
            Assert.That(fx.Alive(Effects.Bits.Chips), Is.GreaterThan(2));

            // An immune cell pops: drops, then gems, then a twinkle as you pick them up.
            Neutrophil n = ImmuneAgent.All.OfType<Neutrophil>().First();
            n.Place(player.transform.position + Vector3.up * 1.5f, Vector3.up);
            int gained = 0;
            void OnCollected(Vector3 at) => gained++;
            ExpDrops.Collected += OnCollected;
            try
            {
                n.Pop();
                yield return null;
                Assert.That(fx.Alive(Effects.Bits.PaleDrops), Is.GreaterThan(5));
                for (float t = 0f; t < 4f && gained == 0; t += Time.deltaTime) yield return null;
                Assert.That(gained, Is.GreaterThan(0), "the gems came to you");
                yield return null;
                Assert.That(fx.Alive(Effects.Bits.GoldSparks), Is.GreaterThan(0));
            }
            finally
            {
                ExpDrops.Collected -= OnCollected;
            }

            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.gameObject.SetActive(false);
            yield return new WaitForSeconds(3f);
            foreach (Effects.Bits kind in System.Enum.GetValues(typeof(Effects.Bits)))
                Assert.That(fx.Alive(kind), Is.EqualTo(0), $"{kind} cleared away");
            Assert.That(fx.PopsShowing, Is.EqualTo(0));
        }

        [UnityTest]
        public IEnumerator TheCoughTearsAirPastYouAndStops()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 15f; t += Time.unscaledDeltaTime) yield return null;
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.gameObject.SetActive(false);
            yield return null;
            Effects fx = Effects.Current;
            Assert.That(fx.Alive(Effects.Bits.Streaks), Is.EqualTo(0));
            CoughBlast air = LungsCough.Current.Blast;
            int most = 0;
            for (float t = 0f; t < 0.6f; t += Time.deltaTime)
            {
                air.Strength = 20f;
                yield return null;
                most = Mathf.Max(most, fx.Alive(Effects.Bits.Streaks));
            }
            Assert.That(most, Is.GreaterThan(8), "streaks of air");
            air.Strength = 0f;
            yield return new WaitForSeconds(1f);
            Assert.That(fx.Alive(Effects.Bits.Streaks), Is.EqualTo(0));
        }
    }
}
