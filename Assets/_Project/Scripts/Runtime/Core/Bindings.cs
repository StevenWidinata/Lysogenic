using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Core
{
    /// <summary>
    /// Remappable controls (Phase 22.1, GDD 9 and 10). Every action you play with can be given another key, mouse
    /// button or gamepad button; the overrides are kept in PlayerPrefs and loaded before the first scene. A control
    /// that's already used by another action in the same scheme is swapped onto that action, so no two share one and
    /// none is left with nothing. The look (mouse and right stick), moving on a stick and Pause (Esc, Start) stay fixed.
    /// </summary>
    public static class Bindings
    {
        public const string KeyboardGroup = "Keyboard&Mouse";
        public const string GamepadGroup = "Gamepad";
        private const string PrefsKey = "lysogenic.bindings";

        public sealed class Row
        {
            public string Label;
            /// <summary>"Player/Dock".</summary>
            public string Action;
            /// <summary>A composite's part ("up", "positive"), or null for a plain binding.</summary>
            public string Part;
            /// <summary>Shown instead of a gamepad binding that can't be changed ("Left stick").</summary>
            public string PadFixed;
        }

        public static readonly IReadOnlyList<Row> Rows = new[]
        {
            new Row { Label = "Swim forward", Action = "Player/Move", Part = "up", PadFixed = "Left stick" },
            new Row { Label = "Swim back", Action = "Player/Move", Part = "down", PadFixed = "Left stick" },
            new Row { Label = "Swim left", Action = "Player/Move", Part = "left", PadFixed = "Left stick" },
            new Row { Label = "Swim right", Action = "Player/Move", Part = "right", PadFixed = "Left stick" },
            new Row { Label = "Rise, spring off a wall", Action = "Player/Vertical", Part = "positive" },
            new Row { Label = "Sink, let go of a wall", Action = "Player/Vertical", Part = "negative" },
            new Row { Label = "Scan (hold)", Action = "Player/Scan" },
            new Row { Label = "Dock with a cell", Action = "Player/Dock" },
            new Row { Label = "Attack, break free", Action = "Player/Ram" },
            new Row { Label = "Dodge", Action = "Player/Dash" },
            new Row { Label = "Switch target", Action = "Player/SwitchTarget" },
            new Row { Label = "Burst the cell", Action = "Player/Burst" },
            new Row { Label = "Send the swarm", Action = "Player/SwarmSend" },
            new Row { Label = "Call the swarm back", Action = "Player/SwarmRecall" },
            new Row { Label = "Swap spike", Action = "Player/SwapSpike" },
            new Row { Label = "Mutations", Action = "Player/Mutate" },
            new Row { Label = "Skill", Action = "Player/Skill" },
            new Row { Label = "Ultimate", Action = "Player/Ultimate" },
            new Row { Label = "Facts (hold)", Action = "Player/Notebook" },
            new Row { Label = "Body map", Action = "Player/Map" },
        };

        private static InputActionRebindingExtensions.RebindingOperation op;
        private static Row listeningRow;
        private static string listeningGroup;

        /// <summary>A binding changed (remapped, swapped or reset).</summary>
        public static event Action Changed;

        /// <summary>When the last listen ended (unscaled), so the click that bound a mouse button isn't also a click on the menu.</summary>
        public static float ListenEndedAt { get; private set; } = -10f;

        public static bool IsListening => op != null;

        public static bool IsListeningTo(Row row, string group) => op != null && listeningRow == row && listeningGroup == group;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            op = null;
            listeningRow = null;
            listeningGroup = null;
            Changed = null;
            ListenEndedAt = -10f;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Load()
        {
            string json = PlayerPrefs.GetString(PrefsKey, "");
            if (string.IsNullOrEmpty(json) || InputSystem.actions == null) return;
            try { InputSystem.actions.LoadBindingOverridesFromJson(json); }
            catch (Exception e) { Debug.LogWarning($"[Lysogenic] Couldn't load key bindings, using the defaults: {e.Message}"); }
        }

        public static void Save()
        {
            if (InputSystem.actions == null) return;
            PlayerPrefs.SetString(PrefsKey, InputSystem.actions.SaveBindingOverridesAsJson());
            PlayerPrefs.Save();
        }

        public static void ResetAll()
        {
            CancelListening();
            if (InputSystem.actions == null) return;
            InputSystem.actions.RemoveAllBindingOverrides();
            PlayerPrefs.DeleteKey(PrefsKey);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>Drop every override in memory without touching what's saved. For tests.</summary>
        public static void ClearOverrides()
        {
            CancelListening();
            InputSystem.actions?.RemoveAllBindingOverrides();
        }

        /// <summary>The index of <paramref name="row"/>'s binding in <paramref name="group"/>, or -1 if it has none there.</summary>
        public static int IndexOf(InputAction action, string part, string group)
        {
            var bindings = action.bindings;
            for (int i = 0; i < bindings.Count; i++)
            {
                InputBinding b = bindings[i];
                if (b.isComposite || !InGroup(b, group)) continue;
                if (part == null ? b.isPartOfComposite : !b.isPartOfComposite || !string.Equals(b.name, part, StringComparison.OrdinalIgnoreCase)) continue;
                return i;
            }
            return -1;
        }

        private static bool InGroup(InputBinding b, string group) =>
            b.groups != null && Array.IndexOf(b.groups.Split(InputBinding.Separator), group) >= 0;

        public static InputAction ActionOf(Row row) => InputSystem.actions != null ? InputSystem.actions.FindAction(row.Action) : null;

        /// <summary>The control's path now (with any override), or null.</summary>
        public static string PathOf(Row row, string group)
        {
            InputAction a = ActionOf(row);
            if (a == null) return null;
            int i = IndexOf(a, row.Part, group);
            return i < 0 ? null : a.bindings[i].effectivePath;
        }

        /// <summary>What's bound, in the words the prompts use ("E", "Space", "left click", "RT").</summary>
        public static string Display(Row row, string group)
        {
            InputAction a = ActionOf(row);
            if (a == null) return "";
            int i = IndexOf(a, row.Part, group);
            if (i < 0) return group == GamepadGroup && row.PadFixed != null ? row.PadFixed : "None";
            string name = Prompts.Control(a.bindings[i].effectivePath);
            return name.Length > 0 ? char.ToUpperInvariant(name[0]) + name.Substring(1) : name;
        }

        /// <summary>Wait for the next key or button and bind it to <paramref name="row"/> in <paramref name="group"/>. Esc cancels.</summary>
        public static void Listen(Row row, string group)
        {
            CancelListening();
            InputAction action = ActionOf(row);
            if (action == null) return;
            int index = IndexOf(action, row.Part, group);
            if (index < 0) return;
            string before = action.bindings[index].effectivePath;
            bool wasEnabled = action.enabled;
            action.Disable();
            listeningRow = row;
            listeningGroup = group;
            var rebind = action.PerformInteractiveRebinding(index)
                .WithCancelingThrough("<Keyboard>/escape")
                .WithControlsExcluding("<Pointer>/position")
                .WithControlsExcluding("<Pointer>/delta")
                .WithControlsExcluding("<Mouse>/scroll")
                .WithControlsExcluding("<Keyboard>/anyKey")
                .WithControlsExcluding("<Gamepad>/start")
                .OnMatchWaitForAnother(0.08f);
            if (group == GamepadGroup) rebind.WithControlsHavingToMatchPath("<Gamepad>");
            else rebind.WithControlsHavingToMatchPath("<Keyboard>").WithControlsHavingToMatchPath("<Mouse>");
            // Sticks are fixed: a stick moved while listening shouldn't become a button.
            rebind.WithControlsExcluding("<Gamepad>/leftStick").WithControlsExcluding("<Gamepad>/rightStick");
            op = rebind
                .OnComplete(o => End(action, wasEnabled, () => Swap(row, group, before)))
                .OnCancel(o => End(action, wasEnabled, null))
                .Start();
        }

        public static void CancelListening()
        {
            if (op == null) return;
            op.Cancel();
        }

        private static void End(InputAction action, bool wasEnabled, Action then)
        {
            var o = op;
            op = null;
            listeningRow = null;
            listeningGroup = null;
            o?.Dispose();
            ListenEndedAt = Time.unscaledTime;
            then?.Invoke();
            if (wasEnabled) action.Enable();
            Save();
            Changed?.Invoke();
        }

        /// <summary>
        /// <paramref name="row"/> now has a control another row in the same scheme had: give that row the one
        /// <paramref name="row"/> had before.
        /// </summary>
        private static void Swap(Row row, string group, string before)
        {
            string now = PathOf(row, group);
            if (string.IsNullOrEmpty(now) || now == before) return;
            foreach (Row other in Rows)
            {
                if (other == row || PathOf(other, group) != now) continue;
                InputAction a = ActionOf(other);
                a.ApplyBindingOverride(IndexOf(a, other.Part, group), before);
            }
        }

        /// <summary>Rows in <paramref name="group"/> that share a control with another row (none, if swapping works). For tests.</summary>
        public static int Clashes(string group)
        {
            int n = 0;
            var seen = new HashSet<string>();
            foreach (Row r in Rows)
            {
                string p = PathOf(r, group);
                if (string.IsNullOrEmpty(p)) continue;
                if (!seen.Add(p)) n++;
            }
            return n;
        }

        /// <summary>Bind <paramref name="row"/> to <paramref name="path"/> as if it had been pressed, swapping any clash. For tests.</summary>
        public static void Assign(Row row, string group, string path)
        {
            InputAction action = ActionOf(row);
            int index = IndexOf(action, row.Part, group);
            string before = action.bindings[index].effectivePath;
            action.ApplyBindingOverride(index, path);
            Swap(row, group, before);
            Changed?.Invoke();
        }
    }
}
