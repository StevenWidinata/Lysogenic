using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The quiet ending (Phase 31.4): going to sleep for good. With every organ yours, and played more quiet than loud, the
    /// immune system makes one last sweep of the brain. Searchers go round its rooms, each with a beam you can see. Get from
    /// the area postrema to the oldest nerve cell in the hippocampus without being found, and stay by it until you're asleep.
    /// Whatever hides you elsewhere hides you here: crawling, keeping still, being inside a cell. Found, or popped, you're
    /// back at the start.
    /// </summary>
    public sealed class HideRun : MonoBehaviour
    {
        public enum Phase { Waiting, Ready, Running, Asleep, Done }

        public const string EndingId = "hidden";

        [System.Serializable]
        public sealed class Room
        {
            public JunctionChamber chamber;
            public Transform[] searchers;
        }

        [SerializeField] private JunctionChamber startRoom;
        [SerializeField] private Transform start;
        [SerializeField] private Room[] rooms;
        [Tooltip("The old neuron you sleep in.")]
        [SerializeField] private Transform bed;

        private readonly RaycastHit[] hits = new RaycastHit[12];
        private float clock, readyAt;
        private int popsAtStart;
        // You, while falling asleep: the player outlives the zone, so leaving mid-sleep has to give your visibility back.
        private ImmuneTarget sleeper;

        public static HideRun Current { get; private set; }

        public Phase State { get; private set; }
        /// <summary>0 unseen .. 1 found.</summary>
        public float Seen { get; private set; }
        /// <summary>In a searcher's beam right now.</summary>
        public bool InBeam { get; private set; }
        /// <summary>0 awake .. 1 asleep in the old neuron.</summary>
        public float Sleep { get; private set; }
        public int TimesFound { get; private set; }
        public Room[] Rooms => rooms;
        public Vector3 Bed => bed.position;
        public Vector3 StartRoom => startRoom.transform.position;
        /// <summary>The dark closing in as you fall asleep, 0..1.</summary>
        public float Veil => State == Phase.Asleep ? Mathf.Clamp01(clock / (HideMath.AsleepSeconds * 0.7f)) : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(JunctionChamber first, Transform entrance, Room[] searched, Transform neuron)
        {
            startRoom = first;
            start = entrance;
            rooms = searched;
            bed = neuron;
            Show();
        }

        /// <summary>Every organ is taken, and you've been more quiet than loud.</summary>
        public static bool IsOpen(GameSession session) => session != null && session.AllOrgansFinished && !session.Style.IsLoud;

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            Wake();
            if (Current == this) Current = null;
        }

        private void Start()
        {
            if (GameSession.Current != null && GameSession.Current.HasEnding(EndingId)) State = Phase.Done;
            Show();
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            GameSession session = GameSession.Current;
            if (you == null || session == null || session.State != GameSession.Mode.Playing) return;
            clock += Time.deltaTime;
            switch (State)
            {
                case Phase.Waiting:
                    if (Time.time < readyAt) break;
                    readyAt = Time.time + 1f;
                    if (IsOpen(session)) Enter(Phase.Ready);
                    break;

                case Phase.Ready:
                    if (Time.time < readyAt || Vector3.Distance(you.transform.position, startRoom.transform.position) > startRoom.Radius) break;
                    Begin(you);
                    break;

                case Phase.Running:
                    if (you.Pops != popsAtStart) { Found(you, popped: true); break; }
                    Search(you, Time.deltaTime);
                    if (State == Phase.Running) Settle(you, Time.deltaTime);
                    break;

                case Phase.Asleep:
                    if (clock >= HideMath.AsleepSeconds) Finish(session);
                    break;
            }
        }

        private void Enter(Phase phase)
        {
            State = phase;
            clock = 0f;
            Show();
        }

        private void Begin(ImmuneTarget you)
        {
            popsAtStart = you.Pops;
            Seen = Sleep = 0f;
            Enter(Phase.Running);
            HostVoice.Say("I think it's finally going away.", 3.5f);
            Captions.Show("sweep", "[the immune system starts one last search]", 4f);
        }

        private void Search(ImmuneTarget you, float dt)
        {
            Vector3 at = you.transform.position;
            float rate = 0f;
            foreach (Room room in rooms)
            {
                for (int i = 0; i < room.searchers.Length; i++)
                {
                    Transform s = room.searchers[i];
                    Place(room, i, clock);
                    if (you.Visibility <= 0f || !Perception.InCone(s.position, s.forward, at, HideMath.Sight, HideMath.HalfAngle) || !Clear(s.position, at, you.transform)) continue;
                    rate = Mathf.Max(rate, Perception.NoticeRate(Vector3.Distance(s.position, at), HideMath.Sight, HideMath.NoticeSeconds, you.Visibility));
                }
            }
            bool was = InBeam;
            InBeam = rate > 0f;
            if (InBeam && !was && Seen < 0.05f) Sound.Play(Sfx.Notice, 0.6f);
            Seen = Mathf.Clamp01(Seen + (InBeam ? rate * DifficultyMath.Notice(GameSettings.Difficulty) * RoundMath.Notice(RoundMath.Round) : -HideMath.Forget) * dt);
            if (Seen >= 1f) Found(you, popped: false);
        }

        /// <summary>Nothing solid between a searcher and you.</summary>
        private bool Clear(Vector3 from, Vector3 to, Transform you)
        {
            Vector3 d = to - from;
            int n = Physics.RaycastNonAlloc(from, d.normalized, hits, d.magnitude, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (!hits[i].collider.transform.IsChildOf(you) && !hits[i].collider.transform.IsChildOf(bed)) return false;
            return true;
        }

        private void Settle(ImmuneTarget you, float dt)
        {
            bool near = Vector3.Distance(you.transform.position, bed.position) < HideMath.SleepReach && !you.IsHidden && !you.IsSwallowed;
            // In a beam you hold your breath: it waits rather than starting over.
            if (near && !InBeam) Sleep += dt / HideMath.SleepSeconds;
            else if (!near) Sleep = Mathf.Max(0f, Sleep - dt);
            if (Sleep < 1f) return;
            Sleep = 1f;
            InBeam = false;
            Enter(Phase.Asleep);
            sleeper = you;
            you.Unnoticed = true;
            Sound.Play(Sfx.Enter, 0.7f);
            HostVoice.Say("Huh. I feel fine, actually.", 3f);
        }

        /// <summary>They found you, or something popped you: back to the start, and they look again.</summary>
        private void Found(ImmuneTarget you, bool popped)
        {
            TimesFound++;
            Seen = Sleep = 0f;
            InBeam = false;
            readyAt = Time.time + HideMath.Breather;
            Enter(Phase.Ready);
            if (!popped) Sound.Play(Sfx.Spotted, 0.8f);
            Captions.Show("sweep", popped ? "[popped: the search starts over]" : "[found: a searcher sweeps you out]", 3.5f);
            you.GetComponent<SwimController>().Teleport(start.position);
            you.SafeFor(HideMath.Breather);
        }

        private void Finish(GameSession session)
        {
            Wake();
            Enter(Phase.Done);
            session.ReachEnding(EndingId);
            if (EndingScreen.Current != null) EndingScreen.Current.Open(EndingId);
        }

        /// <summary>You can be noticed again.</summary>
        private void Wake()
        {
            if (sleeper != null) sleeper.Unnoticed = false;
            sleeper = null;
        }

        private static void Place(Room room, int i, float t)
        {
            HideMath.SearcherAt(i, room.searchers.Length, room.chamber.Radius, t, out Vector3 off, out Vector3 look);
            room.searchers[i].SetPositionAndRotation(room.chamber.transform.position + off, Quaternion.LookRotation(look));
        }

        private void Show()
        {
            foreach (Room room in rooms)
                for (int i = 0; i < room.searchers.Length; i++)
                {
                    room.searchers[i].gameObject.SetActive(State == Phase.Running);
                    Place(room, i, clock);
                }
            // The old neuron is always there: it's been there longer than you have.
            bed.gameObject.SetActive(true);
        }
    }
}
