using Lysogenic.Game;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 16.4: how colonies grow, bud, count towards control and are saved (GDD 3.3, decided 2026-12-10).</summary>
    public sealed class ColonyGrowthTests
    {
        [Test]
        public void AColonyGrowsASizeAMinuteThenAMatBudsEveryNinetySeconds()
        {
            int size = ColonyMath.Seedling;
            float timer = 0f;
            Assert.That(ColonyMath.Grow(ref size, ref timer, 59f), Is.Zero);
            Assert.That(size, Is.EqualTo(ColonyMath.Seedling));
            Assert.That(ColonyMath.Grow(ref size, ref timer, 1f), Is.Zero);
            Assert.That(size, Is.EqualTo(ColonyMath.Mound), "a mound after a minute");
            Assert.That(ColonyMath.Grow(ref size, ref timer, 60f), Is.Zero);
            Assert.That(size, Is.EqualTo(ColonyMath.Mat), "a mat after two");
            Assert.That(ColonyMath.Until(size, timer), Is.EqualTo(ColonyMath.BudTime).Within(1e-4f));
            Assert.That(ColonyMath.Grow(ref size, ref timer, 89f), Is.Zero);
            Assert.That(ColonyMath.Grow(ref size, ref timer, 1f), Is.EqualTo(1), "then a bud every 90 s");
            Assert.That(size, Is.EqualTo(ColonyMath.Mat), "a mat stays a mat");

            // A long gap all at once: grows to a mat, then buds for the rest.
            size = ColonyMath.Seedling;
            timer = 0f;
            Assert.That(ColonyMath.Grow(ref size, ref timer, 120f + 180f), Is.EqualTo(2));
            Assert.That(size, Is.EqualTo(ColonyMath.Mat));
        }

        [Test]
        public void AColonyCountsLikeATakenCellAndAMatLikeTwo()
        {
            Assert.That(ColonyMath.Points(ColonyMath.Seedling), Is.EqualTo(1));
            Assert.That(ColonyMath.Points(ColonyMath.Mound), Is.EqualTo(1));
            Assert.That(ColonyMath.Points(ColonyMath.Mat), Is.EqualTo(2));
            Assert.That(ColonyMath.Points(ColonyMath.Gone), Is.Zero);

            // The lungs: 17 cells, the cough at 60%.
            Assert.That(ColonyMath.Share(11, 0, 17), Is.EqualTo(11f / 17f).Within(1e-5f));
            Assert.That(ColonyMath.Share(3, 8, 17), Is.EqualTo(11f / 17f).Within(1e-5f), "cells and colonies add up");
            Assert.That(ColonyMath.Share(0, 11, 17), Is.GreaterThanOrEqualTo(0.6f), "colonies alone can take an organ");
            Assert.That(ColonyMath.Share(10, 24, 17), Is.EqualTo(1f), "never past all of it");
            Assert.That(ColonyMath.Share(0, 5, 0), Is.Zero, "nothing to take");
        }

        [Test]
        public void ImmuneCellsNoticeColoniesFurtherAsTheAlertRises()
        {
            Assert.That(ColonyMath.ScrapeSight(0f), Is.EqualTo(ColonyMath.ScrapeSightCalm));
            Assert.That(ColonyMath.ScrapeSight(1f), Is.EqualTo(ColonyMath.ScrapeSightAlert));
            Assert.That(ColonyMath.ScrapeSight(0.5f), Is.EqualTo(9f).Within(1e-4f));
            Assert.That(ColonyMath.ScrapeSightAlert, Is.GreaterThan(ColonyMath.ScrapeSightCalm));
        }

        [Test]
        public void ColoniesAreSavedWithTheirSizeAndForgottenWhenLost()
        {
            GameState s = GameState.NewGame("Zone_Lungs", "start");
            string a = s.AddColony("Zone_Lungs", Vector3.zero, Vector3.up);
            string b = s.AddColony("Zone_Lungs", new Vector3(9f, 0f, 0f), Vector3.up);
            Assert.That(s.FindColony(a).size, Is.EqualTo(ColonyMath.Seedling), "a new one is a seedling");
            s.FindColony(b).size = ColonyMath.Mat;
            s.FindColony(b).growth = 42f;
            s.lastColony = a;

            GameState back = GameState.FromJson(s.ToJson());
            Assert.That(back.FindColony(b).size, Is.EqualTo(ColonyMath.Mat));
            Assert.That(back.FindColony(b).growth, Is.EqualTo(42f));
            back.RemoveColony(a);
            Assert.That(back.colonies.Count, Is.EqualTo(1));
            Assert.That(back.FindColony(a), Is.Null);
            Assert.That(back.lastColony, Is.Null, "you can't come back at a colony that's gone");

            // A save from 16.3 has no sizes: those are seedlings.
            GameState old = GameState.FromJson("{\"version\":1,\"zone\":\"Zone_Lungs\",\"colonies\":[{\"key\":\"Zone_Lungs/colony-1\",\"zone\":\"Zone_Lungs\"}]}");
            Assert.That(ColonyMath.Clamp(old.colonies[0].size), Is.EqualTo(ColonyMath.Seedling));
        }

        [Test]
        public void TheBodyMapCountsColoniesInTheProgressLine()
        {
            Assert.That(BodyAtlas.ProgressLine(8, 17), Is.EqualTo("8 of 17 cells infected (47%)"));
            Assert.That(BodyAtlas.ProgressLine(8, 17, 3), Is.EqualTo("8 of 17 cells infected, colonies worth 3 more (65%)"));
            Assert.That(BodyAtlas.ProgressLine(0, 17, 30), Does.EndWith("(100%)"));
        }
    }
}
