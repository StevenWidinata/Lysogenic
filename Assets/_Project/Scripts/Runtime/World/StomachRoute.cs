using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>The parts of the stomach, with their real names.</summary>
    public enum StomachPart { Body, Antrum, Pylorus, LesserCurve, Fundus }

    /// <summary>
    /// The way round the stomach (Phase 26.1): in at the side of its body, down into the antrum, along to the pylorus, up
    /// the lesser curve to the fundus at the top, and out, or back down into the body.
    /// </summary>
    public sealed class StomachRoute : MonoBehaviour
    {
        [Tooltip("Body, antrum, pylorus, fundus.")]
        [SerializeField] private JunctionChamber[] chambers;
        [SerializeField] private ProceduralTube lesserCurve;
        [SerializeField] private Transform wayOut;

        private static readonly StomachPart[] ChamberParts = { StomachPart.Body, StomachPart.Antrum, StomachPart.Pylorus, StomachPart.Fundus };

        public static StomachRoute Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(JunctionChamber[] rooms, ProceduralTube curve, Transform exit)
        {
            chambers = rooms;
            lesserCurve = curve;
            wayOut = exit;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        public ProceduralTube LesserCurve => lesserCurve;
        /// <summary>The gate at the top of the fundus.</summary>
        public Vector3 WayOut => wayOut.position;

        public JunctionChamber Chamber(StomachPart part)
        {
            int i = System.Array.IndexOf(ChamberParts, part);
            return i < 0 ? null : chambers[i];
        }

        /// <summary>Which part a point is in (the nearest, if it's in none).</summary>
        public StomachPart PartAt(Vector3 position)
        {
            TubePath.Sample s = lesserCurve.Path.Nearest(position);
            var best = StomachPart.LesserCurve;
            float nearest = Vector3.Distance(position, s.Position) - s.Radius;
            for (int i = 0; i < chambers.Length; i++)
            {
                float d = Vector3.Distance(position, chambers[i].transform.position) - chambers[i].Radius;
                if (d >= nearest) continue;
                nearest = d;
                best = ChamberParts[i];
            }
            return best;
        }

        private const float IntoTheCurve = 12f;

        private const float UpTheCurve = 14f;

        /// <summary>
        /// Where to head from a point. In the lesser curve that's always a little further up it: the way back down and
        /// round through the body is almost as short, and from near the bottom the arrow would swing between the two.
        /// </summary>
        public Vector3 NextFrom(StomachPart part, Vector3 at)
        {
            if (part != StomachPart.LesserCurve) return NextFrom(part);
            float ahead = lesserCurve.Path.Nearest(at).Distance + UpTheCurve;
            return ahead < lesserCurve.Path.Length ? lesserCurve.Path.Evaluate(ahead).Position : NextFrom(part);
        }

        /// <summary>Where to head from a part.</summary>
        public Vector3 NextFrom(StomachPart part) => part switch
        {
            StomachPart.Body => Chamber(StomachPart.Antrum).transform.position,
            StomachPart.Antrum => Chamber(StomachPart.Pylorus).transform.position,
            // Into the curve, not to the fundus: from this end of the canal the shortest way there is back the way you came.
            StomachPart.Pylorus => lesserCurve.Path.Evaluate(IntoTheCurve).Position,
            StomachPart.LesserCurve => Chamber(StomachPart.Fundus).transform.position,
            _ => wayOut.position,
        };

        /// <summary>The quickest way to the top from a part, in the finale: straight up through the body.</summary>
        public Vector3 UpFrom(StomachPart part, Vector3 at) => part switch
        {
            StomachPart.Antrum => Chamber(StomachPart.Body).transform.position,
            StomachPart.Body => Chamber(StomachPart.Fundus).transform.position,
            _ => NextFrom(part, at),
        };

        /// <summary>
        /// The nearest way out of the acid's reach from a point: a coat of mucus if one is close, else up, into the body
        /// from the antrum and up the lesser curve from the pylorus.
        /// </summary>
        public Vector3 SafetyFrom(Vector3 position)
        {
            MucusCoat coat = MucusCoat.Nearest(position);
            if (coat != null && Vector3.Distance(coat.transform.position, position) < 14f) return coat.transform.position;
            StomachPart part = PartAt(position);
            return part == StomachPart.Body || part == StomachPart.Antrum
                ? Chamber(StomachPart.Body).transform.position + Vector3.up * 4f
                : NextFrom(part, position);
        }
    }
}
