using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Game;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only immune UI: "?" over a cell that's noticing you (filling as it gets sure), "!" when it gives
    /// chase, the zone's alert meter, the break-free meter while a macrophage has you, and a short note when you're
    /// hit, break out, are spat out or popped. The real UI comes in Phase 22.
    /// </summary>
    public sealed class ImmuneHud : MonoBehaviour
    {
        private static readonly Color Calm = UiStyle.Mint;
        private static readonly Color Wary = UiStyle.Amber;
        private static readonly Color Alarmed = UiStyle.Coral;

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
            UiStyle.Begin();
            if (viewCamera == null || player == null) return;
            MakeStyles();
            foreach (ImmuneAgent a in ImmuneAgent.All) Indicator(a);
            DrawAlert();
            if (player.IsSwallowed)
            {
                DrawStruggle();
                return;
            }
            string note = null;
            if (Time.time - player.LastPoppedAt < 4f)
                note = "<b>Popped!</b> You're back at your resting cell with every plate. Things have calmed down.";
            else if (SavedACellJustNow())
                note = "<b>Cell saved!</b> You stopped the T cell's check. Now it's after you, whatever spike you wear.";
            else if (Time.time - player.LastBrokeFreeAt < 2.5f)
                note = "<b>You burst out.</b> It's dizzy for a moment: ram it, or get away.";
            else if (Time.time - player.LastSpatOutAt < 3f)
            {
                int lost = player.Plates != null ? player.Plates.LastHitPlates : 0;
                note = $"Too slow: the {(player.LastCaughtBy ?? "macrophage").ToLowerInvariant()} spat you out {lost} plate{(lost == 1 ? "" : "s")} lighter.";
            }
            else if (Time.time - player.LastStruckAt < 2.5f)
            {
                string by = (player.LastStruckBy ?? "an immune cell").ToLowerInvariant();
                int lost = player.Plates != null ? player.Plates.LastHitPlates : 0;
                string tip = by.EndsWith("neutrophil") ? " Get off its line, or dash just before it lunges."
                    : by.Contains("t cell") ? " The thin line is a feint. Dash when it turns thick."
                    : by.EndsWith("macrophage") ? " Get out of its ring before it slams, or dash just as it does." : "";
                note = $"Hit by the {by.Replace("t cell", "T cell")}: {lost} plate{(lost == 1 ? "" : "s")} off.{tip}";
            }
            if (note != null)
            {
                float w = Mathf.Min(560f, Screen.width - 40f);
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.28f, w, 34f);
                UiStyle.PlateAt(r);
                UiStyle.Print(r, note, small);
            }
        }

        private void Indicator(ImmuneAgent a)
        {
            if (a.IsPopped) return;
            if (a.IsWarning && OffScreen(a)) return;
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
                UiStyle.PlateAt(bar);
                UiStyle.Bar(bar, inspect, Alarmed, Color.clear);
                return;
            }
            var r = new Rect(x - 14f, y - 30f, 28f, 30f);
            UiStyle.PlateAt(r);
            if (!chase)
            {
                // The "?" fills from the bottom as it gets sure.
                Fill(new Rect(r.x, r.yMax - r.height * a.Awareness, r.width, r.height * a.Awareness), new Color(Wary.r, Wary.g, Wary.b, 0.55f));
            }
            mark.normal.textColor = chase ? Alarmed : Color.white;
            UiStyle.Print(r, chase ? "!" : "?", mark);
        }

        /// <summary>
        /// About to attack from where you can't see it: a "!" at the edge of the screen on its side, filling up until it
        /// strikes. False if it's in view.
        /// </summary>
        private bool OffScreen(ImmuneAgent a)
        {
            if ((a.transform.position - player.transform.position).sqrMagnitude > 20f * 20f) return false;
            Vector3 p = viewCamera.WorldToViewportPoint(a.transform.position);
            if (p.z > 0f && p.x is > 0.02f and < 0.98f && p.y is > 0.02f and < 0.98f) return false;
            // Which way it is from the middle of the view; one right behind you shows at the bottom.
            Vector3 local = viewCamera.transform.InverseTransformPoint(a.transform.position);
            var way = new Vector2(local.x, local.z < 0f ? Mathf.Min(local.y, -0.35f * Mathf.Abs(local.z)) : local.y);
            way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.down;
            float hw = Screen.width * 0.5f - 60f, hh = Screen.height * 0.5f - 90f;
            float k = Mathf.Min(hw / Mathf.Max(1e-3f, Mathf.Abs(way.x)), hh / Mathf.Max(1e-3f, Mathf.Abs(way.y)));
            var r = new Rect(Screen.width * 0.5f + way.x * k - 17f, Screen.height * 0.5f - way.y * k - 18f, 34f, 36f);
            UiStyle.PlateAt(r);
            Fill(new Rect(r.x, r.yMax - r.height * a.WarnProgress, r.width, r.height * a.WarnProgress), new Color(Wary.r, Wary.g, Wary.b, 0.7f));
            mark.normal.textColor = Color.white;
            UiStyle.Print(r, "!", mark);
            return true;
        }

        private static bool SavedACellJustNow()
        {
            foreach (ImmuneAgent a in ImmuneAgent.All)
                if (a is TCell t && Time.time - t.SavedCellAt < 2.5f) return true;
            return false;
        }

        /// <summary>Swallowed: how close you are to breaking out, and how long you have left.</summary>
        private void DrawStruggle()
        {
            var m = player.Struggle;
            if (m == null) return;
            float w = Mathf.Min(480f, Screen.width - 40f);
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.6f, w, 84f);
            UiStyle.PlateAt(r);
            string how = GameSettings.HoldToBreakFree ? "<b>Hold</b> {Ram}" : "<b>Mash</b> {Ram}";
            string help = player.StruggleHelpers > 0
                ? $"  ·  {player.StruggleHelpers} cop{(player.StruggleHelpers == 1 ? "y" : "ies")} pushing" : "";
            UiStyle.Print(new Rect(r.x, r.y + 6f, r.width, 24f), $"Swallowed! {how} to break out{help}", small);
            var bar = new Rect(r.x + 10f, r.y + 34f, r.width - 20f, 16f);
            UiStyle.Rounded(bar, UiStyle.PlateTrack, bar.height * 0.5f);
            UiStyle.Bar(bar, m.Progress, Calm, Color.clear);
            // Time left drains from full to nothing; it turns red near the end.
            float left = m.TimeLeft / m.TimeLimit;
            var time = new Rect(r.x + 10f, r.y + 60f, r.width - 20f, 6f);
            UiStyle.Rounded(time, UiStyle.PlateTrack, time.height * 0.5f);
            UiStyle.Bar(time, left, left < 0.3f ? Alarmed : Wary, Color.clear);
        }

        private void DrawAlert()
        {
            Zone z = Zone.At(player.transform.position);
            if (z == null) return;
            Color c = z.AlertLevel == AlertLevel.Alarmed ? Alarmed : z.AlertLevel == AlertLevel.Wary ? Wary : Calm;
            // Bottom right: the dev readout owns the top, the swarm hints the bottom left.
            var r = new Rect(Screen.width - 236f, Screen.height - 62f, 220f, 46f);
            UiStyle.PlateAt(r);
            UiStyle.Print(new Rect(r.x + 10f, r.y + 4f, r.width - 20f, 20f), $"{z.DisplayName}: <b>{z.AlertLevel}</b>", small);
            var bar = new Rect(r.x + 10f, r.y + 28f, r.width - 20f, 8f);
            UiStyle.Rounded(bar, UiStyle.PlateTrack, bar.height * 0.5f);
            UiStyle.Bar(bar, z.Alert, c, Color.clear);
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

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);
    }
}
