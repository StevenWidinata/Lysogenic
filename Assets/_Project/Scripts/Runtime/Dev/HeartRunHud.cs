using Lysogenic.Game;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// The finale's count (Phase 25.4), top centre: the beats left until this chamber's valve opens, one pip each in
    /// bars of four, with the four chambers' progress in words. It sits on the finale in the heart's scene.
    /// </summary>
    public sealed class HeartRunHud : MonoBehaviour
    {
        private const float PipSize = 12f, PipGap = 6f, BarGap = 14f;

        private HeartRun run;
        private GUIStyle big, small;

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }

        private void Awake() => run = GetComponent<HeartRun>();

        private void Update()
        {
            Showing = run == null ? null
                : run.JustFinished ? "The heart is yours"
                : run.State != HeartRun.Phase.Running ? null
                : run.Washing ? "Missed it. Back to the start of this chamber."
                : run.Counting ? HeartRunMath.Count(run.BeatsLeft)
                : run.Chamber < 3 ? "Through!" : null;
        }

        private void OnGUI()
        {
            if (Showing == null || run == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            big ??= UiStyle.Headline(40, UiStyle.PlateText, TextAnchor.MiddleCenter);
            small ??= UiStyle.Label(15, UiStyle.PlateText, TextAnchor.MiddleCenter);

            bool counting = run.Counting;
            float w = 420f, h = counting ? 112f : 44f, x = (Screen.width - w) * 0.5f, y = 14f;
            UiStyle.PlateAt(new Rect(x, y, w, h));
            if (!counting)
            {
                UiStyle.Print(new Rect(x, y, w, h), Showing, small);
                return;
            }
            string kind = run.BeatsLeft > 0 ? "opens in" : "is open";
            UiStyle.Print(new Rect(x, y + 6f, w, 22f), $"{Name(run.Part)}, {run.Chamber + 1} of 4: the valve {kind}", small);
            big.normal.textColor = run.BeatsLeft > 0 ? UiStyle.PlateText : UiStyle.Gold;
            UiStyle.Print(new Rect(x, y + 28f, w, 50f), Showing, big);

            int n = run.TotalBeats, bars = (n + HeartRunMath.Bar - 1) / HeartRunMath.Bar;
            float wide = n * PipSize + (n - bars) * PipGap + (bars - 1) * BarGap;
            float px = x + (w - wide) * 0.5f;
            for (int i = 0; i < n; i++)
            {
                bool gone = i < n - run.BeatsLeft;
                UiStyle.Rounded(new Rect(px, y + 86f, PipSize, PipSize), gone ? UiStyle.Gold : UiStyle.PlateTrack, PipSize * 0.5f);
                px += PipSize + ((i + 1) % HeartRunMath.Bar == 0 ? BarGap : PipGap);
            }
        }

        private static string Name(HeartPart part) => part switch
        {
            HeartPart.RightAtrium => "Right atrium",
            HeartPart.RightVentricle => "Right ventricle",
            HeartPart.LeftAtrium => "Left atrium",
            _ => "Left ventricle",
        };
    }
}
