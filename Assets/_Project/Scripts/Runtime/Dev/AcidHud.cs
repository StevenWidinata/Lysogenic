using Lysogenic.Game;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// The acid in words (Phase 26.1), top centre: that it's coming and you're in its way, that you're burning (with how
    /// soon the next plate goes), or that the mucus is keeping you safe. It sits on the acid in the stomach's scene.
    /// </summary>
    public sealed class AcidHud : MonoBehaviour
    {
        private AcidTide acid;
        private GUIStyle label;

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }

        private void Awake() => acid = GetComponent<AcidTide>();

        private void Update()
        {
            SwimController you = GoalLine.Current != null ? GoalLine.Current.Swimmer : null;
            bool below = you != null && you.transform.position.y < acid.High + 1f;
            Showing = acid.Burning ? "Acid! Get out of it"
                : acid.Sheltered ? "The mucus keeps the acid off you"
                : acid.IsDriven ? null
                : below && (acid.Warning || acid.Stage == AcidMath.Stage.Rising) ? "The acid is coming up" : null;
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            bool burning = acid.Burning;
            float w = 340f, h = burning ? 58f : 40f, x = (Screen.width - w) * 0.5f, y = 14f;
            UiStyle.PlateAt(new Rect(x, y, w, h));
            UiStyle.Print(new Rect(x, y + 4f, w, 32f), Showing, label);
            if (!burning) return;
            var track = new Rect(x + 24f, y + 40f, w - 48f, 8f);
            UiStyle.Rounded(track, UiStyle.PlateTrack, 4f);
            track.width *= acid.Burn;
            if (track.width > 1f) UiStyle.Rounded(track, UiStyle.Gold, 4f);
        }
    }
}
