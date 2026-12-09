using Lysogenic.Progression;

namespace Lysogenic.World
{
    /// <summary>
    /// What an organ gate needs (GDD 6.11): the organ before it taken over, and a minimum level. Pure, so the gate,
    /// its prompt and the body map all say the same thing, and it's unit-tested.
    /// </summary>
    public static class GateRule
    {
        public static bool IsOpen(bool organDone, int needLevel, int exp) => organDone && LevelMath.LevelFor(exp) >= needLevel;

        /// <summary>
        /// What's still missing, as a phrase to finish a sentence ("take over the lungs and reach level 5 (you're
        /// level 3, 45 exp to go)"), or null if nothing is. <paramref name="organ"/> is its lower-case name.
        /// </summary>
        public static string Missing(string organ, bool organDone, int needLevel, int exp)
        {
            int level = LevelMath.LevelFor(exp);
            bool levelDone = level >= needLevel;
            if (organDone && levelDone) return null;
            string takeOver = $"take over the {organ}";
            if (levelDone) return takeOver;
            string reach = $"reach level {needLevel} (you're level {level}, {LevelMath.TotalFor(needLevel) - exp} exp to go)";
            return organDone ? reach : $"{takeOver} and {reach}";
        }

        /// <summary>The phrase with a capital letter, to start a sentence.</summary>
        public static string Capitalised(string phrase) =>
            string.IsNullOrEmpty(phrase) ? phrase : char.ToUpperInvariant(phrase[0]) + phrase.Substring(1);
    }
}
