using System.Collections.Generic;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Where a zone's sugar crystals hang (Phase 36): one in every chamber and every long vessel, off to one side of the way
    /// through. The spot follows from the place's name, so it's the same every visit and old saves have them too.
    /// </summary>
    public static class SugarHunt
    {
        /// <summary>A vessel shorter than this is only a doorway: nothing hidden in it, m.</summary>
        public const float LongVessel = 14f;
        private const float Room = 0.7f;

        /// <summary>
        /// Every place in <paramref name="zone"/> with a crystal, and where it hangs. Another <paramref name="salt"/> gives
        /// other corners of the same places, for other things to find (Phase 39).
        /// </summary>
        public static List<(Transform Place, Vector3 At)> Spots(string zone, string salt = "")
        {
            var list = new List<(Transform, Vector3)>();
            foreach (JunctionChamber c in Object.FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None))
                if (c.gameObject.scene.name == zone && In(c, salt, out Vector3 at)) list.Add((c.transform, at));
            foreach (ProceduralTube t in Object.FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                if (t.gameObject.scene.name == zone && t.Path != null && t.Path.Length >= LongVessel && In(t, salt, out Vector3 at)) list.Add((t.transform, at));
            return list;
        }

        private static bool In(JunctionChamber c, string salt, out Vector3 at)
        {
            uint seed = Seed(c.name + salt);
            for (int i = 0; i < 32; i++)
            {
                // Low and to the side more often than overhead, and never in a doorway.
                float turn = Next(ref seed) * Mathf.PI * 2f, up = Mathf.Lerp(-0.75f, 0.55f, Next(ref seed));
                float flat = Mathf.Sqrt(1f - up * up);
                var dir = new Vector3(Mathf.Cos(turn) * flat, up, Mathf.Sin(turn) * flat);
                at = c.transform.position + dir * (c.Radius * 0.74f);
                if (!JunctionChamber.InPort(c.transform.InverseTransformPoint(c.transform.position + dir * c.Radius), c.Ports) && Free(at)) return true;
            }
            at = default;
            return false;
        }

        private static bool In(ProceduralTube t, string salt, out Vector3 at)
        {
            uint seed = Seed(t.name + salt);
            for (int i = 0; i < 32; i++)
            {
                TubePath.Sample s = t.Path.Evaluate(t.Path.Length * Mathf.Lerp(0.25f, 0.75f, Next(ref seed)));
                float turn = Next(ref seed) * Mathf.PI * 2f;
                at = s.Position + (s.Normal * Mathf.Cos(turn) + s.Binormal * Mathf.Sin(turn)) * Mathf.Max(0f, s.Radius - 1.6f);
                if (Free(at)) return true;
            }
            at = default;
            return false;
        }

        /// <summary>Nothing solid there, and nothing else to press Dock on.</summary>
        private static bool Free(Vector3 at)
        {
            if (Physics.CheckSphere(at, Room, ~0, QueryTriggerInteraction.Ignore)) return false;
            foreach (RestingCell r in RestingCell.All) if ((r.ExitPoint - at).sqrMagnitude < 25f) return false;
            return true;
        }

        /// <summary>A number from a name that never changes between runs or machines.</summary>
        public static uint Seed(string name)
        {
            uint h = 2166136261;
            foreach (char ch in name ?? "") h = (h ^ ch) * 16777619;
            return h == 0 ? 1u : h;
        }

        private static float Next(ref uint seed)
        {
            seed ^= seed << 13;
            seed ^= seed >> 17;
            seed ^= seed << 5;
            return (seed & 0xFFFFFF) / (float)0x1000000;
        }
    }
}
