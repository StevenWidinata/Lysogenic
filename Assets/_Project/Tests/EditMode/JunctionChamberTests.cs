using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class JunctionChamberTests
    {
        private static readonly JunctionChamber.Port[] OnePort =
        {
            new() { direction = Vector3.forward, vesselRadius = 4f, flow = JunctionChamber.PortFlow.Out },
        };

        [Test]
        public void APointInsideAPortsVesselIsInThePort()
        {
            Assert.That(JunctionChamber.InPort(new Vector3(1f, 1f, 12f), OnePort), Is.True);
            Assert.That(JunctionChamber.InPort(new Vector3(5f, 0f, 11f), OnePort), Is.False, "outside the vessel's radius");
            Assert.That(JunctionChamber.InPort(new Vector3(0f, 0f, -12f), OnePort), Is.False, "the far side of the sphere");
        }

        [Test]
        public void EachPortCutsAnOpeningAndTheRestFacesInward()
        {
            var whole = new Mesh();
            var cut = new Mesh();
            JunctionChamber.BuildMesh(whole, 12f, new JunctionChamber.Port[0], 48, 32);
            JunctionChamber.BuildMesh(cut, 12f, OnePort, 48, 32);
            Assert.That(cut.triangles.Length, Is.LessThan(whole.triangles.Length));

            // No triangle left in the middle of the opening.
            int[] t = cut.triangles;
            Vector3[] v = cut.vertices;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 centroid = (v[t[i]] + v[t[i + 1]] + v[t[i + 2]]) / 3f;
                Assert.That(new Vector2(centroid.x, centroid.y).magnitude > 2f || centroid.z < 0f, Is.True, "a triangle blocks the opening");
            }

            // Winding: every face's normal points at the centre.
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 n = Vector3.Cross(b - a, c - a);
                if (n.sqrMagnitude < 1e-8f) continue; // the poles have degenerate slivers
                Assert.That(Vector3.Dot(n, -(a + b + c)), Is.GreaterThan(0f), "a face points outward");
            }
            Object.DestroyImmediate(whole);
            Object.DestroyImmediate(cut);
        }

        [Test]
        public void AVesselMouthSitsDeepEnoughThatItsWallPiercesTheSphere()
        {
            float d = JunctionChamber.MouthDistance(14f, 4.5f);
            // At the mouth, the vessel wall (4.5 m out) must be inside the sphere.
            Assert.That(d * d + 4.5f * 4.5f, Is.LessThan(14f * 14f));
            Assert.That(d, Is.GreaterThan(10f), "but not so deep it sticks far into the room");
        }
    }
}
