using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A thick coat of the slime that stops a stomach digesting itself (Phase 26.1). Inside it the acid can't reach you.
    /// It isn't sticky like the lungs' mucus, but it doesn't hold you either: grip the wall, or the squeeze takes you.
    /// </summary>
    public sealed class MucusCoat : MonoBehaviour
    {
        private static readonly List<MucusCoat> all = new();

        [SerializeField] private float radius = 3f;

        public static IReadOnlyList<MucusCoat> All => all;
        public float Radius => radius;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        public void Configure(float size) => radius = size;

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        public static bool Covers(Vector3 position)
        {
            foreach (MucusCoat c in all)
                if ((c.transform.position - position).sqrMagnitude < c.radius * c.radius) return true;
            return false;
        }

        public static MucusCoat Nearest(Vector3 position)
        {
            MucusCoat best = null;
            float nearest = float.MaxValue;
            foreach (MucusCoat c in all)
            {
                float d = (c.transform.position - position).sqrMagnitude;
                if (d >= nearest) continue;
                nearest = d;
                best = c;
            }
            return best;
        }
    }
}
