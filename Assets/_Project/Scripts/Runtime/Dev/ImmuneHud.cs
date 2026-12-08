using Lysogenic.Immune;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only immune UI: "?" over a cell that's noticing you (filling as it gets sure), "!" when it gives
    /// chase, the zone's alert meter, and a short note when you're swallowed or popped. The real UI comes in Phase 17.
    /// </summary>
    public sealed class ImmuneHud : MonoBehaviour
    {
        private static readonly Color Calm = new(0.55f, 0.95f, 0.78f);
        private static readonly Color Wary = new(0.97f, 0.78f, 0.4f);
        private static readonly Color Alarmed = new(0.93f, 0.38f, 0.34f);

        [SerializeField] private Camera viewCamera;
        [SerializeField] private ImmuneTarget player;

        private GUIStyle mark, small;

        public void Configure(Camera cam, ImmuneTarget target)
        {
            viewCamera = cam;
            player = target;
        }

        private void OnGUI()
        {
            if (viewCamera == null || player == null) return;
            MakeStyles();
            foreach (ImmuneAgent a in ImmuneAgent.All) Indicator(a);
            DrawAlert();
            string note = null;
            if (Time.time - player.LastPoppedAt < 4f)
                note = "<b>Popped!</b> You're back at your resting cell with every plate. Things have calmed down.";
            else if (Time.time - player.LastStruckAt < 2.5f && player.LastStruckAt > player.LastCaughtAt)
            {
                string by = (player.LastStruckBy ?? "an immune cell").ToLowerInvariant();
                int lost = player.Plates != null ? player.Plates.LastHitPlates : 0;
                note = $"Hit by the {by}'s lunge: {lost} plate{(lost == 1 ? "" : "s")} off. Get off its line, or dash just before it goes.";
            }
            else if (Time.time - player.LastCaughtAt < 3f)
            {
                string by = (player.LastCaughtBy ?? "an immune cell").ToLowerInvariant();
                int lost = player.Plates != null ? player.Plates.LastHitPlates : 0;
                note = $"Swallowed by a {by} and spat out. It cost you {lost} plate{(lost == 1 ? "" : "s")}.";
            }
            if (note != null)
            {
                float w = Mathf.Min(560f, Screen.width - 40f);
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.28f, w, 34f);
                Fill(r, new Color(0f, 0f, 0f, 0.65f));
                GUI.Label(r, note, small);
            }
        }

        private void Indicator(ImmuneAgent a)
        {
            if (a.IsPopped) return;
            bool chase = a.State == ImmuneAgent.Mode.Chase;
            float inspect = a is TCell t ? t.InspectProgress : 0f;
            if (!chase && a.Awareness < 0.05f && inspect <= 0f) return;
            Vector3 p = viewCamera.WorldToScreenPoint(a.transform.position + Vector3.up * 1.6f);
            if (p.z <= 0f) return;
            float x = p.x, y = Screen.height - p.y;
            if (inspect > 0f && !chase && a.Awareness < 0.05f)
            {
                // A T cell checking an infected cell: a bar fills until it destroys it.
                var bar = new Rect(x - 40f, y - 14f, 80f, 8f);
                Fill(bar, new Color(0f, 0f, 0f, 0.55f));
                Fill(new Rect(bar.x, bar.y, bar.width * inspect, bar.height), Alarmed);
                return;
            }
            var r = new Rect(x - 14f, y - 30f, 28f, 30f);
            Fill(r, new Color(0f, 0f, 0f, 0.55f));
            if (!chase)
            {
                // The "?" fills from the bottom as it gets sure.
                Fill(new Rect(r.x, r.yMax - r.height * a.Awareness, r.width, r.height * a.Awareness), new Color(Wary.r, Wary.g, Wary.b, 0.55f));
            }
            mark.normal.textColor = chase ? Alarmed : Color.white;
            GUI.Label(r, chase ? "!" : "?", mark);
        }

        private void DrawAlert()
        {
            Zone z = Zone.At(player.transform.position);
            if (z == null) return;
            Color c = z.AlertLevel == AlertLevel.Alarmed ? Alarmed : z.AlertLevel == AlertLevel.Wary ? Wary : Calm;
            // Bottom right: the dev readout owns the top, the swarm hints the bottom left.
            var r = new Rect(Screen.width - 236f, Screen.height - 62f, 220f, 46f);
            Fill(r, new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 20f), $"{z.DisplayName}: <b>{z.AlertLevel}</b>", small);
            var bar = new Rect(r.x + 10f, r.y + 28f, r.width - 20f, 8f);
            Fill(bar, new Color(1f, 1f, 1f, 0.12f));
            Fill(new Rect(bar.x, bar.y, bar.width * z.Alert, bar.height), c);
            // Ticks where it turns Wary and Alarmed.
            Fill(new Rect(bar.x + bar.width * AlertMeter.WaryAt, bar.y - 2f, 1f, bar.height + 4f), Color.white);
            Fill(new Rect(bar.x + bar.width * AlertMeter.AlarmedAt, bar.y - 2f, 1f, bar.height + 4f), Color.white);
        }

        private void MakeStyles()
        {
            if (mark != null) return;
            mark = new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, alignment = TextAnchor.MiddleLeft, wordWrap = true, padding = new RectOffset(10, 10, 0, 0) };
            small.normal.textColor = Color.white;
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }
    }
}
