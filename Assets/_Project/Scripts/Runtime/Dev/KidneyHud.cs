using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>The kidneys in words (Phase 29.1), top centre: at a filter you don't fit, what it wants and the key for it.</summary>
    public sealed class KidneyHud : MonoBehaviour
    {
        private GUIStyle label;
        private float bar;

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            SizeFilter filter = you != null ? SizeFilter.Blocking(you.transform.position) : null;
            KidneyRun chase = KidneyRun.Current;
            bool running = chase != null && chase.State == KidneyRun.Phase.Running;
            bar = running ? Mathf.Clamp01(chase.Gap / KidneyRunMath.Far) : 0f;
            Showing = chase != null && chase.JustFinished ? Prompts.Fill("The kidneys are yours. {SwapSpike} changes your size in every zone now.")
                : filter != null ? Prompts.Fill(SizeFilter.Ask(filter.Lets))
                : running ? $"The flood is {Mathf.Max(0, Mathf.RoundToInt(chase.Gap))} m behind you" : null;
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            float w = 660f, h = bar > 0f ? 58f : 40f, x = (Screen.width - w) * 0.5f, y = 14f;
            UiStyle.PlateAt(new Rect(x, y, w, h));
            UiStyle.Print(new Rect(x, y + 4f, w, 32f), Showing, label);
            if (bar <= 0f) return;
            var track = new Rect(x + 24f, y + 40f, w - 48f, 8f);
            UiStyle.Rounded(track, UiStyle.PlateTrack, 4f);
            track.width *= bar;
            if (track.width > 1f) UiStyle.Rounded(track, UiStyle.Gold, 4f);
        }
    }
}
