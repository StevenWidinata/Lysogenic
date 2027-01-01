using System.Collections.Generic;
using Lysogenic.Species;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Somebody who lives in an organ and talks to you (Phases 36 and 39): a trader or a neighbour with a favour to ask. They
    /// float near a statue, turn to look at you as you come, and immune cells leave them alone. Dock beside one to talk;
    /// <see cref="TalkScreen"/> does the rest. Made when a zone loads, so old saves have them too.
    /// </summary>
    public abstract class Talker : MonoBehaviour
    {
        /// <summary>How near you have to be to talk, m.</summary>
        public const float Reach = 4.5f;
        /// <summary>Room round it that mucus never creeps into, m: enough for you to float beside it.</summary>
        private const float ElbowRoom = 2.5f;

        private static readonly List<Talker> talkers = new();

        /// <summary>Everybody here.</summary>
        public static IReadOnlyList<Talker> Everyone => talkers;

        private Vector3 home;
        protected float Phase { get; private set; }

        public string Name { get; private set; }
        public string Zone { get; private set; }
        /// <summary>Where a picture of it is taken from, and what it looks at.</summary>
        public virtual Vector3 Head => transform.position + Vector3.up * 0.15f;
        public virtual Vector3 Facing => transform.forward;
        /// <summary>The colour of its name.</summary>
        public abstract Color Colour { get; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => talkers.Clear();

        protected virtual void OnEnable() => talkers.Add(this);
        protected virtual void OnDisable() => talkers.Remove(this);

        /// <summary>Whoever is within reach of <paramref name="at"/> and nearest, or null.</summary>
        public static Talker Nearest(Vector3 at, out float distance)
        {
            Talker best = null;
            distance = Reach;
            foreach (Talker t in talkers)
            {
                float d = Vector3.Distance(t.transform.position, at);
                if (d > distance) continue;
                distance = d;
                best = t;
            }
            return best;
        }

        protected void Settle(string name, string zone)
        {
            Name = name;
            Zone = zone;
            home = transform.position;
            Phase = SugarHunt.Seed(name) % 100;
        }

        // ---- What it says ----

        /// <summary>The first line of a talk.</summary>
        public abstract string Greet();
        /// <summary>What you can say back, with a picture for each.</summary>
        public abstract IReadOnlyList<(string Say, string Icon)> Options { get; }
        /// <summary>You said option <paramref name="i"/>.</summary>
        public abstract void Answer(int i, TalkScreen screen);

        // ---- Where it is ----

        /// <summary>A free spot a few metres from the door, or right in front of it if there's none.</summary>
        protected static Vector3 Spot(RestingCell by) => FindSpot(by, out Vector3 at) ? at : by.ExitPoint + by.Door.forward * 3f;

        /// <summary>
        /// A spot a few metres from the door and in sight of it, clear of the statue and of anybody else, with no mucus there
        /// now or creeping by later. False if there isn't one.
        /// </summary>
        protected static bool FindSpot(RestingCell by, out Vector3 at)
        {
            Transform door = by.Door;
            Vector3 from = by.ExitPoint + door.forward * 0.5f;
            Statue statue = by.GetComponentInChildren<Statue>();
            foreach (float far in new[] { 4.6f, 5.6f, 3.8f })
                foreach (float lift in new[] { 1.4f, 2.4f, 0.4f })
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 side = Quaternion.AngleAxis(i * 45f, door.forward) * door.right;
                        at = from + side * far + door.forward * lift;
                        if (Physics.CheckSphere(at, 1.2f, ~0, QueryTriggerInteraction.Ignore) || Physics.Linecast(from, at, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (Lysogenic.Infection.Zone.At(at) == null || !MucusPatch.ClearAt(at, 1.5f)) continue;
                        if (statue != null && (statue.transform.position - at).sqrMagnitude < 9f) continue;
                        if (Crowded(at) || MucusPatch.CreepsBy(at, ElbowRoom)) continue;
                        return true;
                    }
            at = default;
            return false;
        }

        private static bool Crowded(Vector3 at)
        {
            foreach (Talker t in talkers) if ((t.transform.position - at).sqrMagnitude < 36f) return true;
            return false;
        }

        protected static Vector3 Flat(Vector3 v, Vector3 otherwise)
        {
            v.y = 0f;
            if (v.sqrMagnitude > 0.01f) return v.normalized;
            otherwise.y = 0f;
            return otherwise.sqrMagnitude > 0.01f ? otherwise.normalized : Vector3.forward;
        }

        protected virtual void Update()
        {
            transform.position = home + Vector3.up * (0.12f * Mathf.Sin((Time.time + Phase) * 1.3f));
            // It turns to look at you as you come near.
            Immune.ImmuneTarget you = Immune.ImmuneTarget.Current;
            if (you == null) return;
            float near = (you.transform.position - home).sqrMagnitude;
            // You came to talk: mucus doesn't grab you here.
            if (near < (Reach + 1f) * (Reach + 1f)) MucusPatch.LetBe(0.3f);
            if (near < 14f * 14f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Flat(you.transform.position - transform.position, transform.forward)), 1f - Mathf.Exp(-4f * Time.deltaTime));
        }
    }
}
