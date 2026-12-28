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
            Showing = swimmer != null && NerveSignal.Of(swimmer.NearbyRide) != null ? Prompts.Fill("{Dock}  <b>Ride the signal</b>") : null;
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            float w = 320f, x = (Screen.width - w) * 0.5f, y = 14f;
            UiStyle.PlateAt(new Rect(x, y, w, 40f));
            UiStyle.Print(new Rect(x, y + 4f, w, 32f), Showing, label);
        }
    }
}
