using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>
    /// A heart valve's place in the beat. The two between an atrium and its ventricle are inlets, the two out of the
    /// ventricles are outlets, and a ventricle's pair is never open together: that's what makes the blood go one way.
    /// </summary>
    public enum ValveKind
    {
        /// <summary>Tricuspid and mitral: open on the dub, while the heart fills, and shut on the lub.</summary>
        Inlet,
        /// <summary>Pulmonary and aortic: open on the lub, as the heart squeezes, and shut on the dub.</summary>
        Outlet,
    }

    /// <summary>
    /// When the heart's valves open and shut (Phase 25.1), from the beat's phase. Pure, so it's unit-tested. The two
    /// heart sounds are the valves shutting: "lub" is the inlets, "dub" the outlets.
    /// </summary>
    public static class ValveMath
    {
        /// <summary>Where the dub lands inside the heart. At rest a real one squeezes for a bit over a third of each beat.</summary>
        public const float HeartDubAt = 0.4f;
        /// <summary>However fast the heart races, a valve stays open at least this long, seconds: time to get through.</summary>
        public const float MinOpenSeconds = 0.28f;
        /// <summary>A valve opens a moment after the other kind shuts, as a share of the beat.</summary>
        private const float Lag = 0.02f;
        private const float MaxOpenShare = 0.75f;
        /// <summary>Share of its open time a valve spends swinging open, and swinging shut.</summary>
        private const float Swing = 0.15f;

        /// <summary>The phase of the beat it starts to open at.</summary>
        public static float OpensAt(ValveKind kind, float dubAt) => kind == ValveKind.Outlet ? Lag : dubAt + Lag;

        /// <summary>How much of the beat it's open for, at <paramref name="rate"/> beats a minute.</summary>
        public static float OpenShare(ValveKind kind, float dubAt, float rate)
        {
            float share = kind == ValveKind.Outlet ? dubAt - Lag : 1f - dubAt - 2f * Lag;
            return Mathf.Clamp(Mathf.Max(share, MinOpenSeconds * rate / 60f), 0.05f, MaxOpenShare);
        }

        /// <summary>0 shut, 1 wide open.</summary>
        public static float Openness(ValveKind kind, float phase, float dubAt, float rate)
        {
            float t = Mathf.Repeat(phase - OpensAt(kind, dubAt), 1f) / OpenShare(kind, dubAt, rate);
            if (t >= 1f) return 0f;
            return Mathf.Min(Mathf.SmoothStep(0f, 1f, t / Swing), Mathf.SmoothStep(0f, 1f, (1f - t) / Swing));
        }

        /// <summary>How far through its shut time it is: 0 just shut, 1 about to open (and all the while it's open).</summary>
        public static float Wait(ValveKind kind, float phase, float dubAt, float rate)
        {
            float share = OpenShare(kind, dubAt, rate);
            float p = Mathf.Repeat(phase - OpensAt(kind, dubAt), 1f);
            return p < share ? 1f : (p - share) / (1f - share);
        }

        /// <summary>
        /// How hard a shut valve's backwash pushes, 0..1, at <paramref name="before"/> metres in front of it: hardest at
        /// the valve, nothing by <paramref name="reach"/>.
        /// </summary>
        public static float Backwash(float before, float reach) =>
            before < 0f || reach <= 0f ? 0f : Mathf.Clamp01(1f - before / reach);

        /// <summary>
        /// How hard an open valve's blood pulls, 0..1, at <paramref name="along"/> metres past it (negative: in front):
        /// full close by, fading out by <paramref name="reach"/> on either side.
        /// </summary>
        public static float Pull(float along, float reach)
        {
            const float full = 0.55f;
            float far = Mathf.Abs(along) / Mathf.Max(0.01f, reach);
            return far >= 1f ? 0f : Mathf.Clamp01((1f - far) / (1f - full));
        }
    }
}
