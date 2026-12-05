using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// Marks this object and every collider under it as something the virus can crawl on.
    /// Tissue gets it; blood cells, mucus and immune cells don't.
    /// </summary>
    public sealed class CrawlSurface : MonoBehaviour
    {
        public static bool IsCrawlable(Collider c) => c != null && c.GetComponentInParent<CrawlSurface>() != null;
    }
}
