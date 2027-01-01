using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Subtitles and sound captions (Phase 22.1), low in the middle of the screen on a plum plate, a size up with
    /// large subtitles on. The host's lines show when subtitles are on; bracketed lines ("[a phone buzzing]") and the
    /// captions above them when sound captions are on. It also writes the danger captions: an immune cell close enough
    /// to be heard but not on screen (off to the side, behind you or lost in the fog) gets a line saying what it
    /// sounds like and which side it's on, as its voice would tell a hearing player.
    /// </summary>
    public sealed class HostVoiceHud : MonoBehaviour
    {
        /// <summary>A voice this loud (before the effects slider) or louder is worth a caption.</summary>
        public const float CaptionLoudness = 0.06f;

        private readonly HashSet<ImmuneAgent> heard = new();
        private readonly List<ImmuneAgent> gone = new();
        private GUIStyle speech, sound;
        private bool largeWas;

        private void OnDisable() => Captions.Clear();

        private void Update()
        {
            Captions.Expire();
            GameSession session = GameSession.Current;
            Camera cam = Camera.main;
            if (cam == null || (session != null && session.State != GameSession.Mode.Playing))
            {
                heard.Clear();
                return;
            }
            DangerCaptions(cam);
        }

        /// <summary>Caption each immune cell that can be heard but not seen; refresh it while that lasts.</summary>
        private void DangerCaptions(Camera cam)
        {
            Vector3 ear = cam.transform.position;
            float fog = AgentVoiceMath.Fog;
            gone.Clear();
            gone.AddRange(heard);
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (a == null || !a.isActiveAndEnabled || a.IsPopped) continue;
                Vector3 to = a.transform.position - ear;
                float d = to.magnitude;
                (float loud, _) = AgentVoices.Loudness(a, d);
                if (loud < CaptionLoudness) continue;
                gone.Remove(a);
                bool seen = CaptionMath.Seen(cam.WorldToViewportPoint(a.transform.position), d, fog);
                string key = "agent" + a.GetEntityId();
                if (seen)
                {
                    heard.Remove(a);
                    continue;
                }
                heard.Add(a);
                if (!GameSettings.SoundCaptions) continue;
                Transform c = cam.transform;
                string side = CaptionMath.Side(c.right, c.up, c.forward, to);
                Captions.Show(key, CaptionMath.Line(AgentVoices.KindOf(a), a.IsHunting, side), 1.2f);
            }
            foreach (ImmuneAgent a in gone) heard.Remove(a);
        }

        private void OnGUI()
        {
            UiStyle.Begin();
            bool large = GameSettings.LargeSubtitles;
            if (speech == null || large != largeWas)
            {
                int size = large ? UiStyle.Heading : UiStyle.Large;
                speech = UiStyle.Label(size, UiStyle.PlateText, TextAnchor.MiddleCenter, wrap: true);
                speech.padding = new RectOffset(18, 18, 6, 6);
                sound = UiStyle.Label(size - 2, UiStyle.MintLight, TextAnchor.MiddleCenter, wrap: true);
                sound.padding = new RectOffset(16, 16, 4, 4);
                largeWas = large;
            }

            float w = Mathf.Min(large ? 760f : 620f, Screen.width - 40f);
            float bottom = Screen.height * 0.86f;
            // A neighbour calling out to you: words, not a sound, so they always show.
            if (FavourRunner.Current != null && FavourRunner.Current.Saying is { } call && (TalkScreen.Current == null || !TalkScreen.Current.IsOpen) && Time.timeScale > 0f)
                bottom = Plate($"<b><color=#D5F08A>{call.Name}:</color></b> {call.Line}", speech, w, bottom) - 6f;
            if (HostVoice.Speaking)
            {
                string line = HostVoice.Line;
                bool isSound = line.StartsWith("[");
                if (isSound ? GameSettings.SoundCaptions : GameSettings.Subtitles)
                    bottom = Plate(line, isSound ? sound : speech, w, bottom) - 6f;
            }
            if (!GameSettings.SoundCaptions) return;
            for (int i = Captions.Shown.Count - 1; i >= 0; i--)
                bottom = Plate(Captions.Shown[i].Text, sound, w, bottom) - 6f;
        }

        /// <summary>One line on a plate whose bottom edge is at <paramref name="bottom"/>, as wide as its text. Returns its top.</summary>
        private static float Plate(string text, GUIStyle style, float maxWidth, float bottom)
        {
            var content = new GUIContent(text);
            float w = Mathf.Min(maxWidth, style.CalcSize(content).x + 4f);
            float h = style.CalcHeight(content, w);
            var r = new Rect((Screen.width - w) * 0.5f, bottom - h, w, h);
            UiStyle.PlateAt(r);
            GUI.Label(r, text, style);
            return r.y;
        }
    }
}
