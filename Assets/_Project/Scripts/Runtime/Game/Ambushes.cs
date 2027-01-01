using System;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The body strikes back while you take an organ (Phase 33.4): a warning, then a party swims in from out of view and
    /// comes for you. It waits while you're hidden, fighting, still learning or in a finale. Beat them all for a bonus.
    /// Any you don't beat stay and patrol, so the organ gets busier. It also picks which cells are elites when you
    /// arrive. Lives next to the session, which adds it.
    /// </summary>
    public sealed class Ambushes : MonoBehaviour
    {
        public static Ambushes Current { get; private set; }
        /// <summary>A party is on its way.</summary>
        public static event Action Coming;
        /// <summary>All of them are popped: the exp it paid.</summary>
        public static event Action<int> Beaten;

        private readonly List<ImmuneAgent> party = new();
        private readonly List<ImmuneAgent> left = new();
        private GameSession session;
        private AmbushMath.Party who;
        private int sent;
        private float arriveAt = -1f, arrivedAt = -100f, nextLook, nextCall;

        /// <summary>Warned of, not here yet.</summary>
        public bool IsComing => arriveAt >= 0f;
        /// <summary>The last party to arrive (some may be popped or gone).</summary>
        public IReadOnlyList<ImmuneAgent> Party => party;
        /// <summary>How many of them are still in the fight.</summary>
        public int Left
        {
            get
            {
                int n = 0;
                foreach (ImmuneAgent a in left) if (a != null && !a.IsPopped) n++;
                return n;
            }
        }
        public int Sent => sent;
        /// <summary>Whether this cell came with an ambush: once popped, no new one takes its place.</summary>
        public bool Brought(ImmuneAgent a) => party.Contains(a);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Coming = null;
            Beaten = null;
        }

        private void OnEnable()
        {
            Current = this;
            session = GetComponent<GameSession>();
            if (session != null) session.ZoneLoaded += OnZoneLoaded;
            ImmuneAgent.AnyPopped += OnPopped;
        }

        private void OnDisable()
        {
            if (session != null) session.ZoneLoaded -= OnZoneLoaded;
            ImmuneAgent.AnyPopped -= OnPopped;
            if (Current == this) Current = null;
        }

        private void OnZoneLoaded(string zone)
        {
            party.Clear();
            left.Clear();
            arriveAt = -1f;
            Zone z = Here();
            // Coming back to an organ you hold half of: those ambushes are behind you.
            sent = z != null ? AmbushMath.Passed(z.InfectedShare) : 0;
            if (z != null && z.IsOrgan) PickElites();
        }

        private static Zone Here() => ImmuneTarget.Current != null ? Zone.At(ImmuneTarget.Current.transform.position) : null;

        /// <summary>The ones furthest from where you come in, so you never meet one at the door.</summary>
        private void PickElites()
        {
            int taken = session.OrgansTaken;
            if (AmbushMath.EliteNeutrophil(taken)) Furthest<Neutrophil>()?.MakeElite(true);
            if (AmbushMath.EliteMacrophage(taken)) Furthest<Macrophage>()?.MakeElite(true);
        }

        private static T Furthest<T>() where T : ImmuneAgent
        {
            Vector3 you = ImmuneTarget.Current.transform.position;
            T best = null;
            foreach (ImmuneAgent a in ImmuneAgent.All)
                if (a is T t && (best == null || (t.transform.position - you).sqrMagnitude > (best.transform.position - you).sqrMagnitude)) best = t;
            return best;
        }

        private void Update()
        {
            if (session == null || session.State != GameSession.Mode.Playing) return;
            KeepComing();
            if (IsComing)
            {
                if (Time.time < arriveAt) return;
                // Nowhere out of view just now, or you slipped away: they wait for a better moment.
                if (Ready() && Arrive()) arriveAt = -1f;
                else arriveAt = Time.time + 1f;
                return;
            }
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.5f;
            Zone z = Here();
            if (z == null || !z.IsOrgan || left.Count > 0) return;
            if (!AmbushMath.Due(z.InfectedShare, sent, session.OrgansTaken) || !Ready()) return;
            Warn();
        }

        /// <summary>Start one now, whatever you hold. For tests.</summary>
        public void Warn()
        {
            sent++;
            arriveAt = Time.time + AmbushMath.Warning;
            Sound.Play(Sfx.Alarm, 0.6f);
            Coming?.Invoke();
        }

        /// <summary>You're swimming free, nothing is after you, and nothing bigger is going on.</summary>
        private static bool Ready()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            if (you == null || you.IsHidden || you.IsSwallowed || GuidedStart.Active || !StillSpreading()) return false;
            foreach (ImmuneAgent a in ImmuneAgent.All) if (a.CanBeHit && a.IsAfterYou) return false;
            return true;
        }

        /// <summary>The organ's finale (and its boss) come after enough cells: an ambush never lands on top of them.</summary>
        private static bool StillSpreading() =>
            (LungsCough.Current == null || LungsCough.Current.State == LungsCough.Phase.Spreading)
            && (HeartRun.Current == null || HeartRun.Current.State == HeartRun.Phase.Spreading)
            && (StomachRun.Current == null || StomachRun.Current.State == StomachRun.Phase.Spreading)
            && (GutRun.Current == null || GutRun.Current.State == GutRun.Phase.Spreading)
            && (LiverRun.Current == null || LiverRun.Current.State == LiverRun.Phase.Spreading)
            && (KidneyRun.Current == null || KidneyRun.Current.State == KidneyRun.Phase.Spreading)
            && (BrainRun.Current == null || BrainRun.Current.State == BrainRun.Phase.Spreading);

        private bool Arrive()
        {
            Neutrophil swimmer = Like<Neutrophil>();
            if (swimmer == null || !FindWayIn(out Vector3 at)) return false;
            Vector3 you = ImmuneTarget.Current.transform.position;
            who = AmbushMath.For(session.OrgansTaken, GameSettings.Difficulty);
            Macrophage big = who.Macrophage ? Like<Macrophage>() : null;
            party.Clear();
            left.Clear();
            if (big != null) Bring(big, at, Vector3.zero, who.Elite);
            Vector3 side = Vector3.Cross(Vector3.up, you - at).normalized;
            for (int i = 0; i < who.Neutrophils; i++)
            {
                // One in the middle if nobody else leads, the rest to its sides.
                int n = big != null ? i + 1 : i;
                float off = n == 0 ? 0f : (n + 1) / 2 * (n % 2 == 1 ? 2.6f : -2.6f);
                Bring(swimmer, at, side * off, who.Elite && big == null && i == 0);
            }
            arrivedAt = Time.time;
            nextCall = 0f;
            return true;
        }

        private void Bring<T>(T like, Vector3 at, Vector3 off, bool elite) where T : ImmuneAgent
        {
            T one = Arrivals.Copy(like, at, off, $"{typeof(T).Name} (ambush)");
            if (elite) one.MakeElite(true);
            party.Add(one);
            left.Add(one);
        }

        /// <summary>
        /// One of this zone to copy, on or off: an ordinary one if there is one. An organ's only macrophage is an elite once
        /// you've taken four organs, and a copy always starts ordinary, so that one will do as well.
        /// </summary>
        internal static T Like<T>() where T : ImmuneAgent
        {
            T elite = null;
            foreach (T a in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (a.IsElite) elite = a;
                else return a;
            return elite;
        }

        /// <summary>A spot on some neutrophil's patrol, so there's room and a way out of it, that you can't see.</summary>
        private static bool FindWayIn(out Vector3 at)
        {
            at = default;
            Vector3 you = ImmuneTarget.Current.transform.position;
            float best = float.NegativeInfinity;
            foreach (Neutrophil n in FindObjectsByType<Neutrophil>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (n.Route == null) continue;
                foreach (Vector3 p in n.Route)
                {
                    float? score = AmbushMath.Score(Vector3.Distance(p, you), InView(p));
                    if (score == null || score.Value <= best) continue;
                    best = score.Value;
                    at = p;
                }
            }
            return !float.IsNegativeInfinity(best);
        }

        internal static bool InView(Vector3 p)
        {
            Camera cam = Camera.main;
            if (cam == null) return false;
            Vector3 v = cam.WorldToViewportPoint(p);
            if (v.z <= 0f || v.x is < -0.1f or > 1.1f || v.y is < -0.1f or > 1.1f) return false;
            return !Physics.Linecast(cam.transform.position, p, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>For a while they're told where you are, unless you're hidden. After that they have to find you.</summary>
        private void KeepComing()
        {
            if (left.Count == 0 || Time.time - arrivedAt > AmbushMath.HuntSeconds || Time.time < nextCall) return;
            nextCall = Time.time + 1.5f;
            ImmuneTarget you = ImmuneTarget.Current;
            if (you == null || you.Visibility <= 0f) return;
            foreach (ImmuneAgent a in left) if (a != null) a.SendAfter(you.transform.position);
        }

        private void OnPopped(ImmuneAgent a)
        {
            if (!left.Remove(a)) return;
            Destroy(a.gameObject, 3f);
            if (left.Count > 0) return;
            int bonus = AmbushMath.Bonus(who);
            Experience.Gain(bonus, "ambush beaten");
            Wallet.Earn(Wallet.AmbushCoins, "ambush beaten");
            Beaten?.Invoke(bonus);
        }
    }
}
