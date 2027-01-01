using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.Game;
using Lysogenic.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only infection UI: the aiming dot, scan progress, the two docking meters, absorbing a food chest,
    /// a line when there's a new notebook page, and the page itself while you hold Tab (<see cref="Facts"/>). What each
    /// choice inside a cell does is spelled out only then too. The notebook is the game's <c>NotebookScreen</c>.
    /// </summary>
    public sealed class InfectionHud : MonoBehaviour
    {
        private static readonly Color Paper = UiStyle.Paper;
        private static readonly Color Ink = UiStyle.Ink;
        private static readonly Color Mint = UiStyle.Mint;
        private static readonly Color Plum = UiStyle.Hex(0xC4508A);

        [SerializeField] private Scanner scanner;
        [SerializeField] private DockingController docker;
        [SerializeField] private SwarmController swarm;
        [SerializeField] private float cardSeconds = 6f;

        private EncyclopediaEntry card, lookedAt;
        private float cardUntil;
        private GUIStyle text, title, small, centred, ink, inkSmall, noteStyle, centredWrap, moreStyle;

        public void Configure(Scanner scan, DockingController dock, SwarmController copies)
        {
            scanner = scan;
            docker = dock;
            swarm = copies;
        }

        private void OnEnable() => Encyclopedia.Learned += ShowCard;
        private void OnDisable() => Encyclopedia.Learned -= ShowCard;

        /// <summary>The page on screen: only while Tab is held.</summary>
        public EncyclopediaEntry Reading { get; private set; }

        private void ShowCard(EncyclopediaEntry entry)
        {
            card = entry;
            cardUntil = Time.unscaledTime + cardSeconds;
        }

        private void Update()
        {
            EncyclopediaEntry page = Page();
            Facts.Tick(page != null);
            Reading = Facts.Held ? page : null;
        }

        /// <summary>
        /// What Tab would show now: the page just found, else what you're looking at or the cell you're in, else the last
        /// one. Null if you're looking at something you haven't scanned.
        /// </summary>
        private EncyclopediaEntry Page()
        {
            if (docker == null) return null;
            // The page in your hands stays put until you look at something else.
            IScannable at = docker.State == DockingController.Phase.None ? (scanner != null ? scanner.Target : null) : docker.Cell;
            EncyclopediaEntry there = at != null ? at.Entry : null;
            bool moved = there != null && there != lookedAt;
            if (there != null) lookedAt = there;
            if (Reading != null && !moved) return Reading;
            if (card != null && Time.unscaledTime < cardUntil) return card;
            if (there != null) return Encyclopedia.IsKnown(there) ? there : null;
            if (card != null) return card;
            return Encyclopedia.Entries.Count > 0 ? Encyclopedia.Entries[Encyclopedia.Entries.Count - 1] : null;
        }

        private void OnGUI()
        {
            UiStyle.Begin();
            if (docker == null) return;
            if (GameSession.Current != null && GameSession.Current.State == GameSession.Mode.Title) return;
            MakeStyles();
            float cx = Screen.width * 0.5f, cy = Screen.height * 0.5f;

            switch (docker.State)
            {
                case DockingController.Phase.None when docker.IsAbsorbing:
                    AbsorbReadout();
                    break;
                case DockingController.Phase.None when docker.IsRestingInside:
                    RestingReadout();
                    break;
                case DockingController.Phase.None when docker.IsPlanting:
                    Banner(PlantingLine(), Screen.height - 90f);
                    Bar(new Rect((Screen.width - Mathf.Min(720f, Screen.width - 40f)) * 0.5f, Screen.height - 54f, Mathf.Min(720f, Screen.width - 40f), 6f), docker.PlantProgress, Mint);
                    break;
                case DockingController.Phase.None when docker.IsInColonyInside:
                    ColonyReadout();
                    break;
                case DockingController.Phase.None when docker.IsInColony:
                    break;
                case DockingController.Phase.None:
                    Reticle(cx, cy);
                    ScanReadout(cx, cy);
                    if (!string.IsNullOrEmpty(docker.Prompt)) Banner(docker.Prompt, Screen.height - 90f);
                    WakeAndSwarmHints();
                    break;
                case DockingController.Phase.Docking:
                    DockingReadout(cx);
                    break;
                case DockingController.Phase.Entering:
                case DockingController.Phase.Inside:
                    InsideChoice();
                    break;
            }

            ScrapeWarning();

            if (NotebookScreen.Current != null && NotebookScreen.Current.IsOpen) return;
            if (TalkScreen.Current != null && TalkScreen.Current.IsOpen) return;
            if (Reading != null) Card(Reading, new Rect(Screen.width - 376f, 130f, 360f, 250f));
            else if (Facts.Held) Note("Nothing known about this yet. Hold {Scan} to scan it.");
            else if (card != null && Time.unscaledTime < cardUntil) Note($"New: <b>{card.title}</b>. Hold {{Notebook}} to read it.");
        }

        /// <summary>One line in the top right, where the page shows while Tab is held.</summary>
        private void Note(string message)
        {
            float w = Mathf.Min(360f, Screen.width - 32f);
            float h = noteStyle.CalcHeight(new GUIContent(Prompts.Fill(message)), w - 28f) + 14f;
            var r = new Rect(Screen.width - w - 16f, 130f, w, h);
            UiStyle.PlateAt(r);
            UiStyle.Print(new Rect(r.x + 14f, r.y + 7f, r.width - 28f, r.height - 14f), message, noteStyle);
        }

        /// <summary>The hide-or-burst choice, with the alarm counting down. What each does in full while Tab is held.</summary>
        private void InsideChoice()
        {
            HostCell c = docker.Cell;
            if (c == null) return;
            float w = Mathf.Min(620f, Screen.width - 40f);
            float left = c.WarningTimeLeft;
            if (!Facts.Held)
            {
                bool other = Genome.Has(MutationTree.BlockSpike) || Genome.Has(MutationTree.StarSpike);
                Short(left >= 0f ? $"Inside the {c.ScanName.ToLowerInvariant()}. Its alarm goes out in <b>{left:0.0} s</b>." : $"Inside the {c.ScanName.ToLowerInvariant()}. Its alarm has gone out.",
                    $"{{Dock}} hide, quiet      {{Burst}} burst, loud: {c.CopiesOnBurst} copies      {{Mutate}} mutations ({Genome.Material})" + (other ? "      {SwapSpike} swap spike" : ""));
                return;
            }
            var box = new Rect((Screen.width - w) * 0.5f, Screen.height - 198f, w, 148f);
            UiStyle.PlateAt(box);
            string clock = left >= 0f
                ? $"The cell will warn its neighbours in <b>{left:0.0} s</b>."
                : "The cell has warned its neighbours.";
            UiStyle.Print(new Rect(box.x + 14f, box.y + 8f, box.width - 28f, 22f), $"Inside the {c.ScanName.ToLowerInvariant()}. {clock}", text);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 36f, box.width - 28f, 22f),
                left >= 0f ? "{Dock}  <b>Hide</b>   quiet: slip out, the cell sleeps and the warning never goes out. You can wake it later."
                           : "{Dock}  <b>Hide</b>   slip out, the cell sleeps. You can wake it later.", small);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 60f, box.width - 28f, 22f),
                $"{{Burst}}  <b>Burst</b>   loud: the cell pops into {c.CopiesOnBurst} copies of you, and a bigger alarm goes out.", small);
            bool anotherSpike = Genome.Has(MutationTree.BlockSpike) || Genome.Has(MutationTree.StarSpike);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 82f, box.width - 28f, 20f), anotherSpike
                ? $"{{SwapSpike}}  <b>Swap spike</b>   you're a <b>{docker.Spike}</b>. A fresh spike throws off antibodies that learned the old one."
                : $"You're a <b>{docker.Spike}</b>. Other spike shapes are mutations.", small);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 104f, box.width - 28f, 20f),
                $"{{Mutate}}  <b>Mutations</b>   {Genome.Material} genetic material to spend. Time stands still while you choose.", small);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 126f, box.width - 28f, 20f), "This is your respawn point until it bursts or is cleared.", small);
        }

        /// <summary>What's going on and the keys, in two lines above the skill and ultimate; Tab says more.</summary>
        private void Short(string what, string keys)
        {
            float w = Mathf.Min(620f, Screen.width - 40f);
            float h = centredWrap.CalcHeight(new GUIContent(Prompts.Fill(keys)), w - 28f);
            var box = new Rect((Screen.width - w) * 0.5f, Screen.height - 50f - (h + 36f), w, h + 36f);
            UiStyle.PlateAt(box);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 7f, box.width - 28f, 20f), what, text);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 7f, box.width - 28f, 20f), "{Notebook} more", moreStyle);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 29f, box.width - 28f, h), keys, centredWrap);
        }

        private void WakeAndSwarmHints()
        {
            var lines = new System.Collections.Generic.List<string>();
            if (docker.AimedSleeping != null) lines.Add("{Burst} wake this sleeping cell (it bursts)");
            if (docker.SleepingInZone > 0) lines.Add($"Hold {{Burst}}: wake all {docker.SleepingInZone} sleeping cells here at once");
            if (swarm != null && swarm.Count > 0)
            {
                string parts = $"Swarm {swarm.Count}";
                if (swarm.WaitingCount > 0) parts += $" ({swarm.WaitingCount} waiting as decoys)";
                if (swarm.BusyCount > 0) parts += $" ({swarm.BusyCount} on their way or docking)";
                lines.Add($"{parts}:  {{SwarmSend}} send one,  hold {{SwarmSend}} send all,  {{SwarmRecall}} recall");
            }
            if (lines.Count == 0 && docker.WakeAllProgress <= 0f) return;
            float h = 10f + lines.Count * 20f + (docker.WakeAllProgress > 0f ? 14f : 0f);
            // Above the attack and dodge readies in the bottom left.
            float w = docker.WakeAllProgress > 0f ? 200f : 0f;
            foreach (string l in lines) w = Mathf.Max(w, small.CalcSize(new GUIContent(Prompts.Fill(l))).x + 24f);
            // A line for a cell or a wall in the middle, when there's no room beside it, goes underneath.
            var r = new Rect(16f, Screen.height - h - (string.IsNullOrEmpty(docker.Prompt) || Screen.width > 1500f ? 46f : 96f), Mathf.Min(w, Screen.width - 32f), h);
            UiStyle.PlateAt(r);
            for (int i = 0; i < lines.Count; i++)
                UiStyle.Print(new Rect(r.x + 10f, r.y + 5f + i * 20f, r.width - 20f, 20f), lines[i], small);
            if (docker.WakeAllProgress > 0f) Bar(new Rect(r.x + 10f, r.yMax - 12f, r.width - 20f, 6f), docker.WakeAllProgress, Plum);
        }

        private void Reticle(float cx, float cy)
        {
            UiStyle.Rounded(new Rect(cx - 3f, cy - 3f, 6f, 6f), UiStyle.Plate, 3f);
            Fill(new Rect(cx - 2f, cy - 2f, 4f, 4f), Color.white);
        }

        private void ScanReadout(float cx, float cy)
        {
            IScannable target = scanner != null ? scanner.Target : null;
            // Nothing to read about while something is after you, unless you scan on purpose.
            if (target == null || (scanner.Progress <= 0f && (Fighting(target) || Hunted() || GuidedStart.Fighting))) return;
            // Once you know it, its name and page only show while Tab is held.
            if (Encyclopedia.IsKnown(target.Entry)) return;
            string line = Prompts.Fill($"{target.ScanName}   hold {{Scan}} to scan");
            // On a plate sized to the words: tissue behind it can be as light as the text.
            // To the right of the crosshair: the thing scanned stays in view in the middle, the virus below it.
            float tw = Mathf.Min(centred.CalcSize(new GUIContent(line)).x + 24f, 460f);
            var plate = new Rect(cx + 26f, cy - 13f, tw, 26f);
            UiStyle.PlateAt(plate);
            UiStyle.Print(plate, line, centred);
            if (scanner.Progress > 0f) Bar(new Rect(plate.x + 12f, plate.yMax + 6f, Mathf.Min(160f, tw - 24f), 6f), scanner.Progress, Mint);
        }

        private static bool Hunted()
        {
            foreach (ImmuneAgent a in ImmuneAgent.All) if (a.CanBeHit && a.IsAfterYou) return true;
            return false;
        }

        /// <summary>In the middle of a fight with it, so its name stays out of the way. Holding scan still shows it.</summary>
        private static bool Fighting(IScannable target) => target is ImmuneAgent a &&
            (a.IsWarning || a.IsStriking || a.IsRecovering || Time.time - a.LastHitAt < 2f);

        /// <summary>What planting is doing: a golden patch's rings, or the walls helping on the breath in (18.3).</summary>
        private string PlantingLine()
        {
            if (docker.IsGoldenPlanting)
                return docker.PlantRingsWentOut ? "<b>Missed a breath: the rings went out.</b> Keep holding {Dock} for the next breath in."
                    : docker.PlantOpenWide ? $"<b>Breathing in: hold on!</b>   ring {docker.PlantRingsLit + 1} of {JackpotMath.Rings}. Nothing notices you while you plant here."
                    : $"Golden patch: {docker.PlantRingsLit} of {JackpotMath.Rings} rings lit. Keep holding {{Dock}} through the next breath in.";
            return docker.PlantOpenWide
                ? "Planting a colony. Keep holding {Dock}.   <color=#ffe9a0><b>Breathing in: faster</b></color>"
                : "Planting a colony. Keep holding {Dock}.";
        }

        private void DockingReadout(float cx)
        {
            float y = Screen.height - 150f;
            var box = new Rect(cx - 190f, y, 380f, 104f);
            UiStyle.PlateAt(box);
            string fit = docker.Fits ? "<b>It fits.</b> Hold it there." : "Turn your spike to fit the receptor.";
            // A lung cell's ring open wide on the breath in (18.1).
            HostCell docking = docker.Cell;
            if (docking != null && docking.IsJackpot)
            {
                // A jackpot (18.2): a ring a held-fit breath in, three in a row.
                fit = docker.RingsWentOut ? "<b>Missed a breath: the rings went out.</b> Line up for the next breath in."
                    : docker.OpenWide ? (docker.Fits ? $"<b>Breathing in: hold it!</b>   ring {docker.RingsLit + 1} of {JackpotMath.Rings}" : "<b>Breathing in:</b> line your spike up now!")
                    : $"Jackpot: {docker.RingsLit} of {JackpotMath.Rings} rings lit. Line up and wait for the next breath in.";
            }
            else if (docker.IsBeatDock)
            {
                // A heart cell (25.2): what the last press did, for a moment, then what to do next.
                bool fresh = docker.LastBeatPress.HasValue && Time.time - docker.LastBeatPressAt < 0.7f;
                fit = fresh && docker.LastBeatPress == BeatPress.Hit ? $"<b>On the beat!</b>   {docker.BeatsLit} of {BeatMath.Presses}"
                    : fresh && docker.LastBeatPress == BeatPress.OffBeat ? "<b>Off the beat.</b> Press as the ring touches the socket."
                    : fresh && docker.LastBeatPress == BeatPress.NotFitting ? "<b>Not lined up.</b> Turn your spike first."
                    : docker.Fits ? $"<b>It fits.</b> Press {{Dock}} on the lub: {docker.BeatsLit} of {BeatMath.Presses}"
                    : fit;
            }
            else if (docker.Firing != null)
            {
                // A neuron (30.2): what the last press did, for a moment, then whose turn it is.
                FiringLock f = docker.Firing;
                bool fresh = docker.LastFiringPress.HasValue && Time.time - docker.LastFiringPressAt < 1f;
                FiringPress? last = fresh ? docker.LastFiringPress : null;
                fit = last == FiringPress.TooSoon ? "<b>Too quick:</b> that gap was a long one. Watch it again."
                    : last == FiringPress.TooLate ? "<b>Too slow:</b> that gap was a quick one. Watch it again."
                    : last == FiringPress.NotFitting ? "<b>Not lined up.</b> Turn your spike first."
                    : last == FiringPress.NotYet ? "<b>Not yet.</b> Let it finish first."
                    : !f.Listening ? $"<b>Watch it fire:</b> {f.Spikes} spikes, quick gaps and long ones."
                    : docker.Fits ? $"<b>Your turn.</b> Tap {{Dock}} the same way: {f.Copied} of {f.Spikes}"
                    : fit;
            }
            else if (docking != null && docking.GoesBySize)
            {
                // A kidney cell (29.2): the size it wants comes before the turning.
                string want = docking.WantsSize == World.Size.Small ? "small" : "big";
                fit = docker.IsWrongSize ? $"<b>{(docker.SizeTurned ? "Now it wants" : "It wants")} you {want}:</b> press {{SwapSpike}}"
                    : fit + (docker.SizeTurned ? "" : $"   <color=#b9a3b0>it'll want you {(want == "small" ? "big" : "small")} next</color>");
            }
            else if (docking != null && docking.Type.loosenedByAcid)
            {
                // A stomach cell (26.2): how loose the acid has made it, and how long until it's covered.
                float left = World.AcidTide.Current != null ? World.AcidTide.Current.SecondsUntil(docking.Receptor.position.y, 9f) : -1f;
                fit += left >= 0f ? $"   <color=#ffe9a0><b>Acid in {Mathf.CeilToInt(left)} s</b></color>"
                    : AcidDockMath.Looseness(docking.AboveAcid) > 0.2f ? "   <color=#ffe9a0><b>Acid close: easier</b></color>"
                    : "   <color=#b9a3b0>looser when acid is near</color>";
            }
            else if (docking != null && docking.Breathes)
                fit += docker.OpenWide ? "   <color=#ffe9a0><b>Ring open: easier</b></color>" : "   <color=#b9a3b0>ring shut: wait for a breath in</color>";
            UiStyle.Print(new Rect(box.x + 12f, box.y + 8f, box.width - 24f, 22f), fit, text);
            UiStyle.Print(new Rect(box.x + 12f, box.y + 34f, 90f, 20f), "Lock", small);
            Bar(new Rect(box.x + 100f, box.y + 40f, 266f, 8f), docker.Lock, Mint);
            if (docker.IsJackpotDock)
                UiStyle.Print(new Rect(box.x + 12f, box.y + 56f, box.width - 24f, 20f), "A jackpot never gets suspicious: take your time.", small);
            else
            {
                UiStyle.Print(new Rect(box.x + 12f, box.y + 56f, 90f, 20f), "Suspicion", small);
                Bar(new Rect(box.x + 100f, box.y + 62f, 266f, 8f), docker.Suspicion, Plum);
            }
            UiStyle.Print(new Rect(box.x + 12f, box.y + 78f, box.width - 24f, 20f), Prompts.Fill(docker.IsBeatDock
                ? "{Turn} turn    {Dock} on the beat    hold {PullBack} to let go"
                : docker.Firing != null ? "{Turn} turn    {Dock} copy it    hold {PullBack} to let go"
                : docking != null && docking.GoesBySize ? "{Turn} turn    {SwapSpike} change size    {Dock} back off"
                : "{Turn} turn    {Dock} back off"), small);
        }

        private void Card(EncyclopediaEntry e, Rect r)
        {
            r.height = EntryHeight(e, r.width - 32f) + 44f;
            UiStyle.Rounded(r, Paper, UiStyle.ControlRadius + 4f);
            UiStyle.Outline(r, UiStyle.Ink, 2.5f, UiStyle.ControlRadius + 4f);
            UiStyle.Print(new Rect(r.x + 16f, r.y + 8f, r.width - 32f, 20f), Prompts.Fill("In the notebook too: {Pause}, then Notebook"), inkSmall);
            DrawEntry(e, new Rect(r.x + 16f, r.y + 30f, r.width - 32f, r.height - 40f));
        }

        private float EntryHeight(EncyclopediaEntry e, float width)
        {
            float h = 26f;
            foreach (string part in Parts(e)) h += ink.CalcHeight(new GUIContent(Prompts.Fill(part)), width) + 6f;
            return h;
        }

        private void DrawEntry(EncyclopediaEntry e, Rect r)
        {
            UiStyle.Print(new Rect(r.x, r.y, r.width, 24f), e.title, title);
            float y = r.y + 26f;
            foreach (string part in Parts(e))
            {
                float h = ink.CalcHeight(new GUIContent(Prompts.Fill(part)), r.width);
                UiStyle.Print(new Rect(r.x, y, r.width, h), part, ink);
                y += h + 6f;
            }
        }

        private static string[] Parts(EncyclopediaEntry e) => new[]
        {
            $"<b>What it is.</b> {e.whatItIs}",
            $"<b>What it does.</b> {e.whatItDoes}",
            $"<b>What it means for you.</b> {e.whatItMeansForYou}",
        };

        /// <summary>Resting: how to leave, and the species you can switch to.</summary>
        private void RestingReadout()
        {
            var parts = new System.Collections.Generic.List<string>();
            foreach (SpeciesInfo s in SpeciesCatalog.All)
            {
                string name = s.Name.Substring(4); // "The virus" -> "virus"
                if (s.Id == PlayerSpecies.CurrentId) parts.Add($"<b>{name}</b> (you)");
                else if (!SpeciesCatalog.IsUnlocked(s.Id, Experience.Level)) parts.Add($"{name}: level {s.UnlockLevel}");
                else if (!s.Built) parts.Add($"{name}: not in this version yet");
                else parts.Add(name);
            }
            bool canSwitch = SpeciesCatalog.Next(PlayerSpecies.CurrentId, Experience.Level) != PlayerSpecies.CurrentId;
            bool anotherSpike = !PlayerSpecies.BuildsColonies && (Genome.HasSpike(ReceptorShape.Block) || Genome.HasSpike(ReceptorShape.Star));
            Banner("Resting. {Dock} leave" + (anotherSpike ? $"   {{SwapSpike}} swap spike (you're a <b>{docker.Spike}</b>)" : "")
                + (canSwitch ? "   {Mutate} switch species" : ""), Screen.height - 124f);
            Banner(string.Join("   ·   ", parts), Screen.height - 88f);
        }

        /// <summary>Inside one of the bacterium's colonies: what it's good for, how it's growing and the organ's control.</summary>
        private void ColonyReadout()
        {
            World.Colony c = docker.InColony;
            if (!Facts.Held)
            {
                Short("Inside your colony. Nothing can see you here.", $"{{Mutate}} mutations ({Genome.Material})      {{Dock}} leave");
                return;
            }
            float w = Mathf.Min(620f, Screen.width - 40f);
            var box = new Rect((Screen.width - w) * 0.5f, Screen.height - 152f, w, 106f);
            UiStyle.PlateAt(box);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 8f, box.width - 28f, 22f), "Inside your colony. Nothing can see you here, and your plates slowly grow back.", text);
            if (c != null)
            {
                string size = World.ColonyMath.Name(c.Size);
                string next = c.IsMat
                    ? (World.Colony.ZoneHasRoom(c.Zone) ? $"buds a new colony nearby in {Mathf.CeilToInt(c.NextIn)} s" : "the walls here are full")
                    : $"grows into a {World.ColonyMath.Name(c.Size + 1)} in {Mathf.CeilToInt(c.NextIn)} s";
                string control = c.Zone != null && c.Zone.CellCount > 0
                    ? $"   {c.Zone.DisplayName}: {Mathf.RoundToInt(c.Zone.InfectedShare * 100f)}% taken"
                    : "";
                UiStyle.Print(new Rect(box.x + 14f, box.y + 34f, box.width - 28f, 20f),
                    $"A {size}, worth {c.Points} {(c.Points == 1 ? "cell" : "cells")}: it {next}.{control}", small);
            }
            UiStyle.Print(new Rect(box.x + 14f, box.y + 56f, box.width - 28f, 20f),
                Prompts.Fill($"{{Mutate}}  <b>Mutations</b>   {Genome.Material} genetic material to spend.    {{Dock}}  leave"), small);
            UiStyle.Print(new Rect(box.x + 14f, box.y + 78f, box.width - 28f, 20f), "If you're popped, you come back at this colony.", small);
        }

        /// <summary>One of your colonies is being scraped: where, by what, and how far along.</summary>
        private void ScrapeWarning()
        {
            World.Colony scraped = null;
            float best = float.MaxValue;
            Vector3 me = docker.transform.position;
            foreach (World.Colony c in World.Colony.All)
            {
                if (!c.BeingScraped) continue;
                float d = (c.transform.position - me).sqrMagnitude;
                if (d < best) { best = d; scraped = c; }
            }
            if (scraped == null) return;
            string by = scraped.Scraper is Lysogenic.Immune.ImmuneAgent a ? a.ScanName.ToLowerInvariant() : "immune cell";
            string what = scraped.IsSeedling ? "scraping away" : "scraping down";
            float y = Screen.height * 0.3f;
            Banner($"A {by} is {what} your {World.ColonyMath.Name(scraped.Size)} colony {Mathf.Sqrt(best):0} m away. Knock it off!", y);
            float bw = Mathf.Min(360f, Screen.width - 40f);
            Bar(new Rect((Screen.width - bw) * 0.5f, y + 34f, bw, 5f), scraped.ScrapeProgress, new Color(0.93f, 0.38f, 0.34f));
        }

        /// <summary>Latched onto a food chest: how far through, and to keep holding.</summary>
        private void AbsorbReadout()
        {
            var c = docker.Absorbing;
            if (c == null) return;
            float y = Screen.height - 90f;
            Banner($"Absorbing the {c.DisplayName.ToLowerInvariant()}. Keep holding {{Dock}}.", y);
            float w = Mathf.Min(720f, Screen.width - 40f);
            Bar(new Rect((Screen.width - w) * 0.5f, y + 36f, w, 6f), docker.AbsorbProgress, Mint);
        }

        private void Banner(string message, float y)
        {
            // As wide as the words, so it stays clear of the swarm's line on the left.
            float w = Mathf.Min(centred.CalcSize(new GUIContent(Prompts.Fill(message))).x + 32f, Screen.width - 40f);
            var r = new Rect((Screen.width - w) * 0.5f, y, w, 34f);
            UiStyle.PlateAt(r);
            UiStyle.Print(r, message, centred);
        }

        private static void Bar(Rect r, float value, Color color)
        {
            UiStyle.Bar(r, value, color);
        }

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);

        private void MakeStyles()
        {
            if (text != null) return;
            text = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, wordWrap = true };
            small = new GUIStyle(text) { fontSize = 12 };
            centred = new GUIStyle(text) { alignment = TextAnchor.MiddleCenter, wordWrap = false };
            centred.normal.textColor = Color.white;
            text.normal.textColor = Color.white;
            small.normal.textColor = new Color(1f, 1f, 1f, 0.85f);
            // Paper cards use ink-coloured text; the rest of the HUD is white on dark.
            ink = new GUIStyle(text);
            ink.normal.textColor = Ink;
            inkSmall = new GUIStyle(small);
            inkSmall.normal.textColor = new Color(Ink.r, Ink.g, Ink.b, 0.7f);
            title = new GUIStyle(ink) { fontSize = 18, font = UiStyle.Display };
            noteStyle = UiStyle.Label(UiStyle.Body, UiStyle.PlateText, TextAnchor.UpperLeft, wrap: true);
            centredWrap = UiStyle.Label(UiStyle.Body, UiStyle.PlateText, TextAnchor.UpperLeft, wrap: true);
            moreStyle = UiStyle.Label(UiStyle.Small, UiStyle.PlateTextSoft, TextAnchor.UpperRight);
        }
    }
}
