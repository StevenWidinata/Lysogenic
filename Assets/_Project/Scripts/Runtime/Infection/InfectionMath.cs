using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// The shape of a receptor (on a cell) or a spike (on the virus). The number is how many corners it has,
    /// which is also its symmetry: a Wedge fits three ways round, a Block four. Shapes, not colours, tell them apart.
    /// </summary>
    public enum ReceptorShape
    {
        /// <summary>
        /// Not a receptor or a spike: the bacterium's own coat, one shape it can't change. The body learns it like a
        /// spike, so antibodies stick to it (decided 2026-12-10). No cell has it.
        /// </summary>
        Coat = 1,
        Wedge = 3,
        Block = 4,
        Star = 5,
    }

    /// <summary>Pure maths for the receptor lock, unit-tested.</summary>
    public static class ReceptorMath
    {
        public static int Corners(ReceptorShape shape) => (int)shape;

        /// <summary>Turning the shape by this many degrees gives the same outline.</summary>
        public static float SymmetryAngle(ReceptorShape shape) => 360f / Corners(shape);

        /// <summary>
        /// Signed angle (degrees) the key must turn to sit in the socket, taking the shape's symmetry into account:
        /// a Wedge 118 degrees off is really only 2 degrees off.
        /// </summary>
        public static float AngleError(float keyDegrees, float socketDegrees, ReceptorShape shape)
        {
            float sym = SymmetryAngle(shape);
            return Mathf.Repeat(keyDegrees - socketDegrees + sym * 0.5f, sym) - sym * 0.5f;
        }

        public static bool Fits(ReceptorShape spike, ReceptorShape receptor) => spike == receptor;
    }

    public enum DockOutcome
    {
        Ongoing,
        Entered,
        Rejected,
    }

    /// <summary>
    /// The two meters of a docking attempt. Lock fills while your spike fits and drains (slower) when it doesn't.
    /// Suspicion always rises, faster while you don't fit. Lock full = you're in; suspicion full = the cell throws you off.
    /// </summary>
    public sealed class DockingMeter
    {
        private readonly float lockTime, suspicionTime, misfitMultiplier, drainShare;

        public float Lock { get; private set; }
        public float Suspicion { get; private set; }

        public DockingMeter(float lockTime, float suspicionTime, float misfitMultiplier = 2.5f, float drainShare = 0.5f)
        {
            this.lockTime = Mathf.Max(0.01f, lockTime);
            this.suspicionTime = Mathf.Max(0.01f, suspicionTime);
            this.misfitMultiplier = misfitMultiplier;
            this.drainShare = drainShare;
        }

        /// <summary>
        /// One step. <paramref name="lockRate"/> speeds up filling the lock and <paramref name="suspicionRate"/>
        /// scales how fast the cell gets suspicious (a lung cell's receptor open wide on the inhale, 18.1).
        /// </summary>
        public DockOutcome Step(float dt, bool fits, float lockRate = 1f, float suspicionRate = 1f)
        {
            Lock = fits
                ? Mathf.Min(1f, Lock + dt / lockTime * lockRate)
                : Mathf.Max(0f, Lock - dt / lockTime * drainShare);
            Suspicion = Mathf.Min(1f, Suspicion + dt / suspicionTime * (fits ? 1f : misfitMultiplier) * suspicionRate);
            if (Lock >= 1f) return DockOutcome.Entered;
            if (Suspicion >= 1f) return DockOutcome.Rejected;
            return DockOutcome.Ongoing;
        }
    }

    /// <summary>
    /// The lungs' docking twist (Phase 18.1, decided 2026-12-07 and 2026-12-10, GDD 6.12): every lung cell's receptor
    /// ring opens wide on each breath in. Docking while it's open is easier (the spike fits from 1.5 times as far off),
    /// faster (the lock fills 1.5 times as fast) and quieter (the cell gets suspicious half as fast).
    /// </summary>
    public static class InhaleMath
    {
        public const float FitBonus = 1.5f, LockBonus = 1.5f, SuspicionShare = 0.5f;

        public static float Tolerance(float baseTolerance, bool open) => open ? baseTolerance * FitBonus : baseTolerance;
        public static float LockRate(bool open) => open ? LockBonus : 1f;
        public static float SuspicionRate(bool open) => open ? SuspicionShare : 1f;

        /// <summary>
        /// How wide a ring is open (0 shut, 1 wide) for the breath's flow (-1 out .. 1 in): it opens with the air
        /// coming in and stays shut while it goes out.
        /// </summary>
        public static float Openness(float breathFlow) => Mathf.Clamp01(breathFlow * 1.6f);

        /// <summary>Open wide enough for the bonus: most of each breath in (about 1.5 s of 1.7 at rest).</summary>
        public const float OpenAt = 0.35f;
        public static bool IsOpen(float openness) => openness >= OpenAt;

        /// <summary>How open the rings in the current zone are now (shut with no breathing, or while the lungs are held still).</summary>
        public static float CurrentOpenness() => Openness(Body.BodyRhythm.SampleCurrent(Body.RhythmChannel.BreathFlow));
    }

    /// <summary>
    /// Jackpot cells (Phase 18.2, decided 2026-12-10, GDD 6.12): golden lung cells with three rings. Their lock fills
    /// only on breaths in; keep the spike fitted for <see cref="RingHold"/> seconds of one and a ring lights. Three in a
    /// row and you're in. A breath in that ends with no ring lit puts them all out. They never get suspicious, pay a
    /// bonus, and don't count towards taking the lungs.
    /// </summary>
    public static class JackpotMath
    {
        public const int Rings = 3;
        /// <summary>Seconds of a breath in with the spike fitted to light a ring (the ring is open about 1.5 s at rest).</summary>
        public const float RingHold = 0.9f;
        /// <summary>What getting into one pays (about five normal cells' worth), instead of a normal cell's pay.</summary>
        public const int Material = 5, Exp = 10;
    }

    /// <summary>A jackpot cell's lock: one ring a held-fit breath in, three in a row (see <see cref="JackpotMath"/>).</summary>
    public sealed class JackpotLock
    {
        private bool inBreath, litThisBreath;

        /// <summary>Rings lit so far, 0 to 3.</summary>
        public int Lit { get; private set; }
        /// <summary>0..1 towards lighting the next ring, this breath in.</summary>
        public float RingProgress { get; private set; }
        /// <summary>The last breath in ended without a ring and the rings went out (for the readout).</summary>
        public bool JustReset { get; private set; }
        /// <summary>The whole lock, 0..1, for a single bar.</summary>
        public float Progress => Mathf.Clamp01((Lit + (litThisBreath ? 0f : RingProgress)) / JackpotMath.Rings);

        /// <param name="open">The rings are open (a breath in).</param>
        /// <param name="fits">The spike is lined up.</param>
        public DockOutcome Step(float dt, bool open, bool fits)
        {
            if (open)
            {
                if (!inBreath)
                {
                    inBreath = true;
                    litThisBreath = false;
                    RingProgress = 0f;
                    JustReset = false;
                }
                if (fits && !litThisBreath)
                {
                    RingProgress = Mathf.Min(1f, RingProgress + dt / JackpotMath.RingHold);
                    if (RingProgress >= 1f)
                    {
                        litThisBreath = true;
                        Lit++;
                        if (Lit >= JackpotMath.Rings) return DockOutcome.Entered;
                    }
                }
            }
            else if (inBreath)
            {
                // That breath in is over: no ring lit in it, and they all go out.
                inBreath = false;
                if (!litThisBreath && Lit > 0)
                {
                    Lit = 0;
                    JustReset = true;
                }
                RingProgress = 0f;
                litThisBreath = false;
            }
            return DockOutcome.Ongoing;
        }
    }
}
