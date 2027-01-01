using System;
using System.Collections.Generic;
using Lysogenic.Species;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>Something a neighbour lost (Phase 39): it floats in a corner of the organ until you swim into it.</summary>
    public sealed class LostThing : MonoBehaviour
    {
        /// <summary>How near you have to come, m.</summary>
        public const float Reach = 1.9f;

        private static readonly List<LostThing> all = new();

        private Transform turning;
        private float phase;

        public static IReadOnlyList<LostThing> All => all;
        public static event Action<LostThing> Taken;

        /// <summary>The chamber or vessel it floats in, by its object's name.</summary>
        public string Place { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            all.Clear();
            Taken = null;
        }

        public static LostThing Create(string thing, Transform place, Vector3 at)
        {
            var go = new GameObject("Lost " + thing);
            go.transform.SetParent(place, true);
            go.transform.position = at;
            // The place may be scaled; the thing isn't.
            Vector3 s = go.transform.lossyScale;
            go.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, s.x), 1f / Mathf.Max(0.01f, s.y), 1f / Mathf.Max(0.01f, s.z));
            var t = go.AddComponent<LostThing>();
            t.Place = place.name;
            t.phase = Mathf.Abs(at.x * 1.3f + at.z) % 6.28f;
            t.turning = NeighbourShapes.Thing(thing, go.transform);
            return t;
        }

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        private void Update()
        {
            if (turning != null)
            {
                turning.localRotation = Quaternion.Euler(0f, Time.time * 50f + phase * 57f, 0f);
                turning.localPosition = Vector3.up * (0.12f * Mathf.Sin(Time.time * 1.8f + phase));
            }
            Immune.ImmuneTarget you = Immune.ImmuneTarget.Current;
            if (you == null || you.IsSwallowed || (you.transform.position - transform.position).sqrMagnitude > Reach * Reach) return;
            Take();
        }

        public void Take()
        {
            if (!isActiveAndEnabled) return;
            gameObject.SetActive(false);
            Taken?.Invoke(this);
            Destroy(gameObject);
        }
    }
}
