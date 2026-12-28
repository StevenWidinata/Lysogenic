using Lysogenic.World;

namespace Lysogenic.Infection
{
    /// <summary>
    /// Phase 29.2: a kidney cell's lock. It only fills while you're the size the cell wants, and halfway it wants the
    /// other one. Once it has turned it stays turned, even if the lock drains back below half.
    /// </summary>
    public sealed class SizeLock
    {
        /// <summary>How full the lock is when the cell changes its mind.</summary>
        public const float TurnsAt = 0.5f;

        private readonly Size first;

        public SizeLock(Size first) => this.first = first;

        public bool Turned { get; private set; }
        /// <summary>The size it wants now.</summary>
        public Size Wants => Turned ? BodySize.After(first) : first;

        /// <summary>Tell it how full the lock is. True on the step it changes its mind.</summary>
        public bool Step(float locked)
        {
            if (Turned || locked < TurnsAt) return false;
            Turned = true;
            return true;
        }
    }
}
