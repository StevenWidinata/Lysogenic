using System.Text.RegularExpressions;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.Species;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The tutorial (Phase 22.6b; the whole game since 42.2, after the owner's playtest): once the opening breath sets you
    /// down, one step at a time at the top of the screen, each staying until you've done it, with a dot per step. Look,
    /// swim, scan the circled lining cell, dock with it, get out; then a neutrophil comes to practise on (combo, dodge,
    /// heavy hit), then the skill, the ultimate (filled for you), facts on Tab and the map. While you practise your shell
    /// can't run out. Then a last line hands over to the goal, and the usual hints carry on.
    /// Only a new game started from the title's how-to-play sheet runs it (<see cref="Arm"/>), so tests that call
    /// <see cref="GameSession.NewGame"/> start as before. Added by <see cref="TutorialHints"/>, which stays quiet while
    /// it runs.
    /// </summary>
    public sealed class GuidedStart : MonoBehaviour
    {
        public const int StepCount = 12;
        /// <summary>The first step that isn't about cells, and the first after the practice fight.</summary>
        public const int FightStep = 5, SkillStep = 8;
        /// <summary>Seconds the closing line stays up.</summary>
        public const float ReadySeconds = 6f;
        /// <summary>Close enough to the ringed cell to scan and dock with it, metres.</summary>
        public const float Near = 7f;

        public static readonly string[] Steps =
        {
            "Look around with {Look}.",
            "Swim with {Move}. You go where you're looking.",
            "Swim to the circled cell (flat, no hairs: your spike fits it). Point at it and hold {Scan} to scan it.",
            "Press {Dock} on its socket. Then turn your spike with {Turn} until it lines up, and hold it there.",
            "You're in! Now choose: {Dock} hides (quiet, the cell sleeps), {Burst} bursts it into copies of you (loud).",
            "A neutrophil: it hunts germs. Face it and click {Ram} again and again for a combo.",
            "It turns yellow just before it strikes. Move and press {Dash} right then to dodge.",
            "Now a heavy hit: hold {Ram}, then let go. After a few clicks it becomes a finisher.",
            "{Skill} is your skill, <b>[skill]</b>. Use it now. It needs a few seconds before the next one.",
            "The long bar at the bottom is your ultimate, <b>[ultimate]</b>. Fighting and taking cells fill it. It's full now: press {Ultimate}.",
            "Hold {Notebook} while you look at something to read about it. Let go to close it.",
            "[map] to see where you are. Rest where a statue stands to wake it: then the map can take you there. Close it when you've looked.",
        };
        public const string ReadyText = "That's everything. Now take the lungs: the goal at the top says what's next. {Pause} has this tutorial again.";
        /// <summary>With no cell to practise on for this long (another organ), the cell steps are left out, seconds.</summary>
        private const float GiveUpOnCells = 6f;
        /// <summary>How far off the one to practise on starts, metres.</summary>
        private const float PartnerFrom = 9f;

        private static bool armed;

        /// <summary>The guide that's running, or null.</summary>
        public static GuidedStart Current { get; private set; }
        /// <summary>A step is on screen (or the closing line): the tutorial's own hints wait.</summary>
        public static bool Active => Current != null && Current.running;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            armed = false;
            Current = null;
        }

        /// <summary>The next new game runs the guide (the title's Start); Start without the tutorial disarms it.</summary>
        public static void Arm(bool on) => armed = on;

        private GameSession session;
        private SwimController swimmer;
        private DockingController docker;
        private InputAction look, move;
        private bool running, wasInside;
        private float lastDash = -100f;
        private float lookTravel, swimTime, readyAt = -1f, alpha;
        private float stepTime, factsTime, noPartnerFor;
        private int dodges;
        private bool usedSkill, usedUltimate, sawMap;
        private SpikeRam ram;
        private Dash dash;
        private ShellPlates plates;
        private ImmuneAgent partner;
        private GUIStyle style, skipStyle;

        /// <summary>The step on screen, 0 to 4, or <see cref="StepCount"/> for the closing line.</summary>
        public int Step { get; private set; }
        /// <summary>The cell the guide rings: the nearest lining cell your spike fits.</summary>
        public HostCell Target { get; private set; }
        public string Text => !running ? null : Step >= StepCount ? ReadyText
            : Words(Step);
        /// <summary>A step's words with your germ's own skill and ultimate in them. A gamepad has no map button unless you give it one.</summary>
        public static string Words(int step) => Steps[step].Replace("[skill]", PlayerSpecies.Current.Skill)
            .Replace("[ultimate]", PlayerSpecies.Current.Ultimate)
            .Replace("[map]", Lysogenic.Core.Prompts.Name("Map") == "(unbound)" ? "Press {Pause} and pick the map" : "Press {Map}");
        /// <summary>On one of the steps with somebody to fight.</summary>
        public static bool Fighting => Active && Current.Step >= FightStep && Current.Step < SkillStep;
        /// <summary>The neutrophil that came to practise on, or null.</summary>
        public ImmuneAgent Partner => partner;

        public void Configure(GameSession gameSession, SwimController swim, DockingController dock)
        {
            session = gameSession;
            swimmer = swim;
            docker = dock;
            if (swim == null) return;
            ram = swim.GetComponent<SpikeRam>();
            dash = swim.GetComponent<Dash>();
            plates = swim.GetComponent<ShellPlates>();
        }

        private void Awake()
        {
            look = InputSystem.actions.FindAction("Player/Look", true);
            move = InputSystem.actions.FindAction("Player/Move", true);
        }

        private void OnEnable()
        {
            Current = this;
            SpeciesAbilities.Used += OnUsed;
            ImmuneAgent.AnyPopped += OnPopped;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            SpeciesAbilities.Used -= OnUsed;
            ImmuneAgent.AnyPopped -= OnPopped;
        }

        private void OnUsed(string ability)
        {
            if (ability == PlayerSpecies.Current.Skill) usedSkill = true;
            else if (ability == PlayerSpecies.Current.Ultimate) usedUltimate = true;
        }

        /// <summary>The one you practised on isn't one of the organ's own: it doesn't come back.</summary>
        private void OnPopped(ImmuneAgent a)
        {
            if (a == partner && a != null) Destroy(a.gameObject, 3f);
        }

        /// <summary>Starts the guide from the first step (the title's Start, or a test).</summary>
        public void Begin()
        {
            running = true;
            Step = 0;
            lookTravel = swimTime = 0f;
            readyAt = -1f;
            wasInside = false;
            Target = null;
            Enter();
        }

        /// <summary>A new step: what it counts starts again.</summary>
        private void Enter()
        {
            stepTime = factsTime = 0f;
            dodges = 0;
            lastDash = dash != null ? dash.LastDashAt : -100f;
            usedSkill = usedUltimate = sawMap = false;
            // The ultimate normally takes a while to fill: here it's full, so you can see what it does.
            if (running && Step == SkillStep + 1) PlayerSpecies.AddCharge(1f);
            if (!running || Step <= SkillStep + 1) return;
            // The practice fight is over: nobody interrupts the reading, and the noise you were told to make doesn't count.
            if (partner != null) Destroy(partner.gameObject);
            partner = null;
            Zone here = swimmer != null ? Zone.At(swimmer.transform.position) : null;
            if (here != null) here.CalmBy(0f);
        }

        private void MoveOn(int to)
        {
            Step = to;
            Enter();
            if (Step == StepCount) readyAt = Time.unscaledTime;
            Sound.Play(Sfx.Fit, 0.4f);
        }

        /// <summary>Jumps straight to a step, as if the ones before were done. For tests.</summary>
        public void SkipTo(int step)
        {
            Step = Mathf.Clamp(step, 0, StepCount);
            Enter();
            if (Step == StepCount) readyAt = Time.unscaledTime;
        }

        /// <summary>Stops it for good (Skip tutorial, quitting to the title).</summary>
        public void Skip()
        {
            running = false;
            armed = false;
        }

        private void Update()
        {
            if (session == null) return;
            if (session.State != GameSession.Mode.Playing)
            {
                if (session.State == GameSession.Mode.Title) running = false;
                alpha = 0f;
                return;
            }
            // Armed by the title's Start: begin with the new game.
            if (armed)
            {
                armed = false;
                Begin();
                // For checks in the browser: ?lesson=8 starts at that step.
                Match asked = Regex.Match(Application.absoluteURL ?? "", @"[?&]lesson=(\d+)");
                if (asked.Success) SkipTo(int.Parse(asked.Groups[1].Value));
            }
            if (!running) return;
            // Nothing while the opening breath carries you in.
            if (BreathedIn.Current != null && BreathedIn.Current.Riding)
            {
                alpha = 0f;
                return;
            }
            Track();
            if (Step < StepCount && Done(Step)) MoveOn(Step + 1);
            // Played again in an organ with no cell like that: on to the fight.
            else if ((Step == 2 || Step == 3) && Target == null && stepTime > GiveUpOnCells) MoveOn(FightStep);
            if (Step == StepCount && Time.unscaledTime - readyAt > ReadySeconds) running = false;
            alpha = Mathf.MoveTowards(alpha, session.Fade < 0.5f ? 1f : 0f, Time.unscaledDeltaTime * 4f);
        }

        private void Track()
        {
            float dt = Time.deltaTime;
            stepTime += dt;
            if (Facts.Held) factsTime += dt;
            if (BodyMapScreen.Current != null && BodyMapScreen.Current.IsOpen) sawMap = true;
            // A shell that never runs out while you learn.
            if (Step >= FightStep && Step < StepCount && plates != null && plates.Current <= 1) plates.RefillAll();
            if (Step >= FightStep && Step < SkillStep) Practise(dt);
            lookTravel += look.ReadValue<Vector2>().magnitude;
            if (move.ReadValue<Vector2>().magnitude > 0.5f) swimTime += dt;
            if (docker != null && docker.IsInside) wasInside = true;
            if (Step == 2 || Step == 3)
            {
                // Keep a target until it's yours; pick again if it's gone (taken by the swarm, burst, shielded for long).
                if (Target == null || Target.State != HostCell.CellState.Healthy) Target = PickTarget();
            }
        }

        /// <summary>Somebody to fight, brought again if it's popped or lost: in front of you if there's room, else where there is.</summary>
        private void Practise(float dt)
        {
            if (swimmer == null) return;
            if (docker != null && docker.State != DockingController.Phase.None) return;
            Vector3 you = swimmer.transform.position;
            bool here = partner != null && !partner.IsPopped && (partner.transform.position - you).sqrMagnitude < 30f * 30f;
            noPartnerFor = here ? 0f : noPartnerFor + dt;
            if (here || noPartnerFor < 1f) return;
            noPartnerFor = 0f;
            if (partner != null) Destroy(partner.gameObject);
            Neutrophil like = null;
            foreach (Neutrophil n in FindObjectsByType<Neutrophil>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (n != partner) { like = n; break; }
            // None in this organ: nothing to practise on, so on to the skill.
            if (like == null) { MoveOn(SkillStep); return; }
            Transform view = Camera.main != null ? Camera.main.transform : swimmer.transform;
            Vector3 way = view.forward;
            float room = 0f;
            foreach (float turn in new[] { 0f, 35f, -35f, 70f, -70f, 110f, -110f, 180f })
            {
                Vector3 to = Quaternion.AngleAxis(turn, view.up) * view.forward;
                float r = Arrivals.Room(you, to, PartnerFrom, like.BodyRadius);
                if (r <= room + 0.5f) continue;
                room = r;
                way = to;
                if (room >= PartnerFrom - 1f) break;
            }
            partner = Arrivals.Copy(like, you, way * PartnerFrom, "Neutrophil (practice)");
            partner.SendAfter(you);
        }

        private bool Done(int step)
        {
            switch (step)
            {
                case 0: return lookTravel > 250f;
                case 1: return swimTime > 1.5f;
                case 2:
                    return Target != null && Encyclopedia.IsKnown(Target.Entry)
                           && (Target.transform.position - swimmer.transform.position).sqrMagnitude < Near * Near * 4f;
                case 3: return docker != null && docker.IsInside;
                case 4: return wasInside && docker != null && docker.State == DockingController.Phase.None;
                case 5: return ram == null || ram.Hits >= 3;
                case 6:
                    if (dash == null) return true;
                    if (dash.LastDashAt > lastDash) { lastDash = dash.LastDashAt; dodges++; }
                    // A dodge as it strikes, or two tries at it.
                    return stepTime > 1f && (dodges >= 2 || (dodges >= 1 && partner != null && (partner.IsWarning || partner.IsStriking)));
                case 7: return ram == null || (stepTime > 0.5f && Time.time - ram.LastHitAt < 0.5f && IsHeld(ram.Move));
                case 8: return usedSkill;
                case 9: return usedUltimate;
                case 10: return factsTime > 0.8f && !Facts.Held;
                case 11: return sawMap && (BodyMapScreen.Current == null || !BodyMapScreen.Current.IsOpen);
            }
            return false;
        }

        /// <summary>A move you get by holding the attack button.</summary>
        private static bool IsHeld(ComboMove move) => move is ComboMove.Heavy or ComboMove.Uppercut or ComboMove.Skewer or ComboMove.Slam;

        /// <summary>The nearest healthy, ordinary cell your spike fits on your own, calmest first (a lining cell).</summary>
        private HostCell PickTarget()
        {
            if (swimmer == null || docker == null) return null;
            Vector3 at = swimmer.transform.position;
            HostCell best = null;
            float bestScore = float.MaxValue;
            foreach (HostCell c in HostCell.Cells)
            {
                if (c.State != HostCell.CellState.Healthy || c.IsJackpot || c.Type == null) continue;
                if (c.Type.receptor != docker.Spike || c.VirionsNeeded > 1) continue;
                // Distance, with a calm receptor worth a lot: a lining cell over a shaking ciliated one nearby.
                float score = (c.transform.position - at).magnitude + c.Type.wobbleAmplitude * 2f;
                if (score < bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        private void OnGUI()
        {
            if (!running || alpha <= 0.01f || Time.timeScale <= 0f) return;
            if (MutationScreen.Current != null && MutationScreen.Current.IsOpen) return;
            if (NotebookScreen.Current != null && NotebookScreen.Current.IsOpen) return;
            if (BodyMapScreen.Current != null && BodyMapScreen.Current.IsOpen) return;
            UiStyle.Begin();
            style ??= UiStyle.Label(UiStyle.Large, UiStyle.Ink, TextAnchor.MiddleCenter, wrap: true);
            Color ink = new(UiStyle.Ink.r, UiStyle.Ink.g, UiStyle.Ink.b, alpha);
            style.normal.textColor = ink;

            // The card: top centre, where the hints go, a little wider, with the step's dots under the words.
            float top = GoalLine.PlateBottom > 0f ? GoalLine.PlateBottom + 8f : Lysogenic.Dev.BossHud.BarUp ? Lysogenic.Dev.BossHud.Bottom : 20f;
            Lysogenic.Dev.PlatesHud.TopCard(Screen.width, Lysogenic.Dev.PlatesHud.Corner, 620f, ref top, out float x, out float w);
            string text = Text;
            float textH = style.CalcHeight(new GUIContent(Lysogenic.Core.Prompts.Fill(text)), w - 44f);
            float h = Mathf.Max(64f, textH + 44f);
            var r = new Rect(x, top, w, h);
            UiStyle.Rounded(r, new Color(UiStyle.Paper.r, UiStyle.Paper.g, UiStyle.Paper.b, alpha), UiStyle.ControlRadius + 4f);
            UiStyle.Outline(r, ink, 2.5f, UiStyle.ControlRadius + 4f);
            UiStyle.Rounded(new Rect(r.x + 8f, r.y + 9f, 5f, r.height - 18f), new Color(UiStyle.Gold.r, UiStyle.Gold.g, UiStyle.Gold.b, alpha), 2.5f);
            UiStyle.Print(new Rect(r.x + 18f, r.y + 6f, r.width - 30f, textH + 8f), text, style);
            const float dot = 10f, gap = 7f;
            float dotsW = StepCount * dot + (StepCount - 1) * gap;
            float dx = r.center.x - dotsW * 0.5f, dy = r.yMax - 22f;
            for (int i = 0; i < StepCount; i++)
            {
                var d = new Rect(dx + i * (dot + gap), dy, dot, dot);
                bool done = i < Step;
                bool now = i == Step;
                UiStyle.Rounded(d, done ? new Color(UiStyle.Mint.r, UiStyle.Mint.g, UiStyle.Mint.b, alpha)
                    : new Color(UiStyle.Paper.r, UiStyle.Paper.g, UiStyle.Paper.b, alpha), dot * 0.5f);
                UiStyle.Outline(d, ink, now ? 2.5f : 1.5f, dot * 0.5f);
            }
            skipStyle ??= UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.MiddleRight);
            skipStyle.normal.textColor = new Color(UiStyle.InkSoft.r, UiStyle.InkSoft.g, UiStyle.InkSoft.b, alpha);
            if (Step < StepCount) UiStyle.Print(new Rect(r.xMax - 134f, r.yMax - 26f, 120f, 20f), "{Pause} to skip", skipStyle);
            TutorialHints.GuideBottom = r.yMax;

            if (Camera.main == null) return;
            if ((Step == 2 || Step == 3) && Target != null) RingTarget(Camera.main, Target.transform.position, 1.4f);
            // Who to hit, or which way to turn to face it.
            else if (Step >= FightStep && Step < SkillStep && partner != null && !partner.IsPopped)
                RingTarget(Camera.main, partner.transform.position, partner.BodyRadius, ring: false);
        }

        /// <summary>
        /// A mint ring round the target, or a mint arrow at the screen's edge pointing to it, kept below the cards at
        /// the top. Mint, not gold: the golden jackpot cell has gold rings of its own.
        /// </summary>
        private void RingTarget(Camera cam, Vector3 world, float size, bool ring = true)
        {
            Color gold = new(UiStyle.Mint.r, UiStyle.Mint.g, UiStyle.Mint.b, alpha);
            Color ink = new(UiStyle.Ink.r, UiStyle.Ink.g, UiStyle.Ink.b, alpha);
            Vector3 sp = cam.WorldToScreenPoint(world);
            var centre = new Vector2(sp.x, Screen.height - sp.y);
            bool inView = sp.z > 0f && centre.x > 0f && centre.x < Screen.width && centre.y > 0f && centre.y < Screen.height;
            if (inView)
            {
                if (!ring) return;
                // About the cell's size on screen, never tiny.
                Vector3 edge = cam.WorldToScreenPoint(world + cam.transform.right * size);
                float radius = Mathf.Clamp(Mathf.Abs(edge.x - sp.x) * 1.25f, 34f, 260f);
                float pulse = 1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f);
                Circle(centre, radius * pulse + 2f, ink, 6f);
                Circle(centre, radius * pulse, gold, 4f);
                return;
            }
            // Off screen or behind: an arrow at the edge, pointing the way to turn.
            Vector2 dir = new Vector2(sp.x - Screen.width * 0.5f, (Screen.height - sp.y) - Screen.height * 0.5f);
            if (sp.z < 0f) dir = -dir;
            if (dir.sqrMagnitude < 1f) dir = Vector2.down;
            dir.Normalize();
            // Inside the screen less a margin, and below the goal and this card.
            float top = Mathf.Max(60f, TutorialHints.CardBottom + 40f);
            var safe = Rect.MinMaxRect(60f, top, Screen.width - 60f, Screen.height - 60f);
            Vector2 mid = safe.center;
            float t = Mathf.Min((safe.width * 0.5f) / Mathf.Max(0.001f, Mathf.Abs(dir.x)), (safe.height * 0.5f) / Mathf.Max(0.001f, Mathf.Abs(dir.y)));
            Vector2 tip = mid + dir * t;
            Vector2 side = new Vector2(-dir.y, dir.x);
            Vector2 a = tip - dir * 30f + side * 18f, b = tip - dir * 30f - side * 18f;
            UiStyle.Line(tip, a, ink, 9f);
            UiStyle.Line(tip, b, ink, 9f);
            UiStyle.Line(tip, a, gold, 5f);
            UiStyle.Line(tip, b, gold, 5f);
        }

        private static void Circle(Vector2 c, float r, Color colour, float width)
        {
            const int n = 40;
            Vector2 prev = c + new Vector2(r, 0f);
            for (int i = 1; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                Vector2 p = c + new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
                UiStyle.Line(prev, p, colour, width);
                prev = p;
            }
        }
    }
}
