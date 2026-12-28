using System.Linq;
using Lysogenic.Infection;
using Lysogenic.World;
using NUnit.Framework;
using UnityEditor;

namespace Lysogenic.Tests
{
    /// <summary>Phase 28.2: every kind of cell in the liver takes in one nutrient, all three are used, and no other cell does.</summary>
    public sealed class FoodCoatMathTests
    {
        [Test]
        public void TheLiversCellsTakeOneEachAndNoOthersDo()
        {
            CellType[] all = AssetDatabase.FindAssets("t:CellType", new[] { "Assets/_Project/Data/Cells" })
                .Select(g => AssetDatabase.LoadAssetAtPath<CellType>(AssetDatabase.GUIDToAssetPath(g))).ToArray();
            CellType[] takers = all.Where(c => FoodCoatMath.Wants(c.entry.id) != null).ToArray();
            Assert.That(takers.Select(c => c.entry.id), Is.EquivalentTo(new[] { "hepatocyte", "stellate-cell", "sinusoid-lining-cell" }));
            Assert.That(takers.Select(c => FoodCoatMath.Wants(c.entry.id)).Distinct().Count(), Is.EqualTo(3));
        }

        [Test]
        public void ItLastsLongEnoughToCrossTheLobuleAndGetIn()
        {
            Assert.That(FoodCoatMath.Lasts, Is.InRange(20f, 60f));
            Assert.That(FoodCoatMath.Back, Is.LessThan(FoodCoatMath.Lasts), "there's always another before long");
        }
    }
}
