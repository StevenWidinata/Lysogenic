using System;
using Lysogenic.Immune;
using Lysogenic.Movement;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The Pacekeeper's wave (Phase 25.3): a shell of pressure that spreads through the blood of a round room from
    /// where it stands. Anyone swimming when it passes loses a plate and is shoved outwards; anyone gripping a wall lets
    /// it wash over them (the opposite of the dust keeper's slam). Hits once a wave, and never leaves the room.
    /// </summary>
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class PressureWave : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Vector3 roomCentre;
        [SerializeField] private float roomRadius = 18f;
        [SerializeField] private Color colour = new(1f, 0.86f, 0.5f, 0.42f);

        private MeshRenderer view;
        private MaterialPropertyBlock block;
        private Vector3 from;
        private string by = "the wave";
        private float front = -1f, last;
        private bool hit;

        public bool Running => front >= 0f;
        /// <summary>How far it has spread, m.</summary>
        public float Front => Mathf.Max(0f, front);
        /// <summary>How far it has to go to reach the far wall.</summary>
        public float Reach => roomRadius + Vector3.Distance(from, roomCentre);

        /// <summary>The wave knocked plates off the player.</summary>
        public static event Action<PressureWave> HitPlayer;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => HitPlayer = null;

        public void Configure(Vector3 centre, float radius)
        {
            roomCentre = centre;
            roomRadius = radius;
        }

        private void Awake()
        {
            view = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            view.enabled = false;
        }

        private void OnDisable() => Stop();

        public void Run(Vector3 origin, string source)
        {
            from = origin;
            by = source;
            front = last = 0f;
            hit = false;
        }

        public void Stop()
        {
            front = -1f;
            if (view != null) view.enabled = false;
        }

        private void Update()
        {
            if (!Running) return;
            last = front;
            front += PacekeeperMath.WaveSpeed * Time.deltaTime;
            Sweep();
            if (front >= Reach) { Stop(); return; }
            transform.position = from;
            // The unit sphere mesh is 1 m across.
            transform.localScale = Vector3.one * (front * 2f);
            Color c = colour;
            c.a *= 1f - 0.7f * Mathf.Clamp01(front / Reach);
            block.SetColor(ColorId, c);
            view.SetPropertyBlock(block);
            view.enabled = true;
        }

        private void Sweep()
        {
            ImmuneTarget player = ImmuneTarget.Current;
            if (hit || player == null || !player.CanBeCaught) return;
            Vector3 at = player.transform.position;
            if ((at - roomCentre).sqrMagnitude > (roomRadius + 1f) * (roomRadius + 1f)) return;
            float d = Vector3.Distance(at, from);
            // A long frame can carry the front past you: everything it crossed this frame counts.
            if (d > front || d < Mathf.Min(last, front - PacekeeperMath.WaveThickness)) return;
            var swim = player.GetComponent<SwimController>();
            if (swim != null && swim.IsCrawling) return;
            hit = true;
            if (player.Strike(PacekeeperMath.WavePlates, by, from, PacekeeperMath.WavePush)) HitPlayer?.Invoke(this);
        }
    }
}
