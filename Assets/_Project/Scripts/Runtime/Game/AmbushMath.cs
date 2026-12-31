using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The rules of ambushes and of the elites that roam (Phase 33.4), pure so they can be tested. The body sends a party
    /// after you once you hold enough of an organ; the more organs you've taken, the stronger it is. The first organ has
    /// no elites. The numbers are first guesses for the playtest.
    /// </summary>
    public static class AmbushMath
    {
        /// <summary>Who comes: whether a macrophage leads, how many neutrophils, and whether the leader is an elite.</summary>
        public readonly struct Party
        {
            public readonly bool Macrophage, Elite;
            public readonly int Neutrophils;

            public Party(bool macrophage, int neutrophils, bool elite)
            {
                Macrophage = macrophage;
                Neutrophils = neutrophils;
                Elite = elite;
            }

            public int Count => Neutrophils + (Macrophage ? 1 : 0);
        }

        /// <summary>Seconds between the warning and their arrival.</summary>
        public const float Warning = 2.5f;
        /// <summary>How near and how far from you they may swim in, m, and what's best.</summary>
        public const float Nearest = 12f, Furthest = 32f, Best = 18f;
        /// <summary>Seconds they're told where you are, so hiding shakes them off.</summary>
        public const float HuntSeconds = 25f;

        private static readonly float[] Shares = { 0.3f, 0.5f };

        /// <summary>Ambushes in one organ: one, or two once you've taken three.</summary>
        public static int Most(int organsTaken) => organsTaken >= 3 ? 2 : 1;

        /// <summary>How many of an organ's ambushes are behind you when you hold this <paramref name="share"/> of it.</summary>
        public static int Passed(float share)
        {
            int n = 0;
            foreach (float s in Shares) if (share >= s) n++;
            return n;
        }

        /// <summary>Whether the next one is due, with <paramref name="sent"/> sent already.</summary>
        public static bool Due(float share, int sent, int organsTaken) => sent < Most(organsTaken) && Passed(share) > sent;

        public static Party For(int organsTaken, ImmuneDifficulty d)
        {
            int extra = d == ImmuneDifficulty.Fierce ? 1 : 0, fewer = d == ImmuneDifficulty.Gentle ? 1 : 0;
            if (organsTaken <= 0) return new Party(false, 2 + extra - fewer, false);
            if (organsTaken < 4) return new Party(false, 2 + extra, true);
            return new Party(true, 2 + extra - fewer, true);
        }

        /// <summary>Exp for beating all of them, on top of what each one pays.</summary>
        public static int Bonus(Party p) => 10 * p.Count + (p.Elite ? 10 : 0);

        /// <summary>Elites roaming an organ from the start: a neutrophil once you've taken one organ, a macrophage too from four.</summary>
        public static bool EliteNeutrophil(int organsTaken) => organsTaken >= 1;
        public static bool EliteMacrophage(int organsTaken) => organsTaken >= 4;

        /// <summary>How good a place to swim in from is (higher is better), or null if it's no good.</summary>
        public static float? Score(float distance, bool inView) =>
            inView || distance < Nearest || distance > Furthest ? null : -Mathf.Abs(distance - Best);
    }
}
