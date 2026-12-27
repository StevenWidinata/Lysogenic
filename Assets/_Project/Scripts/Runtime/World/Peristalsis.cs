using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The squeeze along one stretch of gut (Phase 27.1): rings you can see travel down it, and a current ahead of each
    /// that carries along anything loose. Grip the wall and it goes past you, as with every current.
    /// </summary>
    [RequireComponent(typeof(ProceduralTube))]
    public sealed class Peristalsis : MonoBehaviour, IFlowSource
    {
        [SerializeField] private Transform[] rings;

        private ProceduralTube tube;
        private float clock;

        public ProceduralTube Tube => tube != null ? tube : tube = GetComponent<ProceduralTube>();
        /// <summary>How hard it pushes: 1 as usual, 0 to stop it (tests), more in the finale.</summary>
        public float Strength { get; set; } = 1f;

        public void Configure(Transform[] ringViews)
        {
            rings = ringViews;
            Pose();
        }

        private static readonly System.Collections.Generic.List<Peristalsis> live = new();

        private void OnEnable()
        {
            FlowField.Register(this);
            live.Add(this);
        }

        private void OnDisable()
        {
            FlowField.Unregister(this);
            live.Remove(this);
        }

        /// <summary>How hard a squeeze is pushing at <paramref name="position"/>: 0 between squeezes and outside the gut, 1 in the thick of one.</summary>
        public static float PushAt(Vector3 position)
        {
            float most = 0f;
            foreach (Peristalsis p in live)
                if (p.TrySample(position, out Vector3 flow)) most = Mathf.Max(most, flow.magnitude / PeristalsisMath.PushSpeed);
            return Mathf.Clamp01(most);
        }

        private void Update()
        {
            clock += Time.deltaTime;
            Pose();
        }

        private void Pose()
        {
            TubePath path = Tube.Path;
            if (path == null || rings == null) return;
            for (int i = 0; i < rings.Length; i++)
            {
                float d = PeristalsisMath.RingAt(i, clock, path.Length);
                float tight = PeristalsisMath.Tightness(d, path.Length) * Mathf.Min(1f, Strength);
                bool show = tight > 0.01f;
                if (rings[i].gameObject.activeSelf != show) rings[i].gameObject.SetActive(show);
                if (!show) continue;
                TubePath.Sample s = path.Evaluate(d);
                rings[i].SetPositionAndRotation(s.Position, Quaternion.LookRotation(s.Normal, s.Tangent));
                // Out of the wall as it tightens.
                rings[i].localScale = new Vector3(1f, 1.1f, 1f) * (s.Radius * Mathf.Lerp(1.2f, 0.9f, tight));
            }
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            TubePath path = Tube.Path;
            if (path == null) return false;
            TubePath.Sample s = path.Nearest(position);
            if (Vector3.Distance(position, s.Position) > s.Radius * 1.1f || path.BeyondEnds(position, s) > 0.25f) return false;
            float push = PeristalsisMath.Push(s.Distance, clock, path.Length) * Strength;
            if (push <= 0f) return false;
            flow = s.Tangent * (PeristalsisMath.PushSpeed * push);
            return true;
        }
    }
}
