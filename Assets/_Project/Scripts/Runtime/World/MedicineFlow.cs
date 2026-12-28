using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The medicine in the liver's finale (Phase 28.4): hard little beads that come in by the portal vein and ride both ways
    /// through to the central vein, one after another. They don't hurt, but one that touches you knocks your disguise off.
    /// </summary>
    public sealed class MedicineFlow : MonoBehaviour
    {
        [SerializeField] private Transform[] beads;
        [Tooltip("The two ways through, end to end. The beads take turns.")]
        [SerializeField] private Vector3[] left, right;

        private float along;

        /// <summary>Set by the finale.</summary>
        public bool On { get; set; }
        public IReadOnlyList<Transform> Beads => beads;

        public void Configure(Transform[] views, Vector3[] one, Vector3[] other)
        {
            beads = views;
            left = one;
            right = other;
            foreach (Transform b in beads) b.gameObject.SetActive(false);
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            if (On) along += LiverRunMath.BeadSpeed * Time.deltaTime; else along = 0f;
            for (int i = 0; i < beads.Length; i++)
            {
                Vector3[] way = i % 2 == 0 ? left : right;
                float length = Length(way), d = along - i / 2 * (length / (beads.Length / 2));
                bool show = On && d >= 0f;
                if (beads[i].gameObject.activeSelf != show) beads[i].gameObject.SetActive(show);
                if (!show) continue;
                d %= length;
                Vector3 at = At(way, d, out Vector3 dir);
                // Round and round, off the middle, so there's always a side to pass on.
                float angle = i * 2.4f;
                Vector3 side = Vector3.Cross(dir, Vector3.up).normalized, up = Vector3.Cross(side, dir);
                at += (side * Mathf.Cos(angle) + up * Mathf.Sin(angle)) * 1.5f;
                beads[i].SetPositionAndRotation(at, Quaternion.LookRotation(dir) * Quaternion.Euler(90f, 0f, 0f));
                if (you != null && FoodCoat.Worn != null && (you.transform.position - at).sqrMagnitude < LiverRunMath.BeadReach * LiverRunMath.BeadReach)
                {
                    FoodCoat.Use();
                    Sound.Play(Sfx.Warn, 0.6f);
                    Captions.Show("medicine-hit", "[clack: the medicine knocks your disguise off]", 2f);
                }
            }
        }

        private static float Length(Vector3[] way)
        {
            float sum = 0f;
            for (int i = 1; i < way.Length; i++) sum += Vector3.Distance(way[i - 1], way[i]);
            return sum;
        }

        private static Vector3 At(Vector3[] way, float d, out Vector3 dir)
        {
            dir = Vector3.forward;
            for (int i = 1; i < way.Length; i++)
            {
                Vector3 leg = way[i] - way[i - 1];
                float m = leg.magnitude;
                dir = leg / m;
                if (d <= m) return way[i - 1] + dir * d;
                d -= m;
            }
            return way[way.Length - 1];
        }
    }
}
