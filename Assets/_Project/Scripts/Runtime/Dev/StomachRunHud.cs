using Lysogenic.Game;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>The stomach finale's line, top centre (Phase 26.4): how far below you the flood is. It makes way for the burn.</summary>
    public sealed class StomachRunHud : MonoBehaviour
    {
        private StomachRun run;
        private GUIStyle label;

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }

        private void Awake() => run = GetComponent<StomachRun>();

        private void Update()
        {
            AcidTide acid = AcidTide.Current;
            Showing = run == null ? null
                : run.JustFinished ? "The stomach is yours. Food feeds you too now: sugar and fat are worth double."
                : run.State != StomachRun.Phase.Running || acid == null || acid.Burning || acid.Sheltered ? null
                : run.HeadStartLeft > 0f ? "Meal time! Get to the top"
                : $"The flood is {Mathf.Max(0, Mathf.RoundToInt(run.Gap))} m below you";
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            float w = run.JustFinished ? 620f : 340f, h = 40f;
            var plate = new Rect((Screen.width - w) * 0.5f, 14f, w, h);
            UiStyle.PlateAt(plate);
            UiStyle.Print(plate, Showing, label);
        }
    }
}
