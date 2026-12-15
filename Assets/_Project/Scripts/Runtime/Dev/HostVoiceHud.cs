using Lysogenic.Game;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>Prototype-only: the host's voice as a subtitle near the bottom of the screen.</summary>
    public sealed class HostVoiceHud : MonoBehaviour
    {
        private GUIStyle style;

        private void OnGUI()
        {
            UiStyle.Begin();
            if (!HostVoice.Speaking) return;
            style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 17, fontStyle = FontStyle.Italic, alignment = TextAnchor.MiddleCenter, wordWrap = true,
            };
            float w = Mathf.Min(560f, Screen.width - 40f);
            var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.8f, w, 32f);
            style.normal.textColor = new Color(0f, 0f, 0f, 0.7f);
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), HostVoice.Line, style);
            style.normal.textColor = new Color(0.93f, 0.9f, 0.84f);
            GUI.Label(r, HostVoice.Line, style);
        }
    }
}
