using System.Collections.Generic;
using System.Linq;
using Lysogenic.Game;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Coins, sugar and accessories (Phase 36): paying, owning, wearing and saving them.</summary>
    public sealed class WalletTests
    {
        [SetUp]
        public void SetUp() => Clear();

        [TearDown]
        public void TearDown() => Clear();

        private static void Clear()
        {
            Wallet.Restore(0, 0);
            Wardrobe.Restore(null, null);
        }

        [Test]
        public void APopPaysCoinsAsLongAsItPaysExp()
        {
            Assert.That(Wallet.CoinsFor(10), Is.EqualTo(4), "a neutrophil");
            Assert.That(Wallet.CoinsFor(25), Is.EqualTo(10), "a macrophage");
            Assert.That(Wallet.CoinsFor(1), Is.EqualTo(1), "never nothing for something");
            Assert.That(Wallet.CoinsFor(0), Is.EqualTo(0), "a post that's paid out pays no coins either");
        }

        [Test]
        public void YouCanOnlySpendWhatYouHave()
        {
            Wallet.Earn(20, "test");
            Wallet.AddSugar(2);
            Assert.That(Wallet.Pay(21, 0), Is.False);
            Assert.That(Wallet.Pay(5, 3), Is.False);
            Assert.That(Wallet.Pay(-5, 0), Is.False, "a negative price would pay you");
            Assert.That((Wallet.Coins, Wallet.Sugar), Is.EqualTo((20, 2)), "nothing's taken when you can't pay");
            Assert.That(Wallet.Pay(15, 1), Is.True);
            Assert.That((Wallet.Coins, Wallet.Sugar), Is.EqualTo((5, 1)));
        }

        [Test]
        public void BuyingPaysOnceAndPutsItOn()
        {
            Accessory hat = Wardrobe.Find(Wardrobe.SantaHat);
            Assert.That(Wardrobe.Buy(hat.Id), Is.False, "no coins");
            Wallet.Earn(hat.Coins * 2, "test");
            Assert.That(Wardrobe.Buy(hat.Id), Is.True);
            Assert.That(Wardrobe.Worn, Is.EqualTo(hat.Id));
            Assert.That(Wardrobe.Buy(hat.Id), Is.False, "you have it");
            Assert.That(Wallet.Coins, Is.EqualTo(hat.Coins), "paid once");
            Assert.That(Wardrobe.Wear(null), Is.True);
            Assert.That(Wardrobe.Worn, Is.Null);
            Assert.That(Wardrobe.Wear(Wardrobe.Crown), Is.False, "not yours");
        }

        [Test]
        public void EveryAccessoryHasOnePriceAndAShape()
        {
            Assert.That(Wardrobe.All.Select(a => a.Id), Is.Unique);
            foreach (Accessory a in Wardrobe.All)
            {
                Assert.That((a.Coins > 0) ^ (a.Sugar > 0), Is.True, $"{a.Name}: coins or sugar");
                var root = new GameObject("test");
                Transform made = AccessoryShapes.Build(a.Id, root.transform);
                Assert.That(made.GetComponentsInChildren<MeshFilter>().Length, Is.GreaterThan(0), a.Name);
                Assert.That(made.GetComponentsInChildren<Collider>().Length, Is.EqualTo(0), a.Name);
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void TheSaveKeepsThemAndOldSavesHaveNone()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            s.coins = 42;
            s.sugar = 3;
            s.sugarFound.Add("Zone_Lungs/Bronchi");
            s.accessories.Add(Wardrobe.TopHat);
            s.worn = Wardrobe.TopHat;
            GameState back = GameState.FromJson(s.ToJson());
            Assert.That((back.coins, back.sugar, back.worn), Is.EqualTo((42, 3, Wardrobe.TopHat)));
            Assert.That(back.sugarFound, Is.EqualTo(new[] { "Zone_Lungs/Bronchi" }));
            Wardrobe.Restore(back.accessories.Append("from-a-newer-game"), "from-a-newer-game");
            Assert.That(Wardrobe.Owned, Is.EqualTo(new[] { Wardrobe.TopHat }), "what this version doesn't know is dropped");
            Assert.That(Wardrobe.Worn, Is.Null);

            GameState old = GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\"}");
            Assert.That((old.coins, old.sugar), Is.EqualTo((0, 0)));
            Assert.That(old.accessories, Is.Not.Null.And.Empty);
            Assert.That(old.sugarFound, Is.Not.Null.And.Empty);

            GameState next = GameState.After(back, "Zone_Lungs", "start", Infection.ReceptorShape.Wedge);
            Assert.That((next.coins, next.sugar, next.worn), Is.EqualTo((42, 3, Wardrobe.TopHat)), "a new body keeps your things");
            Assert.That(next.sugarFound, Is.Empty, "and hides new sugar");
        }

        [Test]
        public void ALathedShapeIsClosedAndFacesOut()
        {
            Mesh ball = Lathe.Make("ball", new List<Vector2> { new(0f, -1f), new(1f, 0f), new(0f, 1f) }, 8);
            Vector3[] v = ball.vertices, n = ball.normals;
            int[] t = ball.triangles;
            Assert.That(t.Length, Is.EqualTo(8 * 2 * 3), "each side closes to a point");
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 face = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]), mid = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                Assert.That(Vector3.Dot(face, mid), Is.GreaterThan(0f), "drawn from outside");
                Assert.That(Vector3.Dot(n[t[i]], mid), Is.GreaterThan(0f), "lit from outside");
            }
            Object.DestroyImmediate(ball);
        }

        [Test]
        public void ThePlaceASugarHangsNeverChanges()
        {
            Assert.That(SugarHunt.Seed("Bronchi"), Is.EqualTo(SugarHunt.Seed("Bronchi")));
            Assert.That(SugarHunt.Seed("Bronchi"), Is.Not.EqualTo(SugarHunt.Seed("Trachea")));
            Assert.That(Trader.LookLine(1, "Lungs"), Does.Contain("One crystal"));
            Assert.That(Trader.LookLine(0, "Lungs"), Does.Contain("found all"));
        }
    }
}
