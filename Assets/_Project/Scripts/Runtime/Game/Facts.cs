using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// Facts only while you ask for them (the owner's playtest, 2026-12-31): hold Tab (<c>Player/Notebook</c>) to read
    /// about what you're looking at, how the body is doing and what each choice inside a cell does. Let go and the
    /// screen is quiet again. The notebook itself opens from the pause menu.
    /// </summary>
    public static class Facts
    {
        /// <summary>Held this long with something to read counts as having found the key, seconds.</summary>
        public const float ReadFor = 0.5f;

        private static InputAction hold;
        private static bool pressed;
        private static float heldFor;

        /// <summary>The key is down and you're playing: the extra lines show.</summary>
        public static bool Held { get; private set; }
        /// <summary>You've held it over something and read it, so the hint about it can go.</summary>
        public static bool EverRead { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            hold = null;
            pressed = Held = EverRead = false;
            heldFor = 0f;
        }

        /// <summary>How tests hold the key.</summary>
        public static void Press(bool down) => pressed = down;

        /// <summary>Once a frame. Menus and screens switch the key off, so it never shows over them.</summary>
        public static void Tick(bool somethingToRead)
        {
            hold ??= InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Notebook") : null;
            Held = Time.timeScale > 0f && (pressed || (hold != null && hold.IsPressed()));
            heldFor = Held && somethingToRead ? heldFor + Time.unscaledDeltaTime : 0f;
            if (heldFor >= ReadFor) EverRead = true;
        }
    }
}
