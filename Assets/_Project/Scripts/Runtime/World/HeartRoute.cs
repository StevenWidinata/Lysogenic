using Lysogenic.Body;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>The parts of the heart, in the order the blood goes through them.</summary>
    public enum HeartPart { RightAtrium, RightVentricle, LungVessel, LeftAtrium, LeftVentricle, Aorta }

    /// <summary>
    /// The way through the heart (Phase 25.1): right atrium, right ventricle, round a lung vessel, left atrium, left
    /// ventricle and out by the aorta. Knows which part a point is in and where the next one starts, and while the heart
    /// is loaded it spreads the beat's two sounds apart, because here they're the valves you have to time.
    /// </summary>
    public sealed class HeartRoute : MonoBehaviour
    {
        [Tooltip("Right atrium, right ventricle, left atrium, left ventricle.")]
        [SerializeField] private JunctionChamber[] chambers;
        [Tooltip("Tricuspid, pulmonary, mitral, aortic.")]
        [SerializeField] private HeartValve[] valves;
        [SerializeField] private ProceduralTube lungVessel, aorta;
        [SerializeField] private Transform wayOut;

        private static readonly HeartPart[] ChamberParts = { HeartPart.RightAtrium, HeartPart.RightVentricle, HeartPart.LeftAtrium, HeartPart.LeftVentricle };
        private static readonly HeartPart[] AfterValve = { HeartPart.RightVentricle, HeartPart.LungVessel, HeartPart.LeftVentricle, HeartPart.Aorta };

        private BodyRhythm body;

        public static HeartRoute Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(JunctionChamber[] rooms, HeartValve[] gates, ProceduralTube lung, ProceduralTube out_, Transform exit)
        {
            chambers = rooms;
            valves = gates;
            lungVessel = lung;
            aorta = out_;
            wayOut = exit;
        }

        private void OnEnable()
        {
            Current = this;
            HeartValve.ResetCounts();
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            if (body != null) body.DubAt = RhythmMath.DubAt;
            body = null;
        }

        private void Update()
        {
            if (body != null || BodyRhythm.Current == null) return;
            body = BodyRhythm.Current;
            body.DubAt = ValveMath.HeartDubAt;
        }

        public JunctionChamber Chamber(HeartPart part)
        {
            int i = System.Array.IndexOf(ChamberParts, part);
            return i < 0 ? null : chambers[i];
        }

        /// <summary>The valve you leave a chamber by, or null for the two vessels.</summary>
        public HeartValve ValveOutOf(HeartPart part)
        {
            int i = System.Array.IndexOf(ChamberParts, part);
            return i < 0 ? null : valves[i];
        }

        /// <summary>Which part of the heart a point is in (the nearest, if it's in none).</summary>
        public HeartPart PartAt(Vector3 position)
        {
            // In a valve's own short vessel, the side of the valve decides.
            for (int i = 0; i < valves.Length; i++)
            {
                HeartValve v = valves[i];
                float along = v.Along(position);
                if (Mathf.Abs(along) > 5f || v.Aside(position) > v.Radius * 1.1f) continue;
                return along < 0f ? ChamberParts[i] : AfterValve[i];
            }
            HeartPart best = HeartPart.RightAtrium;
            float nearest = float.MaxValue;
            for (int i = 0; i < chambers.Length; i++)
                Nearer(ChamberParts[i], Vector3.Distance(position, chambers[i].transform.position) - chambers[i].Radius);
            Nearer(HeartPart.LungVessel, Outside(lungVessel, position));
            Nearer(HeartPart.Aorta, Outside(aorta, position));
            return best;

            void Nearer(HeartPart part, float outside)
            {
                if (outside >= nearest) return;
                nearest = outside;
                best = part;
            }
        }

        private static float Outside(ProceduralTube tube, Vector3 position)
        {
            TubePath.Sample s = tube.Path.Nearest(position);
            return Vector3.Distance(position, s.Position) - s.Radius;
        }

        /// <summary>Where to head from a part: its valve, the end of the lung vessel, or the way out.</summary>
        public Vector3 NextFrom(HeartPart part)
        {
            switch (part)
            {
                case HeartPart.LungVessel: return Chamber(HeartPart.LeftAtrium).transform.position;
                case HeartPart.Aorta: return wayOut.position;
                default: return ValveOutOf(part).transform.position;
            }
        }
    }
}
