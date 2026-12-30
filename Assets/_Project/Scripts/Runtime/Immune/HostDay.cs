using UnityEngine;

namespace Lysogenic.Immune
{
    public enum DayPart { Morning, Afternoon, Evening, Night }

    /// <summary>
    /// The host's day (Phase 31.1), worked out from the body clock's day: they wake as each day begins, and go to bed about
    /// two thirds of the way through it. While they sleep the heart and the breath slow down and so does everything that moves with
    /// them, but the immune system has the body to itself and notices you sooner. Starting numbers.
    /// </summary>
    public static class HostDay
    {
        /// <summary>When each part starts, as a share of the day.</summary>
        public const float AfternoonAt = 0.28f, EveningAt = 0.5f, NightAt = 0.68f;
        /// <summary>How long they take to drop off, and to come round before the next day starts.</summary>
        public const float DropOff = 0.04f, ComeRound = 0.03f;
        /// <summary>What a deep sleep multiplies the heart, the breath and how fast you're noticed by.</summary>
        public const float SleepHeart = 0.78f, SleepBreath = 0.8f, SleepNotice = 1.2f;

        /// <summary>0 as they wake, almost 1 just before they wake again.</summary>
        public static float Share(float day) => Mathf.Repeat(day, 1f);

        public static DayPart PartOf(float day)
        {
            float s = Share(day);
            return s >= NightAt ? DayPart.Night : s >= EveningAt ? DayPart.Evening : s >= AfternoonAt ? DayPart.Afternoon : DayPart.Morning;
        }

        /// <summary>0 awake .. 1 fast asleep, easing in and out.</summary>
        public static float Asleep(float day)
        {
            float s = Share(day);
            return Mathf.SmoothStep(0f, 1f, (s - NightAt) / DropOff) * Mathf.SmoothStep(0f, 1f, (1f - s) / ComeRound);
        }

        public static float Heart(float day) => Mathf.Lerp(1f, SleepHeart, Asleep(day));
        public static float Breath(float day) => Mathf.Lerp(1f, SleepBreath, Asleep(day));
        public static float Notice(float day) => Mathf.Lerp(1f, SleepNotice, Asleep(day));

        public static string Name(DayPart part) => part switch
        {
            DayPart.Morning => "morning",
            DayPart.Afternoon => "afternoon",
            DayPart.Evening => "evening",
            _ => "night",
        };
    }
}
