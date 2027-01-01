using System.Collections.Generic;
using System.Linq;
using Lysogenic.Game;
using Lysogenic.Progression;
using Lysogenic.Species;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>The favours (Phase 39.1): what's in the book, how steps count, and what's saved.</summary>
    public sealed class FavourTests
    {
        [SetUp]
        public void SetUp() => Clear();

        [TearDown]
        public void TearDown() => Clear();

        private static void Clear()
        {
            Favours.Restore(null, null);
            Wallet.Restore(0, 0);
            Experience.Restore(0);
            Wardrobe.Restore(null, null);
        }

        private static Favour Puff => FavourBook.Find("puff");

        [Test]
        public void EveryOrganHasOneWithThreeStepsAndItsOwnGift()
        {
            string[] organs = { GoalLine.LungsZone, GoalLine.HeartZone, GoalLine.StomachZone, GoalLine.IntestinesZone, GoalLine.LiverZone, GoalLine.KidneysZone, GoalLine.BrainZone };
            Assert.That(FavourBook.All.Select(f => f.Zone), Is.EquivalentTo(organs));
            Assert.That(FavourBook.All.Select(f => f.Id), Is.Unique);
            Assert.That(FavourBook.All.Select(f => f.Gift), Is.EquivalentTo(Wardrobe.Gifts.Select(g => g.Id)), "every gift is somebody's, once");
            foreach (Favour f in FavourBook.All)
            {
                Assert.That(f.Steps.Length, Is.EqualTo(3), f.Name);
                Assert.That(Wardrobe.Find(f.Gift).From, Is.EqualTo(f.Name), "the shelf says who it's from");
                Assert.That(f.Coins, Is.GreaterThan(0));
                Assert.That(f.Exp, Is.GreaterThan(0));
                foreach (string line in new[] { f.Title, f.Kind, f.Who, f.Hello, f.ComeBack, f.Thanks, f.After }) Assert.That(line, Is.Not.Empty, f.Name);
                // A talk has room for about this much.
                foreach (string line in f.Steps.Select(s => s.Says).Concat(new[] { f.Who, f.Hello, f.ComeBack, f.Thanks, f.After })) Assert.That(line.Length, Is.LessThan(200), line);
                foreach (FavourStep s in f.Steps)
                {
                    Assert.That(s.Count, Is.GreaterThan(0), s.Goal);
                    Assert.That(s.Goal, Does.Not.EndWith("."), "the goal line adds it");
                    if (s.Task == FavourTask.Fetch) Assert.That(NeighbourShapes.Things, Does.Contain(s.Thing), s.Goal);
                    else Assert.That(s.Thing, Is.Null, s.Goal);
                }
            }
        }

        [Test]
        public void EveryoneAndEverythingHasAShapeAndNothingToBumpInto()
        {
            var root = new GameObject("test");
            try
            {
                foreach (Transform made in FavourBook.All.Select(f => NeighbourShapes.Body(f.Id, root.transform))
                             .Concat(NeighbourShapes.Things.Select(t => NeighbourShapes.Thing(t, root.transform)))
                             .Concat(Wardrobe.Gifts.Select(g => AccessoryShapes.Build(g.Id, root.transform)))
                             .Append(NeighbourShapes.Mark(root.transform)))
                {
                    Assert.That(made, Is.Not.Null);
                    Assert.That(made.GetComponentsInChildren<MeshFilter>().Length, Is.GreaterThan(0), made.name);
                    Assert.That(made.GetComponentsInChildren<MeshFilter>().All(m => m.sharedMesh != null), Is.True, made.name);
                    Assert.That(made.GetComponentsInChildren<Collider>().Length, Is.EqualTo(0), made.name);
                }
                Assert.That(NeighbourShapes.Body("nobody", root.transform), Is.Null);
                Assert.That(NeighbourShapes.Thing("nothing", root.transform), Is.Null);
            }
            finally { Object.DestroyImmediate(root); }
        }

        [Test]
        public void EachStepFollowsTheLastAndAPlaceCountsOnce()
        {
            var steps = new List<int>();
            void OnStepped(Favour f, int i) => steps.Add(i);
            Favours.Stepped += OnStepped;
            try
            {
                Assert.That(Favours.StageOf(Puff), Is.EqualTo(Favours.Stage.Unasked));
                Assert.That(Favours.Advance(Puff), Is.False, "nobody has asked yet");
                Assert.That(Favours.Finish(Puff), Is.False);
                Assert.That(Favours.Begin(Puff), Is.True);
                Assert.That(Favours.Begin(Puff), Is.False, "once");
                Assert.That(Favours.Followed, Is.EqualTo("puff"), "the goal line follows what you just said yes to");

                Favours.Advance(Puff, 1, "A");
                Favours.Advance(Puff, 1, "A");
                Assert.That(Favours.CountOf(Puff), Is.EqualTo(1), "the same place twice");
                Assert.That(Favours.GoalText(Puff), Does.Contain("1 of 3"));
                Favours.Advance(Puff, 1, "B");
                Assert.That(Favours.Advance(Puff, 1, "C"), Is.True);
                Assert.That(Favours.StepOf(Puff).Task, Is.EqualTo(FavourTask.Beat));
                Assert.That(Favours.HasFound(Puff, "A"), Is.False, "a new step starts clean");
                Favours.Advance(Puff);
                Favours.Advance(Puff);

                Assert.That(Favours.StepOf(Puff).Task, Is.EqualTo(FavourTask.Combo));
                Favours.Reach(Puff, 5);
                Favours.Reach(Puff, 2);
                Assert.That(Favours.CountOf(Puff), Is.EqualTo(5), "the best run so far");
                Assert.That(Favours.Reach(Puff, 40), Is.True);
                Assert.That(Favours.StageOf(Puff), Is.EqualTo(Favours.Stage.Ready));
                Assert.That(Favours.GoalText(Puff), Is.EqualTo("Go back to Puff."));
                Assert.That(steps, Is.EqualTo(new[] { 0, 1, 2 }));
            }
            finally { Favours.Stepped -= OnStepped; }
        }

        [Test]
        public void TheyPayOnceAndTheGiftCantBeBought()
        {
            Wallet.Earn(5000, "test");
            Wallet.AddSugar(50);
            Assert.That(Wardrobe.Buy(Puff.Gift), Is.False, "not for sale");
            Wallet.Restore(0, 0);
            Favours.Restore(new[] { new FavourRecord { id = "puff", step = 3 } }, "puff");
            Assert.That(Favours.Finish(Puff), Is.True);
            Assert.That((Wallet.Coins, Experience.Exp), Is.EqualTo((Puff.Coins, Puff.Exp)));
            Assert.That(Wardrobe.Has(Puff.Gift), Is.True);
            Assert.That(Wardrobe.Worn, Is.Null, "putting it on is up to you");
            Assert.That(Favours.Followed, Is.Null, "back to the main goal");
            Assert.That(Favours.Finish(Puff), Is.False);
            Assert.That(Wallet.Coins, Is.EqualTo(Puff.Coins), "paid once");
            Assert.That(Favours.Finished, Is.EqualTo(1));
        }

        [Test]
        public void TheSaveKeepsThemAndDropsWhatItDoesntKnow()
        {
            Favours.Begin(Puff);
            Favours.Advance(Puff, 1, "Chamber A");
            GameState s = GameState.NewGame(GoalLine.LungsZone, "start");
            s.favours = Favours.Save();
            s.favourFollowed = Favours.Followed;
            GameState back = GameState.FromJson(s.ToJson());
            Favours.Advance(Puff, 1, "Chamber B");
            Assert.That(back.favours[0].found, Is.EqualTo(new[] { "Chamber A" }), "a save is a copy");
            Favours.Restore(null, null);
            Assert.That(Favours.StageOf(Puff), Is.EqualTo(Favours.Stage.Unasked));
            Favours.Restore(back.favours, back.favourFollowed);
            Assert.That(Favours.CountOf(Puff), Is.EqualTo(1));
            Assert.That(Favours.HasFound(Puff, "Chamber A"), Is.True);
            Assert.That(Favours.Followed, Is.EqualTo("puff"));

            Favours.Restore(new[] { new FavourRecord { id = "nobody", step = 1 }, new FavourRecord { id = "bump", step = 99, count = 7 }, new FavourRecord { id = "yog", step = 0, count = 99 }, null }, "nobody");
            Assert.That(Favours.Save().Select(r => r.id), Is.EqualTo(new[] { "bump", "yog" }));
            Assert.That(Favours.StageOf(FavourBook.Find("bump")), Is.EqualTo(Favours.Stage.Ready), "past the last step is the last step");
            Assert.That(Favours.CountOf(FavourBook.Find("yog")), Is.EqualTo(2), "never finished by a bad number");
            Assert.That(Favours.Followed, Is.Null);

            GameState old = GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\"}");
            Assert.That(old.favours, Is.Empty, "a save from before favours");
        }

        [Test]
        public void YouFollowOnlyWhatYoureDoing()
        {
            Favour bump = FavourBook.Find("bump");
            Favours.Follow(bump);
            Assert.That(Favours.Followed, Is.Null, "not asked yet");
            Favours.Begin(Puff);
            Favours.Begin(bump);
            Assert.That(Favours.Followed, Is.EqualTo("bump"));
            Favours.Follow(Puff);
            Assert.That(Favours.Followed, Is.EqualTo("puff"));
            Favours.Follow(null);
            Assert.That(Favours.Followed, Is.Null);
        }

        [Test]
        public void EveryNeighbourHasAFaceInTheMenus()
        {
            string art = Resources.Load<TextAsset>("Ui/pixel-art").text;
            foreach (string name in FavourBook.All.Select(f => f.Id).Append("quests")) Assert.That(art, Does.Contain("@" + name + "\n").Or.Contain("@" + name + "\r\n"), name);
        }
    }
}
