using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The person you're inside, heard muffled through the tissue: one line at a time, shown as a subtitle.
    /// Heard as muffled babble that follows the line (Audio/HostSounds.cs). A line in square brackets is a sound, not
    /// speech (a phone buzzing), so the subtitles tell you what's happening out there with the sound off.
    /// </summary>
    public static class HostVoice
    {
        private static float until;

        public static string Line { get; private set; }
        public static bool Speaking => !string.IsNullOrEmpty(Line) && Time.time < until;
        /// <summary>A line was said, and for how long it shows.</summary>
        public static event System.Action<string, float> Said;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Line = null;
            until = 0f;
        }

        public static void Say(string line, float seconds)
        {
            Line = line;
            until = Time.time + seconds;
            Said?.Invoke(line, seconds);
        }

        public static void Hush() => until = 0f;
    }
}
