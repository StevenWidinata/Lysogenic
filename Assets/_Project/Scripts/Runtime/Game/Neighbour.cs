using System.Collections.Generic;
using System.Linq;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Somebody in an organ with a favour to ask (Phase 39.1). A yellow mark floats over them until you've said yes, and
    /// again when all three steps are done and they have something for you.
    /// </summary>
    public sealed class Neighbour : Talker
    {
        private const float Size = 1.35f;

        /// <summary>The statue where a new game starts. Nobody waits there: you're still learning to swim and dock.</summary>
        private const string FirstStatue = ": Opening Airway";

        private enum Reply { Help, Who, Later, Going, Follow, PutOn, Bye }

        private static readonly List<Neighbour> all = new();
        public static IReadOnlyList<Neighbour> All => all;

        private readonly List<(string, string)> options = new();
        private readonly List<Reply> replies = new();
        private Transform body, mark;

        public Favour Favour { get; private set; }
        /// <summary>The mark over their head is up: they want a word.</summary>
        public bool WantsYou => Favours.StageOf(Favour) is Favours.Stage.Unasked or Favours.Stage.Ready;
        public override Color Colour => Section.Quests.Main;
        public override IReadOnlyList<(string Say, string Icon)> Options => options;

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

        /// <summary>The one who lives in <paramref name="zone"/>, near a statue that isn't the trader's. Null if nobody does.</summary>
        public static Neighbour Create(string zone)
        {
            Favour f = FavourBook.In(zone);
            RestingCell by = f != null ? Beside(zone) : null;
            if (by == null) return null;
            var go = new GameObject("Neighbour");
            go.transform.SetParent(by.transform, true);
            go.transform.position = Spot(by);
            go.transform.rotation = Quaternion.LookRotation(Flat(by.ExitPoint - go.transform.position, by.Door.forward));
            var n = go.AddComponent<Neighbour>();
            n.Favour = f;
            n.Settle(f.Name, zone);
            n.body = NeighbourShapes.Body(f.Id, go.transform);
            n.body.localScale = Vector3.one * Size;
            n.mark = NeighbourShapes.Mark(go.transform);
            n.mark.localPosition = Vector3.up * 1.55f;
            return n;
        }

        /// <summary>
        /// The statue nearest the trader's that has a good spot beside it, so you pass it early on. If only the trader's has
        /// one, they share it.
        /// </summary>
        private static RestingCell Beside(string zone)
        {
            RestingCell traders = Trader.Beside(zone);
            if (traders == null) return null;
            var near = RestingCell.All.Where(r => r.gameObject.scene.name == zone && r.Door != null && !r.name.EndsWith(FirstStatue, System.StringComparison.Ordinal))
                .OrderBy(r => r == traders ? float.MaxValue : (r.ExitPoint - traders.ExitPoint).sqrMagnitude).ToList();
            return near.FirstOrDefault(r => FindSpot(r, out _)) ?? near.FirstOrDefault();
        }

        protected override void Update()
        {
            base.Update();
            float t = Time.time + Phase;
            // It breathes: a little taller, a little thinner.
            float s = 0.02f * Mathf.Sin(t * 2.1f);
            body.localScale = new Vector3(1f - s * 0.5f, 1f + s, 1f - s * 0.5f) * Size;
            if (mark.gameObject.activeSelf != WantsYou) mark.gameObject.SetActive(WantsYou);
            mark.localPosition = Vector3.up * (1.55f + 0.08f * Mathf.Sin(t * 2.6f));
            mark.rotation = Quaternion.Euler(0f, t * 60f, 0f);
        }

        // ---- What they say ----

        public override string Greet()
        {
            string line;
            switch (Favours.StageOf(Favour))
            {
                case Favours.Stage.Unasked:
                    Offer((Reply.Help, "I'll help", "check"), (Reply.Who, "Who are you?", "howto"), (Reply.Later, "Not now", "quit"));
                    return Favour.Hello;
                case Favours.Stage.Doing:
                    line = Favours.StepOf(Favour).Says;
                    OfferDoing();
                    return line;
                case Favours.Stage.Ready:
                    Favours.Finish(Favour);
                    Offer((Reply.PutOn, "Put it on", "accessories"), (Reply.Bye, "Thank you", "quit"));
                    return $"{Favour.Thanks}\n\nYou got: {Wardrobe.Find(Favour.Gift).Name.ToLowerInvariant()}, {Favour.Coins} coins and {Favour.Exp} exp.";
                default:
                    Offer((Reply.Who, "Who are you?", "howto"), (Reply.Bye, "Goodbye", "quit"));
                    return Favour.After;
            }
        }

        private void OfferDoing()
        {
            if (Favours.Followed == Favour.Id) Offer((Reply.Going, "On my way", "goal"), (Reply.Who, "Who are you?", "howto"));
            else Offer((Reply.Follow, "I'll do that now", "goal"), (Reply.Who, "Who are you?", "howto"), (Reply.Later, "Later", "quit"));
        }

        public override void Answer(int i, TalkScreen screen)
        {
            switch (replies[i])
            {
                case Reply.Help:
                    Favours.Begin(Favour);
                    screen.Line = Favours.StepOf(Favour).Says;
                    OfferDoing();
                    break;
                case Reply.Who:
                    screen.Line = Favour.Who;
                    break;
                case Reply.Follow:
                    Favours.Follow(Favour);
                    screen.Close();
                    break;
                case Reply.PutOn:
                    Wardrobe.Wear(Favour.Gift);
                    screen.Close();
                    break;
                default:
                    screen.Close();
                    break;
            }
        }

        private void Offer(params (Reply Reply, string Say, string Icon)[] list)
        {
            options.Clear();
            replies.Clear();
            foreach ((Reply r, string say, string icon) in list)
            {
                replies.Add(r);
                options.Add((say, icon));
            }
        }
    }
}
