using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class SurfaceMathTests
    {
        private const float Eps = 1e-3f;

        [Test]
        public void OnTheFloorForwardAndRightFollowTheCamera()
        {
            Vector3 camForward = new Vector3(0f, -0.5f, 1f).normalized; // looking slightly down
            Vector3 camUp = Vector3.Cross(camForward, Vector3.right);
            Vector3 fwd = SurfaceMath.MoveOnSurface(camForward, camUp, Vector3.up, new Vector2(0f, 1f));
            Vector3 right = SurfaceMath.MoveOnSurface(camForward, camUp, Vector3.up, new Vector2(1f, 0f));
            Assert.That(Vector3.Distance(fwd, Vector3.forward), Is.LessThan(Eps));
            Assert.That(Vector3.Distance(right, Vector3.right), Is.LessThan(Eps));
        }

        [Test]
        public void OnTheCeilingRightStaysOnTheScreensRight()
        {
            // Camera has rolled upside down to match the ceiling: its up is world down, its right is world left.
            Vector3 camForward = Vector3.forward;
            Vector3 camUp = Vector3.down;
            Vector3 move = SurfaceMath.MoveOnSurface(camForward, camUp, Vector3.down, new Vector2(1f, 0f));
            Assert.That(Vector3.Distance(move, Vector3.left), Is.LessThan(Eps));
        }

        [Test]
        public void LookingStraightAtTheSurfaceUsesTheCamerasUp()
        {
            Vector3 move = SurfaceMath.MoveOnSurface(Vector3.down, Vector3.forward, Vector3.up, new Vector2(0f, 1f));
            Assert.That(Vector3.Distance(move, Vector3.forward), Is.LessThan(Eps));
        }

        [Test]
        public void MoveIsFlatOnTheSurfaceAndNeverFasterThanFull()
        {
            Vector3 normal = new Vector3(0.3f, 0.8f, -0.5f).normalized;
            Vector3 move = SurfaceMath.MoveOnSurface(new Vector3(0.2f, -0.3f, 1f).normalized, Vector3.up, normal, new Vector2(1f, 1f));
            Assert.That(Mathf.Abs(Vector3.Dot(move, normal)), Is.LessThan(Eps));
            Assert.That(move.magnitude, Is.LessThanOrEqualTo(1f + Eps));
        }

        [Test]
        public void NoInputMeansNoMove()
        {
            Assert.That(SurfaceMath.MoveOnSurface(Vector3.forward, Vector3.up, Vector3.up, Vector2.zero), Is.EqualTo(Vector3.zero));
        }

        [Test]
        public void StepTowardReachesTheTargetAtFullStep()
        {
            Vector3 r = SurfaceMath.StepToward(Vector3.up, Vector3.right, 1f, Vector3.forward);
            Assert.That(Vector3.Distance(r, Vector3.right), Is.LessThan(Eps));
        }

        [Test]
        public void StepTowardOppositeVectorsRollsThroughTheTieBreak()
        {
            Vector3 r = SurfaceMath.StepToward(Vector3.up, Vector3.down, 0.5f, Vector3.forward);
            Assert.That(float.IsNaN(r.x), Is.False);
            Assert.That(r.magnitude, Is.EqualTo(1f).Within(Eps));
            Assert.That(r.z, Is.GreaterThan(0.5f), "should roll toward the tie-break direction");
        }

        [Test]
        public void GrabsOnlyWhenSteeringIntoTheSurface()
        {
            Vector3 wall = Vector3.left; // a wall on your right, facing you
            Assert.That(SurfaceMath.WantsToGrab(Vector3.right, wall, 0.5f), Is.True);
            Assert.That(SurfaceMath.WantsToGrab(new Vector3(0.3f, 0f, 1f), wall, 0.5f), Is.False, "swimming along the wall");
            Assert.That(SurfaceMath.WantsToGrab(Vector3.right * 0.1f, wall, 0.5f), Is.False, "barely pushing the stick");
        }
    }
}
