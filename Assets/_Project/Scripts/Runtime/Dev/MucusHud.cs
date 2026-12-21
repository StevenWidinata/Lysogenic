using Lysogenic.World;
using Lysogenic.Game;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>Prototype-only: while mucus holds you, a small "wriggle free" bar under the middle of the screen.</summary>
    public sealed class MucusHud : MonoBehaviour
    {
        private static readonly Color Mucus = new(0.82f, 0.85f, 0.5f);
        private GUIStyle style;

        private void OnGUI()
        {
            UiStyle.Begin();
            MucusPatch patch = MucusPatch.Holding;
            if (patch == null) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
            float w = 220f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.56f, w, 34f);
            UiStyle.PlateAt(r);
            UiStyle.Print(new Rect(r.x, r.y + 2f, r.width, 18f), "Stuck in mucus: wriggle free", style);
            var bar = new Rect(r.x + 10f, r.y + 23f, r.width - 20f, 5f);
            UiStyle.Rounded(bar, UiStyle.PlateTrack, bar.height * 0.5f);
            UiStyle.Bar(bar, patch.Progress, Mucus, Color.clear);
        }

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);
    }
}
