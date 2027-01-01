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
    /// immune cells leave it alone and it leaves your war alone.
    /// </summary>
    public sealed class Trader : Talker
    {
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

        public override Vector3 Facing => figure != null ? figure.forward : transform.forward;
        public override Color Colour => Section.Accessories.Main;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => all.Clear();

        protected override void OnEnable()
        {
            base.OnEnable();
            all.Add(this);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            all.Remove(this);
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
            t.Settle(name, zone);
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
        public static RestingCell Beside(string zone)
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

        protected override void Update()
        {
            base.Update();
            float t = Time.time + Phase;
            sign.localRotation = Quaternion.Euler(0f, t * 80f, 0f) * Quaternion.Euler(90f, 0f, 0f);
            for (int i = 0; i < tail.Count; i++)
                tail[i].localRotation = Quaternion.Euler(Mathf.Cos(t * 4f - i * 0.9f) * 14f, Mathf.Sin(t * 4f - i * 0.9f) * 14f, 0f);
        }

        // ---- What it says ----

        private static readonly (string, string)[] options = { ("What do you sell?", "coin"), ("Who are you?", "howto"), ("What's hidden here?", "sugar"), ("Goodbye", "quit") };
        public override IReadOnlyList<(string Say, string Icon)> Options => options;

        public override string Greet()
        {
            GameSession s = GameSession.Current;
            string hello = Hello(s != null && s.HasMet(Zone));
            if (s != null) s.Meet(Zone);
            return hello;
        }

        public override void Answer(int i, TalkScreen screen)
        {
            switch (i)
            {
                case 0: screen.OpenShop(); break;
                case 1: screen.Line = WhoLine; break;
                case 2: screen.Line = LookLine(SugarCrystal.All.Count, BodyAtlas.ForZone(Zone)?.Name); break;
                default: screen.Close(); break;
            }
        }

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
