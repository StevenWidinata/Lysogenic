using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Whether you've played loud or quiet so far (Phase 31.3), which decides the ending: loud opens the sneeze, quiet the
    /// hidden one. Loud: cells burst and immune cells popped. Quiet: cells you left asleep and immune cells you slipped past.
    /// Left out: bosses (everyone has to beat them), cells taken by a burst's copies (they hide by themselves, so they'd make
    /// the loudest players look quiet), jackpots, and the bacterium's colonies (they spread on their own).
    /// </summary>
    public readonly struct PlayStyle
    {
        /// <summary>Fewer choices than this say nothing yet.</summary>
        public const int Enough = 8;

        public readonly int Loud, Quiet;

        public PlayStyle(int loud, int quiet)
        {
            Loud = Mathf.Max(0, loud);
            Quiet = Mathf.Max(0, quiet);
        }

        public int Choices => Loud + Quiet;
        public bool TooEarly => Choices < Enough;
        /// <summary>0 all quiet .. 1 all loud, the middle before you've done anything.</summary>
        public float Lean => Choices == 0 ? 0.5f : Loud / (float)Choices;
        /// <summary>Which ending opens. Exactly half and half is the sneeze: something always opens.</summary>
        public bool IsLoud => Loud >= Quiet;

        /// <summary>What the body map says about it.</summary>
        public string Line => TooEarly ? "Too early to tell."
            : Lean >= 0.75f ? "Loud. The whole body can hear you."
            : Lean >= 0.5f ? "A little loud."
            : Lean > 0.25f ? "A little quiet."
            : "Quiet. They hardly know you're here.";
    }
}
