using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
    /// The trader, sugar and accessories in the real game (Phase 36): you can swim up and talk, buy something and see it on
    /// you, find a crystal once, and get coins from a fight, and all of it is saved.
    /// </summary>
    public sealed class TraderFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-trader-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            TalkScreen.Current?.Close();
            Genome.Restore(0, new string[0]);
            Experience.Restore(0);
            Explored.Restore(null);
            Wallet.Restore(0, 0);
            Wardrobe.Restore(null, null);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator YouTalkBuyAHatAndWearIt()
        {
            yield return NewGame();
            Assert.That(Trader.All.Count, Is.EqualTo(1), "one in the lungs");
            Trader pip = Trader.All[0];
            Assert.That(Zone.At(pip.transform.position), Is.Not.Null, "inside the organ");
            Assert.That(Physics.CheckSphere(pip.transform.position, 0.9f, ~0, QueryTriggerInteraction.Ignore), Is.False, "not in a wall");
            Assert.That(pip.GetComponentsInChildren<MonoBehaviour>(true).Where(b => b is not Trader && b is not FaceLook), Is.Empty, "none of your own scripts");
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) Object.Destroy(a.gameObject);

            ImmuneTarget you = ImmuneTarget.Current;
            you.GetComponent<SwimController>().Teleport(pip.transform.position + pip.Facing * 2.2f);
            yield return null;
            yield return null;
            Assert.That(you.Docker.TraderCandidate, Is.EqualTo(pip));
            Assert.That(you.Docker.Prompt, Does.Contain(pip.Name));
            Assert.That(you.Docker.HandleDockPress(), Is.True);
            TalkScreen talk = TalkScreen.Current;
            Assert.That(talk.Showing, Is.EqualTo(TalkScreen.Page.Talk));
            Assert.That(talk.Line, Does.Contain("I'm Pip"), "it says who it is the first time");
            Assert.That(Time.timeScale, Is.EqualTo(0f), "nothing can hit you while you talk");
            talk.Say(1);
            Assert.That(talk.Line, Is.EqualTo(Trader.WhoLine));
            talk.Say(2);
            Assert.That(talk.Line, Does.Contain("lungs"));

            talk.Say(0);
            Assert.That(talk.Showing, Is.EqualTo(TalkScreen.Page.Shop));
            talk.Pick(Wardrobe.SantaHat);
            Assert.That(talk.Act(), Is.False, "no coins yet");
            Wallet.Earn(150, "test");
            Assert.That(talk.Act(), Is.True);
            Assert.That(Wardrobe.Worn, Is.EqualTo(Wardrobe.SantaHat));
            talk.Back();
            Assert.That(talk.Showing, Is.EqualTo(TalkScreen.Page.Talk), "back to the talk first");
            talk.Say(3);
            Assert.That(talk.IsOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f));
            yield return null;
            var look = you.GetComponentInChildren<AccessoryLook>();
            Assert.That(look.Shown, Is.EqualTo(Wardrobe.SantaHat));
            Assert.That(look.transform.Cast<Transform>().Count(t => t.name == "Accessory"), Is.EqualTo(1), "one hat");
            Assert.That(you.GetComponentsInChildren<Collider>().Any(c => c.transform.IsChildOf(look.transform)), Is.False, "it's only a look");

            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.accessories, Is.EqualTo(new[] { Wardrobe.SantaHat }));
            Assert.That(saved.worn, Is.EqualTo(Wardrobe.SantaHat));
            Assert.That(saved.coins, Is.EqualTo(150 - Wardrobe.Find(Wardrobe.SantaHat).Coins));
            Assert.That(GameSession.Current.HasMet(GoalLine.LungsZone), Is.True);
        }

        [UnityTest]
        public IEnumerator FromTheEscMenuYouCanChangeButNotBuy()
        {
            yield return NewGame();
            Wallet.Earn(500, "test");
            TalkScreen talk = TalkScreen.Current;
            Assert.That(talk.OpenWardrobe(), Is.True);
            talk.Pick(Wardrobe.TopHat);
            Assert.That(talk.Act(), Is.False, "buying needs a trader");
            Assert.That(Wallet.Coins, Is.EqualTo(500));
            Wardrobe.Restore(new[] { Wardrobe.TopHat }, null);
            Assert.That(talk.Act(), Is.True);
            Assert.That(Wardrobe.Worn, Is.EqualTo(Wardrobe.TopHat));
            Assert.That(talk.Act(), Is.True, "and off again");
            Assert.That(Wardrobe.Worn, Is.Null);
            talk.Back();
            Assert.That(talk.IsOpen, Is.False);
        }

        [UnityTest]
        public IEnumerator EverySugarCrystalCanBeReachedAndIsFoundOnce()
        {
            yield return NewGame();
            (int found, int all) = GameSession.Current.SugarHere;
            Assert.That(found, Is.EqualTo(0));
            Assert.That(all, Is.GreaterThanOrEqualTo(5), "enough to look for in the lungs");
            var places = new HashSet<string>();
            foreach (SugarCrystal c in SugarCrystal.All)
            {
                Assert.That(places.Add(c.Place), Is.True, $"one to a place: {c.Place}");
                Assert.That(Zone.At(c.transform.position), Is.Not.Null, $"{c.Place}'s is inside the organ");
                Assert.That(Physics.CheckSphere(c.transform.position, 0.6f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{c.Place}'s is in the open");
            }
            SugarCrystal one = SugarCrystal.All[0];
            string place = one.Place;
            ImmuneTarget.Current.GetComponent<SwimController>().Teleport(one.transform.position);
            for (int i = 0; i < 5; i++) yield return null;
            Assert.That(Wallet.Sugar, Is.EqualTo(1));
            Assert.That(GameSession.Current.SugarHere.Found, Is.EqualTo(1));
            Assert.That(GameState.FromJson(SaveStore.Read()).sugarFound, Is.EqualTo(new[] { GameState.CellKey(GoalLine.LungsZone, place) }));
        }

        [UnityTest]
        public IEnumerator APoppedCellDropsCoinsThatComeToYou()
        {
            yield return NewGame();
            ImmuneTarget you = ImmuneTarget.Current;
            ExpDrops drops = you.GetComponent<ExpDrops>();
            drops.SpawnCoins(you.transform.position + Vector3.up * 1.5f, 10, "test", you.gameObject.scene);
            Assert.That(drops.CoinCount, Is.EqualTo(5));
            Assert.That(drops.Count, Is.EqualTo(0), "coins aren't exp");
            for (float t = 0f; drops.CoinCount > 0 && t < 4f; t += Time.deltaTime) yield return null;
            Assert.That(Wallet.Coins, Is.EqualTo(10), "every coin counted once");
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession.Current.NewGame();
            yield return UntilPlaying(GameSession.Current);
            BreathedIn.Current?.Stop();
            yield return null;
        }

        private static IEnumerator UntilPlaying(GameSession s)
        {
            yield return null;
            for (float t = 0f; (s.State != GameSession.Mode.Playing || s.Fade > 0.01f) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(s.State, Is.EqualTo(GameSession.Mode.Playing));
        }
    }
}
