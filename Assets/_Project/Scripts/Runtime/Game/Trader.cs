using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// A Squatter who trades (Phase 36): a harmless bacterium floating near a statue in every organ. Nobody's enemy, so
    /// immune cells leave it alone and it leaves your war alone. Dock beside it to talk; <see cref="TalkScreen"/> does the rest.
    /// Made when a zone loads, like the statues.
    /// </summary>
    public sealed class Trader : MonoBehaviour
    {
        /// <summary>How near you have to be to talk, m.</summary>
        public const float Reach = 4.5f;
        private const float Size = 1.25f;

        private static readonly List<Trader> all = new();
        private static readonly Dictionary<string, (string Name, string Hat)> who = new()
        {
            [GoalLine.LungsZone] = ("Pip", Wardrobe.Flower),
            [GoalLine.BloodstreamZone] = ("Rue", Wardrobe.TopHat),
            [GoalLine.HeartZone] = ("Bo", Wardrobe.BowTie),
            [GoalLine.StomachZone] = ("Gus", Wardrobe.ChefHat),
            [GoalLine.IntestinesZone] = ("Mo", Wardrobe.PartyHat),
            [GoalLine.LiverZone] = ("Vee", Wardrobe.TopHat),
            [GoalLine.KidneysZone] = ("Kit", Wardrobe.SantaHat),
            [GoalLine.BrainZone] = ("Nell", Wardrobe.Flower),
        };

        public static IReadOnlyList<Trader> All => all;

        private Transform figure, sign;
        private readonly List<Transform> tail = new();
        private Vector3 home;
        private float phase;

        public string Name { get; private set; }
        public string Zone { get; private set; }
        /// <summary>Where a picture of it is taken from, and what it looks at.</summary>
        public Vector3 Head => transform.position + Vector3.up * 0.15f;
        public Vector3 Facing => figure != null ? figure.forward : transform.forward;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        private void OnEnable() => all.Add(this);
        private void OnDisable() => all.Remove(this);

        /// <summary>The trader within reach of <paramref name="at"/>, or null.</summary>
        public static Trader Nearest(Vector3 at, out float distance)
        {
            Trader best = null;
            distance = Reach;
            foreach (Trader t in all)
            {
                float d = Vector3.Distance(t.transform.position, at);
                if (d > distance) continue;
                distance = d;
                best = t;
            }
            return best;
        }

        /// <summary>One for <paramref name="zone"/>, near one of its statues. Null if there's nowhere to put it.</summary>
        public static Trader Create(string zone, SpeciesLook model)
        {
            RestingCell by = Beside(zone);
            if (by == null || model == null) return null;
            var go = new GameObject("Trader");
            // Asleep until it's dressed, so none of your own scripts starts on it.
            go.SetActive(false);
            go.transform.SetParent(by.transform, true);
            go.transform.position = Spot(by);
            go.transform.rotation = Quaternion.LookRotation(Flat(by.ExitPoint - go.transform.position, by.Door.forward));
            var t = go.AddComponent<Trader>();
            (string name, string hat) = who.TryGetValue(zone, out var known) ? known : ("Pip", Wardrobe.Flower);
            t.Name = name;
            t.Zone = zone;
            t.home = go.transform.position;
            t.phase = SugarHunt.Seed(name) % 100;
            t.figure = SpeciesLook.Figure(model, SpeciesCatalog.Bacterium, go.transform, new Color(0.93f, 0.72f, 0.3f));
            t.figure.localScale = Vector3.one * Size;
            AccessoryLook.Dress(t.figure, hat, SpeciesCatalog.Bacterium);
            foreach (Transform j in t.figure.GetComponentsInChildren<Transform>(true)) if (j.name.StartsWith("Joint ")) t.tail.Add(j);
            // A coin turning over its head: that's what you can see from across the room.
            t.sign = new GameObject("Sign").transform;
            t.sign.SetParent(go.transform, false);
            t.sign.localPosition = Vector3.up * 1.5f;
            t.sign.localScale = Vector3.one * 2f;
            t.sign.gameObject.AddComponent<MeshFilter>().sharedMesh = AccessoryShapes.Coin;
            var coin = t.sign.gameObject.AddComponent<MeshRenderer>();
            coin.sharedMaterial = AccessoryShapes.CoinPaint;
            coin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            go.SetActive(true);
            foreach (Renderer r in t.figure.GetComponentsInChildren<Renderer>()) r.enabled = true;
            if (t.figure.TryGetComponent(out FaceLook face)) face.Hold(Mood.Grin);
            return t;
        }

        /// <summary>The bronchi in the lungs, where everybody passes; elsewhere the first statue by name.</summary>
        private static RestingCell Beside(string zone)
        {
            RestingCell best = null;
            foreach (RestingCell r in RestingCell.All)
            {
                if (r.gameObject.scene.name != zone || r.Door == null) continue;
                if (r.name.EndsWith(": Bronchi")) return r;
                if (best == null || string.CompareOrdinal(r.name, best.name) < 0) best = r;
            }
            return best;
        }

        /// <summary>A free spot a few metres from the door, in sight of it, clear of the statue and of mucus.</summary>
        private static Vector3 Spot(RestingCell by)
        {
            Transform door = by.Door;
            Vector3 from = by.ExitPoint + door.forward * 0.5f;
            Statue statue = by.GetComponentInChildren<Statue>();
            foreach (float far in new[] { 4.6f, 5.6f, 3.8f })
                foreach (float lift in new[] { 1.4f, 2.4f, 0.4f })
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 side = Quaternion.AngleAxis(i * 45f, door.forward) * door.right;
                        Vector3 at = from + side * far + door.forward * lift;
                        if (Physics.CheckSphere(at, 1.2f, ~0, QueryTriggerInteraction.Ignore) || Physics.Linecast(from, at, ~0, QueryTriggerInteraction.Ignore)) continue;
                        if (Lysogenic.Infection.Zone.At(at) == null || !MucusPatch.ClearAt(at, 1.5f)) continue;
                        if (statue != null && (statue.transform.position - at).sqrMagnitude < 9f) continue;
                        return at;
                    }
            return from + door.forward * 2.5f;
        }

        private static Vector3 Flat(Vector3 v, Vector3 otherwise)
        {
            v.y = 0f;
            if (v.sqrMagnitude > 0.01f) return v.normalized;
            otherwise.y = 0f;
            return otherwise.sqrMagnitude > 0.01f ? otherwise.normalized : Vector3.forward;
        }

        private void Update()
        {
            float t = Time.time + phase;
            transform.position = home + Vector3.up * (0.12f * Mathf.Sin(t * 1.3f));
            // It turns to look at you as you come near.
            ImmuneTarget you = ImmuneTarget.Current;
            if (you != null && (you.transform.position - home).sqrMagnitude < 14f * 14f)
                transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(Flat(you.transform.position - transform.position, transform.forward)), 1f - Mathf.Exp(-4f * Time.deltaTime));
            sign.localRotation = Quaternion.Euler(0f, t * 80f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < tail.Count; i++)
                tail[i].localRotation = Quaternion.Euler(Mathf.Cos(t * 4f - i * 0.9f) * 14f, Mathf.Sin(t * 4f - i * 0.9f) * 14f, 0f);
        }

        // ---- What it says ----

        public string Hello(bool met) => met ? "You again! Good. What do you need?"
            : $"A new face! I'm {Name}. I only live here, I'm on nobody's side. Want to trade?";

        public static string WhoLine =>
            "A Squatter. A harmless bacterium. The body puts up with us, and we stay out of its wars.";

        /// <summary>About the sugar still hanging in this organ: the one thing worth looking for that the goal doesn't mention.</summary>
        public static string LookLine(int left, string organ)
        {
            string where = string.IsNullOrEmpty(organ) ? "here" : $"in the {organ.ToLowerInvariant()}";
            if (left <= 0) return $"You've found all the sugar {where}. Try the next organ.";
            return left == 1 ? $"Sugar. One crystal is still hiding {where}. The best things here only cost sugar."
                : $"Sugar. {left} crystals are hiding {where}, one to a room. The best things here only cost sugar.";
        }
    }
}
