using System.Collections.Generic;
using System.Linq;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Game
{
    /// <summary>
    /// Plays out the favour of the organ you're in (Phase 39.1): it puts the lost things in their corners, brings the immune
    /// cells a step asks for, counts your hits, moves and dodges, and passes on what the neighbour says when a step is done.
    /// The rules are <see cref="Favours"/>'s. Lives next to the session, which adds it.
    /// </summary>
    public sealed class FavourRunner : MonoBehaviour
    {
        /// <summary>Seconds from a step starting to its immune cells arriving: time to read what was said.</summary>
        public const float Warning = 5f;
        /// <summary>Nobody to fight this long, when the step needs somebody: two neutrophils come.</summary>
        public const float Lonely = 10f;
        private const float NearEnough = 45f;
        /// <summary>How far ahead on the way to you they're sent at a time, m: about as far as they get before the next look.</summary>
        private const float NextCorner = 9f;

        public static FavourRunner Current { get; private set; }

        private readonly List<ImmuneAgent> party = new();
        private GameSession session;
        private SpikeRam ram;
        private Dash dash;
        private string sayer, said;
        private float saidUntil = -1f, arriveAt = -1f, arrivedAt = -100f, nextCall, aloneSince;
        private bool stale = true, helped;
        private RouteMap map;
        private string mapOf;

        /// <summary>What a neighbour is calling out to you right now, and who, or null.</summary>
        public (string Name, string Line)? Saying => said != null && Time.time < saidUntil ? (sayer, said) : null;
        /// <summary>The favour of the organ you're in, if you're doing it or have to go back.</summary>
        public Favour Here => session != null && session.State == GameSession.Mode.Playing && FavourBook.In(session.ZoneName) is { } f
                              && Favours.StageOf(f) is Favours.Stage.Doing or Favours.Stage.Ready ? f : null;
        /// <summary>The immune cells that came for it and are still in the fight.</summary>
        public IEnumerable<ImmuneAgent> Party => party.Where(a => a != null && !a.IsPopped);
        /// <summary>Whether this cell came for a favour: once popped, no new one takes its place.</summary>
        public bool Brought(ImmuneAgent a) => party.Contains(a);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void OnEnable()
        {
            Current = this;
            session = GetComponent<GameSession>();
            if (session != null) session.ZoneLoaded += OnZoneLoaded;
            Favours.Changed += OnChanged;
            Favours.Stepped += OnStepped;
            LostThing.Taken += OnTaken;
            ImmuneAgent.AnyPopped += OnPopped;
        }

        private void OnDisable()
        {
            if (session != null) session.ZoneLoaded -= OnZoneLoaded;
            Favours.Changed -= OnChanged;
            Favours.Stepped -= OnStepped;
            LostThing.Taken -= OnTaken;
            ImmuneAgent.AnyPopped -= OnPopped;
            Listen(null);
            if (Current == this) Current = null;
        }

        private void OnChanged() => stale = true;

        private void OnZoneLoaded(string zone)
        {
            party.Clear();
            helped = false;
            map = null;
            said = null;
            arriveAt = -1f;
            aloneSince = Time.time;
            stale = true;
        }

        /// <summary>A step is done: they say what's next, or that they have something for you.</summary>
        private void OnStepped(Favour f, int step)
        {
            FavourStep next = Favours.StepOf(f);
            Say(f.Name, next != null ? next.Says : f.ComeBack);
            arriveAt = -1f;
            aloneSince = Time.time;
            Sound.Play(Sfx.Mutation, 0.5f);
        }

        private void Say(string name, string line)
        {
            sayer = name;
            said = line;
            // Long enough to read twice over in a fight.
            saidUntil = Time.time + 3f + line.Length * 0.065f;
        }

        // ---- Each frame ----

        private void Update()
        {
            Favour f = Here;
            if (f == null)
            {
                if (stale && session != null && session.State == GameSession.Mode.Playing) SetOut(null);
                return;
            }
            Listen(ImmuneTarget.Current);
            FavourStep s = Favours.StepOf(f);
            if (stale) SetOut(f);
            if (s == null) return;
            KeepComing();
            if (s.Task == FavourTask.Fetch) return;
            if (s.Task == FavourTask.Combo && ram != null && ram.Hits > 0) Favours.Reach(f, ram.Hits);
            if (s.Task == FavourTask.Beat) Bring(s.Count - Favours.CountOf(f), s);
            else if (Favours.StepOf(f) == s) Company();
        }

        /// <summary>The player's own attacks and dodges. They're a new object after some loads, so this looks each time.</summary>
        private void Listen(ImmuneTarget you)
        {
            SpikeRam r = you != null ? you.GetComponent<SpikeRam>() : null;
            Dash d = you != null ? you.GetComponent<Dash>() : null;
            if (r != ram)
            {
                if (ram != null) ram.Landed -= OnLanded;
                ram = r;
                if (ram != null) ram.Landed += OnLanded;
            }
            if (d == dash) return;
            if (dash != null) dash.PerfectDodged -= OnDodged;
            dash = d;
            if (dash != null) dash.PerfectDodged += OnDodged;
        }

        private void OnLanded(ImmuneAgent first, RamStats stats, int hits)
        {
            Favour f = Here;
            if (Favours.StepOf(f) is { Task: FavourTask.Move } s && ram.Move == s.Move) Count(f);
        }

        private void OnDodged(ImmuneAgent from)
        {
            Favour f = Here;
            if (Favours.StepOf(f) is { Task: FavourTask.Dodge }) Count(f);
        }

        private static void Count(Favour f)
        {
            if (!Favours.Advance(f)) Sound.Play(Sfx.Fit, 0.6f);
        }

        // ---- Things to find ----

        /// <summary>Put out what the step still needs, in the places nearest the neighbour you haven't looked in. Clears what it doesn't.</summary>
        private void SetOut(Favour f)
        {
            stale = false;
            FavourStep s = Favours.StepOf(f);
            int want = s is { Task: FavourTask.Fetch } ? s.Count - Favours.CountOf(f) : 0;
            string name = "Lost " + s?.Thing;
            foreach (LostThing t in LostThing.All.ToArray())
            {
                if (want > 0 && t.name == name) { want--; continue; }
                t.gameObject.SetActive(false);
                Destroy(t.gameObject);
            }
            if (want <= 0) return;
            Neighbour who = Neighbour.All.FirstOrDefault();
            Vector3 from = who != null ? who.transform.parent.position : ImmuneTarget.Current != null ? ImmuneTarget.Current.transform.position : Vector3.zero;
            var busy = new HashSet<string>(LostThing.All.Select(t => t.Place));
            foreach ((Transform place, Vector3 at) in SugarHunt.Spots(f.Zone, f.Id).OrderBy(p => (p.At - from).sqrMagnitude))
            {
                if (busy.Contains(place.name) || Favours.HasFound(f, place.name) || InArena(at)) continue;
                LostThing.Create(s.Thing, place, at);
                if (--want == 0) return;
            }
            // A small organ: the rest wait where something was found before.
            if (want > 0) Debug.LogWarning($"[Lysogenic] {f.Name}'s {s.Thing}: no room for {want} more.");
        }

        /// <summary>A boss's own room: nobody should have to go in there for an umbrella.</summary>
        private static bool InArena(Vector3 at) => FindObjectsByType<Boss>(FindObjectsInactive.Include, FindObjectsSortMode.None).Any(b => b.InArena(at));

        private void OnTaken(LostThing t)
        {
            Favour f = Here;
            if (Favours.StepOf(f) is not { Task: FavourTask.Fetch }) return;
            if (!Favours.Advance(f, 1, t.Place)) Sound.Play(Sfx.Fit, 0.7f);
        }

        // ---- Immune cells ----

        /// <summary>Have <paramref name="count"/> of them in the fight. They wait for a fair moment and swim in from out of view.</summary>
        private void Bring(int count, FavourStep s)
        {
            int missing = count - Party.Count();
            if (missing <= 0) { arriveAt = -1f; return; }
            if (arriveAt < 0f) { arriveAt = Time.time + Warning; return; }
            if (Time.time < arriveAt) return;
            if (!Ready() || !Arrive(missing, Party.Any() ? null : s)) arriveAt = Time.time + 1f;
            else arriveAt = -1f;
        }

        /// <summary>Somebody to practise on, if nobody has been near for a while.</summary>
        private void Company()
        {
            Vector3 you = ImmuneTarget.Current != null ? ImmuneTarget.Current.transform.position : Vector3.zero;
            bool company = ImmuneAgent.All.Any(a => a.CanBeHit && a is not Boss && (a.transform.position - you).sqrMagnitude < NearEnough * NearEnough);
            if (company) { aloneSince = Time.time; return; }
            if (Time.time - aloneSince < Lonely || !Ready()) return;
            aloneSince = Time.time;
            if (!Arrive(2, null)) return;
            // They keep coming for as long as you need them, so only the first two pay: nobody gets rich by not finishing.
            if (helped) foreach (ImmuneAgent a in Party) a.PaysNothing = true;
            helped = true;
        }

        private static bool Ready()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            if (you == null || you.IsHidden || you.IsSwallowed || GuidedStart.Active || Finale.Running || BossFight) return false;
            if (Ambushes.Current != null && (Ambushes.Current.IsComing || Ambushes.Current.Left > 0)) return false;
            return !ImmuneAgent.All.Any(a => a.CanBeHit && a.IsAfterYou);
        }

        /// <summary>You're in a boss's room and it isn't beaten.</summary>
        public static bool BossFight => ImmuneAgent.All.Any(a => a is Boss { IsBeaten: false } b && b.PlayerInArena);

        /// <summary><paramref name="count"/> of them swim in. The first is as big, strong or well dressed as <paramref name="first"/> says.</summary>
        private bool Arrive(int count, FavourStep first)
        {
            Neutrophil swimmer = Ambushes.Like<Neutrophil>();
            if (swimmer == null || !WayIn(out Vector3 at)) return false;
            party.RemoveAll(a => a == null);
            Vector3 you = ImmuneTarget.Current.transform.position;
            Vector3 side = Vector3.Cross(Vector3.up, you - at).normalized;
            for (int i = 0; i < count; i++)
            {
                bool leads = i == 0 && first != null;
                ImmuneAgent like = leads && first.Big && Ambushes.Like<Macrophage>() is { } big ? big : swimmer;
                float off = i == 0 ? 0f : (i + 1) / 2 * (i % 2 == 1 ? 2.6f : -2.6f);
                ImmuneAgent one = Arrivals.Copy(like, at, side * off, $"{like.GetType().Name} (favour)");
                if (leads && first.Elite) one.MakeElite(true);
                if (leads && first.Hat != null) PutOn(one, first.Hat);
                party.Add(one);
            }
            arrivedAt = Time.time;
            nextCall = 0f;
            Sound.Play(Sfx.Alarm, 0.5f);
            return true;
        }

        /// <summary>A stolen hat, on top of whoever stole it.</summary>
        private static void PutOn(ImmuneAgent thief, string hat)
        {
            var holder = new GameObject(AccessoryLook.PartName).transform;
            holder.SetParent(thief.transform, false);
            float scale = Mathf.Max(0.01f, thief.transform.lossyScale.x);
            holder.localPosition = Vector3.up * (thief.BodyRadius * 0.92f / scale);
            holder.localScale = Vector3.one * (thief.BodyRadius * 2.1f / scale);
            AccessoryShapes.Build(hat, holder);
        }

        /// <summary>For a while they're told where you are, unless you're hidden. After that the goal's arrow finds them for you.</summary>
        private void KeepComing()
        {
            if (Time.time - arrivedAt > AmbushMath.HuntSeconds || Time.time < nextCall) return;
            nextCall = Time.time + 1.5f;
            ImmuneTarget you = ImmuneTarget.Current;
            if (you == null || you.Visibility <= 0f) return;
            foreach (ImmuneAgent a in Party) a.SendAfter(Towards(a.transform.position, you.transform.position));
        }

        /// <summary>Where one at <paramref name="from"/> should head for: you, or the next corner on the way to you.</summary>
        private Vector3 Towards(Vector3 from, Vector3 you)
        {
            if (Map == null || ClearWay(from, you)) return you;
            List<Vector3> way = Map.Route(from, you);
            return way.Count > 1 ? RouteMap.PointAlong(way, NextCorner) : you;
        }

        private RouteMap Map
        {
            get
            {
                string zone = session != null ? session.ZoneName : null;
                if (map != null && mapOf == zone) return map;
                mapOf = zone;
                return map = string.IsNullOrEmpty(zone) ? null : RouteMap.FromScene(SceneManager.GetSceneByName(zone));
            }
        }

        /// <summary>
        /// Where they swim in from: an open spot in a room or vessel near you that you can't see, if possible with nothing
        /// between you and it. An organ's own neutrophils patrol one room, and a favour can take you anywhere.
        /// </summary>
        private bool WayIn(out Vector3 at)
        {
            at = default;
            Vector3 you = ImmuneTarget.Current.transform.position;
            Boss[] bosses = FindObjectsByType<Boss>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            float best = float.NegativeInfinity;
            foreach (Vector3 p in OpenSpots())
            {
                if (AmbushMath.Score(Vector3.Distance(p, you), Ambushes.InView(p)) is not { } score) continue;
                if (!ClearWay(p, you)) score -= AmbushMath.Furthest;
                if (score <= best || bosses.Any(b => b.InArena(p)) || Physics.CheckSphere(p, 1f, ~0, QueryTriggerInteraction.Ignore)) continue;
                best = score;
                at = p;
            }
            return !float.IsNegativeInfinity(best);
        }

        /// <summary>The middle of every room of this organ, and points along every vessel.</summary>
        private IEnumerable<Vector3> OpenSpots()
        {
            string zone = session.ZoneName;
            foreach (JunctionChamber c in FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None))
                if (c.gameObject.scene.name == zone) yield return c.transform.position;
            foreach (ProceduralTube t in FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
                if (t.gameObject.scene.name == zone && t.Path != null)
                    for (float d = 2f; d < t.Path.Length; d += 4f) yield return t.Path.Evaluate(d).Position;
        }

        /// <summary>No wall between two points. You and the immune cells don't count.</summary>
        private static bool ClearWay(Vector3 from, Vector3 to)
        {
            Vector3 way = to - from;
            foreach (RaycastHit hit in Physics.RaycastAll(from, way.normalized, way.magnitude, ~0, QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<ImmuneTarget>() == null && hit.collider.GetComponentInParent<ImmuneAgent>() == null) return false;
            return true;
        }

        private void OnPopped(ImmuneAgent a)
        {
            if (!party.Contains(a)) return;
            Destroy(a.gameObject, 3f);
            Favour f = Here;
            if (Favours.StepOf(f) is { Task: FavourTask.Beat }) Favours.Advance(f);
        }

        // ---- The goal line ----

        /// <summary>What the goal line should say instead of the main goal: the favour you follow, in its own organ. False if there isn't one.</summary>
        public bool Goal(out string id, out string text, out Vector3? target, out int count)
        {
            id = null;
            text = null;
            target = null;
            count = 0;
            Favour f = Here;
            if (f == null || Favours.Followed != f.Id) return false;
            FavourStep s = Favours.StepOf(f);
            id = $"favour-{f.Id}-{Favours.StepsDone(f)}";
            text = Favours.GoalText(f);
            count = Favours.CountOf(f);
            Vector3 you = ImmuneTarget.Current != null ? ImmuneTarget.Current.transform.position : Vector3.zero;
            if (s == null) target = Neighbour.All.FirstOrDefault()?.transform.position;
            else if (s.Task == FavourTask.Fetch) target = Nearest(LostThing.All.Select(t => t.transform.position), you);
            else if (Party.Any()) target = Nearest(Party.Select(a => a.transform.position), you);
            else if (s.Task == FavourTask.Beat) text = $"{s.Goal}. They're on their way.";
            else target = Nearest(ImmuneAgent.All.Where(a => a.CanBeHit && a is not Boss).Select(a => a.transform.position), you);
            return true;
        }

        private static Vector3? Nearest(IEnumerable<Vector3> points, Vector3 to)
        {
            Vector3? best = null;
            foreach (Vector3 p in points) if (best == null || (p - to).sqrMagnitude < (best.Value - to).sqrMagnitude) best = p;
            return best;
        }
    }
}
