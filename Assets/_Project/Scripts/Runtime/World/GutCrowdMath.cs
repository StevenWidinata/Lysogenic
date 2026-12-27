using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>The numbers for the gut's crowds of bacteria and the phages that hunt them (Phase 27.2). Starting points.</summary>
    public static class GutCrowdMath
    {
        /// <summary>How hard the Locals shove a swimmer at the middle of their patch, m/s.</summary>
        public const float Shove = 3.4f;
        /// <summary>Seconds among them before they cost you a plate, and before each one after that.</summary>
        public const float FirstSting = 2.5f, NextSting = 2f;
        /// <summary>How visible you are among the Squatters, compared with outside.</summary>
        public const float HiddenShare = 0.4f;
        /// <summary>Share of a crowd one phage gets through in a second.</summary>
        public const float EatPerSecond = 0.13f;
        /// <summary>Seconds a cleared patch lies bare, and seconds the Squatters then take to fill it.</summary>
        public const float Bare = 2.5f, FillSeconds = 3f;
        /// <summary>Phages join you this close, m, and go for a patch of Locals this close to you.</summary>
        public const float JoinRange = 2.6f, HuntRange = 9f;
        /// <summary>Seconds before a patch of Squatters that gave you a gene has another.</summary>
        public const float NextGene = 90f;
        /// <summary>The most that follow you at once.</summary>
        public const int Pack = 6;

        /// <summary>How fast the Locals push you away, <paramref name="distance"/> m from the middle.</summary>
        public static float ShoveAt(float distance, float radius, float strength) =>
            distance >= radius ? 0f : Shove * strength * (1f - 0.6f * distance / Mathf.Max(0.1f, radius));

        /// <summary>Seconds for this many phages to clear a full crowd.</summary>
        public static float ClearSeconds(int phages) => phages <= 0 ? float.PositiveInfinity : 1f / (EatPerSecond * phages);

        /// <summary>Among the Locals: counts up, and is true when a plate goes. Out of them it runs down twice as fast.</summary>
        public static bool Sting(ref float among, ref int stung, bool inside, float dt)
        {
            if (!inside)
            {
                among = Mathf.Max(0f, among - 2f * dt);
                if (among <= 0f) stung = 0;
                return false;
            }
            among += dt;
            if (among < Needed(stung)) return false;
            among = 0f;
            stung++;
            return true;
        }

        public static float Needed(int stung) => stung == 0 ? FirstSting : NextSting;
    }
}
