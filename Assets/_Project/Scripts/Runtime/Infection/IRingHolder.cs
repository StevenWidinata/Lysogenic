namespace Lysogenic.Infection
{
    /// <summary>
    /// Something with breathing rings that light one by one (18.2 and 18.3): a jackpot cell, or the bacterium's golden
    /// patch. <see cref="BreathRing"/> reads it.
    /// </summary>
    public interface IRingHolder
    {
        /// <summary>Rings lit by the docking or planting going on now.</summary>
        int RingsLit { get; }
        /// <summary>0..1 towards the next ring, this breath in.</summary>
        float RingProgress { get; }
        /// <summary>Whether its rings show at all (a cell that's taken, a patch that's used, hides them).</summary>
        bool ShowsRings { get; }
    }
}
