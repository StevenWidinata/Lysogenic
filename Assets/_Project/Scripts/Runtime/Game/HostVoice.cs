using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The person you're inside, heard muffled through the tissue: one line at a time, shown as a subtitle.
    /// Placeholder until there's recorded audio.
    /// </summary>
    public static class HostVoice
    {
        private static float until;

        public static string Line { get; private set; }
        public static bool Speaking => !string.IsNullOrEmpty(Line) && Time.time < until;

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
        }

        public static void Hush() => until = 0f;
    }
}
