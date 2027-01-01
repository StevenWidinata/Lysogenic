using System.Collections;
using System.Linq;
using Lysogenic.Combat;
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
    /// <summary>A favour in the real game (Phase 39.1), from the first word to the gift, and one waiting in every organ.</summary>
    public sealed class FavourFlowTests
    {
        private string slotWas;
        private ImmuneDifficulty was;

        [SetUp]
        public void SetUp()
        {
            was = GameSettings.Difficulty;
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-favour-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            TalkScreen.Current?.Close();
            Favours.Restore(null, null);
            Genome.Restore(0, new string[0]);
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            Explored.Restore(null);
            Wallet.Restore(0, 0);
            Wardrobe.Restore(null, null);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            GameSettings.PlayAt(was);
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator PuffsFavourFromHelloToTheHat()
        {
            yield return NewGame();
            Assert.That(Neighbour.All.Count, Is.EqualTo(1));
            Assert.That(Trader.All.Count, Is.EqualTo(1), "the trader is still here");
            Neighbour puff = Neighbour.All[0];
            Favour f = puff.Favour;
            Assert.That(f.Id, Is.EqualTo("puff"));
            Assert.That(puff.WantsYou, Is.True);
            Assert.That(LostThing.All, Is.Empty, "nothing to find until Puff asks");
            Assert.That(MucusPatch.CreepsBy(puff.transform.position, 2f), Is.False, "you don't get stuck on the way to say hello");
            Assert.That(Vector3.Distance(puff.transform.position, Trader.All.Single().transform.position), Is.GreaterThan(5f), "not on top of the trader");
            Assert.That(Vector3.Distance(puff.transform.position, ImmuneTarget.Current.transform.position), Is.GreaterThan(20f), "not where a new game starts");
            string main = GoalLine.Current.Id;
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.gameObject.SetActive(false);

            // Talk, ask who it is, say yes.
            ImmuneTarget you = ImmuneTarget.Current;
            you.SafeFor(600f);
            SwimController swim = you.GetComponent<SwimController>();
            yield return GoTo(swim, puff);
            Assert.That(you.Docker.TalkCandidate, Is.EqualTo(puff));
            Assert.That(you.Docker.HandleDockPress(), Is.True);
            TalkScreen talk = TalkScreen.Current;
            Assert.That(talk.Line, Is.EqualTo(f.Hello));
            // Their picture is of them, even with you right where it's taken from: it's the same with you out of the way.
            swim.transform.position = puff.Head + puff.Facing * 2.7f;
            yield return null;
            yield return null;
            Color with = Middle(talk.Portrait);
            swim.transform.position = puff.Head + puff.Facing * 2.7f + Vector3.up * 30f;
            yield return null;
            yield return null;
            Color without = Middle(talk.Portrait);
            Assert.That(Mathf.Abs(with.r - without.r) + Mathf.Abs(with.g - without.g) + Mathf.Abs(with.b - without.b), Is.LessThan(0.1f), $"{with} and {without}");
            talk.Say(1);
            Assert.That(talk.Line, Is.EqualTo(f.Who));
            talk.Say(0);
            Assert.That(Favours.Followed, Is.EqualTo("puff"));
            Assert.That(talk.Line, Is.EqualTo(f.Steps[0].Says));
            talk.Say(0);
            Assert.That(talk.IsOpen, Is.False);

            // Three bubbles in three places, and the goal line leads to them.
            yield return null;
            yield return null;
            Assert.That(puff.WantsYou, Is.False);
            Assert.That(LostThing.All.Count, Is.EqualTo(3));
            Assert.That(LostThing.All.Select(t => t.Place), Is.Unique);
            Assert.That(GoalLine.Current.Text, Does.Contain("bubbles"));
            Assert.That(GoalLine.Current.MainText, Is.Not.EqualTo(GoalLine.Current.Text), "the main goal is still known");
            for (int i = 0; i < 3; i++)
            {
                swim.Teleport(GoalLine.Current.Target.Value);
                for (int k = 0; k < 5; k++) yield return null;
                Assert.That(LostThing.All.Count, Is.EqualTo(2 - i));
                if (i == 0) Assert.That(GameState.FromJson(SaveStore.Read()).favours[0].count, Is.EqualTo(1), "saved as you go");
            }
            Assert.That(FavourRunner.Current.Saying?.Line, Is.EqualTo(f.Steps[1].Says), "Puff calls out what's next");

            // Two neutrophils come for it.
            yield return Until(() => FavourRunner.Current.Party.Any(), "they come", FavourRunner.Warning + 20f);
            ImmuneAgent[] party = FavourRunner.Current.Party.ToArray();
            Assert.That(party.Length, Is.EqualTo(2));
            foreach (ImmuneAgent a in party) Assert.That(Vector3.Distance(a.transform.position, you.transform.position), Is.GreaterThan(8f), "not on top of you");
            party[0].Pop();
            yield return null;
            Assert.That(Favours.CountOf(f), Is.EqualTo(1));
            party[1].Pop();
            yield return null;
            Assert.That(Favours.StepOf(f).Task, Is.EqualTo(FavourTask.Combo));

            // Nobody left to hit: somebody comes along.
            yield return Until(() => FavourRunner.Current.Party.Any(), "company", FavourRunner.Lonely + 20f);
            Favours.Reach(f, f.Steps[2].Count);
            yield return null;
            Assert.That(Favours.StageOf(f), Is.EqualTo(Favours.Stage.Ready));
            Assert.That(puff.WantsYou, Is.True);
            Assert.That(GoalLine.Current.Target, Is.Not.Null);
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.gameObject.SetActive(false);

            // Back to Puff for the hat.
            yield return GoTo(swim, puff);
            int coins = Wallet.Coins;
            Assert.That(you.Docker.HandleDockPress(), Is.True);
            Assert.That(talk.Line, Does.StartWith(f.Thanks));
            Assert.That(Wallet.Coins, Is.EqualTo(coins + f.Coins));
            talk.Say(0);
            Assert.That(Wardrobe.Worn, Is.EqualTo(f.Gift));
            yield return null;
            yield return null;
            Assert.That(GoalLine.Current.Id, Is.EqualTo(main), "back to the main goal");
            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.favours[0].done, Is.True);
            Assert.That(saved.worn, Is.EqualTo(f.Gift));
        }

        [UnityTest, Timeout(120000)]
        public IEnumerator YourOwnMovesCount()
        {
            yield return NewGame();
            ImmuneTarget you = ImmuneTarget.Current;
            you.SafeFor(600f);
            Favour f = FavourBook.In(GoalLine.LungsZone);
            Favours.Restore(new[] { new FavourRecord { id = f.Id, step = 2 } }, f.Id);
            yield return null;
            yield return null;
            ImmuneAgent a = ImmuneAgent.All.First(x => x is Neutrophil);
            foreach (ImmuneAgent other in ImmuneAgent.All.ToArray()) if (other != a) other.gameObject.SetActive(false);
            a.ConfigureFight(40, 60f);
            SwimController swim = you.GetComponent<SwimController>();
            SpikeRam ram = you.GetComponent<SpikeRam>();
            // In the open middle of the bronchi, with the cell put back in front of you when it's knocked away.
            swim.Teleport(GameObject.Find("Carina").transform.position);
            Transform view = Camera.main.transform;
            for (float t = 0f; Favours.CountOf(f) < 3 && t < 25f; t += Time.deltaTime)
            {
                if (Vector3.Distance(a.transform.position, you.transform.position) > 4f) a.Place(you.transform.position + view.forward * 2.8f, -view.forward);
                Vector3 to = a.transform.position - you.transform.position;
                // Every frame: the camera only turns while it's asked to.
                view.GetComponent<Lysogenic.Cameras.ThirdPersonCamera>().RequestLook(to.normalized);
                if (ram.IsReady && Vector3.Angle(view.forward, to) < 20f) ram.TryRam();
                yield return null;
            }
            Assert.That(Favours.CountOf(f), Is.GreaterThanOrEqualTo(3), "hits in a row are counted as you land them");
            Assert.That(GoalLine.Current.Text, Does.Contain("best"));
        }

        [UnityTest, Timeout(240000)]
        public IEnumerator SomebodyWaitsInEveryOtherOrgan([Values("bump", "yog", "colin", "olive", "pebble", "astrid")] string id)
        {
            Favour f = FavourBook.Find(id);
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession s = GameSession.Current;
            s.NewGame();
            yield return UntilIn(s, GoalLine.LungsZone);
            SkipTo(s, f.Zone);
            yield return UntilIn(s, f.Zone);
            Neighbour n = Neighbour.All.Single();
            Assert.That(n.Favour, Is.EqualTo(f));
            Assert.That(Zone.At(n.transform.position), Is.Not.Null, "inside the organ");
            Assert.That(Physics.CheckSphere(n.transform.position, 0.8f, ~0, QueryTriggerInteraction.Ignore), Is.False, "not in a wall");
            Assert.That(Vector3.Distance(n.transform.position, Trader.All.Single().transform.position), Is.GreaterThan(5f), "not on top of the trader");

            ImmuneTarget you = ImmuneTarget.Current;
            you.SafeFor(600f);
            int step = System.Array.FindIndex(f.Steps, x => x.Task == FavourTask.Fetch);
            Favours.Restore(new[] { new FavourRecord { id = id, step = step } }, id);
            yield return null;
            yield return null;
            Assert.That(LostThing.All.Count, Is.EqualTo(f.Steps[step].Count));
            foreach (LostThing t in LostThing.All)
            {
                Assert.That(Zone.At(t.transform.position), Is.Not.Null, $"{t.Place}'s is inside the organ");
                Assert.That(Physics.CheckSphere(t.transform.position, 0.6f, ~0, QueryTriggerInteraction.Ignore), Is.False, $"{t.Place}'s is in the open");
                foreach (Boss b in Object.FindObjectsByType<Boss>(FindObjectsInactive.Include, FindObjectsSortMode.None)) Assert.That(b.InArena(t.transform.position), Is.False, $"{t.Place} is the boss's");
            }

            // And the ones it sends come.
            foreach (ImmuneAgent a in ImmuneAgent.All.ToArray()) a.gameObject.SetActive(false);
            step = System.Array.FindIndex(f.Steps, x => x.Task == FavourTask.Beat);
            Favours.Restore(new[] { new FavourRecord { id = id, step = step } }, id);
            yield return Until(() => FavourRunner.Current.Party.Any(), "they come", FavourRunner.Warning + 20f);
            Assert.That(LostThing.All, Is.Empty);
            ImmuneAgent[] party = FavourRunner.Current.Party.ToArray();
            Assert.That(party.Length, Is.EqualTo(f.Steps[step].Count));
            Assert.That(party.Count(a => a.IsElite), Is.EqualTo(f.Steps[step].Elite ? 1 : 0));
            Assert.That(party.Count(a => a is Macrophage), Is.EqualTo(f.Steps[step].Big ? 1 : 0));
            // From wherever they start, round corners too.
            yield return Until(() => party.Any(a => Vector3.Distance(a.transform.position, ImmuneTarget.Current.transform.position) < 8f), "and find you", 30f);
            foreach (ImmuneAgent a in party) a.Pop();
            yield return null;
            Assert.That(Favours.StepsDone(f), Is.EqualTo(step + 1));
        }

        private static void SkipTo(GameSession s, string zone)
        {
            switch (zone)
            {
                case GoalLine.HeartZone: s.SkipToHeart(); break;
                case GoalLine.StomachZone: s.SkipToStomach(); break;
                case GoalLine.IntestinesZone: s.SkipToIntestines(); break;
                case GoalLine.LiverZone: s.SkipToLiver(); break;
                case GoalLine.KidneysZone: s.SkipToKidneys(); break;
                default: s.SkipToBrain(); break;
            }
        }

        private static IEnumerator GoTo(SwimController swim, Talker who)
        {
            swim.Teleport(who.transform.position + who.Facing * 2.4f);
            yield return null;
            yield return null;
            yield return null;
        }

        /// <summary>The average colour of the middle quarter of a picture.</summary>
        private static Color Middle(RenderTexture of)
        {
            RenderTexture was = RenderTexture.active;
            RenderTexture.active = of;
            int w = of.width / 4, h = of.height / 4;
            var copy = new Texture2D(w, h, TextureFormat.RGB24, false);
            copy.ReadPixels(new Rect((of.width - w) / 2, (of.height - h) / 2, w, h), 0, 0);
            copy.Apply();
            RenderTexture.active = was;
            Color sum = Color.clear;
            Color[] all = copy.GetPixels();
            foreach (Color c in all) sum += c;
            Object.Destroy(copy);
            return sum / all.Length;
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float seconds)
        {
            for (float t = 0f; !done() && t < seconds; t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, what);
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession.Current.NewGame();
            yield return UntilIn(GameSession.Current, GoalLine.LungsZone);
            BreathedIn.Current?.Stop();
            GuidedStart.Current?.Skip();
            yield return null;
            yield return null;
        }

        private static IEnumerator UntilIn(GameSession s, string zone)
        {
            yield return null;
            for (float t = 0f; (s.State != GameSession.Mode.Playing || s.ZoneName != zone || s.Fade > 0.01f) && t < 40f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(s.ZoneName, Is.EqualTo(zone));
        }
    }
}
