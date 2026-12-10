using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The numbers behind the bacterium's colonies (GDD 3.3, decided 2026-12-10 for Phase 16.4). A colony has three
    /// sizes: a seedling, a mound and a mat. It grows a size every <see cref="GrowTime"/> seconds you play in its zone;
    /// a mat buds a new seedling on the wall nearby every <see cref="BudTime"/> seconds, up to <see cref="MaxPerZone"/>
    /// colonies in a zone. Each colony counts like a taken cell towards the organ's control, a mat like two.
    /// A neutrophil scrapes one down a size in <see cref="ScrapeTime"/> seconds; a scraped seedling is gone.
    /// </summary>
    public static class ColonyMath
    {
        public const int Gone = 0, Seedling = 1, Mound = 2, Mat = 3;

        /// <summary>Seconds of play for a colony to grow a size.</summary>
        public const float GrowTime = 60f;
        /// <summary>Seconds between a mat's buds.</summary>
        public const float BudTime = 90f;
        /// <summary>Colonies a zone holds at most (buds and spores stop there; planting by hand too).</summary>
        public const int MaxPerZone = 12;
        /// <summary>How far from its parent a bud lands, m (at least the spacing between colonies).</summary>
        public const float BudMin = 6.5f, BudMax = 9f;

        /// <summary>Seconds a neutrophil scrapes to take a colony down a size.</summary>
        public const float ScrapeTime = 4f;
        /// <summary>How far immune cells notice a colony: calm, and at full zone alert, m.</summary>
        public const float ScrapeSightCalm = 6f, ScrapeSightAlert = 12f;
        /// <summary>From this zone alert, macrophages go looking for seedlings to eat instead of only bumping into them.</summary>
        public const float HungryAlert = 0.5f;
        /// <summary>Seconds an immune cell leaves colonies alone after scraping one.</summary>
        public const float ScrapeRest = 8f;

        /// <summary>Bloom: colonies within this distance of you grow, m (45 with Wide bloom: Genome.BloomRange).</summary>
        public const float BloomRange = 30f;
        /// <summary>Bloom: spores each blooming colony throws (3 with Wide bloom), and how far they land, m.</summary>
        public const int SporesEach = 2;
        public const float SporeMin = 6f, SporeMax = 10f;

        /// <summary>What a colony of <paramref name="size"/> counts for towards control, in taken cells.</summary>
        public static int Points(int size) => size >= Mat ? 2 : size >= Seedling ? 1 : 0;

        /// <summary>The organ's control: cells taken plus colony points, over its cells, at most 1.</summary>
        public static float Share(int cellsTaken, int colonyPoints, int cells) =>
            cells <= 0 ? 0f : Mathf.Min(1f, (cellsTaken + Mathf.Max(0, colonyPoints)) / (float)cells);

        public static int Clamp(int size) => Mathf.Clamp(size, Seedling, Mat);

        public static string Name(int size) => size >= Mat ? "mat" : size == Mound ? "mound" : "seedling";

        /// <summary>
        /// <paramref name="dt"/> seconds of growing: a size every <see cref="GrowTime"/> until a mat, then a bud every
        /// <see cref="BudTime"/>, both times <paramref name="timeShare"/> (Fast growth makes it 2/3). Returns how many
        /// buds are due.
        /// </summary>
        public static int Grow(ref int size, ref float timer, float dt, float timeShare = 1f)
        {
            float grow = GrowTime * Mathf.Max(0.05f, timeShare), bud = BudTime * Mathf.Max(0.05f, timeShare);
            size = Clamp(size);
            timer += Mathf.Max(0f, dt);
            int buds = 0;
            for (int guard = 0; guard < 64; guard++)
            {
                if (size < Mat)
                {
                    if (timer < grow) break;
                    timer -= grow;
                    size++;
                }
                else
                {
                    if (timer < bud) break;
                    timer -= bud;
                    buds++;
                }
            }
            return buds;
        }

        /// <summary>Seconds until the next size, or the next bud for a mat.</summary>
        public static float Until(int size, float timer, float timeShare = 1f) =>
            Mathf.Max(0f, (Clamp(size) < Mat ? GrowTime : BudTime) * Mathf.Max(0.05f, timeShare) - timer);

        /// <summary>How far immune cells notice colonies at this zone alert (0..1), m.</summary>
        public static float ScrapeSight(float alert) => Mathf.Lerp(ScrapeSightCalm, ScrapeSightAlert, Mathf.Clamp01(alert));
    }
}
