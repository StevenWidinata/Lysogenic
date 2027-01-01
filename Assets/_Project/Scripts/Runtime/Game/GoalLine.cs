using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Game
{
    /// <summary>
    /// What to do next (Phase 22.4): one line in the top right that always says it, worked out from where the game
    /// is (find a cell, take the lungs, beat the dust keeper, get out). If you go a while without getting any closer,
    /// a hand-drawn arrow points the way, along the airways rather than through the walls, until you get there.
    /// </summary>
    public sealed class GoalLine : MonoBehaviour
    {
        public const string LungsZone = "Zone_Lungs";
        public const string BloodstreamZone = "Zone_Bloodstream";
        public const string HeartZone = "Zone_Heart";
        public const string StomachZone = "Zone_Stomach";
        public const string IntestinesZone = "Zone_Intestines";
        public const string LiverZone = "Zone_Liver";
        public const string KidneysZone = "Zone_Kidneys";
        public const string BrainZone = "Zone_Brain";

        /// <summary>Seconds without getting closer before the arrow shows (40 until 22.6c). Tests shorten it.</summary>
        public static float LostAfter = 20f;
        /// <summary>Seconds the arrow shows by itself whenever the goal changes (Phase 22.6c), lost or not.</summary>
        public const float IntroSeconds = 15f;
        /// <summary>The bottom of the goal plate on screen (0 when it's not up), so the hint card can sit under it.</summary>
        public static float PlateBottom { get; private set; }
        /// <summary>Closer than this, the arrow isn't needed (and goes once you arrive).</summary>
        public const float NearEnough = 8f;
        /// <summary>How much closer counts as getting somewhere, metres.</summary>
        public const float Closer = 5f;
        /// <summary>How far along the route the arrow points, metres.</summary>
        public const float Ahead = 9f;

        [SerializeField] private GameSession session;
        [SerializeField] private SwimController swimmer;
        [SerializeField] private DockingController docker;

        private RouteMap map;
        private string mapZone;
        private string key;
        private float clock, best, routeAt = -1f, alpha, shownAt = -10f, introUntil = -1f;
        private string introId;
        private bool introPointing;
        private List<Vector3> route = new();
        private GUIStyle textStyle, handStyle;

        public static GoalLine Current { get; private set; }
        public SwimController Swimmer => swimmer;

        /// <summary>The goal's id ("first-cell", "take-lungs", "dust-keeper", "hold-on", "way-out", ...), or null.</summary>
        public string Id { get; private set; }
        /// <summary>The line as written, with its controls filled in.</summary>
        public string Text => raw == null ? null : Prompts.Fill(raw);
        private string raw;
        /// <summary>Where the goal is, if it's somewhere.</summary>
        public Vector3? Target { get; private set; }
        /// <summary>The arrow is up: you've gone a while without getting closer.</summary>
        public bool Pointing { get; private set; }
        /// <summary>The point the arrow is showing, a few metres along the way.</summary>
        public Vector3 Waypoint { get; private set; }
        /// <summary>Where the arrow is drawn, in GUI coordinates (y down), and whether it's the point itself on screen.</summary>
        public Vector2 ArrowScreen { get; private set; }
        public bool WaypointOnScreen { get; private set; }
        /// <summary>The line can be seen right now.</summary>
        public bool Visible => raw != null && alpha > 0.5f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            LostAfter = 20f;
            PlateBottom = 0f;
        }

        public void Configure(GameSession gameSession, SwimController swim, DockingController dock)
        {
            session = gameSession;
            swimmer = swim;
            docker = dock;
        }

        private void OnEnable() => Current = this;

        private void Awake()
        {
            // ?lost=5 in the page's address shows the arrow after 5 s instead of 40 (playtests and screenshots).
            string url = Application.absoluteURL ?? "";
            System.Text.RegularExpressions.Match m = System.Text.RegularExpressions.Regex.Match(url, @"[?&]lost=([0-9.]+)");
            if (m.Success && float.TryParse(m.Groups[1].Value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float s)) LostAfter = Mathf.Max(1f, s);
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private bool Hidden =>
            session == null || session.State != GameSession.Mode.Playing || swimmer == null || !swimmer.isActiveAndEnabled
            || (BreathedIn.Current != null && BreathedIn.Current.Riding);

        private void Update()
        {
            if (Hidden)
            {
                alpha = 0f;
                Pointing = false;
                clock = Time.time;
                return;
            }
            Decide(out string id, out string text, out Vector3? target, out int count);
            MainText = text;
            // A favour you follow, in its own organ, unless the organ has something more pressing to say (Phase 39).
            if (!Pressing(id) && FavourRunner.Current != null && FavourRunner.Current.Goal(out string favour, out string asks, out Vector3? where, out int done))
                (id, text, target, count) = (favour, asks, where, done);
            if (id != Id) shownAt = Time.unscaledTime;
            Id = id;
            raw = text;
            Target = target;
            Track(id, count);
            alpha = Mathf.MoveTowards(alpha, raw != null && session.Fade < 0.5f ? 1f : 0f, Time.unscaledDeltaTime * 3f);
        }

        private void LateUpdate()
        {
            if (!Pointing || Camera.main == null) return;
            Project(Camera.main, Waypoint);
        }

        /// <summary>The main goal, whatever the line is showing.</summary>
        public string MainText { get; private set; }

        /// <summary>A finale, a boss in front of you, or acid at your heels: favours can wait.</summary>
        private static bool Pressing(string id) => Finale.Running || FavourRunner.BossFight || id is "hold-on" or "sneeze" or "acid-inside" or "acid-covered" or "acid";

        // ---- What to do next ----

        private void Decide(out string id, out string text, out Vector3? target, out int count)
        {
            id = null;
            text = null;
            target = null;
            count = 0;
            Vector3 at = swimmer.transform.position;
            LungsCough cough = LungsCough.Current;
            string zone = session.ZoneName;

            if (zone == LungsZone && cough != null)
            {
                if (cough.State == LungsCough.Phase.Warning || cough.State == LungsCough.Phase.Coughing)
                {
                    id = "hold-on";
                    text = "Hold on to a wall: the host is going to cough.";
                    return;
                }
                SneezeRun sneeze = SneezeRun.Current;
                if (sneeze != null && sneeze.IsBusy)
                {
                    id = "sneeze";
                    text = sneeze.State == SneezeRun.Phase.Inhale ? "Here it comes. Get to the middle of the airway." : "Swim up with the sneeze, round the mucus, and out of the throat!";
                    target = sneeze.Trachea.Path.Evaluate(0f).Position;
                    return;
                }
                if (sneeze != null && sneeze.State == SneezeRun.Phase.Tickling)
                {
                    id = "tickle";
                    text = $"The whole body is yours. Make the host sneeze: touch the ticklish spots ({sneeze.Touched} of {SneezeMath.Spots}).";
                    count = sneeze.Touched;
                    target = sneeze.NextSpot;
                    return;
                }
                if (session.IsOrganFinished("Lungs"))
                {
                    id = "way-out";
                    text = "The lungs are yours. Leave for the bloodstream, off the right air sacs.";
                    target = GatePosition(BloodstreamZone);
                    return;
                }
                if (cough.WaitingForBoss && DustKeeper.Current != null)
                {
                    id = "dust-keeper";
                    text = "Beat the dust keeper. It's in its own air sac, off the right air sacs. The lungs can't be yours while it's there.";
                    target = DustKeeper.Current.transform.position;
                    return;
                }
                Zone lungs = Zone.At(cough.transform.position);
                if (lungs == null) return;
                int need = GoalMath.CellsNeeded(lungs.CellCount, cough.Threshold);
                int have = GoalMath.CellsHave(lungs.InfectedShare, lungs.CellCount);
                count = have;
                if (PlayerSpecies.BuildsColonies)
                {
                    id = "take-lungs";
                    text = $"Take the lungs: {have} of {need}. Plant colonies on the walls ({{Dock}}).";
                    return;
                }
                HostCell next = NearestOpenCell(lungs, at, out bool fits);
                // A spike you've grown but aren't wearing fits better than the one you have on: swap first.
                RestingCell rest = null;
                HostCell other = fits ? NeedsSwap(lungs, at, ref next, out rest) : null;
                // A jackpot is a bonus that doesn't count towards the lungs: being inside one isn't the first cell.
                bool inCountedCell = docker != null && docker.IsInside && docker.Cell != null && !docker.Cell.IsJackpot;
                if (lungs.TakenCount == 0 && !inCountedCell)
                {
                    id = "first-cell";
                    text = "Find a cell your spike fits, and get inside.";
                    if (next != null) target = next.transform.position;
                    return;
                }
                if (other != null)
                {
                    id = "swap-spike";
                    text = $"Take the lungs: {have} of {need} cells. Swap to your {other.Type.receptor} spike in a resting cell ({{SwapSpike}}).";
                    target = rest.Door.position;
                    return;
                }
                id = "take-lungs";
                text = fits || next == null
                    ? $"Take the lungs: {have} of {need} cells."
                    : $"Take the lungs: {have} of {need} cells. The cells left need another spike shape: grow one inside a cell ({{Mutate}}).";
                if (next != null && fits) target = next.transform.position;
                return;
            }

            if (zone == HeartZone && HeartRoute.Current != null)
            {
                Pacekeeper boss = Pacekeeper.Current;
                if (boss != null && !boss.IsBeaten && boss.PlayerInArena)
                {
                    id = Pacekeeper.Id;
                    text = "Beat the Pacekeeper. It strikes on the big thump: listen, then dash ({Dash}). Hit its nucleus while it glows.";
                    target = boss.transform.position;
                    return;
                }
                HeartPart part = HeartRoute.Current.PartAt(at);
                target = HeartRoute.Current.NextFrom(part);
                HeartRun run = HeartRun.Current;
                if (session.IsOrganFinished(BodyAtlas.Heart))
                {
                    id = "heart-taken";
                    text = "The heart is yours. Leave by the aorta when you like.";
                    return;
                }
                if (run != null && run.State == HeartRun.Phase.WaitingForBoss && boss != null)
                {
                    // 25.4: enough cells, but the Pacekeeper is still at it.
                    id = "find-pacekeeper";
                    text = "Enough of the heart is yours. Beat the Pacekeeper: its room is under the left ventricle.";
                    if (part == HeartPart.LeftVentricle) target = boss.ArenaCentre;
                    return;
                }
                if (run != null && run.State == HeartRun.Phase.Ready)
                {
                    id = "heart-run-ready";
                    text = "The heart is making its last stand. Go out by the aorta and come back in: the run starts in the right atrium.";
                    return;
                }
                if (run != null && run.State == HeartRun.Phase.Running)
                {
                    id = "heart-run";
                    text = part == HeartPart.LungVessel ? "Halfway. Get your breath back: the count starts again in the left atrium."
                        : "Four chambers, one beat. Be at the valve when the count runs out, and go.";
                    return;
                }
                // 25.1: the way through, a part at a time.
                id = "heart-" + part;
                text = GoalMath.HeartText(part);
                Zone heartZone = Zone.At(HeartRoute.Current.transform.position);
                if (run != null && heartZone != null && heartZone.TakenCount > 0)
                {
                    int needed = GoalMath.CellsNeeded(heartZone.CellCount, run.Threshold);
                    count = GoalMath.CellsHave(heartZone.InfectedShare, heartZone.CellCount);
                    text = $"Take the heart: {count} of {needed} cells. {text}";
                }
                return;
            }

            if (zone == BrainZone && BrainRoute.Current != null)
            {
                Pruner pruner = Pruner.Current;
                if (pruner != null && !pruner.IsBeaten && pruner.InArena(at))
                {
                    id = Pruner.Id;
                    text = "Beat the Pruner. When it fires a pattern, tap {Dock} the same way. Hit its nucleus while it glows.";
                    return;
                }
                BrainRoute nerves = BrainRoute.Current;
                BrainPart brain = nerves.PartAt(at);
                BrainRun escape = BrainRun.Current;
                target = nerves.NextFrom(at);
                HideRun hide = HideRun.Current;
                if (hide != null && hide.State == HideRun.Phase.Running)
                {
                    bool there = brain == BrainPart.Hippocampus;
                    id = there ? "old-neuron" : "hide";
                    text = there ? "Stay by the old neuron, out of the beams, until you're asleep."
                        : "One last search. Keep out of the beams, and get to the old neuron in the hippocampus.";
                    // Round by the cortex: the perforant path leads down to it.
                    target = there ? hide.Bed : nerves.RoundFrom(at);
                    return;
                }
                if (hide != null && hide.State == HideRun.Phase.Ready)
                {
                    if (hide.TimesFound > 0 && brain == BrainPart.AreaPostrema)
                    {
                        id = "hide-again";
                        text = "They found you. Get ready: they're about to look again.";
                        target = null;
                        return;
                    }
                    id = "hide-ready";
                    text = "The whole body is yours, and it hardly knows. Go out by the great sinus and come back in to settle down for good.";
                    return;
                }
                if (session.IsOrganFinished(BodyAtlas.Brain))
                {
                    id = "brain-taken";
                    text = "The brain is yours. Leave by the great sinus when you like.";
                    return;
                }
                if (escape != null && escape.State == BrainRun.Phase.Running)
                {
                    if (escape.IsOpen)
                    {
                        id = "barrier-open";
                        text = "The barrier's down. Swim out to the great sinus!";
                        return;
                    }
                    if (escape.Spark > 0f && nerves.ByTheBarrier(at))
                    {
                        id = "barrier-spark";
                        text = "Touch the barrier while your spark lasts. Keep away from the microglia: they snip at it.";
                        target = escape.BarrierAt;
                        return;
                    }
                    id = "barrier-round";
                    text = "The barrier's shut. Ride the signals round by the hippocampus and the thalamus, and bring a spark back here.";
                    target = nerves.RoundFrom(at);
                    return;
                }
                if (escape != null && escape.State == BrainRun.Phase.Ready)
                {
                    id = "brain-run-ready";
                    text = "The host's head is throbbing. Go to the cortex, and be ready to break out.";
                    if (brain == BrainPart.Cortex) target = nerves.Chamber(BrainPart.Cortex).transform.position;
                    return;
                }
                if (escape != null && escape.State == BrainRun.Phase.WaitingForBoss && pruner != null)
                {
                    id = "find-pruner";
                    text = "Enough of the brain is yours. Beat the Pruner: its room is over the cortex.";
                    if (brain == BrainPart.Cortex) target = pruner.ArenaCentre;
                    return;
                }
                id = "brain-" + brain;
                text = GoalMath.BrainText(brain);
                Zone brainZone = Zone.At(nerves.Chamber(BrainPart.Cortex).transform.position);
                if (escape != null && brainZone != null && brainZone.TakenCount > 0)
                {
                    count = GoalMath.CellsHave(brainZone.InfectedShare, brainZone.CellCount);
                    text = $"Take the brain: {count} of {GoalMath.CellsNeeded(brainZone.CellCount, escape.Threshold)} cells. {text}";
                }
                return;
            }

            if (zone == KidneysZone && KidneyRoute.Current != null)
            {
                Sifter sifter = Sifter.Current;
                if (sifter != null && !sifter.IsBeaten && sifter.InArena(at))
                {
                    id = Sifter.Id;
                    text = "Beat the Sifter. The rings over its head show what size to be for each wave. Hit its nucleus while it glows.";
                    return;
                }
                KidneyRoute nephron = KidneyRoute.Current;
                KidneyPart kidney = nephron.PartAt(at);
                KidneyRun chase = KidneyRun.Current;
                target = nephron.NextFrom(at);
                if (session.IsOrganFinished(BodyAtlas.Kidneys))
                {
                    id = "kidneys-taken";
                    text = "The kidneys are yours. Leave by the renal vein when you like.";
                    return;
                }
                if (chase != null && chase.State == KidneyRun.Phase.Running)
                {
                    id = "kidney-run";
                    text = "Swim! Get back into the blood ahead of the flood. Every filter wants the other size from the last.";
                    return;
                }
                if (chase != null && chase.State == KidneyRun.Phase.Ready)
                {
                    id = "kidney-run-ready";
                    text = "The host is thirsty. Go back to the glomerulus, where the blood comes in, and be ready to swim.";
                    target = nephron.BackFrom(at);
                    return;
                }
                if (chase != null && chase.State == KidneyRun.Phase.WaitingForBoss && sifter != null)
                {
                    id = "find-sifter";
                    text = "Enough of the kidneys is yours. Beat the Sifter: its room is under the glomerulus.";
                    target = kidney == KidneyPart.Glomerulus ? sifter.ArenaCentre : nephron.BackFrom(at);
                    return;
                }
                id = "kidney-" + kidney;
                text = GoalMath.KidneyText(kidney);
                Zone kidneyZone = Zone.At(nephron.Chamber(KidneyPart.Glomerulus).transform.position);
                if (chase != null && kidneyZone != null && kidneyZone.TakenCount > 0)
                {
                    count = GoalMath.CellsHave(kidneyZone.InfectedShare, kidneyZone.CellCount);
                    text = $"Take the kidneys: {count} of {GoalMath.CellsNeeded(kidneyZone.CellCount, chase.Threshold)} cells. {text}";
                }
                return;
            }

            if (zone == LiverZone && LiverRoute.Current != null)
            {
                Inspector inspector = Inspector.Current;
                if (inspector != null && !inspector.IsBeaten && inspector.InArena(at))
                {
                    id = Inspector.Id;
                    text = "Beat the Inspector. Dress as the food over its head before it looks. Hit its nucleus while it glows.";
                    return;
                }
                LiverRoute through = LiverRoute.Current;
                LiverPart liver = through.PartAt(at);
                LiverRun dose = LiverRun.Current;
                if (session.IsOrganFinished(BodyAtlas.Liver))
                {
                    id = "liver-taken";
                    text = "The liver is yours. Leave by the central vein when you like.";
                    target = through.NextFrom(at);
                    return;
                }
                if (dose != null && dose.Next != null)
                {
                    string food = FoodCoatMath.Name(dose.Next.Wants);
                    id = dose.State == LiverRun.Phase.Running ? "liver-run" : "liver-run-again";
                    text = dose.State != LiverRun.Phase.Running ? $"The medicine won that round. Bring {food} to the store in the {GoalMath.StorePlace(dose.Next.Part)}, and it starts again."
                        : FoodCoat.Worn == dose.Next.Wants ? $"Take the {food} to the enzyme store in the {GoalMath.StorePlace(dose.Next.Part)}. Mind the beads."
                        : $"The store in the {GoalMath.StorePlace(dose.Next.Part)} breaks medicine down, but it needs {food}. Swim into some.";
                    count = dose.Fed;
                    target = dose.Target(at);
                    return;
                }
                if (dose != null && dose.State == LiverRun.Phase.Ready)
                {
                    id = "liver-run-ready";
                    text = "Medicine is on its way. Meet it where the blood comes in: the portal vein.";
                    target = through.Toward(LiverPart.PortalVein, at, false);
                    return;
                }
                if (dose != null && dose.State == LiverRun.Phase.WaitingForBoss && inspector != null)
                {
                    id = "find-inspector";
                    text = "Enough of the liver is yours. Beat the Inspector: its room is off the lobule.";
                    target = liver == LiverPart.Lobule ? inspector.ArenaCentre : through.Toward(LiverPart.Lobule, at, false);
                    return;
                }
                id = "liver-" + liver;
                text = GoalMath.LiverText(liver);
                Zone liverZone = Zone.At(through.Chamber(LiverPart.Lobule).transform.position);
                if (dose != null && liverZone != null && liverZone.TakenCount > 0)
                {
                    count = GoalMath.CellsHave(liverZone.InfectedShare, liverZone.CellCount);
                    text = $"Take the liver: {count} of {GoalMath.CellsNeeded(liverZone.CellCount, dose.Threshold)} cells. {text}";
                }
                target = LiverRoute.Current.NextFrom(at);
                return;
            }

            if (zone == IntestinesZone && GutRoute.Current != null)
            {
                Gardener gardener = Gardener.Current;
                if (gardener != null && !gardener.IsBeaten && gardener.InArena(at))
                {
                    id = Gardener.Id;
                    text = "Beat the Gardener. When it swells, hide among the Squatters. Hit its nucleus while it glows.";
                    return;
                }
                GutRoute way = GutRoute.Current;
                GutPart gut = way.PartAt(at);
                GutRun run = GutRun.Current;
                if (session.IsOrganFinished(BodyAtlas.Intestines))
                {
                    id = "gut-taken";
                    text = "The intestines are yours. Leave by the sigmoid when you like.";
                    target = way.NextFrom(at);
                    return;
                }
                if (run != null && run.Next != null)
                {
                    GutCrowd patch = run.Next;
                    id = run.State == GutRun.Phase.Running ? "gut-run" : "gut-run-again";
                    text = run.State == GutRun.Phase.Running ? "Bring the phages to the Locals' patches, all the way along the large intestine, before the time is up."
                        : "The Locals held on. Go back to the nearest patch they still have, and it starts again.";
                    count = run.Won;
                    GutPart there = way.PartAt(patch.transform.position);
                    target = gut == there ? patch.transform.position + patch.transform.up * 3f : way.Toward(there, at);
                    return;
                }
                if (run != null && run.State == GutRun.Phase.Ready)
                {
                    id = "gut-run-ready";
                    text = "Nobody keeps the bacteria in order now. Go to the cecum, then turn the large intestine against its lining.";
                    target = way.Toward(GutPart.Cecum, at);
                    return;
                }
                if (run != null && run.State == GutRun.Phase.WaitingForBoss && gardener != null)
                {
                    id = "find-gardener";
                    text = "Enough of the gut is yours. Beat the Gardener: its crypt is off the ileum.";
                    target = gut == GutPart.Ileum ? gardener.ArenaCentre : way.Toward(GutPart.Ileum, at);
                    return;
                }
                id = "gut-" + gut;
                text = GoalMath.GutText(gut);
                target = way.NextFrom(at);
                Zone gutZone = Zone.At(way.Chamber(GutPart.Duodenum).transform.position);
                if (run != null && gutZone != null && gutZone.TakenCount > 0)
                {
                    count = GoalMath.CellsHave(gutZone.InfectedShare, gutZone.CellCount);
                    text = $"Take the intestines: {count} of {GoalMath.CellsNeeded(gutZone.CellCount, run.Threshold)} cells. {text}";
                }
                return;
            }

            if (zone == StomachZone && StomachRoute.Current != null)
            {
                AcidTide acid = AcidTide.Current;
                Grumbler grumbler = Grumbler.Current;
                if (grumbler != null && !grumbler.IsBeaten && grumbler.InArena(at))
                {
                    id = Grumbler.Id;
                    text = "Beat the Grumbler. When it swells, the acid comes up: climb. Hit its nucleus while it glows.";
                    return;
                }
                StomachRun meal = StomachRun.Current;
                if (session.IsOrganFinished(BodyAtlas.Stomach))
                {
                    id = "stomach-taken";
                    text = "The stomach is yours. Leave from the fundus, at the top, when you like.";
                    target = StomachRoute.Current.WayOut;
                    return;
                }
                if (meal != null && meal.State == StomachRun.Phase.Running)
                {
                    id = "stomach-run";
                    text = "Up! Through the body to the fundus and out, before the flood gets there. Go round the food.";
                    target = StomachRoute.Current.UpFrom(StomachRoute.Current.PartAt(at), at);
                    return;
                }
                if (meal != null && meal.State == StomachRun.Phase.Ready)
                {
                    id = "stomach-run-ready";
                    text = "The stomach is empty, and the next meal is a big one. Go down to the antrum, then race the flood to the top.";
                    target = StomachRoute.Current.Chamber(StomachPart.Antrum).transform.position;
                    return;
                }
                if (docker != null && docker.IsInside && acid != null && at.y < acid.High && (acid.Flooding || at.y < acid.Level))
                {
                    id = "acid-inside";
                    text = "The acid can't get in here. Stay in the cell until it drains.";
                    return;
                }
                bool inReach = acid != null && at.y < acid.High && (acid.Flooding || at.y < acid.Level);
                if (inReach && MucusCoat.Covers(at))
                {
                    id = "acid-covered";
                    text = "The mucus covers you. Hold on to the wall until the acid drains.";
                    target = MucusCoat.Nearest(at).transform.position;
                    return;
                }
                if (inReach)
                {
                    id = "acid";
                    text = "The acid is coming up. Climb, ride a crumb ({Dock}), or hold on to the wall in a coat of mucus.";
                    target = StomachRoute.Current.SafetyFrom(at);
                    return;
                }
                if (meal != null && meal.State == StomachRun.Phase.WaitingForBoss && grumbler != null)
                {
                    id = "find-grumbler";
                    text = "Enough of the stomach is yours. Beat the Grumbler: its room is off the side of the body.";
                    target = grumbler.ArenaCentre;
                    return;
                }
                StomachPart part = StomachRoute.Current.PartAt(at);
                if (part == StomachPart.Body && acid != null && acid.Level > StomachRoute.Current.NextFrom(part).y)
                {
                    id = "acid-wait";
                    text = "The antrum below is full of acid. Wait up here until it drains.";
                    return;
                }
                id = "stomach-" + part;
                text = GoalMath.StomachText(part);
                target = StomachRoute.Current.NextFrom(part, at);
                Zone stomachZone = Zone.At(StomachRoute.Current.Chamber(StomachPart.Body).transform.position);
                if (meal != null && stomachZone != null && stomachZone.TakenCount > 0)
                {
                    int needed = GoalMath.CellsNeeded(stomachZone.CellCount, meal.Threshold);
                    count = GoalMath.CellsHave(stomachZone.InfectedShare, stomachZone.CellCount);
                    text = $"Take the stomach: {count} of {needed} cells. {text}";
                }
                return;
            }

            if (zone == BloodstreamZone)
            {
                if (!session.IsOrganFinished("Lungs"))
                {
                    id = "back-to-lungs";
                    text = "Go back to the lungs and take them.";
                    target = GatePosition(LungsZone);
                    return;
                }
                ZoneGate heart = Gate(HeartZone);
                if (heart != null && !heart.IsOpen)
                {
                    id = "grow";
                    text = $"Grow to level {heart.RequiresLevel} to open the way to the heart. You're level {Experience.Level}.";
                    count = Experience.Level;
                    target = heart.transform.position;
                    return;
                }
                if (SneezeRun.IsOpen(session) && !session.HasEnding(SneezeRun.EndingId))
                {
                    id = "to-the-sneeze";
                    text = "Every organ is yours, and the host's nose is itching. Go back to the lungs.";
                    target = GatePosition(LungsZone);
                    return;
                }
                if (HideRun.IsOpen(session) && !session.HasEnding(HideRun.EndingId))
                {
                    id = "to-the-hiding-place";
                    text = "Every organ is yours, and hardly anyone noticed. Go back to the brain, and settle down for good.";
                    target = GatePosition(BrainZone);
                    return;
                }
                if (session.IsOrganFinished(BodyAtlas.Brain))
                {
                    id = "end-of-slice";
                    text = "Every organ there is so far is yours. Go wherever you like.";
                    return;
                }
                if (session.IsOrganFinished(BodyAtlas.Kidneys))
                {
                    ZoneGate brainGate = Gate(BrainZone);
                    if (brainGate != null && !brainGate.IsOpen)
                    {
                        id = "grow";
                        text = $"Grow to level {brainGate.RequiresLevel} to open the way to the brain. You're level {Experience.Level}.";
                        count = Experience.Level;
                    }
                    else
                    {
                        id = "end-of-slice";
                        text = "The way to the brain is open.";
                    }
                    if (brainGate != null) target = brainGate.transform.position;
                    return;
                }
                if (session.IsOrganFinished(BodyAtlas.Liver))
                {
                    ZoneGate kidneyGate = Gate(KidneysZone);
                    if (kidneyGate != null && !kidneyGate.IsOpen)
                    {
                        id = "grow";
                        text = $"Grow to level {kidneyGate.RequiresLevel} to open the way to the kidneys. You're level {Experience.Level}.";
                        count = Experience.Level;
                    }
                    else
                    {
                        id = "end-of-slice";
                        text = "The way to the kidneys is open.";
                    }
                    if (kidneyGate != null) target = kidneyGate.transform.position;
                    return;
                }
                if (session.IsOrganFinished(BodyAtlas.Intestines))
                {
                    ZoneGate liverGate = Gate(LiverZone);
                    if (liverGate != null && !liverGate.IsOpen)
                    {
                        id = "grow";
                        text = $"Grow to level {liverGate.RequiresLevel} to open the way to the liver. You're level {Experience.Level}.";
                        count = Experience.Level;
                    }
                    else
                    {
                        id = "end-of-slice";
                        text = "The way to the liver is open.";
                    }
                    if (liverGate != null) target = liverGate.transform.position;
                    return;
                }
                if (session.IsOrganFinished(BodyAtlas.Stomach))
                {
                    ZoneGate gut = Gate(IntestinesZone);
                    if (gut != null && !gut.IsOpen)
                    {
                        id = "grow";
                        text = $"Grow to level {gut.RequiresLevel} to open the way to the intestines. You're level {Experience.Level}.";
                        count = Experience.Level;
                    }
                    else
                    {
                        id = "end-of-slice";
                        text = "The way to the intestines is open.";
                    }
                    if (gut != null) target = gut.transform.position;
                    return;
                }
                if (session.IsOrganFinished(BodyAtlas.Heart))
                {
                    ZoneGate stomach = Gate(StomachZone);
                    if (stomach != null && !stomach.IsOpen)
                    {
                        id = "grow";
                        text = $"Grow to level {stomach.RequiresLevel} to open the way to the stomach. You're level {Experience.Level}.";
                        count = Experience.Level;
                    }
                    else
                    {
                        id = "end-of-slice";
                        text = "The way to the stomach is open.";
                    }
                    if (stomach != null) target = stomach.transform.position;
                    return;
                }
                id = "end-of-slice";
                text = heart != null && heart.LeadsSomewhere
                    ? "The way to the heart is open."
                    : "The heart isn't in this build yet. That's as far as it goes for now.";
                if (heart != null && heart.LeadsSomewhere) target = heart.transform.position;
            }
        }

        /// <summary>The nearest healthy cell you could get into (one you can open alone, if there is one).</summary>
        private HostCell NearestOpenCell(Zone zone, Vector3 at, out bool fits)
        {
            HostCell alone = null, any = null, other = null;
            float da = float.MaxValue, dn = float.MaxValue, dother = float.MaxValue;
            foreach (HostCell c in HostCell.Cells)
            {
                if (c.Zone != zone || c.IsJackpot || c.State != HostCell.CellState.Healthy || c.Type == null) continue;
                float d = (c.transform.position - at).sqrMagnitude;
                if (!Fits(c.Type.receptor))
                {
                    if (d < dother) { dother = d; other = c; }
                    continue;
                }
                if (d < dn) { dn = d; any = c; }
                if (c.VirionsNeeded <= 1 && d < da) { da = d; alone = c; }
            }
            fits = any != null;
            return alone ?? any ?? other;
        }

        /// <summary>The spike it last told you to swap to.</summary>
        private ReceptorShape? advised;

        /// <summary>
        /// The cell worth swapping spikes for, with the resting cell to do it in, or null if the spike you're wearing will
        /// do: there's a cell for it you can open alone, no farther than going to rest and on to the other one.
        /// </summary>
        private HostCell NeedsSwap(Zone zone, Vector3 at, ref HostCell next, out RestingCell rest)
        {
            rest = null;
            if (docker == null || docker.State != DockingController.Phase.None || PlayerSpecies.CurrentId == SpeciesCatalog.ShapeShifter || GutCrowd.HasGene) return null;
            float restAway = float.MaxValue;
            foreach (RestingCell r in RestingCell.All)
            {
                if (r.Door == null || r.gameObject.scene != zone.gameObject.scene) continue;
                float d = Vector3.Distance(r.Door.position, at);
                if (d < restAway) { restAway = d; rest = r; }
            }
            if (rest == null) return null;
            HostCell worn = null, other = null;
            float dWorn = float.MaxValue, dOther = float.MaxValue;
            foreach (HostCell c in HostCell.Cells)
            {
                if (c.Zone != zone || c.IsJackpot || c.State != HostCell.CellState.Healthy || c.Type == null || c.VirionsNeeded > 1) continue;
                bool wearing = c.Type.receptor == docker.Spike;
                if (!wearing && !Fits(c.Type.receptor)) continue;
                float d = Vector3.Distance(c.transform.position, wearing ? at : rest.Door.position);
                if (wearing && d < dWorn) { dWorn = d; worn = c; }
                else if (!wearing && d < dOther) { dOther = d; other = c; }
            }
            if (other != null && (worn == null || GoalMath.WorthSwapping(restAway + dOther, dWorn, saying: advised == other.Type.receptor, done: advised == docker.Spike)))
            {
                advised = other.Type.receptor;
                return other;
            }
            // No swap: point at a cell for the spike you're wearing.
            if (worn != null) next = worn;
            return null;
        }

        /// <summary>You've grown a spike for this receptor (worn or not).</summary>
        private bool Fits(ReceptorShape receptor) => GutCrowd.HasGene || Genome.HasSpike(receptor) || (docker != null && docker.Spike == receptor);

        private static ZoneGate Gate(string zone)
        {
            foreach (ZoneGate g in FindObjectsByType<ZoneGate>(FindObjectsSortMode.None))
                if (g.TargetZone == zone) return g;
            return null;
        }

        private static Vector3? GatePosition(string zone)
        {
            ZoneGate g = Gate(zone);
            return g != null ? g.transform.position : null;
        }

        // ---- Lost? ----

        private void Track(string id, int count)
        {
            Vector3 at = swimmer.transform.position;
            string now = id + "|" + count;
            float dist = Target.HasValue ? Vector3.Distance(at, Target.Value) : 0f;
            if (now != key)
            {
                // Something happened: a new goal, or a step along this one. A new goal shows its arrow for a while.
                if (id != introId)
                {
                    introId = id;
                    introUntil = Time.time + IntroSeconds;
                }
                introPointing = false;
                key = now;
                clock = Time.time;
                best = dist;
                Pointing = false;
                return;
            }
            // The guided start (22.6b) points the way itself, so the goal's arrow waits until it's done.
            if (!Target.HasValue || (docker != null && docker.IsBusy) || GuidedStart.Active)
            {
                clock = Time.time;
                best = dist;
                Pointing = false;
                return;
            }
            bool intro = Time.time < introUntil;
            if (Pointing)
            {
                if (dist < NearEnough || (introPointing && !intro))
                {
                    Pointing = false;
                    introPointing = false;
                    clock = Time.time;
                    best = dist;
                }
                else UpdateWay(at);
                return;
            }
            if (intro && dist >= NearEnough)
            {
                Pointing = true;
                introPointing = true;
                routeAt = -1f;
                UpdateWay(at);
                return;
            }
            if (dist < best - Closer || dist < NearEnough)
            {
                best = Mathf.Min(best, dist);
                clock = Time.time;
                return;
            }
            if (Time.time - clock >= LostAfter)
            {
                Pointing = true;
                introPointing = false;
                routeAt = -1f;
                UpdateWay(at);
            }
        }

        private void UpdateWay(Vector3 at)
        {
            if (Time.time - routeAt < 0.25f) return;
            routeAt = Time.time;
            string zone = session.ZoneName;
            if (map == null || mapZone != zone)
            {
                map = RouteMap.FromScene(SceneManager.GetSceneByName(zone));
                mapZone = zone;
            }
            route = map.Route(at, Target.Value);
            Waypoint = route.Count > 1 ? RouteMap.PointAlong(route, Ahead) : Target.Value;
        }

        /// <summary>Where on screen the arrow goes: on the point if it's in view, else at the edge towards it.</summary>
        private void Project(Camera cam, Vector3 point)
        {
            Vector3 sp = cam.WorldToScreenPoint(point);
            var gui = new Vector2(sp.x, Screen.height - sp.y);
            const float inset = 72f;
            // Below the goal plate and the hint card at the top centre.
            float top = Mathf.Max(inset + 40f, TutorialHints.CardBottom + 36f, PlateBottom + 36f);
            var safe = Rect.MinMaxRect(inset, top, Screen.width - inset, Screen.height - inset - 80f);
            if (sp.z > 0f && safe.Contains(gui))
            {
                WaypointOnScreen = true;
                ArrowScreen = gui;
                return;
            }
            WaypointOnScreen = false;
            Vector2 centre = new(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dir = gui - centre;
            if (sp.z < 0f) dir = -dir;
            if (dir.sqrMagnitude < 1f) dir = Vector2.down;
            dir.Normalize();
            float tx = dir.x != 0f ? (safe.width * 0.5f) / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = dir.y != 0f ? (safe.height * 0.5f) / Mathf.Abs(dir.y) : float.MaxValue;
            ArrowScreen = new Vector2(safe.center.x, safe.center.y) + dir * Mathf.Min(tx, ty);
        }

        // ---- Drawing ----

        private void OnGUI()
        {
            UiStyle.Begin();
            if (Event.current.type == EventType.Layout) PlateBottom = 0f;
            // The guided start says what to do itself: one thing to read at a time.
            if (raw == null || alpha <= 0.01f || Time.timeScale <= 0f || GuidedStart.Active) return;
            if (MutationScreen.Current != null && MutationScreen.Current.IsOpen) return;
            if (NotebookScreen.Current != null && NotebookScreen.Current.IsOpen) return;
            if (TalkScreen.Current != null && TalkScreen.Current.IsOpen) return;
            if (BodyMapScreen.Current != null && BodyMapScreen.Current.IsOpen) return;

            // Top centre and a size up (Phase 22.6c, the owner's playtest: the corner plate went unseen), under the
            // boss's bar when that's up; the hint and guide cards sit under it.
            textStyle ??= UiStyle.Label(UiStyle.Large, UiStyle.PlateText, TextAnchor.MiddleCenter, wrap: true);
            float top = Lysogenic.Dev.BossHud.BarUp ? Lysogenic.Dev.BossHud.Bottom : 14f;
            Lysogenic.Dev.PlatesHud.TopCard(Screen.width, Lysogenic.Dev.PlatesHud.Corner, 620f, ref top, out float x, out float w);
            string line = "<b>Goal:</b>  " + raw;
            float h = Mathf.Max(44f, textStyle.CalcHeight(new GUIContent(Prompts.Fill(line)), w - 40f) + 18f);
            // A new goal drops in once; nothing loops.
            float slide = 1f - Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - shownAt) / 0.35f));
            var r = new Rect(x, top - slide * 30f, w, h);
            PlateBottom = top + h;
            Color was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            UiStyle.Toast(r, UiStyle.Mint);
            UiStyle.Print(new Rect(r.x + 20f, r.y, r.width - 32f, r.height), line, textStyle);
            if (Pointing) Arrow();
            GUI.color = was;
        }

        /// <summary>A hand-drawn arrow at the screen's edge, or a ringed dot on the way itself, labelled like the chart.</summary>
        private void Arrow()
        {
            handStyle ??= UiStyle.Lettering(UiStyle.Large + 2, UiStyle.Ink, TextAnchor.MiddleCenter);
            Vector2 p = ArrowScreen;
            Color ink = UiStyle.Ink, paper = UiStyle.Paper;
            if (WaypointOnScreen)
            {
                UiStyle.Rounded(new Rect(p.x - 13f, p.y - 13f, 26f, 26f), paper, 13f);
                UiStyle.Outline(new Rect(p.x - 13f, p.y - 13f, 26f, 26f), ink, 3f, 13f);
                UiStyle.Rounded(new Rect(p.x - 4f, p.y - 4f, 8f, 8f), UiStyle.MintDark, 4f);
                UiStyle.Callout(new Vector2(p.x + 10f, p.y - 10f), new Vector2(p.x + 40f, p.y - 44f), "this way", ink, UiStyle.Large + 2);
                return;
            }
            Vector2 centre = new(Screen.width * 0.5f, Screen.height * 0.5f);
            Vector2 dir = (p - centre).normalized;
            Vector2 side = new(-dir.y, dir.x);
            // A paper disc with an ink ring under the arrow, so it reads on any tissue (the pale halo alone vanished on pink).
            const float R = 30f;
            var disc = new Rect(p.x - R, p.y - R, R * 2f, R * 2f);
            UiStyle.Rounded(disc, paper, R);
            UiStyle.Outline(disc, ink, 3f, R);
            Vector2 tip = p + dir * 17f, tail = p - dir * 17f;
            Vector2 l = tip - dir * 12f + side * 10f, rr = tip - dir * 12f - side * 10f;
            UiStyle.Line(tail, tip, ink, 4f);
            UiStyle.Line(l, tip, ink, 4f);
            UiStyle.Line(rr, tip, ink, 4f);
            Vector2 label = p - dir * (R + 26f);
            GUI.Label(new Rect(label.x - 50f, label.y - 14f, 100f, 28f), "this way", handStyle);
        }
    }

    /// <summary>The goal line's sums, kept apart so they can be tested.</summary>
    public static class GoalMath
    {
        /// <summary>Cells needed to reach a share of the organ (14 of the lungs' 23 at 60%).</summary>
        public static int CellsNeeded(int cells, float share) => Mathf.CeilToInt(cells * share - 1e-4f);

        /// <summary>How much nearer a cell must be to change the line's mind about which spike to wear, m.</summary>
        public const float ChangeMind = 15f;

        /// <summary>
        /// Is it worth swapping spikes for a cell <paramref name="toOther"/> m away (by way of a resting cell), with one
        /// for the spike you're wearing <paramref name="toWorn"/> m away? Whatever it said last gets the benefit of the
        /// doubt, both while it's <paramref name="saying"/> to swap and once you've <paramref name="done"/> it. Otherwise
        /// it would flicker, or have you swapping back and forth in the resting cell.
        /// </summary>
        public static bool WorthSwapping(float toOther, float toWorn, bool saying, bool done) =>
            toOther < toWorn + (done ? -ChangeMind : saying ? ChangeMind : 0f);

        /// <summary>How many cells' worth are taken, colonies counted as they count towards control.</summary>
        public static int CellsHave(float infectedShare, int cells) => Mathf.RoundToInt(infectedShare * cells);

        /// <summary>Where one of the finale's stores is, in words (28.4).</summary>
        public static string StorePlace(LiverPart part) => part switch { LiverPart.Lobule => "lobule", LiverPart.CentralVein => "central vein", _ => "portal vein" };

        /// <summary>What to do in each part of the brain (30.1).</summary>
        public static string BrainText(BrainPart part) => part switch
        {
            BrainPart.AreaPostrema => "The area postrema: the one leaky spot in the brain's wall. Catch a signal where the nerve begins: {Dock}.",
            BrainPart.SensoryTract => "The sensory tract. Signals only run one way, and they're faster than you.",
            BrainPart.Thalamus => "The thalamus passes every message on. The next nerve goes up to the cortex.",
            BrainPart.Radiation => "Up to the cortex. A signal hides you while you ride it.",
            BrainPart.Cortex => "The cortex, where the host does its thinking. The way out is by the bridging vein.",
            BrainPart.BridgingVein => "A bridging vein. No signals here, it's blood again: swim.",
            BrainPart.Sinus => "The great sinus, where the brain's blood drains away. The way out is ahead.",
            BrainPart.PerforantPath => "The perforant path, down to the hippocampus.",
            BrainPart.Hippocampus => "The hippocampus, where memories are made. The fornix leads back round to the thalamus.",
            _ => "The fornix, back round to the thalamus.",
        };

        /// <summary>What to do in each part of the kidneys (29.1).</summary>
        public static string KidneyText(KidneyPart part) => part switch
        {
            KidneyPart.Glomerulus => "The glomerulus: the kidneys filter the blood here. The way on is through the slits.",
            KidneyPart.Slits => "Only small things get through the slits. {SwapSpike} makes you small, then big.",
            KidneyPart.Capsule => "Bowman's capsule catches what the filter lets through. Follow it down.",
            KidneyPart.DescendingLimb => "Down the loop of Henle. Small things get carried along faster.",
            KidneyPart.LoopOfHenle => "The bottom of the loop. The way on is up the other side.",
            KidneyPart.AscendingLimb => "Up again. The flaps at the top only give to something big: {SwapSpike}.",
            KidneyPart.DistalTubule => "What the body keeps goes back to the blood, straight ahead. The rest goes down to the renal pelvis.",
            KidneyPart.Reabsorption => "One more set of slits, then you're back in the blood. Be small: {SwapSpike}.",
            KidneyPart.RenalVein => "The renal vein. The way out is ahead.",
            KidneyPart.CollectingDuct => "The collecting duct, down to where the urine gathers. The flaps want you big: {SwapSpike}.",
            _ => "The renal pelvis. It's a dead end for you, but a quiet one.",
        };

        /// <summary>What to do in each part of the liver (28.1).</summary>
        public static string LiverText(LiverPart part) => part switch
        {
            LiverPart.PortalVein => "The portal vein: all the blood from the gut comes in here. Go on between the liver's cells, either side.",
            LiverPart.Sinusoids => "The liver breaks down whatever stays put. Keep moving.",
            LiverPart.Lobule => "The lobule, in among the liver's cells. The way on is ahead; the gallbladder, below, is safe to rest in.",
            LiverPart.Venules => "On to the central vein. Don't stop here either.",
            LiverPart.CentralVein => "The central vein. Nothing breaks you down here, and the way out is ahead.",
            _ => "The gallbladder. Nothing breaks you down here. The way back is up the bile duct.",
        };

        /// <summary>What to do in each part of the intestines (27.1).</summary>
        public static string GutText(GutPart part) => part switch
        {
            GutPart.Duodenum => "The duodenum, the start of the small intestine. Go in: the gut squeezes the way food goes.",
            GutPart.Jejunum => "The small intestine. Swim ahead of a ring as it squeezes, and it pushes you along.",
            GutPart.Ileum => "The ileum. A tight valve leads on to the large intestine.",
            GutPart.Cecum => "The cecum, where the large intestine begins. The way on is up. The appendix hangs below, out of the current.",
            GutPart.Ascending => "The large intestine, going up. Ride the squeeze.",
            GutPart.Transverse => "The top of the large intestine. The way on is down the other side.",
            GutPart.Descending => "The large intestine, going down. Nearly there.",
            _ => "The sigmoid, the last bend. The way out is below you.",
        };

        /// <summary>What to do in each part of the stomach (26.1).</summary>
        public static string StomachText(StomachPart part) => part switch
        {
            StomachPart.Body => "The body of the stomach. The antrum is below: go down once the acid has drained.",
            StomachPart.Antrum => "The antrum, the lowest part. Get through to the pylorus before the next meal.",
            StomachPart.Pylorus => "The pylorus. The way on is up, along the lesser curve.",
            StomachPart.LesserCurve => "The lesser curve. Keep climbing: the top half stays dry.",
            _ => "The fundus, at the very top. The acid never gets here. The way out is above you.",
        };

        /// <summary>What to do in each part of the heart (25.1): which half of the beat its valve opens on.</summary>
        public static string HeartText(HeartPart part) => part switch
        {
            HeartPart.RightAtrium => "Right atrium. Its valve opens on the dub, the beat's second, softer thump. Go through with the blood.",
            HeartPart.RightVentricle => "Right ventricle. This valve opens on the lub, the big thump. Wait close to it, then dash ({Dash}) as it opens.",
            HeartPart.LungVessel => "A vessel through the lungs. Ride it round to the left side of the heart.",
            HeartPart.LeftAtrium => "Left atrium. Go through on the dub, like the first valve.",
            HeartPart.LeftVentricle => "Left ventricle. One valve left: dash ({Dash}) on the lub and you're out.",
            _ => "The aorta, the way out. It carries you back to the bloodstream.",
        };
    }
}
