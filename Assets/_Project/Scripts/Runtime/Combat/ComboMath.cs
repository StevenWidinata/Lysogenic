using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Combat
{
    /// <summary>What one attack in a combo is. The first is the plain click; the rest are named for what they do.</summary>
    public enum ComboMove
    {
        /// <summary>A click: the first three of a chain.</summary>
        Hit,
        /// <summary>Click four times: the fourth lands hardest and throws the cell off.</summary>
        Flurry,
        /// <summary>Hold on its own: slow to start, hits like two.</summary>
        Heavy,
        /// <summary>Click, hold: knocks it up and leaves it dizzy for long.</summary>
        Uppercut,
        /// <summary>Click, click, hold: runs through everything in a line.</summary>
        Skewer,
        /// <summary>Click, click, click, hold: hits everything round you.</summary>
        Slam,
        /// <summary>Dash, click: a long, fast lunge that carries the chain on.</summary>
        DashStrike,
        /// <summary>Jump, click: down on it from above, catching what's beside it.</summary>
        Dive,
        /// <summary>Burst, in the middle of a run: an infected cell close by goes off and hits everything round it (33.3).</summary>
        CellBurst,
    }

    /// <summary>
    /// Pure maths for your combos (Phase 33.1), unit-tested: which move a click or a hold makes, what each move does on
    /// top of your germ's own attack, and what a run of hits is worth. Starting numbers, tuned in Phase 43.
    /// </summary>
    public static class ComboMath
    {
        /// <summary>Clicks in a full chain.</summary>
        public const int ChainLength = 4;

        /// <summary>
        /// The move the next attack makes. <paramref name="step"/> is how many hits of the chain have landed (0 to 3).
        /// A jump wins over a dash, and both win over where you are in the chain; a hold after a dash is the usual hold.
        /// </summary>
        public static ComboMove Next(int step, bool held, bool justDashed, bool justJumped)
        {
            if (justJumped) return ComboMove.Dive;
            if (held)
                return Mathf.Clamp(step, 0, ChainLength - 1) switch
                {
                    0 => ComboMove.Heavy,
                    1 => ComboMove.Uppercut,
                    2 => ComboMove.Skewer,
                    _ => ComboMove.Slam,
                };
            if (justDashed) return ComboMove.DashStrike;
            return step >= ChainLength - 1 ? ComboMove.Flurry : ComboMove.Hit;
        }

        /// <summary>It closes the chain: the next click starts a new one.</summary>
        public static bool EndsChain(ComboMove move) => move != ComboMove.Hit && move != ComboMove.DashStrike;

        /// <summary>The chain's step after <paramref name="move"/> lands at <paramref name="step"/>.</summary>
        public static int StepAfter(ComboMove move, int step) => EndsChain(move) ? 0 : Mathf.Min(step + 1, ChainLength - 1);

        /// <summary>Your germ's own attack turned into <paramref name="move"/>, after a run of <paramref name="hits"/>.</summary>
        public static RamStats Shape(RamStats basic, ComboMove move, int hits)
        {
            int extra = BonusDamage(hits);
            float push = basic.Knockback, daze = basic.Stun, spread = basic.Spread;
            switch (move)
            {
                case ComboMove.Flurry: extra += 2; push = Mathf.Max(8f, push * 1.5f); daze += 0.4f; break;
                case ComboMove.Heavy: extra += 2; push = Mathf.Max(7f, push * 1.4f); daze = Mathf.Max(1.4f, daze); break;
                case ComboMove.Uppercut: extra += 1; push = 7f; daze = 2f; break;
                case ComboMove.Skewer: extra += 3; push = Mathf.Max(5f, push); daze = Mathf.Max(1f, daze); break;
                case ComboMove.Slam: extra += 2; push = 10f; daze = Mathf.Max(1.6f, daze); spread = 5f; break;
                case ComboMove.DashStrike: extra += 1; break;
                case ComboMove.CellBurst: extra += 4; push = 9f; daze = Mathf.Max(1.8f, daze); spread = 0f; break;
                case ComboMove.Dive: extra += 2; push = Mathf.Max(5f, push); daze = Mathf.Max(1.6f, daze); spread = Mathf.Max(2.5f, spread); break;
            }
            return new RamStats(basic.Damage + extra, push, daze, spread);
        }

        /// <summary>Hits in a row before an infected cell can be burst as a finisher.</summary>
        public const int CellBurstFrom = 3;
        /// <summary>How near you that cell must be, and how far from its middle the burst hits, m.</summary>
        public const float CellBurstNear = 8f, CellBurstReach = 9f;

        /// <summary>Seconds after a perfect dodge that a hit still counts as the counter.</summary>
        public const float CounterWindow = 2.5f;

        /// <summary>How far a skewer runs through past the first cell it meets, m.</summary>
        public const float SkewerLength = 6f;

        /// <summary>The bacterium does the same moves as sweeps: how far past touching, m, and half the arc, degrees.</summary>
        public static (float reach, float halfAngle) Sweep(ComboMove move) => move switch
        {
            ComboMove.Flurry => (3f, 180f),
            ComboMove.Heavy => (3.5f, 95f),
            ComboMove.Skewer => (7f, 16f),
            ComboMove.Slam => (4.5f, 180f),
            ComboMove.DashStrike => (3.5f, CombatMath.LashHalfAngle),
            ComboMove.Dive => (3.5f, 180f),
            _ => (CombatMath.LashReach, CombatMath.LashHalfAngle),
        };

        // ---- The counter ----

        /// <summary>A run of hits ends this long after the last one, s.</summary>
        public const float RunSeconds = 2.5f;

        /// <summary>Extra damage on every hit once a run is this long: 1 from 5 hits, 2 from 10, 3 from 20.</summary>
        public static int BonusDamage(int hits) => hits >= 20 ? 3 : hits >= 10 ? 2 : hits >= 5 ? 1 : 0;

        /// <summary>How much of the ultimate a hit fills: a hundredth at first, up to three in a long run.</summary>
        public static float Charge(int hits) => 0.01f + 0.001f * Mathf.Clamp(hits, 0, 20);

        /// <summary>What the counter calls a move, or null for a plain click.</summary>
        public static string Name(ComboMove move) => move switch
        {
            ComboMove.Hit => null,
            ComboMove.DashStrike => "Dash strike",
            ComboMove.CellBurst => "Cell burst",
            _ => move.ToString(),
        };

        /// <summary>Which spike's lunge the body acts out for <paramref name="move"/>: stabbing, shoving or spinning.</summary>
        public static ReceptorShape Pose(ComboMove move, ReceptorShape worn) => move switch
        {
            ComboMove.Skewer or ComboMove.DashStrike or ComboMove.Uppercut => ReceptorShape.Wedge,
            ComboMove.Heavy or ComboMove.Slam => ReceptorShape.Block,
            ComboMove.Flurry or ComboMove.Dive => ReceptorShape.Star,
            _ => worn,
        };
    }

    /// <summary>A run of hits: it grows with every hit that hurts, and ends when you stop or get hit.</summary>
    public sealed class ComboRun
    {
        private int hits;
        private float lastAt = -100f;

        public int HitsAt(float now) => now - lastAt <= ComboMath.RunSeconds ? hits : 0;
        /// <summary>1 just after a hit, down to 0 when the run ends.</summary>
        public float LeftAt(float now) => Mathf.Clamp01(1f - (now - lastAt) / ComboMath.RunSeconds);

        public void Add(int count, float now)
        {
            if (count <= 0) return;
            hits = HitsAt(now) + count;
            lastAt = now;
        }

        public void Break()
        {
            hits = 0;
            lastAt = -100f;
        }
    }
}
