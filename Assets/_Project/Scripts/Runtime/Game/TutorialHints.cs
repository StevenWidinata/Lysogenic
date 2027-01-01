using System;
using System.Collections.Generic;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The airway tutorial's hints: one short line at a time, shown when it's useful and gone once you've done it.
    /// Anything you work out on your own is ticked off without ever being shown. Followed hints are saved, so they
    /// never come back. Each one waits until you've gone a while without doing what it says (Phase 22.4): a player who
    /// works it out never sees it. None speak while the opening breath carries you in.
    /// </summary>
    public sealed class TutorialHints : MonoBehaviour
    {
        private static readonly Color Paper = UiStyle.Paper;
        private static readonly Color Ink = UiStyle.Ink;

        private sealed class Hint
        {
            public string Id;
            public string Text;
            public Func<bool> Ready;
            public Func<bool> Done;
            /// <summary>Shown whenever it's useful, not in tutorial order (mucus, cilia).</summary>
            public bool Anytime;
            /// <summary>Seconds it must have been useful, and not done, before it speaks.</summary>
            public float Wait;
            public float ReadyFor;
        }

        [SerializeField] private GameSession session;
        [SerializeField] private SwimController swimmer;
        [SerializeField] private CrawlController crawler;
        [SerializeField] private DockingController docker;
        [Tooltip("Seconds a hint stays up after you've done it, so it doesn't blink away.")]
        [SerializeField] private float lingerSeconds = 0.8f;

        private readonly List<Hint> hints = new();
        private InputAction look, move, vertical;
        private float lookTravel, swimTime, riseTime, ciliaTime, takenTime, inhaleTime, jackpotTime, beatDockTime, eliteTime;
        private bool wasCrawling, sprangOff;
        private Hint showing;
        private float doneAt = -1f;
        private float alpha;
        private GUIStyle style;

        public void Configure(GameSession gameSession, SwimController swim, CrawlController crawl, DockingController dock)
        {
            session = gameSession;
            swimmer = swim;
            crawler = crawl;
            docker = dock;
        }

        /// <summary>The hint on screen right now, or null. For tests.</summary>
        public string Showing => showing != null && doneAt < 0f ? showing.Id : null;
        /// <summary>The bottom of the hint card on screen (0 when there's none), so toasts can sit under it.</summary>
        public static float CardBottom => Mathf.Max(cardBottom, GuidedStart.Active ? GuideBottom : 0f);
        private static float cardBottom;
        /// <summary>The bottom of the guided start's card (Phase 22.6b), drawn by <see cref="GuidedStart"/>.</summary>
        internal static float GuideBottom;

        /// <summary>The words on the hint card right now, controls filled in, or null.</summary>
        public string ShowingText => Showing != null ? Lysogenic.Core.Prompts.Fill(showing.Text) : null;

        private void Awake()
        {
            look = InputSystem.actions.FindAction("Player/Look", true);
            move = InputSystem.actions.FindAction("Player/Move", true);
            vertical = InputSystem.actions.FindAction("Player/Vertical", true);
            Add("look", "Use {Look} to look around.", () => true, () => lookTravel > 250f, wait: 5f);
            Add("swim", "Swim with {Move}. You go where you're looking.", () => true, () => swimTime > 1.5f, wait: 6f);
            Add("rise", "{Vertical+} to rise, {Vertical-} to sink.", () => true, () => riseTime > 0.6f, wait: 12f);
            Add("grab", "Swim into the wall to grab on.", () => true, () => crawler != null && crawler.IsCrawling, wait: 20f);
            Add("spring", "You're crawling. {Vertical+} springs you off the wall.", () => crawler != null && crawler.IsCrawling, () => sprangOff, wait: 10f);
            Add("scan", "A cell. Keep it in the middle of the screen and hold {Scan} to scan it.",
                () => NearCell(10f, needsFit: false) != null, () => NotebookScreen.FoundCount > StartingPages, wait: 8f);
            Add("dock", "Its receptor fits your spike. Get close and press {Dock} to dock.",
                () => NearCell(6f, needsFit: true) != null, () => docker != null && docker.State != DockingController.Phase.None, wait: 6f);
            Add("fit", "Turn your spike with {Turn} until it lines up with the socket.",
                () => docker != null && docker.State == DockingController.Phase.Docking, () => docker != null && docker.IsInside, wait: 5f);
            Add("inhale", "The ring round its receptor opens on every <b>breath in</b>. Dock while it's wide: it fits more easily, locks faster and the cell notices you less.",
                () => docker != null && docker.State == DockingController.Phase.Docking && docker.Cell != null && docker.Cell.Breathes,
                // Read for a moment, then done once you're in (or after a while).
                () => inhaleTime > 10f || (inhaleTime > 1.5f && docker != null && docker.IsInside && docker.Cell != null && docker.Cell.Breathes), wait: 2f);
            Add("mucus", "Stuck in mucus. Tap {Move} to wriggle free. Your copies help pull you out.",
                () => MucusPatch.Holding != null, () => MucusPatch.Escapes > 0, wait: 2.5f, anytime: true);
            Add("cilia", "Cilia sweep the wall back up. Swim down the middle of the airway to get past.",
                () => OnCilia(), () => ciliaTime > 6f, wait: 4f, anytime: true);
            Add("cough", "Something's building in the chest. Grab hold of a wall: crawling keeps your place.",
                () => CoughIs(LungsCough.Phase.Warning), () => CoughIs(LungsCough.Phase.Coughing) || CoughIs(LungsCough.Phase.Done), wait: 0f, anytime: true);
            Add("grow", "You have genetic material. Inside a cell you're safe: press {Mutate} to grow mutations.",
                () => docker != null && docker.State == DockingController.Phase.Inside && Genome.Material >= 2,
                () => MutationScreen.Current != null && MutationScreen.Current.IsOpen, wait: 1.5f, anytime: true);
            Add("facts", "Hold {Notebook} to read about what you're looking at. Every page is kept in the notebook, in the {Pause} menu.",
                () => NotebookScreen.FoundCount > StartingPages,
                () => Facts.EverRead, wait: 4f, anytime: true);
            Add("body-map", "Press {Map} for the map: where you are, what you've found and the statues you can travel to.",
                () => session.HintDone("facts") && HostCell.InfectedCount >= 2,
                () => BodyMapScreen.Current != null && BodyMapScreen.Current.EverOpened, wait: 20f, anytime: true);
            Add("lungs-taken", "The lungs are yours. The way out to the bloodstream, off the right air sacs, is open.",
                () => LungsCough.Current != null && LungsCough.Current.JustFinished, () => takenTime > 6f, wait: 0f, anytime: true);
            // The heart's valves (25.1): only for someone who keeps getting thrown back.
            Add("valve", "A shut valve pushes you off. Stay close and watch the ring of light: when it reaches the rim, the valve opens. Dash ({Dash}) then.",
                () => HeartRoute.Current != null && HeartValve.Missed >= 2, () => HeartValve.PassedOutlets > 0, wait: 0.5f, anytime: true);
            // Heart cells (25.2) open to the beat.
            Add("beat-dock", "Heart cells open to the beat. Line up your spike, then press {Dock} each time you hear the <b>lub</b>, as the ring touches the socket. Three beats and you're in.",
                () => docker != null && docker.IsBeatDock,
                () => beatDockTime > 12f || (docker != null && docker.IsInside && docker.Cell != null && docker.Cell.Type.dockOnBeat), wait: 0.5f, anytime: true);
            // An elite (33.4) shrugs off ordinary hits: say so once, or it looks like they don't work.
            Add("elite", "A pale outline means an <b>elite</b>. Only a finisher, or breaking its chain with a last-moment dodge, dazes it.",
                () => NearElite(14f), () => eliteTime > 8f, wait: 0.5f, anytime: true);
            // The first statue you come near (37): what it's for.
            Add("statue", "A <b>statue</b> marks a resting cell. Press {Dock} at its round door to rest and wake it: you come back here if you're popped, and the map can bring you here.",
                () => session.HintDone("fit") && NearSleepingStatue(12f), () => AnyStatueAwake(), wait: 1.5f, anytime: true);
            // The least urgent: a jackpot nearby (18.2), once you've been inside a cell and know how docking goes
            // (one sits just below where the opening breath leaves you, 22.4).
            Add("jackpot", "A golden <b>jackpot</b> cell. Its lock only fills on breaths in: dock, line your spike up and hold it through three breaths in a row.",
                () => session.HintDone("fit") && NearJackpot(8f), () => jackpotTime > 8f || (docker != null && docker.IsJackpotDock && docker.RingsLit > 0), wait: 2f, anytime: true);
            // The guided first minute (22.6b) rides along; it only runs when the title's Start arms it.
            gameObject.AddComponent<GuidedStart>().Configure(session, swimmer, docker);
        }

        private void Add(string id, string text, Func<bool> ready, Func<bool> done, float wait = 0f, bool anytime = false) =>
            hints.Add(new Hint { Id = id, Text = text, Ready = ready, Done = done, Wait = wait, Anytime = anytime });

        /// <summary>Useful now, and has waited long enough without being done.</summary>
        private static bool Due(Hint h) => h.ReadyFor > 0f && h.ReadyFor >= h.Wait;

        /// <summary>How long a hint waits before speaking. For tests.</summary>
        public float WaitOf(string id) => hints.Find(h => h.Id == id)?.Wait ?? -1f;

        /// <summary>Pages the notebook starts with (your own), so a hint can tell when you've found something.</summary>
        private static int StartingPages
        {
            get
            {
                int n = 0;
                foreach (NotebookSlot s in NotebookCatalog.All) if (s.Find == NotebookFind.Start) n++;
                return n;
            }
        }

        private bool NearSleepingStatue(float range)
        {
            RestingCell r = swimmer != null ? RestingCell.Nearest(swimmer.transform.position, range, out _) : null;
            return r != null && !r.IsLit;
        }

        private static bool AnyStatueAwake()
        {
            foreach (RestingCell r in RestingCell.All) if (r.IsLit) return true;
            return false;
        }

        private bool NearElite(float range)
        {
            if (swimmer == null) return false;
            foreach (Immune.ImmuneAgent a in Immune.ImmuneAgent.All)
                if (a.IsElite && a.CanBeHit && a.IsAfterYou && (a.transform.position - swimmer.transform.position).sqrMagnitude < range * range) return true;
            return false;
        }

        private static bool CoughIs(LungsCough.Phase phase) => LungsCough.Current != null && LungsCough.Current.State == phase;

        private bool OnCilia() => swimmer != null && CiliaStrip.SweepAt(swimmer.transform.position).sqrMagnitude > 0.25f;

        private void Update()
        {
            if (session == null || session.State != GameSession.Mode.Playing || swimmer == null || !swimmer.isActiveAndEnabled)
            {
                alpha = 0f;
                return;
            }
            Track();

            // Tick off anything already done, shown or not.
            foreach (Hint h in hints)
                if (!session.HintDone(h.Id) && h.Done()) Finish(h);

            // The opening breath is carrying you in, or the guided start is talking: nothing to say, and nothing starts waiting.
            if ((BreathedIn.Current != null && BreathedIn.Current.Riding) || GuidedStart.Active)
            {
                showing = null;
                doneAt = -1f;
                alpha = 0f;
                return;
            }
            foreach (Hint h in hints)
                h.ReadyFor = !session.HintDone(h.Id) && h.Ready() ? h.ReadyFor + Time.deltaTime : 0f;

            // Marked done some other way (a test, a loaded save): let it go like any finished hint.
            if (showing != null && doneAt < 0f && session.HintDone(showing.Id)) doneAt = Time.unscaledTime;
            if (showing != null && doneAt >= 0f && Time.unscaledTime - doneAt > lingerSeconds)
            {
                showing = null;
                doneAt = -1f;
            }
            // A situational hint (stuck in mucus, the cough coming) can't wait: it takes over from a tutorial step,
            // which comes back once it's done, and from a less urgent situational one (they're listed most urgent
            // first), so a new notebook page never hides the cough coming.
            if (showing != null && doneAt < 0f)
            {
                foreach (Hint h in hints)
                {
                    if (h == showing && showing.Anytime) break;
                    if (h.Anytime && !session.HintDone(h.Id) && Due(h)) { showing = null; break; }
                }
            }
            if (showing == null)
            {
                // Situational hints first, whenever they apply; then the tutorial, one at a time, in order.
                foreach (Hint h in hints)
                    if (h.Anytime && !session.HintDone(h.Id) && Due(h)) { showing = h; break; }
                if (showing == null)
                {
                    foreach (Hint h in hints)
                    {
                        if (h.Anytime || session.HintDone(h.Id)) continue;
                        if (Due(h)) showing = h;
                        break;
                    }
                }
            }
            float target = showing != null && doneAt < 0f && session.Fade < 0.5f ? 1f : 0f;
            alpha = Mathf.MoveTowards(alpha, target, Time.unscaledDeltaTime * 4f);
        }

        private void Finish(Hint h)
        {
            session.MarkHintDone(h.Id);
            if (h == showing) doneAt = Time.unscaledTime;
        }

        private void Track()
        {
            float dt = Time.deltaTime;
            lookTravel += look.ReadValue<Vector2>().magnitude;
            if (move.ReadValue<Vector2>().magnitude > 0.5f) swimTime += dt;
            if (Mathf.Abs(vertical.ReadValue<float>()) > 0.5f) riseTime += dt;
            if (showing != null && showing.Id == "cilia") ciliaTime += dt; // read it for a while, then it goes
            if (showing != null && showing.Id == "lungs-taken") takenTime += dt;
            if (showing != null && showing.Id == "inhale") inhaleTime += dt;
            if (showing != null && showing.Id == "jackpot") jackpotTime += dt;
            if (showing != null && showing.Id == "elite") eliteTime += dt;
            if (showing != null && showing.Id == "beat-dock") beatDockTime += dt;
            bool crawling = crawler != null && crawler.IsCrawling;
            if (wasCrawling && !crawling && (docker == null || docker.State == DockingController.Phase.None)) sprangOff = true;
            wasCrawling = crawling;
        }

        private bool NearJackpot(float reach)
        {
            Vector3 at = swimmer.transform.position;
            foreach (HostCell c in HostCell.Cells)
                if (c.IsJackpot && c.State == HostCell.CellState.Healthy && (c.transform.position - at).sqrMagnitude < reach * reach) return true;
            return false;
        }

                private HostCell NearCell(float reach, bool needsFit)
        {
            Vector3 at = swimmer.transform.position;
            HostCell best = null;
            float bd = reach * reach;
            foreach (HostCell c in HostCell.Cells)
            {
                if (c.State != HostCell.CellState.Healthy) continue;
                if (needsFit && (docker == null || c.Type == null || c.Type.receptor != docker.Spike)) continue;
                float d = (c.transform.position - at).sqrMagnitude;
                if (d < bd) { bd = d; best = c; }
            }
            return best;
        }

        private void OnDisable() => cardBottom = 0f;

        private void OnGUI()
        {
            UiStyle.Begin();
            cardBottom = 0f;
            if (showing == null || alpha <= 0.01f) return;
            // Not under the pause menu or a screen: they all stop time.
            if (Time.timeScale <= 0f) return;
            if (MutationScreen.Current != null && MutationScreen.Current.IsOpen) return;
            if (NotebookScreen.Current != null && NotebookScreen.Current.IsOpen) return;
            if (TalkScreen.Current != null && TalkScreen.Current.IsOpen) return;
            if (BodyMapScreen.Current != null && BodyMapScreen.Current.IsOpen) return;
            style ??= UiStyle.Label(UiStyle.Large - 1, UiStyle.Ink, TextAnchor.MiddleCenter, wrap: true);
            style.normal.textColor = new Color(Ink.r, Ink.g, Ink.b, alpha);
            float top = GoalLine.PlateBottom > 0f ? GoalLine.PlateBottom + 8f : Lysogenic.Dev.BossHud.BarUp ? Lysogenic.Dev.BossHud.Bottom : 20f;
            Lysogenic.Dev.PlatesHud.TopCard(Screen.width, Lysogenic.Dev.PlatesHud.Corner, 560f, ref top, out float x, out float w);
            // Top centre under the goal (22.6c), off the virus and the middle of the view.
            float h = Mathf.Max(48f, style.CalcHeight(new GUIContent(Lysogenic.Core.Prompts.Fill(showing.Text)), w - 44f) + 16f);
            var r = new Rect(x, top, w, h);
            cardBottom = r.yMax;
            // A paper card in ink, with a mint tab: the game talking to you.
            UiStyle.Rounded(r, new Color(Paper.r, Paper.g, Paper.b, alpha), UiStyle.ControlRadius + 4f);
            UiStyle.Outline(r, new Color(Ink.r, Ink.g, Ink.b, alpha), 2.5f, UiStyle.ControlRadius + 4f);
            UiStyle.Rounded(new Rect(r.x + 8f, r.y + 9f, 5f, r.height - 18f), new Color(UiStyle.MintDark.r, UiStyle.MintDark.g, UiStyle.MintDark.b, alpha), 2.5f);
            UiStyle.Print(new Rect(r.x + 16f, r.y, r.width - 28f, r.height), showing.Text, style);
        }
    }
}
