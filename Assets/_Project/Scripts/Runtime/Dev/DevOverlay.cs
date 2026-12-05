using Lysogenic.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Dev
{
    /// <summary>Prototype-only readout and control hints. F1 hides it. Replaced by the real HUD in Phase 16.</summary>
    public sealed class DevOverlay : MonoBehaviour
    {
        [SerializeField] private SwimController swimmer;
        private bool visible = true;
        private GUIStyle style;

        public void Configure(SwimController controller) => swimmer = controller;

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) visible = !visible;
        }

        private void OnGUI()
        {
            if (!visible || swimmer == null) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };
            float rel = (swimmer.Velocity - swimmer.Flow).magnitude;
            string ride = swimmer.Riding != null ? "Riding a red blood cell. <b>E</b> or click to let go."
                : swimmer.NearbyRide != null ? "<b>E</b> or click to grab the red blood cell."
                : "";
            string mouse = Cursor.lockState == CursorLockMode.Locked ? "<b>Esc</b> frees the mouse." : "Click to steer with the mouse.";
            string text =
                $"Speed {swimmer.Velocity.magnitude:0.0} m/s   (yours {rel:0.0}, current {swimmer.Flow.magnitude:0.0})\n" +
                $"<b>WASD</b> swim  <b>Space</b>/<b>Ctrl</b> up/down  {mouse}\n{ride}";
            var box = new Rect(16, 16, 560, 76);
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 10, box.y + 6, box.width - 20, box.height - 12), text, style);
        }
    }
}
