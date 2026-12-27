using System.Collections.Generic;
using Lysogenic.Game;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Phase 22.4: the way through a zone follows its tubes and chambers, the opening breath carries you a good way
    /// down the trachea and tops out, and the goal line counts the lungs' cells the way the cough does.
    /// </summary>
    public sealed class GoalTests
    {
        // A chamber at the origin with tubes off it: up (where you start), right and left (branches), and a stub
        // off the right one's far end with nothing at its end, like a gate.
        private static RouteMap Junction()
        {
            var map = new RouteMap();
            map.AddRoom(Vector3.zero, 5f);
            map.AddTube(Tube(new Vector3(0f, 45f, 0f), new Vector3(0f, 5f, 0f)));
            map.AddTube(Tube(new Vector3(5f, 0f, 0f), new Vector3(45f, 0f, 0f)));
            map.AddTube(Tube(new Vector3(-5f, 0f, 0f), new Vector3(-45f, 0f, 0f)));
            return map;
        }

        private static TubePath Tube(Vector3 a, Vector3 b, float radius = 3f) =>
            new(new[] { a, Vector3.Lerp(a, b, 0.5f), b }, new[] { radius, radius, radius }, 8, closed: false);

        private static bool OnTheAirways(Vector3 p) =>
            (Mathf.Abs(p.x) < 0.01f && p.y >= -0.01f) || (Mathf.Abs(p.y) < 0.01f) || p.magnitude < 5f;

        [Test]
        public void TheWayGoesDownTheTubeThroughTheChamberAndAlongTheBranch()
        {
            var from = new Vector3(0f, 30f, 0f);
            var to = new Vector3(-30f, 0f, 1f);
            List<Vector3> route = Junction().Route(from, to);
            Assert.That(route.Count, Is.GreaterThan(3));
            Assert.That(route[0], Is.EqualTo(from));
            Assert.That(route[route.Count - 1], Is.EqualTo(to));
            foreach (Vector3 p in route)
            {
                if (p == from || p == to) continue;
                Assert.That(OnTheAirways(p), Is.True, $"{p} is off the airways");
                Assert.That(p.x, Is.LessThan(5.1f), "never down the right branch");
            }
            Assert.That(RouteMap.Length(route), Is.EqualTo(60f).Within(2f), "25 down, through the chamber, 25 along");
            Assert.That(RouteMap.Length(route), Is.GreaterThan(Vector3.Distance(from, to) + 10f), "not straight through the wall");
        }

        [Test]
        public void TheArrowPointsAlongTheWayNotAtTheGoal()
        {
            var from = new Vector3(0f, 30f, 0f);
            List<Vector3> route = Junction().Route(from, new Vector3(30f, 0f, 0f));
            Vector3 ahead = RouteMap.PointAlong(route, 9f);
            Assert.That(ahead.x, Is.EqualTo(0f).Within(0.01f), "still down the tube you're in");
            Assert.That(ahead.y, Is.EqualTo(21f).Within(0.3f));
            Assert.That(RouteMap.PointAlong(route, 1000f), Is.EqualTo(route[route.Count - 1]), "the goal itself once it's near");
        }

        [Test]
        public void InTheSameTubeOrChamberItsStraightThere()
        {
            RouteMap map = Junction();
            List<Vector3> down = map.Route(new Vector3(0f, 40f, 0f), new Vector3(0f, 20f, 0f));
            Assert.That(RouteMap.Length(down), Is.EqualTo(20f).Within(0.5f));
            List<Vector3> room = map.Route(new Vector3(1f, 1f, 0f), new Vector3(-2f, 0f, 1f));
            Assert.That(room.Count, Is.EqualTo(2));
        }

        [Test]
        public void PastTheMiddleOfABigRoomItDoesntSendYouBack()
        {
            var map = new RouteMap();
            map.AddRoom(Vector3.zero, 17f);
            map.AddTube(Tube(new Vector3(0f, -16f, 0f), new Vector3(0f, -40f, 0f)));
            var goal = new Vector3(0f, -38f, 0f);
            for (float y = 14f; y > -15f; y -= 1f)
            {
                var at = new Vector3(2f, y, 0f);
                Vector3 next = RouteMap.PointAlong(map.Route(at, goal), 6f);
                Assert.That(next.y, Is.LessThan(y - 4f), $"from {y} m it still leads on down");
            }
        }

        [Test]
        public void ADeadEndAndAStartInAChamberWork()
        {
            RouteMap map = Junction();
            // A gate stub off the far end of the right branch, ending in nothing.
            map.AddTube(Tube(new Vector3(45f, 0f, 0f), new Vector3(45f, -20f, 0f), 2f));
            List<Vector3> route = map.Route(Vector3.zero, new Vector3(45f, -15f, 0f));
            Assert.That(route.Count, Is.GreaterThan(2));
            Assert.That(RouteMap.Length(route), Is.EqualTo(60f).Within(3f), "out along the branch, then down the stub");
        }

        [Test]
        public void PlacesThatDontConnectHaveNoWay()
        {
            var map = new RouteMap();
            map.AddTube(Tube(new Vector3(0f, 0f, 0f), new Vector3(0f, 30f, 0f)));
            map.AddTube(Tube(new Vector3(100f, 0f, 0f), new Vector3(100f, 30f, 0f)));
            Assert.That(map.Route(new Vector3(0f, 10f, 0f), new Vector3(100f, 10f, 0f)), Is.Empty);
        }

        [Test]
        public void HavingSwappedItDoesntTellYouToSwapBack()
        {
            // In a resting cell with a cell for each spike about as far off, whichever is nearer.
            foreach ((float wedge, float block) in new[] { (12f, 12f), (10f, 14f), (14f, 10f), (30f, 18f) })
            {
                bool wearingBlock = false;
                int swaps = 0;
                bool? advisedBlock = null;
                for (int i = 0; i < 20; i++)
                {
                    float other = wearingBlock ? wedge : block, worn = wearingBlock ? block : wedge;
                    if (!GoalMath.WorthSwapping(other, worn, saying: advisedBlock == !wearingBlock, done: advisedBlock == wearingBlock)) break;
                    advisedBlock = wearingBlock = !wearingBlock;
                    swaps++;
                }
                Assert.That(swaps, Is.LessThanOrEqualTo(1), $"wedge {wedge} m, block {block} m");
            }
            Assert.That(GoalMath.WorthSwapping(10f, 40f, false, true), Is.True, "a much nearer cell still changes its mind");
        }

        [Test]
        public void TheOpeningBreathCarriesYouDownAndTopsOut()
        {
            const float seconds = 5f, peak = 6.5f;
            Assert.That(BreathedInMath.Speed(0f, seconds, peak), Is.EqualTo(0f));
            Assert.That(BreathedInMath.Speed(2f, seconds, peak), Is.EqualTo(peak).Within(0.01f), "full speed in the middle");
            Assert.That(BreathedInMath.Speed(seconds, seconds, peak), Is.EqualTo(0f));
            float carry = BreathedInMath.Carry(seconds, peak);
            Assert.That(carry, Is.InRange(18f, 30f), "down to the first cells (the trachea's tutorial pair start 34 m down)");
            Assert.That(BreathedInMath.Flow(1f, seconds), Is.EqualTo(1f), "breathing all the way in");
            Assert.That(BreathedInMath.Flow(seconds, seconds), Is.EqualTo(0f).Within(0.001f), "topped out");
            Assert.That(BreathedInMath.Fullness(0f, seconds), Is.LessThan(BreathedInMath.Fullness(seconds, seconds)));
            Assert.That(BreathedInMath.Fullness(seconds, seconds), Is.EqualTo(1f).Within(0.001f));
        }

        [Test]
        public void TheGoalCountsTheLungsLikeTheCough()
        {
            Assert.That(GoalMath.CellsNeeded(23, 0.6f), Is.EqualTo(14), "13.8 rounds up");
            Assert.That(GoalMath.CellsNeeded(20, 0.6f), Is.EqualTo(12), "exactly 12, not 13");
            Assert.That(GoalMath.CellsHave(13f / 23f, 23), Is.EqualTo(13));
            Assert.That(GoalMath.CellsHave(0f, 23), Is.EqualTo(0));
        }
    }
}
