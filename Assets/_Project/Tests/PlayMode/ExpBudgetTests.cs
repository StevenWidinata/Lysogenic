using System.Collections;
using System.Collections.Generic;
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
    /// Phase 15's "done when", on paper: counts every source of exp the real slice holds on the way to the heart gate
    /// and checks that a player who fights and explores can reach its level in one run, while one who only sneaks
    /// falls short (and so sees what they're missing). Kept as a test so a change to any number, cell or chest that
    /// breaks the balance fails here. Second pops, extra alarms and coming back to the lungs aren't counted.
    /// </summary>
    public sealed class ExpBudgetTests
    {
        private const float CoughShare = 0.6f; // the lungs are taken over at 60% (SandboxBuilder.Lungs)
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-budget-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator AFighterReachesTheHeartGatesLevelAndASneakerFallsShort()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilIn(session, "Zone_Lungs");

            // Every immune cell the lungs can hold in one run: the ones on patrol and the reinforcement that comes when the
            // alarm goes up, each popped once. The T cells only come once most of the body is yours (32.1).
            int pops = 0, watchers = 0;
            var kinds = new List<string>();
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (a.gameObject.scene.name != "Zone_Lungs" || a is TCell) continue;
                pops += LevelMath.PopReward(a.ExpWorth, 0);
                kinds.Add(a.name);
                if (a.gameObject.activeInHierarchy && a.WatchesForYou) watchers++;
            }
            int cells = 0;
            foreach (HostCell c in HostCell.Cells) if (c.gameObject.scene.name == "Zone_Lungs") cells++;
            int cough = Mathf.CeilToInt(cells * CoughShare);
            int lungSugar = Sugar("Zone_Lungs");

            session.SetOrganFinished("Lungs", true);
            session.Travel("Zone_Bloodstream", "from-lungs");
            yield return UntilIn(session, "Zone_Bloodstream");
            int bloodSugar = Sugar("Zone_Bloodstream");
            int sugar = (lungSugar + bloodSugar) * FoodChest.SugarExp;

            int need = LevelMath.TotalFor(LevelMath.HeartGateLevel);
            int fighter = pops + sugar + cough * LevelMath.ExpForInfection;
            int sneaker = sugar + cells * LevelMath.ExpForInfection + watchers * LevelMath.ExpForSlipPast;
            Debug.Log($"[Budget] immune cells {string.Join(", ", kinds)}: {pops} exp; sugar chests {lungSugar} + {bloodSugar}: {sugar}; " +
                      $"cells {cells} (cough at {cough}); fighter {fighter}, sneaker {sneaker} (slipping past {watchers}); level 5 needs {need}");

            Assert.That(fighter, Is.GreaterThanOrEqualTo(need), "pop every cell once, open every sugar chest and take the lungs: level 5");
            Assert.That(sneaker, Is.LessThan(need), "only sneaking, even taking every cell, stays short of level 5");
            Assert.That(LevelMath.LevelFor(sneaker), Is.GreaterThanOrEqualTo(3), "but sneaking still moves you on");
        }

        private static int Sugar(string zone)
        {
            int n = 0;
            foreach (FoodChest c in FoodChest.All)
                if (c.gameObject.scene.name == zone && c.Kind == FoodChest.Nutrient.Sugar) n++;
            return n;
        }

        private static IEnumerator UntilIn(GameSession session, string zone)
        {
            float t = 0f;
            while ((session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            yield return null;
        }
    }
}
