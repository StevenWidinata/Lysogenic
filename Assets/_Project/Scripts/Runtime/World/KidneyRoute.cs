using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>The parts of one nephron, with their real names, in the order the way goes. The collecting duct and the pelvis are off it.</summary>
    public enum KidneyPart { Glomerulus, Slits, Capsule, DescendingLimb, LoopOfHenle, AscendingLimb, DistalTubule, Reabsorption, RenalVein, CollectingDuct, Pelvis }

    /// <summary>
    /// The way through the kidneys (Phase 29.1), laid out as one nephron: in with the blood to the glomerulus, through the
    /// slits into Bowman's capsule, down one limb of the loop of Henle and up the other to the distal tubule, and back into
    /// the blood at the renal vein. The collecting duct leads off to the renal pelvis, where the urine gathers.
    /// </summary>
    public sealed class KidneyRoute : MonoBehaviour
    {
        [Tooltip("Glomerulus, capsule, loop, distal tubule, renal vein, pelvis.")]
        [SerializeField] private JunctionChamber[] chambers;
        [Tooltip("Slits, descending limb, ascending limb, reabsorption, collecting duct.")]
        [SerializeField] private ProceduralTube[] tubes;
        [SerializeField] private Transform wayOut;

        private static readonly KidneyPart[] ChamberParts =
            { KidneyPart.Glomerulus, KidneyPart.Capsule, KidneyPart.LoopOfHenle, KidneyPart.DistalTubule, KidneyPart.RenalVein, KidneyPart.Pelvis };
        private static readonly KidneyPart[] TubeParts =
            { KidneyPart.Slits, KidneyPart.DescendingLimb, KidneyPart.AscendingLimb, KidneyPart.Reabsorption, KidneyPart.CollectingDuct };
        private const float Ahead = 12f;

        public static KidneyRoute Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(JunctionChamber[] rooms, ProceduralTube[] ways, Transform exit)
        {
            chambers = rooms;
            tubes = ways;
            wayOut = exit;
        }

        private void OnEnable()
        {
            Current = this;
            BodySize.Enter(true);
        }

        private void OnDisable()
        {
            if (Current != this) return;
            Current = null;
            BodySize.Enter(false);
        }

        public Vector3 WayOut => wayOut.position;
        public JunctionChamber Chamber(KidneyPart part) => chambers[System.Array.IndexOf(ChamberParts, part)];
        public ProceduralTube Tube(KidneyPart part) => tubes[System.Array.IndexOf(TubeParts, part)];

        /// <summary>Which part a point is in (the nearest, if it's in none).</summary>
        public KidneyPart PartAt(Vector3 position)
        {
            var best = KidneyPart.Glomerulus;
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

        /// <summary>Where to head from a point to get back to the glomerulus.</summary>
        public Vector3 BackFrom(Vector3 at)
        {
            KidneyPart part = PartAt(at);
            switch (part)
            {
                case KidneyPart.Glomerulus: return Chamber(part).transform.position;
                case KidneyPart.Pelvis:
                case KidneyPart.CollectingDuct: return Chamber(KidneyPart.DistalTubule).transform.position;
                case KidneyPart.Capsule:
                case KidneyPart.LoopOfHenle:
                case KidneyPart.DistalTubule:
                case KidneyPart.RenalVein:
                    TubePath before = Tube(part - 1).Path;
                    return before.Evaluate(before.Length - Ahead).Position;
            }
            TubePath path = Tube(part).Path;
            float d = path.Nearest(at).Distance - Ahead;
            return d > 0f ? path.Evaluate(d).Position : Chamber(part - 1).transform.position;
        }

        /// <summary>Where to head from a point to get out: the way the filtrate goes, a little ahead in the tubes.</summary>
        public Vector3 NextFrom(Vector3 at)
        {
            KidneyPart part = PartAt(at);
            switch (part)
            {
                case KidneyPart.RenalVein: return WayOut;
                case KidneyPart.Pelvis:
                case KidneyPart.CollectingDuct: return Chamber(KidneyPart.DistalTubule).transform.position;
                case KidneyPart.Glomerulus:
                case KidneyPart.Capsule:
                case KidneyPart.LoopOfHenle:
                case KidneyPart.DistalTubule: return Tube(part + 1).Path.Evaluate(Ahead).Position;
            }
            TubePath path = Tube(part).Path;
            float d = path.Nearest(at).Distance + Ahead;
            return d < path.Length ? path.Evaluate(d).Position : Chamber(part + 1).transform.position;
        }
    }
}
