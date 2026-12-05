using Lysogenic.Body;
using Lysogenic.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only body rhythm controls. F5 opens it (and frees the mouse). Sliders for the base heart and
    /// breathing rates, presets for the host's moods, and "Body still" to compare a room with and without the rhythm.
    /// </summary>
    public sealed class RhythmPanel : MonoBehaviour
    {
        private static readonly (string name, float heart, float breath)[] Presets =
        {
            ("Asleep", 52f, 8f), ("Resting", 72f, 14f), ("After coffee", 100f, 18f), ("Panicking", 150f, 32f),
        };

        private bool open;
        private Rect window = new(0, 0, 330, 270);
        private GUIStyle label;

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null || !k.f5Key.wasPressedThisFrame) return;
            open = !open;
            if (open) PointerGate.Hold();
            else PointerGate.Release();
        }

        private void OnDisable()
        {
            if (open) PointerGate.Release();
            open = false;
        }

        private void OnGUI()
        {
            BodyRhythm body = BodyRhythm.Current;
            if (!open || body == null) return;
            label ??= new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true };
            window.x = Screen.width - window.width - 16;
            window.y = 16;
            GUI.color = new Color(1f, 1f, 1f, 0.95f);
            GUILayout.BeginArea(window, GUI.skin.box);

            GUILayout.Label($"<b>Body rhythm</b>   (F5 closes)", label);
            GUILayout.Label($"Heart  {body.BaseHeartRate:0} bpm   (now {body.HeartRate:0})", label);
            body.BaseHeartRate = GUILayout.HorizontalSlider(body.BaseHeartRate, 30f, 200f);
            GUILayout.Space(6);
            GUILayout.Label($"Breathing  {body.BaseBreathRate:0} /min   (now {body.BreathRate:0.0})", label);
            body.BaseBreathRate = GUILayout.HorizontalSlider(body.BaseBreathRate, 2f, 60f);
            GUILayout.Space(8);

            GUILayout.BeginHorizontal();
            foreach (var p in Presets)
            {
                if (GUILayout.Button(p.name))
                {
                    body.BaseHeartRate = p.heart;
                    body.BaseBreathRate = p.breath;
                }
            }
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            body.Still = GUILayout.Toggle(body.Still, " Body still (compare the room frozen)");
            GUILayout.Space(8);
            Bar("Lungs", body.Sample(RhythmChannel.BreathFullness), body.IsInhaling ? "breathing in" : "breathing out");
            Bar("Valve", body.Sample(RhythmChannel.HeartValve), "");
            GUILayout.EndArea();
        }

        private void Bar(string name, float value, string note)
        {
            GUILayout.BeginHorizontal();
            GUILayout.Label(name, label, GUILayout.Width(52));
            Rect r = GUILayoutUtility.GetRect(170, 14, GUILayout.Width(170));
            r.y += 4;
            GUI.color = new Color(0f, 0f, 0f, 0.5f);
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = new Color(0.55f, 0.95f, 0.78f);
            GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(value), r.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUILayout.Label(note, label);
            GUILayout.EndHorizontal();
        }
    }
}
