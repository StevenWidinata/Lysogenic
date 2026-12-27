using System.Collections.Generic;
using Lysogenic.Immune;
using UnityEngine;
using Lysogenic.World;

namespace Lysogenic.Game
{
    /// <summary>
    /// The meal in the stomach's finale (26.4): lumps of food that sink from the fundus to the antrum while you climb.
    /// They come into being well ahead of you and shove you aside and down if you're in their way; they don't hurt. They
    /// dissolve in the acid.
    /// </summary>
    public sealed class SinkingMeal : MonoBehaviour, IFlowSource
    {
        [Tooltip("The lumps, turned off until the meal lands.")]
        [SerializeField] private Transform[] lumps;
        [Tooltip("The way down, from the top.")]
        [SerializeField] private Vector3[] way;
        [SerializeField] private float speed = 5f, every = 1.7f, ahead = 22f, lumpRadius = 1.7f;

        private readonly List<float> along = new();
        private readonly List<Vector3> aside = new();
        private float nextIn, length;
        private int made;

        /// <summary>Lumps on their way down now.</summary>
        public int Falling { get; private set; }
        public IReadOnlyList<Transform> Lumps => lumps;
        /// <summary>How far from its middle a lump pushes.</summary>
        public float Reach => lumpRadius + 1.2f;

        public void Configure(Transform[] pieces, Vector3[] path)
        {
            lumps = pieces;
            way = path;
        }

        private void OnEnable()
        {
            along.Clear();
            aside.Clear();
            foreach (Transform t in lumps)
            {
                along.Add(-1f);
                aside.Add(Vector3.zero);
                t.gameObject.SetActive(false);
            }
            length = 0f;
            for (int i = 1; i < way.Length; i++) length += Vector3.Distance(way[i - 1], way[i]);
            FlowField.Register(this);
        }

        private void OnDisable() => FlowField.Unregister(this);

        private void Update()
        {
            StomachRun run = StomachRun.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            bool on = run != null && run.State == StomachRun.Phase.Running && you != null;
            float acid = AcidTide.Current != null ? AcidTide.Current.Level : float.MinValue;
            if (on)
            {
                nextIn -= Time.deltaTime;
                if (nextIn <= 0f)
                {
                    nextIn = every;
                    Send(Nearest(you.transform.position) - ahead);
                }
            }
            else nextIn = 0f;
            Falling = 0;
            for (int i = 0; i < lumps.Length; i++)
            {
                if (along[i] < 0f) continue;
                along[i] += speed * Time.deltaTime;
                Vector3 p = At(along[i]) + aside[i];
                Transform t = lumps[i];
                if (!on || along[i] >= length || p.y < acid - lumpRadius)
                {
                    along[i] = -1f;
                    t.gameObject.SetActive(false);
                    continue;
                }
                Falling++;
                t.position = p;
                t.Rotate(30f * Time.deltaTime, 20f * Time.deltaTime, 0f, Space.Self);
            }
        }

        private void Send(float from)
        {
            // Too near the top to see one coming: no more of them.
            if (from < 0f) return;
            for (int i = 0; i < lumps.Length; i++)
            {
                if (along[i] >= 0f) continue;
                along[i] = from;
                // Round and round, off to one side or down the middle, so there's always a gap to read.
                float angle = made * 2.4f, off = 1f + made % 3 * 0.9f;
                aside[i] = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * off;
                made++;
                lumps[i].position = At(from) + aside[i];
                lumps[i].gameObject.SetActive(true);
                return;
            }
        }

        private Vector3 At(float distance)
        {
            for (int i = 1; i < way.Length; i++)
            {
                float leg = Vector3.Distance(way[i - 1], way[i]);
                if (distance <= leg) return Vector3.Lerp(way[i - 1], way[i], distance / leg);
                distance -= leg;
            }
            return way[way.Length - 1];
        }

        /// <summary>How far down the way the point nearest to a position is.</summary>
        private float Nearest(Vector3 p)
        {
            float best = 0f, nearest = float.MaxValue, gone = 0f;
            for (int i = 1; i < way.Length; i++)
            {
                Vector3 leg = way[i] - way[i - 1];
                float t = Mathf.Clamp01(Vector3.Dot(p - way[i - 1], leg) / leg.sqrMagnitude);
                float d = (way[i - 1] + leg * t - p).sqrMagnitude;
                if (d < nearest) { nearest = d; best = gone + leg.magnitude * t; }
                gone += leg.magnitude;
            }
            return best;
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (Falling == 0) return false;
            for (int i = 0; i < lumps.Length; i++)
                if (along[i] >= 0f) flow += StomachRunMath.Shove(position - lumps[i].position, Reach);
            return flow != Vector3.zero;
        }
    }
}
