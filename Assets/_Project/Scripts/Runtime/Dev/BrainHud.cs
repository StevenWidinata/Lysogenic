using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>The brain in words (Phase 30.1), top centre: when there's a signal to grab, the key for it.</summary>
    public sealed class BrainHud : MonoBehaviour
    {
        private GUIStyle label;
        private SwimController swimmer;

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }

        private void Update()
        {
            if (swimmer == null)
            {
                GameObject you = GameObject.FindWithTag("Player");
                if (you != null) swimmer = you.GetComponent<SwimController>();
            }
            BrainRun run = BrainRun.Current;
            HideRun hide = HideRun.Current;
            if (hide != null && hide.State == HideRun.Phase.Running)
            {
                Showing = hide.Sleep > 0f ? $"Falling asleep: {Mathf.FloorToInt(hide.Sleep * 100f)}%{(hide.InBeam ? "   <b>keep still, you're in a beam</b>" : "")}"
                    : hide.Seen > 0f ? $"{(hide.InBeam ? "<b>In a beam</b>" : "Out of the beam")}   noticed: {Mathf.CeilToInt(hide.Seen * 100f)}%"
                    : "Unseen";
                return;
            }
            Showing = swimmer != null && NerveSignal.Of(swimmer.NearbyRide) != null ? Prompts.Fill("{Dock}  <b>Ride the signal</b>")
                : run == null ? null
                : run.JustFinished ? "The brain is yours. Alarms calm down faster in every zone now."
                : run.State != BrainRun.Phase.Running ? null
                : run.IsOpen ? "The barrier's down. Swim out!"
                : Status(run);
        }

        private static string Status(BrainRun run)
        {
            string text = $"Barrier: {run.Broken} of {BrainRunMath.Seams} seams broken";
            if (run.Spark > 0f) text += $"   <b>spark: {Mathf.CeilToInt(run.Spark)} s</b>";
            if (run.MendsIn is { } left && left < BrainRunMath.MendWarning) text += $"   one mends in {Mathf.CeilToInt(left)} s";
            return text;
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            float w = 620f, x = (Screen.width - w) * 0.5f, y = 14f;
            UiStyle.PlateAt(new Rect(x, y, w, 40f));
            UiStyle.Print(new Rect(x, y + 4f, w, 32f), Showing, label);
        }
    }
}
