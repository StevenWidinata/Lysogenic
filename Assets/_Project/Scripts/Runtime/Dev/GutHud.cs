using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// The gut's neighbours in words (Phase 27.2), top centre: that the Locals are pushing you out (and how soon it costs
    /// a plate), that the Squatters hide you, and how many phages follow you.
    /// </summary>
    public sealed class GutHud : MonoBehaviour
    {
        private GUIStyle label;

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }
        private bool crowded;

        private void Update()
        {
            PhagePack pack = PhagePack.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            Showing = null;
            crowded = false;
            if (pack == null || you == null || you.IsHidden) return;
            Vector3 at = you.transform.position;
            crowded = GutCrowd.At(at, GutCrowd.Side.Locals) != null;
            GutRun run = GutRun.Current;
            bool running = run != null && run.State == GutRun.Phase.Running;
            Showing = run != null && run.JustFinished ? "The intestines are yours. With the bacteria on your side, you're harder to notice everywhere."
                : running && !crowded ? $"{run.Won} of {run.Patches} patches won, {Mathf.CeilToInt(run.SecondsLeft)} s left"
                : crowded ? (pack.Eating > 0 ? "The phages are eating the Locals" : pack.Following > 0 ? "The Locals crowd you out" : "The Locals crowd you out. Find a phage to clear them")
                : GutCrowd.At(at, GutCrowd.Side.Squatters) != null ? "The Squatters hide you"
                : pack.Eating > 0 ? "The phages are eating the Locals"
                : GutCrowd.HasGene ? "You carry a borrowed gene"
                : pack.Following > 0 ? (pack.Following == 1 ? "1 phage follows you" : $"{pack.Following} phages follow you") : null;
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            float w = Showing.Length > 60 ? 760f : 460f, h = crowded ? 58f : 40f, x = (Screen.width - w) * 0.5f, y = 14f;
            UiStyle.PlateAt(new Rect(x, y, w, h));
            UiStyle.Print(new Rect(x, y + 4f, w, 32f), Showing, label);
            if (!crowded) return;
            var track = new Rect(x + 24f, y + 40f, w - 48f, 8f);
            UiStyle.Rounded(track, UiStyle.PlateTrack, 4f);
            track.width *= PhagePack.Current != null ? PhagePack.Current.Crowded : 0f;
            if (track.width > 1f) UiStyle.Rounded(track, UiStyle.Gold, 4f);
        }
    }
}
