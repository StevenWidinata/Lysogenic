using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Game;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only body UI: the day and stage, how well the body knows each spike, a note when a new stage
    /// begins, and a warning while antibodies are stuck to you. The real UI comes in Phase 22.
    /// </summary>
    public sealed class BodyHud : MonoBehaviour
    {
        private static readonly Color Amber = UiStyle.Amber;
        private static readonly Color Coral = UiStyle.Coral;

        [SerializeField] private float noteSeconds = 9f;

        private BodyClock subscribed;
        private BodyStage noteStage;
        private float noteUntil;
        private GUIStyle small;

        private void Update()
        {
            BodyClock clock = BodyClock.Current;
            if (clock == subscribed) return;
            if (subscribed != null) subscribed.StageChanged -= Note;
            subscribed = clock;
            if (clock != null) clock.StageChanged += Note;
        }

        private void OnDisable()
        {
            if (subscribed != null) subscribed.StageChanged -= Note;
            subscribed = null;
        }

        private void Note(BodyStage stage)
        {
            noteStage = stage;
            noteUntil = Time.time + noteSeconds;
        }

        private void OnGUI()
        {
            UiStyle.Begin();
            BodyClock clock = BodyClock.Current;
            ImmuneTarget player = ImmuneTarget.Current;
            if (clock == null || player == null || player.Docker == null) return;
            if (small == null)
            {
                small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true, padding = new RectOffset(10, 10, 0, 0) };
                small.normal.textColor = Color.white;
            }

            // How the body is doing and which spikes it knows: a look with Tab. News of a new stage still speaks up.
            if (Facts.Held) Panel(clock, player.Docker);
            if (Time.time < noteUntil) StageNote(clock, player.ShownShape);
            if (player.Stuck > 0)
            {
                float w = Mathf.Min(560f, Screen.width - 40f);
                string text = $"<b>{player.Stuck}</b> antibod{(player.Stuck == 1 ? "y" : "ies")} stuck to you: you're slower and easier to spot. " +
                             (Lysogenic.Progression.PlayerSpecies.BuildsColonies
                                 ? "Your coat can't change, so you can't shake them off: they drop off after a while."
                                 : HasOtherSpike(player)
                                     ? "Swap spikes in a resting cell or an infected one ({SwapSpike}) and they fall off."
                                     // 22.6, the owner's playtest: with one spike there's nothing to swap to yet, so say how to get one.
                                     : "To shake them off you need a new spike: inside a cell you've infected, grow one ({Mutate}), then swap to it ({SwapSpike}).");
                float h = Mathf.Max(42f, small.CalcHeight(new GUIContent(Lysogenic.Core.Prompts.Fill(text)), w) + 12f);
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.28f + 44f, w, h);
                UiStyle.PlateAt(r);
                UiStyle.Print(r, text, small);
            }
        }

        /// <summary>Bottom right, above the alert meter: the day, the stage and the three spike bars.</summary>
        private void Panel(BodyClock clock, DockingController docker)
        {
            // The bacterium has no spikes: the body learns its coat, one shape.
            bool coat = Lysogenic.Progression.PlayerSpecies.BuildsColonies;
            int rows = coat ? 1 : docker.Spikes.Count;
            const float width = 312f; // wide enough that "Day 12, afternoon: antibodies, next in 2 organs" fits on one line
            var r = new Rect(Screen.width - width - 16f, Screen.height - 74f - (34f + rows * 18f), width, 28f + rows * 18f);
            UiStyle.PlateAt(r);
            string next = clock.IsLastStage ? "" : clock.OrgansToNext == 0 ? ", next any moment" : $", next in {clock.OrgansToNext} organ{(clock.OrgansToNext == 1 ? "" : "s")}";
            UiStyle.Print(new Rect(r.x, r.y + 4f, r.width, 20f), $"Day <b>{Mathf.FloorToInt(clock.Day)}</b>, {HostDay.Name(clock.Part)}: {StageName(clock.Stage)}{next}", small);
            for (int i = 0; i < rows; i++)
            {
                ReceptorShape s = coat ? ReceptorShape.Coat : docker.Spikes[i];
                float y = r.y + 26f + i * 18f;
                bool mine = coat || s == docker.Spike;
                // New shape: every spike counts as fresh (gold), whatever the bars say.
                string label = mine ? $"<b>{s}</b> (you)" : s.ToString();
                if (Disguise.AllFresh) label = $"<color=#FFDB6B>{label}</color>";
                UiStyle.Print(new Rect(r.x, y - 3f, 90f, 18f), label, small);
                var bar = new Rect(r.x + 92f, y + 4f, r.width - 102f, 6f);
                float v = clock.Memory[s];
                UiStyle.Rounded(bar, UiStyle.PlateTrack, bar.height * 0.5f);
                UiStyle.Bar(bar, v, v >= SpikeMemory.LearnedAt ? Coral : Amber, Color.clear);
                Fill(new Rect(bar.x + bar.width * SpikeMemory.LearnedAt, bar.y - 2f, 1f, bar.height + 4f), Color.white);
            }
        }

        private void StageNote(BodyClock clock, ReceptorShape spike)
        {
            string text = noteStage switch
            {
                BodyStage.Fever => "<b>Fever.</b> The body is heating up: immune cells move faster and notice you sooner, and the heart races.",
                BodyStage.Antibodies => $"<b>Antibodies.</b> The body now makes antibodies that fit spikes it has learned. Your {spike} is {clock.Memory[spike] * 100f:0}% learned (red past the tick). Antibodies stick to a learned spike.",
                BodyStage.TCells => "<b>T cells.</b> They destroy infected cells, sleeping ones too, but only cells opened by a spike the body has learned.",
                _ => "",
            };
            if (text.Length == 0) return;
            float w = Mathf.Min(600f, Screen.width - 40f);
            var r = new Rect((Screen.width - w) * 0.5f, 120f, w, 48f);
            UiStyle.PlateAt(r);
            UiStyle.Rounded(new Rect(r.x + 6f, r.y + 6f, 4f, r.height - 12f), noteStage == BodyStage.Fever ? Amber : Coral, 2f);
            UiStyle.Print(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), text, small);
        }

        private static string StageName(BodyStage s) => s switch
        {
            BodyStage.Fever => "fever",
            BodyStage.Antibodies => "antibodies",
            BodyStage.TCells => "T cells",
            _ => "first response",
        };

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);

        /// <summary>You've grown a spike other than the one the antibodies are stuck to, so a swap would shake them off.</summary>
        private static bool HasOtherSpike(ImmuneTarget player)
        {
            ReceptorShape worn = player.Docker != null ? player.Docker.Spike : ReceptorShape.Wedge;
            foreach (ReceptorShape s in new[] { ReceptorShape.Wedge, ReceptorShape.Block, ReceptorShape.Star })
                if (s != worn && Lysogenic.Progression.Genome.HasSpike(s)) return true;
            return false;
        }
    }
}
