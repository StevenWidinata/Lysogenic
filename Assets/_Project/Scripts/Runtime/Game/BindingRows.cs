using Lysogenic.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// The settings sheet's key list: each action with its keyboard-and-mouse control and its gamepad button. Click
    /// one, then press the new key or button (Esc or Start to cancel). A control another action had is swapped onto it.
    /// </summary>
    public static class BindingRows
    {
        public const float RowHeight = 44f;

        private static GUIStyle label, header, fixedNote;

        /// <summary>Draws the list from <paramref name="area"/>'s top left across its width. Returns the y under it.</summary>
        public static float Draw(Rect area)
        {
            label ??= UiStyle.Label(UiStyle.Body, UiStyle.Ink, TextAnchor.MiddleLeft, wrap: true);
            header ??= UiStyle.Headline(UiStyle.Body, UiStyle.Ink, TextAnchor.MiddleCenter);
            fixedNote ??= UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.UpperLeft, wrap: true);

            // Start cancels a gamepad listen (Esc is the rebinding's own cancel).
            Gamepad pad = Gamepad.current;
            if (Bindings.IsListening && pad != null && pad.startButton.wasPressedThisFrame) Bindings.CancelListening();

            float w = area.width, y = area.y;
            float colW = Mathf.Min(150f, w * 0.27f), padX = w - colW, keyX = padX - colW - 8f;
            GUI.Label(new Rect(keyX, y, colW, 28f), "Keyboard", header);
            GUI.Label(new Rect(padX, y, colW, 28f), "Gamepad", header);
            y += 32f;
            // Just after a listen ends, ignore clicks, so the mouse button that was bound doesn't press a row too.
            bool settle = Time.unscaledTime - Bindings.ListenEndedAt < 0.3f;
            foreach (Bindings.Row row in Bindings.Rows)
            {
                if (Event.current.type == EventType.Repaint && ((int)(y / RowHeight)) % 2 == 0)
                    UiStyle.Rounded(new Rect(area.x, y, w, RowHeight - 4f), new Color(UiStyle.Paper.r, UiStyle.Paper.g, UiStyle.Paper.b, 0.9f), UiStyle.ControlRadius);
                GUI.Label(new Rect(area.x + 8f, y, keyX - area.x - 16f, RowHeight - 4f), row.Label, label);
                Cell(new Rect(keyX, y + 3f, colW, RowHeight - 10f), row, Bindings.KeyboardGroup, settle);
                Cell(new Rect(padX, y + 3f, colW, RowHeight - 10f), row, Bindings.GamepadGroup, settle);
                y += RowHeight;
            }
            y += 6f;
            GUI.Label(new Rect(area.x + 4f, y, w - 8f, 44f), "Esc and Start always pause. Look with the mouse or the right stick; on a gamepad you swim with the left stick.", fixedNote);
            return y + 48f;
        }

        private static void Cell(Rect r, Bindings.Row row, string group, bool settle)
        {
            bool listening = Bindings.IsListeningTo(row, group);
            bool canChange = Bindings.ActionOf(row) is InputAction a && Bindings.IndexOf(a, row.Part, group) >= 0;
            string text = listening ? (group == Bindings.GamepadGroup ? "Press a button" : "Press a key") : Bindings.Display(row, group);
            if (!canChange)
            {
                GUI.Label(r, text, UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.MiddleCenter));
                return;
            }
            bool clicked = UiStyle.Button(r, text, primary: listening, size: UiStyle.Body);
            if (clicked && !settle && !listening) Bindings.Listen(row, group);
        }
    }
}
