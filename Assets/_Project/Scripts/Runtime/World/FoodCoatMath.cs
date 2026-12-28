namespace Lysogenic.World
{
    /// <summary>
    /// Passing as food (Phase 28.2). The liver takes nutrients in by the ton, so a germ wrapped in one gets waved
    /// through: real hepatitis viruses do much the same. Starting numbers.
    /// </summary>
    public static class FoodCoatMath
    {
        /// <summary>Seconds a disguise lasts, and seconds before the nutrient it was made of drifts back.</summary>
        public const float Lasts = 35f, Back = 12f;
        /// <summary>Metres at which you pick one up.</summary>
        public const float Reach = 1.9f;
        /// <summary>How visible you are in one, compared with outside.</summary>
        public const float SeenShare = 0.5f;

        /// <summary>What a kind of liver cell takes in, by its page in the notebook: null for every other cell in the body.</summary>
        public static FoodChest.Nutrient? Wants(string cellId) => cellId switch
        {
            "hepatocyte" => FoodChest.Nutrient.Sugar,
            "stellate-cell" => FoodChest.Nutrient.Fat,
            "sinusoid-lining-cell" => FoodChest.Nutrient.Iron,
            _ => null,
        };

        public static string Name(FoodChest.Nutrient kind) => kind switch
        {
            FoodChest.Nutrient.Sugar => "sugar",
            FoodChest.Nutrient.Fat => "fat",
            _ => "iron",
        };
    }
}
