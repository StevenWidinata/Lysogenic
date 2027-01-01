using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The shape-shifter's tricks on the body's memory (GDD 3.3). <b>Shift</b> makes antibodies lose you for a few
    /// seconds; <b>New shape</b> makes every spike count as fresh for a while: antibodies don't grip you, T cells
    /// don't know you or the cells you opened, and the body learns nothing about your spike meanwhile (decided
    /// 2026-12-10). Times are in game seconds, so a paused game doesn't wear them off. Not saved: they're short.
    /// </summary>
    public static class Disguise
    {
        /// <summary>When New shape wears off (game time).</summary>
        public static float FreshUntil { get; private set; } = -1f;
        /// <summary>When antibodies can find you again after a Shift (game time).</summary>
        public static float LostUntil { get; private set; } = -1f;

        /// <summary>New shape is on: every spike counts as fresh.</summary>
        public static bool AllFresh => IsFresh(Time.time);
        public static float FreshLeft => Mathf.Max(0f, FreshUntil - Time.time);
        /// <summary>Antibodies can't find you: just after a Shift, or while New shape is on.</summary>
        public static bool AntibodiesLost => AntibodiesLostAt(Time.time);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Clear();

        public static bool IsFresh(float now) => now < FreshUntil;
        public static bool AntibodiesLostAt(float now) => IsFresh(now) || now < LostUntil;

        public static void WearNewShape(float seconds) => WearNewShape(seconds, Time.time);
        public static void WearNewShape(float seconds, float now) => FreshUntil = Mathf.Max(FreshUntil, now + Mathf.Max(0f, seconds));

        public static void LoseAntibodies(float seconds) => LoseAntibodies(seconds, Time.time);
        public static void LoseAntibodies(float seconds, float now) => LostUntil = Mathf.Max(LostUntil, now + Mathf.Max(0f, seconds));

        /// <summary>When a stolen face wears off (game time): until then immune cells take you for one of them.</summary>
        public static float FaceUntil { get; private set; } = -1f;
        public static bool WearsFace => Time.time < FaceUntil;
        public static void WearFace(float seconds) => FaceUntil = Mathf.Max(FaceUntil, Time.time + Mathf.Max(0f, seconds));

        /// <summary>Everything off (a new game, tests).</summary>
        public static void Clear()
        {
            FaceUntil = -1f;
            FreshUntil = -1f;
            LostUntil = -1f;
        }

        /// <summary>Whether the body knows <paramref name="spike"/> right now: learned, and New shape isn't on.</summary>
        public static bool Recognises(SpikeMemory memory, ReceptorShape spike) => Recognises(memory, spike, Time.time);

        public static bool Recognises(SpikeMemory memory, ReceptorShape spike, float now) =>
            memory != null && !IsFresh(now) && memory.IsLearned(spike);
    }
}
