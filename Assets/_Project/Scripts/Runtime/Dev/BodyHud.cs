using Lysogenic.Immune;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only body UI: the day and stage, how well the body knows each spike, a note when a new stage
    /// begins, and a warning while antibodies are stuck to you. The real UI comes in Phase 22.
    /// </summary>
    public sealed class BodyHud : MonoBehaviour
    {
        private static readonly Color Amber = new(0.97f, 0.78f, 0.4f);
        private static readonly Color Coral = new(0.93f, 0.38f, 0.34f);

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
            BodyClock clock = BodyClock.Current;
            ImmuneTarget player = ImmuneTarget.Current;
            if (clock == null || player == null || player.Docker == null) return;
            if (small == null)
            {
                small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, wordWrap = true, padding = new RectOffset(10, 10, 0, 0) };
                small.normal.textColor = Color.white;
            }

            Panel(clock, player.Docker);
            if (Time.time < noteUntil) StageNote(clock, player.ShownShape);
            if (player.Stuck > 0)
            {
                float w = Mathf.Min(560f, Screen.width - 40f);
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.28f + 44f, w, 42f);
                Fill(r, new Color(0f, 0f, 0f, 0.6f));
                GUI.Label(r, $"<b>{player.Stuck}</b> antibod{(player.Stuck == 1 ? "y" : "ies")} stuck to you: you're slower and easier to spot. " +
                             (Lysogenic.Progression.PlayerSpecies.BuildsColonies
                                 ? "Your coat can't change, so you can't shake them off: they drop off after a while."
                                 : "Swap spikes inside an infected cell (<b>T</b>) and they fall off."), small);
            }
        }

        /// <summary>Bottom right, above the alert meter: the day, the stage and the three spike bars.</summary>
        private void Panel(BodyClock clock, DockingController docker)
        {
            // The bacterium has no spikes: the body learns its coat, one shape.
            bool coat = Lysogenic.Progression.PlayerSpecies.BuildsColonies;
            int rows = coat ? 1 : docker.Spikes.Count;
            const float width = 300f; // wide enough that "Day 12: antibodies, next on day 14" fits on one line
            var r = new Rect(Screen.width - width - 16f, Screen.height - 74f - (34f + rows * 18f), width, 28f + rows * 18f);
            Fill(r, new Color(0f, 0f, 0f, 0.55f));
            string next = clock.NextStageDay > 0f ? $", next on day {clock.NextStageDay:0}" : "";
            GUI.Label(new Rect(r.x, r.y + 4f, r.width, 20f), $"Day <b>{Mathf.FloorToInt(clock.Day)}</b>: {StageName(clock.Stage)}{next}", small);
            for (int i = 0; i < rows; i++)
            {
                ReceptorShape s = coat ? ReceptorShape.Coat : docker.Spikes[i];
                float y = r.y + 26f + i * 18f;
                bool mine = coat || s == docker.Spike;
                // New shape: every spike counts as fresh (gold), whatever the bars say.
                string label = mine ? $"<b>{s}</b> (you)" : s.ToString();
                if (Disguise.AllFresh) label = $"<color=#FFDB6B>{label}</color>";
                GUI.Label(new Rect(r.x, y - 3f, 90f, 18f), label, small);
                var bar = new Rect(r.x + 92f, y + 4f, r.width - 102f, 6f);
                float v = clock.Memory[s];
                Fill(bar, new Color(1f, 1f, 1f, 0.12f));
                Fill(new Rect(bar.x, bar.y, bar.width * v, bar.height), v >= SpikeMemory.LearnedAt ? Coral : Amber);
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
            Fill(r, new Color(0f, 0f, 0f, 0.65f));
            Fill(new Rect(r.x, r.y, 3f, r.height), noteStage == BodyStage.Fever ? Amber : Coral);
            GUI.Label(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), text, small);
        }

        private static string StageName(BodyStage s) => s switch
        {
            BodyStage.Fever => "fever",
            BodyStage.Antibodies => "antibodies",
            BodyStage.TCells => "T cells",
            _ => "first response",
        };

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }
    }
}
