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

        public DockOutcome Step(float dt, bool fits)
        {
            Lock = fits
                ? Mathf.Min(1f, Lock + dt / lockTime)
                : Mathf.Max(0f, Lock - dt / lockTime * drainShare);
            Suspicion = Mathf.Min(1f, Suspicion + dt / suspicionTime * (fits ? 1f : misfitMultiplier));
            if (Lock >= 1f) return DockOutcome.Entered;
            if (Suspicion >= 1f) return DockOutcome.Rejected;
            return DockOutcome.Ongoing;
        }
    }
}
