using System;
using System.Globalization;
using Lysogenic.Core;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Phase 24.1: "Give feedback" on the title and the pause menu, and one small note after you take the lungs. It opens
    /// a form whose address is in Resources/feedback-link.txt; while that's empty nothing about feedback shows. The word
    /// PROGRESS in the address is swapped for <see cref="Progress"/>: the player sees it filled in on the form and can
    /// change it. Nothing is sent from the game itself.
    /// </summary>
    public sealed class Feedback : MonoBehaviour
    {
        public const string LinkFile = "feedback-link", Placeholder = "PROGRESS", AskedHint = "feedback-asked";
        private const float AskAfter = 14f, AskFor = 14f;

        private static string link;
        private static string progress;
        private static float blockedAt = -100f;
        private static Feedback current;

        private float playing, frameTime;
        private int frames;
        private float askAt = -1f, shownUntil = -1f;
        private GUIStyle text;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            link = progress = null;
            blockedAt = -100f;
            current = null;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Make()
        {
            var go = new GameObject("Feedback") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            current = go.AddComponent<Feedback>();
        }

        /// <summary>The form's address, or empty.</summary>
        public static string Link
        {
            get
            {
                if (link == null)
                {
                    var file = Resources.Load<TextAsset>(LinkFile);
                    link = Clean(file != null ? file.text : "");
                }
                return link;
            }
        }

        /// <summary>There is a form to open.</summary>
        public static bool Available => Link.Length > 0;

        /// <summary>The browser wouldn't open the form a moment ago (it only does for a real click or key).</summary>
        public static bool WasBlocked => Time.unscaledTime - blockedAt < 6f;

        /// <summary>The first line that is a web address; anything else counts as no address.</summary>
        public static string Clean(string file)
        {
            foreach (string line in (file ?? "").Split('\n'))
            {
                string l = line.Trim();
                if (l.StartsWith("https://", StringComparison.Ordinal)) return l;
            }
            return "";
        }

        /// <summary>The form's address with <paramref name="where"/> filled in.</summary>
        public static string Address(string form, string where) => form.Replace(Placeholder, Uri.EscapeDataString(where ?? ""));

        public static void Open()
        {
            if (!Available) return;
            if (current != null) current.Note();
            string address = Address(Link, progress ?? $"Version {Application.version}");
            if (WebPage.Open(address)) blockedAt = -100f;
            else blockedAt = Time.unscaledTime;
        }

        /// <summary>How far you are and how it runs, in one readable line.</summary>
        public static string Progress(string version, float minutes, int level, int cells, bool boss, bool lungs, bool pad, float fps, GraphicsQuality quality)
        {
            string line = string.Format(CultureInfo.InvariantCulture, "Version {0}, {1:0} min this visit, level {2}, {3} lung cells", version, minutes, level, cells);
            if (boss) line += ", dust keeper beaten";
            if (lungs) line += ", lungs taken";
            line += pad ? ", gamepad" : ", mouse and keyboard";
            if (fps > 0f) line += string.Format(CultureInfo.InvariantCulture, ", {0:0} fps on {1}", fps, quality);
            return line;
        }

        private void OnEnable() => LungsCough.Finished += OnLungsTaken;
        private void OnDisable() => LungsCough.Finished -= OnLungsTaken;

        // Once the noise has died down, not on top of the cough.
        private void OnLungsTaken(LungsCough cough) => askAt = playing + AskAfter;

        private void Update()
        {
            GameSession session = GameSession.Current;
            if (session == null || session.State != GameSession.Mode.Playing || Time.timeScale <= 0.01f) return;
            float dt = Time.unscaledDeltaTime;
            playing += dt;
            frames++;
            frameTime += dt;
            if (playing % 5f < dt) Note();
            if (askAt >= 0f && playing >= askAt)
            {
                askAt = -1f;
                if (!Available || session.HintDone(AskedHint)) return;
                session.MarkHintDone(AskedHint);
                shownUntil = playing + AskFor;
            }
        }

        /// <summary>Remember where you are, for when the button is pressed from the title.</summary>
        private void Note()
        {
            GameSession session = GameSession.Current;
            if (session == null || session.State != GameSession.Mode.Playing) return;
            progress = Progress(Application.version, playing / 60f, Experience.Level, session.TakenCells("Zone_Lungs"), session.IsBossBeaten("dust-keeper"),
                session.IsOrganFinished("Lungs"), Prompts.UsingGamepad, frameTime > 1f ? frames / frameTime : 0f, GameSettings.Graphics);
        }

        private void OnGUI()
        {
            GameSession session = GameSession.Current;
            if (playing >= shownUntil || session == null || session.State != GameSession.Mode.Playing || Time.timeScale <= 0.01f) return;
            UiStyle.Begin();
            text ??= UiStyle.Label(UiStyle.Body, UiStyle.PlateText, TextAnchor.MiddleLeft, wrap: true);
            var r = new Rect(16f, 150f, Mathf.Min(340f, Screen.width - 32f), 66f);
            UiStyle.Toast(r, UiStyle.Mint);
            GUI.Label(new Rect(r.x + 20f, r.y, r.width - 32f, r.height), Prompts.Fill("The lungs are yours! What did you think? {Pause}, then \"Give feedback\"."), text);
        }
    }
}
