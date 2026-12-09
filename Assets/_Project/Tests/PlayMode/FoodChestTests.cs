using System.Collections;
using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 15.3, in the real game: six food chests, each in its own side pocket you can swim into (lungs: 2 sugar,
    /// 1 iron, 1 fat; bloodstream: 1 sugar, 1 iron). Holding Dock by one for two seconds absorbs it; letting go or
    /// being hit loses the progress; an absorbed chest stays empty, and that's saved. No input is pressed.
    /// </summary>
    public sealed class FoodChestTests
    {
        private const string Carina = "Food Chest: Carina";
        private const float Grace = 2.6f; // just past the 2.5 s you can't be hit after arriving
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-food-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            Experience.Restore(0);
            Genome.Restore(0, null);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator TheLungsHaveFourChestsEachInAPocketYouCanSwimInto()
        {
            yield return NewGame();
            List<FoodChest> lungs = InZone("Zone_Lungs");
            Assert.That(Count(lungs, FoodChest.Nutrient.Sugar), Is.EqualTo(2));
            Assert.That(Count(lungs, FoodChest.Nutrient.Iron), Is.EqualTo(1));
            Assert.That(Count(lungs, FoodChest.Nutrient.Fat), Is.EqualTo(1));
            AssertEachInItsOwnReachablePocket(lungs);
        }

        [UnityTest]
        public IEnumerator TheBloodstreamHasASugarAndAnIronChest()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            session.Travel("Zone_Bloodstream", "from-lungs");
            float t = 0f;
            while ((session.ZoneName != "Zone_Bloodstream" || session.State != GameSession.Mode.Playing) && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            yield return null;
            List<FoodChest> blood = InZone("Zone_Bloodstream");
            Assert.That(blood.Count, Is.EqualTo(2));
            Assert.That(Count(blood, FoodChest.Nutrient.Sugar), Is.EqualTo(1));
            Assert.That(Count(blood, FoodChest.Nutrient.Iron), Is.EqualTo(1));
            AssertEachInItsOwnReachablePocket(blood);
            Assert.That(InZone("Zone_Lungs").Count, Is.EqualTo(0), "the lungs' ones went with the lungs");
        }

        [UnityTest]
        public IEnumerator HoldingBySugarForTwoSecondsAbsorbsItAndItStaysEmpty()
        {
            GameSession session = null;
            yield return NewGame(s => session = s);
            ImmuneTarget player = Player();
            FoodChest sugar = Find(Carina);
            Assert.That(sugar.IsEmpty, Is.False);
            yield return LatchOn(player, sugar);

            yield return new WaitForSeconds(1f);
            Assert.That(player.Docker.IsAbsorbing, Is.True);
            Assert.That(player.GetComponent<SwimController>().IsHeld, Is.True, "you can't move while you absorb");
            Assert.That(Experience.Exp, Is.EqualTo(0));
            yield return new WaitForSeconds(1.3f);
            Assert.That(player.Docker.IsAbsorbing, Is.False);
            Assert.That(player.GetComponent<SwimController>().IsHeld, Is.False, "let go once it's done");
            Assert.That(sugar.IsEmpty, Is.True);
            Assert.That(Experience.Exp, Is.EqualTo(FoodChest.SugarExp));
            yield return null;
            Assert.That(player.Docker.ChestCandidate, Is.Null, "nothing left to absorb");
            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.IsChestEmpty("Zone_Lungs/" + Carina), Is.True, "saved the moment it was absorbed");

            // Reload: still empty, and the exp is kept.
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            session = GameSession.Current;
            session.Continue();
            yield return UntilPlaying(session);
            Assert.That(Find(Carina).IsEmpty, Is.True);
            Assert.That(Find("Food Chest: Left Air Sacs").IsEmpty, Is.False);
            Assert.That(Experience.Exp, Is.EqualTo(FoodChest.SugarExp));
        }

        [UnityTest]
        public IEnumerator LettingGoOrBeingHitLosesTheProgress()
        {
            yield return NewGame();
            yield return new WaitForSeconds(Grace);
            ImmuneTarget player = Player();
            FoodChest sugar = Find(Carina);

            yield return LatchOn(player, sugar);
            yield return new WaitForSeconds(1f);
            player.Docker.KeepAbsorbing = false;
            yield return null;
            yield return null;
            Assert.That(player.Docker.IsAbsorbing, Is.False, "let go");
            Assert.That(player.Docker.AbsorbProgress, Is.EqualTo(0f));
            Assert.That(sugar.IsEmpty, Is.False);

            yield return LatchOn(player, sugar);
            yield return new WaitForSeconds(1f);
            Assert.That(player.Strike(1, "test", sugar.LatchPoint + Vector3.up, 3f), Is.True);
            yield return null;
            Assert.That(player.Docker.IsAbsorbing, Is.False, "knocked off");
            Assert.That(sugar.IsEmpty, Is.False);
            Assert.That(Experience.Exp, Is.EqualTo(0));
            Assert.That(player.GetComponent<SwimController>().IsHeld, Is.False);
        }

        [UnityTest]
        public IEnumerator IronMendsYourPlatesAndFatGivesMaterial()
        {
            yield return NewGame();
            yield return new WaitForSeconds(Grace);
            ImmuneTarget player = Player();
            player.Plates.TakeHit(3, "test");
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max - 3));

            yield return Absorb(player, Find("Food Chest: Right Air Sacs, Near"));
            Assert.That(player.Plates.Current, Is.EqualTo(player.Plates.Max), "every cracked plate mended");

            int material = Genome.Material;
            yield return Absorb(player, Find("Food Chest: Left Air Sacs"));
            Assert.That(Genome.Material, Is.EqualTo(material + FoodChest.FatMaterial));
            Assert.That(Experience.Exp, Is.EqualTo(0), "fat and iron give no exp");
        }

        private static IEnumerator Absorb(ImmuneTarget player, FoodChest chest)
        {
            yield return LatchOn(player, chest);
            float t = 0f;
            while (!chest.IsEmpty && t < 4f)
            {
                t += Time.deltaTime;
                yield return null;
            }
            Assert.That(chest.IsEmpty, Is.True, $"absorbed the {chest.name}");
        }

        private static IEnumerator LatchOn(ImmuneTarget player, FoodChest chest)
        {
            player.GetComponent<SwimController>().Teleport(chest.LatchPoint);
            yield return null;
            Assert.That(player.Docker.ChestCandidate, Is.SameAs(chest));
            Assert.That(player.Docker.Prompt, Does.Contain("absorb"));
            player.Docker.KeepAbsorbing = true;
            Assert.That(player.Docker.HandleDockPress(), Is.True);
            Assert.That(player.Docker.IsAbsorbing, Is.True);
        }

        /// <summary>Each in a different pocket, inside the zone, with a clear swim from the chamber down to it.</summary>
        private static void AssertEachInItsOwnReachablePocket(List<FoodChest> chests)
        {
            var pockets = new HashSet<Transform>();
            foreach (FoodChest c in chests)
            {
                Assert.That(c.IsEmpty, Is.False, $"{c.name} starts full");
                Assert.That(pockets.Add(c.transform.parent), Is.True, $"{c.name} has a pocket of its own");
                Assert.That(Zone.At(c.LatchPoint), Is.Not.Null, $"{c.name} is inside the zone");
                // Out from the chest, back up the passage and into the chamber: nothing in the way for a virus.
                bool blocked = Physics.SphereCast(c.LatchPoint, 0.5f, c.Mouth.forward, out RaycastHit hit, 15f, ~0, QueryTriggerInteraction.Ignore);
                Assert.That(blocked, Is.False, $"the way to {c.name} is blocked by {(blocked ? hit.collider.name : "")} {hit.distance:0.0} m out");
            }
        }

        private static int Count(List<FoodChest> chests, FoodChest.Nutrient kind) => chests.FindAll(c => c.Kind == kind).Count;

        private static List<FoodChest> InZone(string zone)
        {
            var list = new List<FoodChest>();
            foreach (FoodChest c in FoodChest.All)
                if (c.gameObject.scene.name == zone) list.Add(c);
            return list;
        }

        private static FoodChest Find(string name)
        {
            foreach (FoodChest c in FoodChest.All)
                if (c.name == name) return c;
            Assert.Fail($"No {name}");
            return null;
        }

        private static IEnumerator NewGame(System.Action<GameSession> got = null)
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            Assert.That(session, Is.Not.Null);
            session.NewGame();
            yield return UntilPlaying(session);
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            got?.Invoke(session);
        }

        private static IEnumerator UntilPlaying(GameSession session)
        {
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f)
            {
                t += Time.unscaledDeltaTime;
                yield return null;
            }
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing), "the zone loaded");
            yield return null;
        }

        private static ImmuneTarget Player() => GameObject.FindWithTag("Player").GetComponent<ImmuneTarget>();
    }
}
