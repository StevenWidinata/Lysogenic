using Lysogenic.World;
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
            MucusPatch patch = MucusPatch.Holding;
            if (patch == null) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 14, alignment = TextAnchor.MiddleCenter };
            style.normal.textColor = Color.white;
            float w = 220f;
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.56f, w, 34f);
            Fill(r, new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(new Rect(r.x, r.y + 2f, r.width, 18f), "Stuck in mucus: wriggle free", style);
            var bar = new Rect(r.x + 10f, r.y + 23f, r.width - 20f, 5f);
            Fill(bar, new Color(1f, 1f, 1f, 0.15f));
            Fill(new Rect(bar.x, bar.y, bar.width * patch.Progress, bar.height), Mucus);
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }
    }
}
