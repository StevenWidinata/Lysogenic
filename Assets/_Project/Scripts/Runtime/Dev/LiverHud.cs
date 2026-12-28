using Lysogenic.Game;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>The liver in words (Phase 28.1), top centre: that its cells are breaking you down,
    /// and how soon it costs a plate; or what you're dressed as, and for how long.</summary>
    public sealed class LiverHud : MonoBehaviour
    {
        private GUIStyle label;

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }
        private float bar;

        private void Update()
        {
            bar = Detox.Current != null ? Detox.Current.Hold : 0f;
            LiverRun run = LiverRun.Current;
            bool running = run != null && run.State == LiverRun.Phase.Running;
            Showing = run != null && run.JustFinished ? "The liver is yours. It feeds you between meals: your skill is ready sooner, everywhere."
                : running && bar <= 0f ? $"{run.Fed} of {run.Stores} stores fed. Full strength in {Mathf.CeilToInt(run.SecondsLeft)} s" + (FoodCoat.Worn is { } on ? $". Dressed as {FoodCoatMath.Name(on)}" : "")
                : bar > 0f ? "The liver is breaking you down. Keep moving"
                : FoodCoat.Worn is { } food ? $"Dressed as {FoodCoatMath.Name(food)}, {Mathf.CeilToInt(FoodCoat.SecondsLeft)} s left. The cells that take it open for you" : null;
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            float w = Showing.Length > 60 ? 720f : 460f, h = bar > 0f ? 58f : 40f, x = (Screen.width - w) * 0.5f, y = 14f;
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
