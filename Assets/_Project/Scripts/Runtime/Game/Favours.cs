using System;
using System.Collections.Generic;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>A favour you've said yes to, as it's saved.</summary>
    [Serializable]
    public sealed class FavourRecord
    {
        public string id;
        /// <summary>The step you're on. Past the last one, they're waiting to thank you.</summary>
        public int step;
        /// <summary>How far along it is.</summary>
        public int count;
        /// <summary>The places you've found something in, this step.</summary>
        public List<string> found = new();
        public bool done;

        public FavourRecord Clone() => new() { id = id, step = step, count = count, done = done, found = new List<string>(found ?? new List<string>()) };
    }

    /// <summary>
    /// The favours you're doing (Phase 39.1): how far along each is and which one the goal line follows. Only the rules;
    /// <see cref="FavourRunner"/> puts the things and the immune cells in the organ and says what happened.
    /// </summary>
    public static class Favours
    {
        public enum Stage
        {
            /// <summary>Nobody has asked you yet, or you said not now.</summary>
            Unasked,
            Doing,
            /// <summary>All three steps done: go back to them.</summary>
            Ready,
            Done,
        }

        private static readonly List<FavourRecord> records = new();

        /// <summary>The favour the goal line shows while you're in its organ, or null for the main goal.</summary>
        public static string Followed { get; private set; }

        /// <summary>Anything changed: begun, got further, followed, loaded.</summary>
        public static event Action Changed;
        /// <summary>Something worth saving at once: everything but a better run of hits in the middle of a fight.</summary>
        public static event Action Kept;
        /// <summary>A step is done: the favour, and the step (0 to 2).</summary>
        public static event Action<Favour, int> Stepped;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            records.Clear();
            Followed = null;
            Changed = null;
            Kept = null;
            Stepped = null;
        }

        private static FavourRecord Record(string id)
        {
            foreach (FavourRecord r in records) if (r.id == id) return r;
            return null;
        }

        public static Stage StageOf(Favour f)
        {
            FavourRecord r = f != null ? Record(f.Id) : null;
            return r == null ? Stage.Unasked : r.done ? Stage.Done : r.step >= f.Steps.Length ? Stage.Ready : Stage.Doing;
        }

        /// <summary>The step you're on, or null if you're not doing it (or only have to go back).</summary>
        public static FavourStep StepOf(Favour f) => StageOf(f) == Stage.Doing ? f.Steps[Record(f.Id).step] : null;
        /// <summary>How many steps are behind you, 0 to 3.</summary>
        public static int StepsDone(Favour f)
        {
            FavourRecord r = f != null ? Record(f.Id) : null;
            return r == null ? 0 : r.done ? f.Steps.Length : Mathf.Min(r.step, f.Steps.Length);
        }

        public static int CountOf(Favour f) => f != null && Record(f.Id) is { } r ? r.count : 0;
        public static bool HasFound(Favour f, string place) => f != null && Record(f.Id) is { } r && r.found.Contains(place);

        public static int Finished
        {
            get
            {
                int n = 0;
                foreach (FavourRecord r in records) if (r.done) n++;
                return n;
            }
        }

        /// <summary>Say yes. The goal line follows it from now on.</summary>
        public static bool Begin(Favour f)
        {
            if (f == null || StageOf(f) != Stage.Unasked) return false;
            records.Add(new FavourRecord { id = f.Id });
            Followed = f.Id;
            Changed?.Invoke();
            Kept?.Invoke();
            return true;
        }

        /// <summary>Have the goal line follow <paramref name="f"/>, or null for the main goal. Only one you're doing.</summary>
        public static void Follow(Favour f)
        {
            string id = f != null && StageOf(f) is Stage.Doing or Stage.Ready ? f.Id : null;
            if (id == Followed) return;
            Followed = id;
            Changed?.Invoke();
            Kept?.Invoke();
        }

        /// <summary>
        /// The step you're on got <paramref name="by"/> further. <paramref name="place"/> is where, if it was something
        /// found: each place counts once. True if that finished the step.
        /// </summary>
        public static bool Advance(Favour f, int by = 1, string place = null)
        {
            FavourStep s = StepOf(f);
            if (s == null || by <= 0) return false;
            return Reach(f, Record(f.Id).count + by, place);
        }

        /// <summary>The same, as a best so far (hits in a row): it never goes back down.</summary>
        public static bool Reach(Favour f, int count, string place = null)
        {
            FavourStep s = StepOf(f);
            if (s == null) return false;
            FavourRecord r = Record(f.Id);
            if (place != null)
            {
                if (r.found.Contains(place)) return false;
                r.found.Add(place);
            }
            if (count <= r.count) return false;
            r.count = Mathf.Min(count, s.Count);
            bool finished = r.count >= s.Count;
            int step = r.step;
            if (finished)
            {
                r.step++;
                r.count = 0;
                r.found.Clear();
            }
            Changed?.Invoke();
            if (finished) Stepped?.Invoke(f, step);
            if (finished || s.Task != FavourTask.Combo) Kept?.Invoke();
            return finished;
        }

        /// <summary>Back with them: they thank you and pay, once. The gift is yours; wearing it is up to you.</summary>
        public static bool Finish(Favour f)
        {
            if (StageOf(f) != Stage.Ready) return false;
            Record(f.Id).done = true;
            if (Followed == f.Id) Followed = null;
            Wallet.Earn(f.Coins, "favour");
            Experience.Gain(f.Exp, "favour");
            Wardrobe.Give(f.Gift);
            Changed?.Invoke();
            Kept?.Invoke();
            return true;
        }

        /// <summary>The goal line's words for it: "Puff: Find Puff's bubbles (1 of 3)".</summary>
        public static string GoalText(Favour f)
        {
            FavourStep s = StepOf(f);
            if (s == null) return StageOf(f) == Stage.Ready ? $"Go back to {f.Name}." : null;
            if (s.Count <= 1) return s.Goal + ".";
            int n = CountOf(f);
            // Hits in a row start over each time, so it's the best so far that shows, once there is one.
            if (s.Task == FavourTask.Combo) return n > 0 ? $"{s.Goal} (best {n})." : s.Goal + ".";
            return $"{s.Goal} ({n} of {s.Count}).";
        }

        // ---- Saving ----

        public static List<FavourRecord> Save()
        {
            var list = new List<FavourRecord>();
            foreach (FavourRecord r in records) list.Add(r.Clone());
            return list;
        }

        /// <summary>Load a save (or a new game: none). Anything this version doesn't know is dropped.</summary>
        public static void Restore(IEnumerable<FavourRecord> saved, string followed)
        {
            records.Clear();
            if (saved != null)
                foreach (FavourRecord r in saved)
                {
                    Favour f = r != null ? FavourBook.Find(r.id) : null;
                    if (f == null || Record(r.id) != null) continue;
                    FavourRecord mine = r.Clone();
                    mine.step = Mathf.Clamp(mine.step, 0, f.Steps.Length);
                    mine.count = mine.step < f.Steps.Length ? Mathf.Clamp(mine.count, 0, f.Steps[mine.step].Count - 1) : 0;
                    records.Add(mine);
                }
            Favour want = FavourBook.Find(followed);
            Followed = want != null && StageOf(want) is Stage.Doing or Stage.Ready ? followed : null;
            Changed?.Invoke();
        }
    }
}
