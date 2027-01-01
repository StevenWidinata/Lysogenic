using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// Menus without a mouse (Phase 22.2): the d-pad, the left stick or the arrow keys move a focus through the
    /// controls on screen in the order they're drawn, A (Cross) or Enter presses the one in focus, left and right
    /// change a slider or a choice, and B (Circle) goes back. The focus shows as a thick gold ring and the spike, and only once you
    /// navigate; moving the mouse hides it again. Every <see cref="UiStyle"/> control takes part on its own.
    /// </summary>
    public static class UiNav
    {
        private const float RepeatDelay = 0.4f, RepeatEvery = 0.13f;

        private static int count, shownCount, lastCount;
        private static int keyFrame = -1;
        private static EventType keyType;
        private static int pendingMove, pendingSide;
        private static bool pendingSubmit, pendingBack;
        private static int heldDir, heldSide;
        private static float heldSince, lastRepeat;

        /// <summary>The control in focus, by draw order, or -1.</summary>
        public static int Focus { get; private set; } = -1;
        /// <summary>The focus ring is showing (a gamepad or the arrow keys moved it since the mouse last did).</summary>
        public static bool Active { get; private set; }
        /// <summary>Where the control in focus was drawn, in screen space (for scrolling it into view).</summary>
        public static Rect FocusRect { get; private set; }
        /// <summary>B, Circle or Backspace went down this frame: go back a screen.</summary>
        public static bool BackPressed { get; private set; }
        /// <summary>The shoulder buttons this frame: -1 for LB, +1 for RB (flip pages).</summary>
        public static int PageFlip { get; private set; }
        /// <summary>OnGUI has drawn at least one control since startup (it doesn't in a headless test run).</summary>
        public static bool EverDrawn { get; private set; }
        /// <summary>The place in the order of the control drawn last, for a grid's own left and right.</summary>
        public static int LastIndex { get; private set; } = -1;
        /// <summary>Controls drawn last frame.</summary>
        public static int Count => lastCount;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            count = shownCount = lastCount = 0;
            keyFrame = -1;
            pendingMove = pendingSide = heldDir = heldSide = 0;
            pendingSubmit = false;
            Focus = -1;
            Mover = null;
            Active = false;
            BackPressed = false;
            PageFlip = 0;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Make()
        {
            var go = new GameObject("UI Nav") { hideFlags = HideFlags.HideAndDontSave };
            Object.DontDestroyOnLoad(go);
            go.AddComponent<Runner>();
        }

        /// <summary>
        /// A new screen opened: forget the old focus. On a gamepad the ring starts on the first control (the main
        /// action, drawn first), unless <paramref name="focusFirst"/> is false (a list that opens on its own choice).
        /// </summary>
        public static void Reset(bool focusFirst = true)
        {
            bool pad = Lysogenic.Core.Prompts.UsingGamepad;
            Active = pad;
            Focus = pad && focusFirst ? 0 : -1;
            pendingMove = pendingSide = 0;
            pendingSubmit = false;
        }

        /// <summary>Simulated input, for tests: move the focus, nudge, press.</summary>
        public static void Simulate(int move = 0, int side = 0, bool submit = false, bool back = false)
        {
            Active = true;
            pendingBack |= back;
            if (move != 0) Step(move);
            if (side != 0) Across(side);
            pendingSubmit |= submit;
        }

        /// <summary>
        /// Called by each control as it's drawn: its place in the order, and the ring if it's in focus. Call after
        /// drawing the control so the ring sits on top.
        /// </summary>
        public static int Register(Rect r)
        {
            Event e = Event.current;
            if (e == null) return -1;
            if (keyFrame != Time.frameCount || keyType != e.type)
            {
                keyFrame = Time.frameCount;
                keyType = e.type;
                count = 0;
            }
            int index = LastIndex = count++;
            if (e.type == EventType.Repaint)
            {
                EverDrawn = true;
                shownCount = Mathf.Max(shownCount, count);
                if (Active && index == Focus)
                {
                    FocusRect = new Rect(GUIUtility.GUIToScreenPoint(r.position), r.size);
                    UiStyle.Ring(r);
                }
            }
            return index;
        }

        /// <summary>True once, when the control at <paramref name="index"/> is in focus and A or Enter is pressed.</summary>
        public static bool Pressed(int index)
        {
            if (!Active || index != Focus || !pendingSubmit || Event.current == null || Event.current.type != EventType.Repaint) return false;
            pendingSubmit = false;
            return true;
        }

        /// <summary>The control at <paramref name="index"/> has the focus ring (a screen can select what's in focus).</summary>
        public static bool IsFocused(int index) => Active && index >= 0 && index == Focus;

        /// <summary>The right stick's up and down this frame, for scrolling a page of text (-1..1, up is positive).</summary>
        public static float ScrollStick
        {
            get
            {
                Gamepad pad = Gamepad.current;
                if (pad == null) return 0f;
                float y = pad.rightStick.ReadValue().y;
                return Mathf.Abs(y) < 0.2f ? 0f : y;
            }
        }

        /// <summary>
        /// After a scroll view whose on-screen rect is <paramref name="view"/>: if the control in focus is drawn inside
        /// it but out of sight, scroll so it shows. Call on Repaint, after GUI.EndScrollView.
        /// </summary>
        public static void KeepInView(ref Vector2 scroll, Rect view)
        {
            if (!Active || Focus < 0 || Event.current == null || Event.current.type != EventType.Repaint) return;
            Rect f = FocusRect;
            Rect v = new Rect(GUIUtility.GUIToScreenPoint(view.position), view.size);
            if (f.center.x < v.x || f.center.x > v.xMax) return;
            if (f.y < v.y) scroll.y -= v.y - f.y + 8f;
            else if (f.yMax > v.yMax) scroll.y += f.yMax - v.yMax + 8f;
            scroll.y = Mathf.Max(0f, scroll.y);
        }

        /// <summary>-1, 0 or +1 once: left or right on the control at <paramref name="index"/> while it's in focus.</summary>
        public static int Side(int index)
        {
            if (!Active || index != Focus || pendingSide == 0 || Event.current == null || Event.current.type != EventType.Repaint) return 0;
            int s = (int)Mathf.Sign(pendingSide);
            pendingSide = 0;
            return s;
        }

        /// <summary>Put the focus on the control at <paramref name="index"/> (a grid's sideways move, or a screen's own first pick).</summary>
        public static void MoveTo(int index)
        {
            Active = true;
            Focus = index;
        }

        /// <summary>True for a control that moves the ring (the d-pad, the arrow keys), so a screen doesn't also act on it.</summary>
        public static bool Moves(InputControl control)
        {
            if (control == null) return false;
            if (control.parent is UnityEngine.InputSystem.Controls.DpadControl) return true;
            Keyboard kb = Keyboard.current;
            return kb != null && (control == kb.upArrowKey || control == kb.downArrowKey || control == kb.leftArrowKey || control == kb.rightArrowKey);
        }

        /// <summary>
        /// A screen whose controls aren't in a list: where the ring goes from a control (-1: none yet) when you push across
        /// and down. Set while the screen is open, null after.
        /// </summary>
        public static System.Func<int, int, int, int> Mover { get; set; }

        private static void Across(int side)
        {
            if (Mover != null) { Active = true; Focus = Mover(Focus, side, 0); }
            else pendingSide += side;
        }

        private static void Step(int dir)
        {
            if (Mover != null) { Active = true; Focus = Mover(Focus, 0, dir); return; }
            int n = Mathf.Max(1, lastCount);
            Focus = Focus < 0 ? (dir > 0 ? 0 : n - 1) : ((Focus + dir) % n + n) % n;
        }

        [DefaultExecutionOrder(-100)]
        private sealed class Runner : MonoBehaviour
        {
            private void Update()
            {
                float now = Time.unscaledTime;
                Gamepad pad = Gamepad.current;
                Keyboard kb = Keyboard.current;
                Mouse mouse = Mouse.current;

                // A press that starts and ends inside one frame still counts (wasPressedThisFrame); holding repeats.
                int pressDir = 0, pressSide = 0;
                if (kb != null)
                {
                    if (kb.upArrowKey.wasPressedThisFrame) pressDir = -1;
                    else if (kb.downArrowKey.wasPressedThisFrame) pressDir = 1;
                    if (kb.leftArrowKey.wasPressedThisFrame) pressSide = -1;
                    else if (kb.rightArrowKey.wasPressedThisFrame) pressSide = 1;
                }
                if (pad != null)
                {
                    if (pad.dpad.up.wasPressedThisFrame) pressDir = -1;
                    else if (pad.dpad.down.wasPressedThisFrame) pressDir = 1;
                    if (pad.dpad.left.wasPressedThisFrame) pressSide = -1;
                    else if (pad.dpad.right.wasPressedThisFrame) pressSide = 1;
                }

                int dir = 0, side = 0;
                if (pad != null)
                {
                    Vector2 s = pad.leftStick.ReadValue() + pad.dpad.ReadValue();
                    if (Mathf.Abs(s.y) > 0.5f && Mathf.Abs(s.y) >= Mathf.Abs(s.x)) dir = s.y > 0f ? -1 : 1;
                    else if (Mathf.Abs(s.x) > 0.5f) side = s.x > 0f ? 1 : -1;
                }
                if (kb != null)
                {
                    if (kb.upArrowKey.isPressed) dir = -1;
                    else if (kb.downArrowKey.isPressed) dir = 1;
                    if (kb.leftArrowKey.isPressed) side = -1;
                    else if (kb.rightArrowKey.isPressed) side = 1;
                }

                // A step on the first push, then repeats while held.
                if (pressDir != 0 || pressSide != 0)
                {
                    heldSince = lastRepeat = now;
                    bool wasActive = Active;
                    Active = true;
                    if (pressDir != 0) Step(wasActive || Focus >= 0 ? pressDir : 1);
                    else Across(pressSide);
                    if (dir == 0 && side == 0) { dir = pressDir; side = pressSide; }
                }
                else if (dir != 0 || side != 0)
                {
                    bool fresh = dir != heldDir || side != heldSide;
                    if (fresh || (now - heldSince > RepeatDelay && now - lastRepeat > RepeatEvery))
                    {
                        if (fresh) heldSince = now;
                        lastRepeat = now;
                        bool wasActive = Active;
                        Active = true;
                        if (dir != 0) Step(wasActive || Focus >= 0 ? dir : 1);
                        else Across(side);
                    }
                }
                heldDir = dir;
                heldSide = side;

                bool submit = (pad != null && pad.buttonSouth.wasPressedThisFrame)
                              || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));
                if (submit && Active && Focus >= 0) pendingSubmit = true;
                else if (submit && pad != null && pad.buttonSouth.wasPressedThisFrame && shownCount > 0)
                {
                    // The first press on a pad shows the focus on the first control rather than pressing blind.
                    Active = true;
                    if (Focus < 0) Focus = 0;
                }
                BackPressed = pendingBack || (pad != null && pad.buttonEast.wasPressedThisFrame) || (kb != null && kb.backspaceKey.wasPressedThisFrame);
                pendingBack = false;
                PageFlip = pad == null ? 0 : pad.rightShoulder.wasPressedThisFrame ? 1 : pad.leftShoulder.wasPressedThisFrame ? -1 : 0;

                if (mouse != null && Active && (mouse.delta.ReadValue().sqrMagnitude > 9f || mouse.leftButton.wasPressedThisFrame)) Active = false;

                // Nothing on screen: nothing to focus. The count is rebuilt by this frame's drawing.
                lastCount = shownCount;
                shownCount = 0;
                if (lastCount == 0) Focus = -1;
                else if (Focus >= lastCount) Focus = lastCount - 1;
            }
        }
    }
}
