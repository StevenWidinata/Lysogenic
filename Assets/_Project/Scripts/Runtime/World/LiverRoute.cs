using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>The parts of the liver, with their real names, in the order the blood goes through them. The gallbladder is off the way.</summary>
    public enum LiverPart { PortalVein, Sinusoids, Lobule, Venules, CentralVein, Gallbladder }

    /// <summary>
    /// The way through the liver (Phase 28.1): in by the portal vein, which brings the blood from the gut, through either
    /// of two narrow sinusoids between the liver's cells to the lobule, on by either of two venules to the central vein,
    /// and out. The bile duct goes down from the lobule to the gallbladder, where nothing breaks you down.
    /// </summary>
    public sealed class LiverRoute : MonoBehaviour
    {
        [Tooltip("Portal vein, lobule, central vein, gallbladder.")]
        [SerializeField] private JunctionChamber[] chambers;
        [Tooltip("Two sinusoids, then two venules.")]
        [SerializeField] private ProceduralTube[] tubes;
        [SerializeField] private Transform wayOut;

        private static readonly LiverPart[] ChamberParts = { LiverPart.PortalVein, LiverPart.Lobule, LiverPart.CentralVein, LiverPart.Gallbladder };
        private static readonly LiverPart[] TubeParts = { LiverPart.Sinusoids, LiverPart.Sinusoids, LiverPart.Venules, LiverPart.Venules };
        private const float Ahead = 12f;

        public static LiverRoute Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(JunctionChamber[] rooms, ProceduralTube[] ways, Transform exit)
        {
            chambers = rooms;
            tubes = ways;
            wayOut = exit;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        public Vector3 WayOut => wayOut.position;
        public JunctionChamber Chamber(LiverPart part) => chambers[System.Array.IndexOf(ChamberParts, part)];

        /// <summary>The way with this part's name nearest to a point: there are two of each.</summary>
        public ProceduralTube Tube(LiverPart part, Vector3 near)
        {
            ProceduralTube best = null;
            float nearest = float.MaxValue;
            for (int i = 0; i < tubes.Length; i++)
            {
                if (TubeParts[i] != part) continue;
                float d = Vector3.Distance(near, tubes[i].Path.Nearest(near).Position);
                if (d < nearest) { nearest = d; best = tubes[i]; }
            }
            return best;
        }

        /// <summary>Which part a point is in (the nearest, if it's in none).</summary>
        public LiverPart PartAt(Vector3 position)
        {
            var best = LiverPart.PortalVein;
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

        /// <summary>Is a point on the way through (or in the gallbladder), and not in the Inspector's room or a pocket?</summary>
        public bool Holds(Vector3 position)
        {
            foreach (JunctionChamber c in chambers) if (Vector3.Distance(position, c.transform.position) < c.Radius) return true;
            foreach (ProceduralTube t in tubes)
            {
                TubePath.Sample s = t.Path.Nearest(position);
                if (Vector3.Distance(position, s.Position) < s.Radius) return true;
            }
            return false;
        }

        /// <summary>The way from a point to another part, up or down the liver, by the right-hand side or the left.</summary>
        public Vector3 Toward(LiverPart goal, Vector3 at, bool byTheRight)
        {
            LiverPart here = PartAt(at);
            if (here == LiverPart.Gallbladder || goal == LiverPart.Gallbladder && here == LiverPart.Lobule) return Chamber(here == goal ? goal : here == LiverPart.Lobule ? LiverPart.Gallbladder : LiverPart.Lobule).transform.position;
            if (goal == LiverPart.Gallbladder) goal = LiverPart.Lobule;
            if (here == goal && System.Array.IndexOf(ChamberParts, goal) >= 0) return Chamber(goal).transform.position;
            bool on = goal >= here;
            bool inTube = here is LiverPart.Sinusoids or LiverPart.Venules;
            if (!inTube)
            {
                TubePath way = tubes[((on ? here + 1 : here - 1) == LiverPart.Sinusoids ? 0 : 2) + (byTheRight ? 1 : 0)].Path;
                return way.Evaluate(on ? Ahead : way.Length - Ahead).Position;
            }
            TubePath path = Tube(here, at).Path;
            float d = path.Nearest(at).Distance + (on ? Ahead : -Ahead);
            return d > 0f && d < path.Length ? path.Evaluate(d).Position : Chamber(on ? here + 1 : here - 1).transform.position;
        }

        /// <summary>Where the liver's cells break down what stays put: between them, not in the big veins or the gallbladder.</summary>
        public bool BreaksDownAt(Vector3 position) => PartAt(position) is LiverPart.Sinusoids or LiverPart.Lobule or LiverPart.Venules;

        /// <summary>Where to head from a point: the way the blood goes, a little ahead in the narrow parts.</summary>
        public Vector3 NextFrom(Vector3 at)
        {
            LiverPart part = PartAt(at);
            switch (part)
            {
                case LiverPart.CentralVein: return WayOut;
                case LiverPart.Gallbladder: return Chamber(LiverPart.Lobule).transform.position;
                case LiverPart.PortalVein: return Tube(LiverPart.Sinusoids, at).Path.Evaluate(Ahead).Position;
                case LiverPart.Lobule: return Tube(LiverPart.Venules, at).Path.Evaluate(Ahead).Position;
            }
            TubePath path = Tube(part, at).Path;
            float d = path.Nearest(at).Distance + Ahead;
            return d < path.Length ? path.Evaluate(d).Position : Chamber(part + 1).transform.position;
        }
    }
}
