using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    public sealed class ProceduralTubeTests
    {
        private GameObject go;

        [TearDown]
        public void TearDown()
        {
            if (go != null) Object.DestroyImmediate(go);
        }

        private ProceduralTube MakeTube()
        {
            go = new GameObject("Tube under test");
            go.AddComponent<MeshFilter>();
            go.AddComponent<MeshRenderer>();
            go.AddComponent<MeshCollider>();
            var tube = go.AddComponent<ProceduralTube>();
            tube.Configure(
                new[] { new Vector3(0, 0, 0), new Vector3(30, 5, 0), new Vector3(35, 0, 30), new Vector3(0, -5, 30) },
                new[] { 4f, 2f, 5f, 3f });
            return tube;
        }

        [Test]
        public void EveryTriangleFacesTheInsideOfTheTube()
        {
            ProceduralTube tube = MakeTube();
            Mesh mesh = go.GetComponent<MeshFilter>().sharedMesh;
            Vector3[] v = mesh.vertices;
            int[] t = mesh.triangles;
            int wrong = 0;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = v[t[i]], b = v[t[i + 1]], c = v[t[i + 2]];
                Vector3 face = Vector3.Cross(b - a, c - a);
                Vector3 centroid = (a + b + c) / 3f;
                Vector3 toAxis = tube.Path.Nearest(centroid).Position - centroid;
                if (Vector3.Dot(face, toAxis) <= 0f) wrong++;
            }
            Assert.That(wrong, Is.Zero, $"{wrong} of {t.Length / 3} triangles face outward");
        }

        [Test]
        public void CurrentIsFasterInTheNarrowPartAndSlowerNearTheWall()
        {
            ProceduralTube tube = MakeTube();
            Assert.That(tube.FlowSpeedAt(2f), Is.GreaterThan(tube.FlowSpeedAt(4f)));

            TubePath.Sample s = tube.Path.Evaluate(5f);
            Assert.That(tube.TrySample(s.Position, out Vector3 centre), Is.True);
            Assert.That(tube.TrySample(s.Position + s.Normal * s.Radius * 0.9f, out Vector3 nearWall), Is.True);
            Assert.That(nearWall.magnitude, Is.LessThan(centre.magnitude));
            Assert.That(Vector3.Dot(centre, s.Tangent), Is.GreaterThan(0f), "the current runs along the tube");
        }

        [Test]
        public void NoCurrentFarOutsideTheTube()
        {
            ProceduralTube tube = MakeTube();
            Assert.That(tube.TrySample(new Vector3(0, 100, 0), out _), Is.False);
        }
    }
}
