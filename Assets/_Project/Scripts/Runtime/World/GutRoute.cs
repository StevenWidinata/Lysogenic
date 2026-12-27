using System;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>The parts of the intestines, with their real names, in the order food goes through them.</summary>
    public enum GutPart { Duodenum, Jejunum, Ileum, Cecum, Ascending, Transverse, Descending, Sigmoid }

    /// <summary>
    /// The way through the intestines (Phase 27.1): the duodenum, the coils of the small intestine, the ileum, through the
    /// valve into the cecum, then up, across and down the large intestine and out by the sigmoid. One way, no shortcuts.
    /// </summary>
    public sealed class GutRoute : MonoBehaviour
    {
        [Tooltip("Duodenum, ileum, cecum, transverse, sigmoid.")]
        [SerializeField] private JunctionChamber[] chambers;
        [Tooltip("Jejunum, ascending, descending.")]
        [SerializeField] private ProceduralTube[] tubes;
        [SerializeField] private Transform wayOut;

        private static readonly GutPart[] ChamberParts = { GutPart.Duodenum, GutPart.Ileum, GutPart.Cecum, GutPart.Transverse, GutPart.Sigmoid };
        private static readonly GutPart[] TubeParts = { GutPart.Jejunum, GutPart.Ascending, GutPart.Descending };

        public static GutRoute Current { get; private set; }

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

        public JunctionChamber Chamber(GutPart part)
        {
            int i = Array.IndexOf(ChamberParts, part);
            return i < 0 ? null : chambers[i];
        }

        public ProceduralTube Tube(GutPart part)
        {
            int i = Array.IndexOf(TubeParts, part);
            return i < 0 ? null : tubes[i];
        }

        /// <summary>Which part a point is in (the nearest, if it's in none).</summary>
        public GutPart PartAt(Vector3 position)
        {
            var best = GutPart.Duodenum;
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

        private const float Ahead = 14f;

        /// <summary>
        /// Where to head to reach <paramref name="goal"/>, on or back. Off the way (the crypt, the appendix, a pocket),
        /// back to the chamber it hangs off first.
        /// </summary>
        public Vector3 Toward(GutPart goal, Vector3 at)
        {
            GutPart part = PartAt(at);
            JunctionChamber room = Chamber(part);
            if (room != null && Vector3.Distance(at, room.transform.position) > room.Radius + 2f) return room.transform.position;
            if (part == goal) return room != null ? room.transform.position : Tube(part).Path.Evaluate(Tube(part).Path.Length * 0.5f).Position;
            if (part < goal) return part == GutPart.Sigmoid ? WayOut : NextFrom(at);
            ProceduralTube here = Tube(part);
            if (here != null)
            {
                float d = here.Path.Nearest(at).Distance - Ahead;
                return d > 0f ? here.Path.Evaluate(d).Position : Chamber(part - 1).transform.position;
            }
            ProceduralTube back = Tube(part - 1);
            return back != null ? back.Path.Evaluate(back.Path.Length - Ahead).Position : Chamber(part - 1).transform.position;
        }

        /// <summary>Where to head from a point: always the way the food goes, a little ahead in the long stretches.</summary>
        public Vector3 NextFrom(Vector3 at)
        {
            GutPart part = PartAt(at);
            if (part == GutPart.Sigmoid) return WayOut;
            ProceduralTube here = Tube(part);
            if (here != null)
            {
                float d = here.Path.Nearest(at).Distance + Ahead;
                return d < here.Path.Length ? here.Path.Evaluate(d).Position : Chamber(part + 1).transform.position;
            }
            ProceduralTube next = Tube(part + 1);
            return next != null ? next.Path.Evaluate(Ahead).Position : Chamber(part + 1).transform.position;
        }
    }
}
