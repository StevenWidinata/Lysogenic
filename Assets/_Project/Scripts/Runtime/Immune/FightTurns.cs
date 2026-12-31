using System.Collections.Generic;
using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// How immune cells fight as a team (Phase 33.3): they take turns, so a group is hard but fair. One attacks at a time
    /// (two on Fierce) with a breather between attacks, and whoever has waited longest goes next. The others spread out
    /// round your sides, and a macrophage braces itself in your way. A cell you've knocked dizzy gives its turn up, so
    /// the rest don't stand and watch while you beat it. Bosses don't take part.
    /// </summary>
    public static class FightTurns
    {
        /// <summary>Only cells this near you are in the same fight, m.</summary>
        public const float FightRange = 20f;
        /// <summary>How far from you the waiting ones keep, m.</summary>
        public const float FlankDistance = 6f;
        /// <summary>Where the flankers stand, degrees round you from whoever is in front.</summary>
        public const float FirstFlank = 100f, LastFlank = 260f;

        // ---- The rules, pure so they can be tested ----

        public static int AtOnce(ImmuneDifficulty d) => d == ImmuneDifficulty.Fierce ? 2 : 1;

        /// <summary>Seconds after one cell's attack before another may start.</summary>
        public static float Breather(ImmuneDifficulty d) => d switch
        {
            ImmuneDifficulty.Gentle => 1.5f,
            ImmuneDifficulty.Fierce => 0.4f,
            _ => 0.9f,
        };

        /// <summary>
        /// Whether a cell may attack now: with <paramref name="attacking"/> others at it, <paramref name="sinceLast"/>
        /// seconds after another's last attack, and nobody who has waited longer.
        /// </summary>
        public static bool MayAttack(int attacking, float sinceLast, bool someoneWaitedLonger, ImmuneDifficulty d) =>
            attacking < AtOnce(d) && !someoneWaitedLonger && sinceLast >= Breather(d);

        /// <summary>
        /// The angle for flanker <paramref name="index"/> of <paramref name="count"/>, counted round from the front. A lone
        /// one takes the side it's already on (<paramref name="nowAt"/>, degrees).
        /// </summary>
        public static float FlankAngle(int index, int count, float nowAt)
        {
            if (count <= 1) return nowAt <= 180f ? FirstFlank : LastFlank;
            return Mathf.Lerp(FirstFlank, LastFlank, Mathf.Clamp01(index / (count - 1f)));
        }

        /// <summary>Degrees, 0 to 360, round <paramref name="centre"/> from <paramref name="front"/> to <paramref name="at"/>, seen from above.</summary>
        public static float AngleRound(Vector3 centre, Vector3 front, Vector3 at)
        {
            Vector3 a = Flat(front - centre), b = Flat(at - centre);
            return Mathf.Repeat(Vector3.SignedAngle(a, b, Vector3.up), 360f);
        }

        private static Vector3 Flat(Vector3 v)
        {
            v.y = 0f;
            return v.sqrMagnitude > 1e-4f ? v.normalized : Vector3.forward;
        }

        // ---- The fight going on now ----

        private static readonly List<ImmuneAgent> flankers = new();

        /// <summary>Whether <paramref name="asking"/> may start its attack on you now. It's asked every frame it's ready to.</summary>
        public static bool Mine(ImmuneAgent asking, Vector3 you)
        {
            int attacking = 0;
            float last = -100f;
            bool longer = false;
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (a == asking || !InFight(a, you)) continue;
                if (!a.IsStunned && (a.IsWarning || a.IsStriking || a.IsHolding)) attacking++;
                if (a.IsWaiting && a.LastTurnAt < asking.LastTurnAt) longer = true;
                last = Mathf.Max(last, a.LastTurnAt);
            }
            return MayAttack(attacking, Time.time - last, longer, GameSettings.Difficulty);
        }

        /// <summary>Where <paramref name="flanker"/> should wait: spread round your sides, away from whoever is in front.</summary>
        public static Vector3 WaitAt(ImmuneAgent flanker, Vector3 you)
        {
            // In front: a macrophage in your way if there is one, else whoever is attacking.
            ImmuneAgent front = null;
            flankers.Clear();
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (!InFight(a, you) || !a.IsAfterYou) continue;
                if (a is Macrophage) { if (front is not Macrophage) front = a; }
                else if (a.IsWaiting) flankers.Add(a);
                else if (front == null) front = a;
            }
            Vector3 ahead = front != null && front != flanker ? front.transform.position : flanker.transform.position;
            float mine = AngleRound(you, ahead, flanker.transform.position);
            int before = 0;
            foreach (ImmuneAgent a in flankers)
                if (a != flanker && AngleRound(you, ahead, a.transform.position) < mine) before++;
            float angle = front != null && front != flanker ? FlankAngle(before, flankers.Count, mine) : mine;
            Vector3 way = Quaternion.AngleAxis(angle, Vector3.up) * Flat(ahead - you);
            return you + way * FlankDistance;
        }

        private static bool InFight(ImmuneAgent a, Vector3 you) =>
            a != null && a.CanBeHit && a is not Boss && (a.transform.position - you).sqrMagnitude <= FightRange * FightRange;
    }
}
