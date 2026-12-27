using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.World
{
    /// <summary>
    /// The way through a zone (Phase 22.4): its tubes and chambers as a graph, so a goal can be pointed at along the
    /// airways rather than straight through the tissue. Every zone is built from open tubes whose ends sit in the
    /// mouths of round chambers (side pockets and gate stubs too), so that's all it needs to know.
    /// </summary>
    public sealed class RouteMap
    {
        private sealed class Tube
        {
            public TubePath Path;
            public int Start = -1, End = -1;
        }

        private struct Node
        {
            public Vector3 Centre;
            public float Radius;
            public bool Room;
        }

        /// <summary>Where a point is: in a chamber, or along a tube.</summary>
        private struct Place
        {
            public int Node;
            public int Tube;
            public float Along;
            public bool Valid => Node >= 0 || Tube >= 0;
        }

        private readonly List<Node> nodes = new();
        private readonly List<Tube> tubes = new();
        private bool linked;

        public int RoomCount { get; private set; }
        public int TubeCount => tubes.Count;

        public void AddRoom(Vector3 centre, float radius)
        {
            nodes.Add(new Node { Centre = centre, Radius = radius, Room = true });
            RoomCount++;
            linked = false;
        }

        public void AddTube(TubePath path)
        {
            if (path == null || path.Closed || path.Samples.Count < 2) return;
            tubes.Add(new Tube { Path = path });
            linked = false;
        }

        /// <summary>Every open tube and chamber in a scene.</summary>
        public static RouteMap FromScene(Scene scene)
        {
            var map = new RouteMap();
            if (!scene.IsValid() || !scene.isLoaded) return map;
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                foreach (JunctionChamber j in root.GetComponentsInChildren<JunctionChamber>()) map.AddRoom(j.transform.position, j.Radius);
                foreach (ProceduralTube t in root.GetComponentsInChildren<ProceduralTube>()) map.AddTube(t.Path);
            }
            return map;
        }

        // ---- Linking ----

        private void Link()
        {
            if (linked) return;
            linked = true;
            // Ends that open into no chamber (a gate stub's capped end, two tubes meeting) get nodes of their own.
            nodes.RemoveAll(n => !n.Room);
            foreach (Tube t in tubes)
            {
                IReadOnlyList<TubePath.Sample> s = t.Path.Samples;
                t.Start = NodeAt(s[0]);
                t.End = NodeAt(s[s.Count - 1]);
            }
        }

        private int NodeAt(TubePath.Sample end)
        {
            int best = -1;
            float bestGap = float.MaxValue;
            for (int i = 0; i < nodes.Count; i++)
            {
                Node n = nodes[i];
                // A tube's mouth sits on the chamber's wall: its end is about one chamber radius from the centre.
                float gap = Vector3.Distance(end.Position, n.Centre) - n.Radius;
                float allowed = n.Room ? end.Radius + 1.5f : 1.5f;
                if (gap < allowed && gap < bestGap) { bestGap = gap; best = i; }
            }
            if (best >= 0) return best;
            nodes.Add(new Node { Centre = end.Position, Radius = 0f, Room = false });
            return nodes.Count - 1;
        }

        private Place Locate(Vector3 p)
        {
            var place = new Place { Node = -1, Tube = -1 };
            // Inside a chamber: the smallest one that holds it (a pocket's room before the chamber it's off).
            float smallest = float.MaxValue;
            for (int i = 0; i < nodes.Count; i++)
            {
                Node n = nodes[i];
                if (!n.Room || n.Radius >= smallest) continue;
                if ((p - n.Centre).sqrMagnitude < n.Radius * n.Radius) { smallest = n.Radius; place.Node = i; }
            }
            if (place.Node >= 0) return place;

            // Otherwise the tube whose wall it's nearest inside of, or failing that the nearest tube or chamber.
            float best = float.MaxValue;
            for (int i = 0; i < tubes.Count; i++)
            {
                TubePath.Sample s = tubes[i].Path.Nearest(p);
                float outside = Vector3.Distance(p, s.Position) - s.Radius + tubes[i].Path.BeyondEnds(p, s);
                if (outside < best) { best = outside; place.Tube = i; place.Along = s.Distance; }
            }
            for (int i = 0; i < nodes.Count; i++)
            {
                if (!nodes[i].Room) continue;
                float outside = Vector3.Distance(p, nodes[i].Centre) - nodes[i].Radius;
                if (outside < best) { best = outside; place.Node = i; place.Tube = -1; }
            }
            return place;
        }

        // ---- Routes ----

        /// <summary>
        /// The way from <paramref name="from"/> to <paramref name="to"/> as points along the tubes' centre lines and
        /// through the middles of the chambers in between, starting at <paramref name="from"/> and ending at <paramref name="to"/>.
        /// Empty if the two aren't connected.
        /// </summary>
        public List<Vector3> Route(Vector3 from, Vector3 to)
        {
            var points = new List<Vector3>();
            Link();
            Place a = Locate(from), b = Locate(to);
            if (!a.Valid || !b.Valid) return points;
            points.Add(from);

            // The same tube, or the same chamber: straight along it.
            if (a.Tube >= 0 && a.Tube == b.Tube)
            {
                AlongTube(points, tubes[a.Tube].Path, a.Along, b.Along);
                points.Add(to);
                return points;
            }
            if (a.Tube < 0 && a.Node == b.Node && b.Tube < 0)
            {
                points.Add(to);
                return points;
            }

            // Dijkstra over the nodes, from the start's node (or both ends of its tube) to the end's.
            int count = nodes.Count;
            var dist = new float[count];
            var prevNode = new int[count];
            var prevTube = new int[count];
            var done = new bool[count];
            for (int i = 0; i < count; i++) { dist[i] = float.MaxValue; prevNode[i] = -1; prevTube[i] = -1; }
            if (a.Tube >= 0)
            {
                Tube t = tubes[a.Tube];
                Relax(t.Start, a.Along, -1, a.Tube);
                Relax(t.End, t.Path.Length - a.Along, -1, a.Tube);
            }
            else dist[a.Node] = 0f;

            void Relax(int node, float d, int from_, int via)
            {
                if (node < 0 || d >= dist[node]) return;
                dist[node] = d;
                prevNode[node] = from_;
                prevTube[node] = via;
            }

            while (true)
            {
                int u = -1;
                for (int i = 0; i < count; i++)
                    if (!done[i] && dist[i] < float.MaxValue && (u < 0 || dist[i] < dist[u])) u = i;
                if (u < 0) break;
                done[u] = true;
                for (int ti = 0; ti < tubes.Count; ti++)
                {
                    Tube t = tubes[ti];
                    float through = nodes[u].Radius; // crossing a chamber costs about its radius
                    if (t.Start == u) Relax(t.End, dist[u] + through + t.Path.Length, u, ti);
                    if (t.End == u) Relax(t.Start, dist[u] + through + t.Path.Length, u, ti);
                }
            }

            // Which node to finish from: the end's chamber, or whichever end of its tube is nearer by the route.
            int last;
            if (b.Tube >= 0)
            {
                Tube t = tubes[b.Tube];
                float viaStart = t.Start >= 0 && dist[t.Start] < float.MaxValue ? dist[t.Start] + b.Along : float.MaxValue;
                float viaEnd = t.End >= 0 && dist[t.End] < float.MaxValue ? dist[t.End] + t.Path.Length - b.Along : float.MaxValue;
                last = viaStart <= viaEnd ? t.Start : t.End;
                if (Mathf.Min(viaStart, viaEnd) == float.MaxValue) return new List<Vector3>();
            }
            else
            {
                last = b.Node;
                if (dist[last] == float.MaxValue) return new List<Vector3>();
            }

            // Walk back to the start, then lay the points down in order.
            var chain = new List<int>();
            for (int n = last; n >= 0; n = prevNode[n]) chain.Add(n);
            chain.Reverse();

            int first = chain[0];
            if (a.Tube >= 0)
            {
                Tube t = tubes[a.Tube];
                AlongTube(points, t.Path, a.Along, first == t.Start ? 0f : t.Path.Length);
            }
            for (int i = 0; i < chain.Count; i++)
            {
                int n = chain[i];
                // Not the room you're in or the one you're going to: those are open, so it's straight across. By way of the
                // middle, someone already past it would be sent back to it, and never get out of a big room.
                bool yours = (i == 0 && a.Tube < 0) || (i == chain.Count - 1 && b.Tube < 0);
                if (nodes[n].Room && !yours) points.Add(nodes[n].Centre);
                if (i + 1 < chain.Count)
                {
                    int next = chain[i + 1];
                    Tube t = tubes[prevTube[next]];
                    bool forwards = t.Start == n;
                    AlongTube(points, t.Path, forwards ? 0f : t.Path.Length, forwards ? t.Path.Length : 0f);
                }
            }
            if (b.Tube >= 0)
            {
                Tube t = tubes[b.Tube];
                AlongTube(points, t.Path, last == t.Start ? 0f : t.Path.Length, b.Along);
            }
            points.Add(to);
            return points;
        }

        /// <summary>Points along a tube's centre line between two distances, in either direction.</summary>
        private static void AlongTube(List<Vector3> into, TubePath path, float from, float to)
        {
            into.Add(path.Evaluate(from).Position);
            IReadOnlyList<TubePath.Sample> s = path.Samples;
            if (to >= from)
            {
                for (int i = 0; i < s.Count; i++)
                    if (s[i].Distance > from && s[i].Distance < to) into.Add(s[i].Position);
            }
            else
            {
                for (int i = s.Count - 1; i >= 0; i--)
                    if (s[i].Distance < from && s[i].Distance > to) into.Add(s[i].Position);
            }
            into.Add(path.Evaluate(to).Position);
        }

        /// <summary>How long a route is, in metres.</summary>
        public static float Length(List<Vector3> route)
        {
            float d = 0f;
            for (int i = 1; i < route.Count; i++) d += Vector3.Distance(route[i - 1], route[i]);
            return d;
        }

        /// <summary>The point <paramref name="ahead"/> metres along a route (its end, if it's shorter).</summary>
        public static Vector3 PointAlong(List<Vector3> route, float ahead)
        {
            if (route == null || route.Count == 0) return Vector3.zero;
            for (int i = 1; i < route.Count; i++)
            {
                float step = Vector3.Distance(route[i - 1], route[i]);
                if (step >= ahead) return Vector3.Lerp(route[i - 1], route[i], step > 1e-5f ? ahead / step : 1f);
                ahead -= step;
            }
            return route[route.Count - 1];
        }
    }
}
