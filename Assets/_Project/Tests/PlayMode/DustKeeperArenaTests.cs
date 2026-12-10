using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 17.1: the dust keeper's air sac in the real lungs (decided 2026-12-10, GDD 6.12). A neck off the far side
    /// of the right air sacs leads into it; its six cells count towards the lungs; its lobes swell in on the exhale;
    /// the macrophage lives there now.
    /// </summary>
    public sealed class DustKeeperArenaTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-arena-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheArenaIsThroughANeckOffTheRightAirSacsWithSixCellsAndTheMacrophage()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            yield return null;

            GameObject arenaGo = GameObject.Find("Dust Keeper's Sac");
            GameObject sacsGo = GameObject.Find("Right Air Sacs");
            Assert.That(arenaGo, Is.Not.Null, "the arena is built");
            Assert.That(sacsGo, Is.Not.Null);
            Vector3 arena = arenaGo.transform.position, sacs = sacsGo.transform.position;
            Zone lungs = Zone.At(arena);
            Assert.That(lungs, Is.Not.Null, "inside the lungs");
            Assert.That(lungs.DisplayName, Is.EqualTo("Lungs"));

            // Through the neck: nothing solid from just inside the right air sacs' wall to the arena's middle.
            Vector3 dir = (arena - sacs).normalized;
            Vector3 from = sacs + dir * 12f;
            foreach (RaycastHit hit in Physics.RaycastAll(from, arena - from, Vector3.Distance(from, arena), ~0, QueryTriggerInteraction.Ignore))
                Assert.That(hit.collider.GetComponentInParent<ImmuneAgent>(), Is.Not.Null, $"the neck is open (hit {hit.collider.name})");
            Assert.That(Vector3.Distance(arena, sacs), Is.GreaterThan(15f + 18f), "its own sac, past the right air sacs' wall");

            int inArena = 0;
            foreach (HostCell c in HostCell.Cells)
                if (c.Zone == lungs && Vector3.Distance(c.transform.position, arena) < 18.5f) inArena++;
            Assert.That(inArena, Is.EqualTo(6), "six cells line its walls");
            Assert.That(lungs.CellCount, Is.EqualTo(23));

            Macrophage keeper = null;
            foreach (Macrophage m in Object.FindObjectsByType<Macrophage>(FindObjectsSortMode.None))
                if (m.gameObject.scene.name == "Zone_Lungs") keeper = m;
            Assert.That(keeper, Is.Not.Null);
            Assert.That(Vector3.Distance(keeper.transform.position, arena), Is.LessThan(18f), "the macrophage lives in the arena now");

            // The lobes are bigger on the breath out than on the breath in.
            Transform lobe = arenaGo.transform.Find("Lobes/Lobe 1");
            Assert.That(lobe, Is.Not.Null);
            float smallest = float.MaxValue, biggest = 0f;
            for (float w = 0f; w < 7f; w += Time.deltaTime)
            {
                float s = lobe.localScale.x;
                smallest = Mathf.Min(smallest, s);
                biggest = Mathf.Max(biggest, s);
                yield return null;
            }
            Assert.That(biggest - smallest, Is.GreaterThan(3f), $"the lobes breathe ({smallest:0.0} to {biggest:0.0})");
            Assert.That(arenaGo.GetComponent<NotebookScanTarget>(), Is.Not.Null, "it scans as the air sacs");
        }
    }
}
