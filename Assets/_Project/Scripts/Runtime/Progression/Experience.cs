using System;
using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Your exp and level (GDD 6.11). Exp comes from beating immune cells (and, later, food chests and sneaking); each
    /// level makes you a little stronger, with no menu. It's separate from genetic material, which still buys
    /// mutations, and it belongs to you, not the species you play. Saved by the game session.
    /// </summary>
    public static class Experience
    {
        public static int Exp { get; private set; }
        public static int Level { get; private set; } = 1;
        /// <summary>0..1 of the way to the next level.</summary>
        public static float Progress => LevelMath.Progress(Exp);
        public static int ToNextLevel => Level >= LevelMath.MaxLevel ? 0 : LevelMath.TotalFor(Level + 1) - Exp;

        /// <summary>Anything changed: exp gained or a save loaded.</summary>
        public static event Action Changed;
        /// <summary>Exp gained, and why ("neutrophil", "chest", "dev"...).</summary>
        public static event Action<int, string> Gained;
        /// <summary>You reached a new level (the new level).</summary>
        public static event Action<int> LevelledUp;

        public static float SpeedFactor => LevelMath.SpeedFactor(Level);
        public static float RegrowFactor => LevelMath.RegrowFactor(Level);
        public static int ExtraPlates => LevelMath.ExtraPlates(Level);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Exp = 0;
            Level = 1;
            Changed = null;
            Gained = null;
            LevelledUp = null;
        }

        public static void Gain(int amount, string why)
        {
            if (amount <= 0) return;
            int before = Level;
            Exp += amount;
            Level = LevelMath.LevelFor(Exp);
            Gained?.Invoke(amount, why);
            if (Level > before) LevelledUp?.Invoke(Level);
            Changed?.Invoke();
        }

        /// <summary>Load a save (or a new game: 0), with no events but <see cref="Changed"/>.</summary>
        public static void Restore(int exp)
        {
            Exp = Mathf.Max(0, exp);
            Level = LevelMath.LevelFor(Exp);
            Changed?.Invoke();
        }
    }
}
