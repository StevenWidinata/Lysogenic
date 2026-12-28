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

        /// <summary>What it's showing (tests): null when hidden.</summary>
        public string Showing { get; private set; }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            SizeFilter filter = you != null ? SizeFilter.Blocking(you.transform.position) : null;
            Showing = filter != null ? Prompts.Fill(SizeFilter.Ask(filter.Lets)) : null;
        }

        private void OnGUI()
        {
            if (Showing == null) return;
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            UiStyle.Begin();
            label ??= UiStyle.Label(17, UiStyle.PlateText, TextAnchor.MiddleCenter);
            float w = 660f, x = (Screen.width - w) * 0.5f, y = 14f;
            UiStyle.PlateAt(new Rect(x, y, w, 40f));
            UiStyle.Print(new Rect(x, y + 4f, w, 32f), Showing, label);
        }
    }
}
