using System.Text;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.DualShock;

namespace Lysogenic.Core
{
    /// <summary>
    /// On-screen key and button names (Phase 22.2). Text that names a control writes it as a token, <c>{Dock}</c>,
    /// and <see cref="Fill"/> turns it into the control bound to that action now, for whichever device you last
    /// touched: "E" on a keyboard, "RT" on an Xbox pad, "R2" on a PlayStation one. Remapping a key changes every
    /// prompt at once. <c>{Move}</c>, <c>{Turn}</c>, <c>{PullBack}</c>, <c>{Look}</c>, <c>{Pause}</c> and <c>{Back}</c> name the stick, mouse or keys that do it;
    /// <c>{Vertical+}</c> and <c>{Vertical-}</c> are rising and sinking.
    /// </summary>
    public static class Prompts
    {
        public enum Device { Keyboard, Gamepad }

        private static Device last = Device.Keyboard;
        private static bool playStation;
        private static int checkedFrame = -1;
        /// <summary>Set by tests to pin the device; null follows the player.</summary>
        public static Device? Forced { get; set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            last = Device.Keyboard;
            playStation = false;
            checkedFrame = -1;
            Forced = null;
        }

        /// <summary>The device you last used: a gamepad once a button or stick moves, the keyboard once a key or the mouse does.</summary>
        public static Device Current
        {
            get
            {
                if (Forced.HasValue) return Forced.Value;
                if (checkedFrame != Time.frameCount)
                {
                    checkedFrame = Time.frameCount;
                    Gamepad pad = Gamepad.current;
                    if (pad != null && PadActive(pad))
                    {
                        last = Device.Gamepad;
                        playStation = pad is DualShockGamepad;
                    }
                    else if ((Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame)
                             || (Mouse.current != null && (Mouse.current.delta.ReadValue().sqrMagnitude > 4f || Mouse.current.leftButton.wasPressedThisFrame)))
                        last = Device.Keyboard;
                }
                return last;
            }
        }

        public static bool UsingGamepad => Current == Device.Gamepad;

        private static bool PadActive(Gamepad pad)
        {
            if (pad.leftStick.ReadValue().sqrMagnitude > 0.16f || pad.rightStick.ReadValue().sqrMagnitude > 0.16f) return true;
            foreach (InputControl c in pad.allControls)
                if (c is UnityEngine.InputSystem.Controls.ButtonControl b && !b.synthetic && b.wasPressedThisFrame) return true;
            return false;
        }

        /// <summary>Replace every <c>{Action}</c> in <paramref name="text"/> with its control, in bold.</summary>
        public static string Fill(string text)
        {
            if (string.IsNullOrEmpty(text) || text.IndexOf('{') < 0) return text;
            var sb = new StringBuilder(text.Length + 16);
            int i = 0;
            while (i < text.Length)
            {
                int open = text.IndexOf('{', i);
                int close = open < 0 ? -1 : text.IndexOf('}', open + 1);
                if (open < 0 || close < 0)
                {
                    sb.Append(text, i, text.Length - i);
                    break;
                }
                sb.Append(text, i, open - i);
                string name = text.Substring(open + 1, close - open - 1);
                string control = Name(name);
                if (control == null) sb.Append(text, open, close - open + 1);
                else sb.Append("<b>").Append(control).Append("</b>");
                i = close + 1;
            }
            return sb.ToString();
        }

        /// <summary>The control for one token's name ("Dock", "Move"), or null if there's no such action.</summary>
        public static string Name(string token) => Name(token, Current);

        public static string Name(string token, Device device)
        {
            bool pad = device == Device.Gamepad;
            switch (token)
            {
                case "Move": return pad ? "the left stick" : Keys("Player/Move", " ", "up", "left", "down", "right");
                case "Turn": return pad ? "the left stick" : Keys("Player/Move", " / ", "left", "right");
                case "PullBack": return pad ? "the left stick back" : Keys("Player/Move", " ", "down");
                case "Look": return pad ? "the right stick" : "the mouse";
                case "Pause": return pad ? Pad("<Gamepad>/start") : "Esc";
                case "Press": return pad ? Pad("<Gamepad>/buttonSouth") : "Enter";
                case "Back": return pad ? Pad("<Gamepad>/buttonEast") : "Esc";
            }
            InputAction action = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/" + token) : null;
            if (action == null)
            {
                // A composite's half: {Vertical+} rises, {Vertical-} sinks.
                if (token.EndsWith("+") || token.EndsWith("-"))
                {
                    action = InputSystem.actions?.FindAction("Player/" + token.Substring(0, token.Length - 1));
                    if (action == null) return null;
                    int part = Bindings.IndexOf(action, token.EndsWith("+") ? "positive" : "negative", pad ? Bindings.GamepadGroup : Bindings.KeyboardGroup);
                    return part < 0 ? "?" : Control(action.bindings[part].effectivePath);
                }
                return null;
            }
            int index = Bindings.IndexOf(action, null, pad ? Bindings.GamepadGroup : Bindings.KeyboardGroup);
            return index < 0 ? (pad ? "(unbound)" : "?") : Control(action.bindings[index].effectivePath);
        }

        private static string Keys(string action, string between, params string[] parts)
        {
            InputAction a = InputSystem.actions?.FindAction(action);
            if (a == null) return "?";
            var sb = new StringBuilder();
            foreach (string p in parts)
            {
                int i = Bindings.IndexOf(a, p, Bindings.KeyboardGroup);
                if (i < 0) continue;
                if (sb.Length > 0) sb.Append(between);
                sb.Append(Control(a.bindings[i].effectivePath));
            }
            return sb.ToString();
        }

        /// <summary>A control path as it's written on screen.</summary>
        public static string Control(string path)
        {
            if (string.IsNullOrEmpty(path)) return "?";
            if (path.StartsWith("<Gamepad>")) return Pad(path);
            switch (path)
            {
                case "<Mouse>/leftButton": return "left click";
                case "<Mouse>/rightButton": return "right mouse";
                case "<Mouse>/middleButton": return "middle mouse";
                case "<Keyboard>/leftCtrl": return "Ctrl";
                case "<Keyboard>/leftShift": return "Shift";
                case "<Keyboard>/space": return "Space";
                case "<Keyboard>/tab": return "Tab";
                case "<Keyboard>/escape": return "Esc";
            }
            return InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice);
        }

        /// <summary>A gamepad control's name, in the words printed on the pad you're holding.</summary>
        public static string Pad(string path)
        {
            string c = path.Substring(path.IndexOf('/') + 1);
            bool ps = playStation;
            return c switch
            {
                "buttonSouth" => ps ? "Cross" : "A",
                "buttonEast" => ps ? "Circle" : "B",
                "buttonWest" => ps ? "Square" : "X",
                "buttonNorth" => ps ? "Triangle" : "Y",
                "leftShoulder" => ps ? "L1" : "LB",
                "rightShoulder" => ps ? "R1" : "RB",
                "leftTrigger" => ps ? "L2" : "LT",
                "rightTrigger" => ps ? "R2" : "RT",
                "leftStickPress" => ps ? "L3" : "LS",
                "rightStickPress" => ps ? "R3" : "RS",
                "start" => ps ? "Options" : "Menu",
                "select" => ps ? "Share" : "View",
                "dpad/up" => "D-pad up",
                "dpad/down" => "D-pad down",
                "dpad/left" => "D-pad left",
                "dpad/right" => "D-pad right",
                _ => InputControlPath.ToHumanReadableString(path, InputControlPath.HumanReadableStringOptions.OmitDevice),
            };
        }
    }
}
