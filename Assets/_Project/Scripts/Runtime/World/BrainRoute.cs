using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>The parts of the brain, with their real names. The first seven are the way through; the hippocampus and its two nerves close a loop off it.</summary>
    public enum BrainPart { AreaPostrema, SensoryTract, Thalamus, Radiation, Cortex, BridgingVein, Sinus, PerforantPath, Hippocampus, Fornix }

    /// <summary>
    /// The way through the brain (Phase 30.1). In at the area postrema, the one place where the brain's wall against the
    /// blood really is leaky; along the sensory tract to the thalamus, which passes every message on; out along its
    /// radiation to the cortex; and back into the blood by a bridging vein to the great sinus. From the cortex the perforant
    /// path leads to the hippocampus, and the fornix from there back to the thalamus: a real loop, the one memories go round.
    /// </summary>
    public sealed class BrainRoute : MonoBehaviour
    {
        [Tooltip("Area postrema, thalamus, cortex, sinus, hippocampus.")]
        [SerializeField] private JunctionChamber[] chambers;
        [Tooltip("Sensory tract, radiation, bridging vein, perforant path, fornix.")]
        [SerializeField] private ProceduralTube[] tubes;
        [SerializeField] private Transform wayOut;

        private static readonly BrainPart[] ChamberParts =
            { BrainPart.AreaPostrema, BrainPart.Thalamus, BrainPart.Cortex, BrainPart.Sinus, BrainPart.Hippocampus };
        private static readonly BrainPart[] TubeParts =
            { BrainPart.SensoryTract, BrainPart.Radiation, BrainPart.BridgingVein, BrainPart.PerforantPath, BrainPart.Fornix };
        private const float Ahead = 12f;

        public static BrainRoute Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(JunctionChamber[] rooms, ProceduralTube[] ways, Transform exit)
        {
            chambers = rooms;
            tubes = ways;
            wayOut = exit;
        }

        private void OnEnable() => Current = this;
        private void OnDisable() { if (Current == this) Current = null; }

        public Vector3 WayOut => wayOut.position;
        public JunctionChamber Chamber(BrainPart part) => chambers[System.Array.IndexOf(ChamberParts, part)];
        public ProceduralTube Tube(BrainPart part) => tubes[System.Array.IndexOf(TubeParts, part)];

        /// <summary>Which part a point is in (the nearest, if it's in none).</summary>
        public BrainPart PartAt(Vector3 position)
        {
            var best = BrainPart.AreaPostrema;
            float nearest = float.MaxValue;
            for (int i = 0; i < chambers.Length; i++)
            {
                float d = Vector3.Distance(position, chambers[i].transform.position) - chambers[i].Radius;
                if (d < nearest) { nearest = d; best = ChamberParts[i]; }
            }
            for (int i = 0; i < tubes.Length; i++)
            {
                TubePath.Sample s = tubes[i].Path.Nearest(position);
                float d = Vector3.Distance(position, s.Position) - s.Radius;
                if (d < nearest) { nearest = d; best = TubeParts[i]; }
            }
            return best;
        }

        /// <summary>In the cortex, or up against the barrier in the mouth of the vein, which counts as the vein (30.4).</summary>
        public bool ByTheBarrier(Vector3 at) => PartAt(at) is BrainPart.Cortex or BrainPart.BridgingVein;

        /// <summary>Where to head from a point to go round the loop: cortex, hippocampus, thalamus and back (the finale, 30.4).</summary>
        public Vector3 RoundFrom(Vector3 at) => ByTheBarrier(at) ? Tube(BrainPart.PerforantPath).Path.Evaluate(0f).Position : NextFrom(at);

        /// <summary>Where to head from a point to get out, always the way the signals run.</summary>
        public Vector3 NextFrom(Vector3 at)
        {
            BrainPart part = PartAt(at);
            switch (part)
            {
                case BrainPart.Sinus: return WayOut;
                case BrainPart.AreaPostrema:
                case BrainPart.Thalamus:
                case BrainPart.Cortex: return Tube(part + 1).Path.Evaluate(Ahead).Position;
                case BrainPart.Hippocampus: return Tube(BrainPart.Fornix).Path.Evaluate(Ahead).Position;
            }
            TubePath path = Tube(part).Path;
            float d = path.Nearest(at).Distance + Ahead;
            if (d < path.Length) return path.Evaluate(d).Position;
            BrainPart then = part == BrainPart.Fornix ? BrainPart.Thalamus : part + 1;
            return Chamber(then).transform.position;
        }
    }
}
