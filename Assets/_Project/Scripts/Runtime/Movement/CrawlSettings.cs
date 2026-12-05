using UnityEngine;

namespace Lysogenic.Movement
{
    /// <summary>Every number that decides how crawling feels, in one asset you can tweak in play mode.</summary>
    [CreateAssetMenu(fileName = "CrawlSettings", menuName = "Lysogenic/Crawl Settings")]
    public sealed class CrawlSettings : ScriptableObject
    {
        [Header("Speed")]
        [Tooltip("Top crawling speed, m/s. Slower than swimming, but currents can't push you.")]
        public float crawlSpeed = 3.4f;
        [Tooltip("How fast you reach crawling speed. Higher = snappier.")]
        public float acceleration = 10f;
        [Tooltip("How fast you stop when you let go of the controls.")]
        public float braking = 14f;
        [Tooltip("Metres covered per full step cycle of the legs.")]
        public float strideLength = 0.7f;

        [Header("Grabbing on")]
        [Tooltip("How close to a surface you have to be to grab it, m (measured from your skin).")]
        public float grabReach = 0.3f;
        [Tooltip("How directly you must steer into a surface to grab it. 0.5 = within 60 degrees of straight in.")]
        [Range(0f, 1f)] public float grabMinDot = 0.5f;
        [Tooltip("After springing off, seconds before you can grab a surface again.")]
        public float regrabDelay = 0.35f;

        [Header("Sticking")]
        [Tooltip("Gap kept between your body and the surface, m.")]
        public float hover = 0.04f;
        [Tooltip("How far past the surface the probe still finds it, m. Bigger = harder to fall off edges.")]
        public float probeReach = 0.6f;
        [Tooltip("How hard you're pulled back onto the surface.")]
        public float stickSharpness = 14f;
        [Tooltip("Fastest pull back onto the surface, m/s.")]
        public float maxStickSpeed = 7f;
        [Tooltip("How fast your body turns to match a new surface angle.")]
        public float surfaceTurnSharpness = 11f;
        [Tooltip("Seconds without any surface before you drop back to swimming.")]
        public float loseSurfaceGrace = 0.15f;

        [Header("Leaving")]
        [Tooltip("Speed away from the surface when you spring off (Space), m/s.")]
        public float springSpeed = 6.5f;
        [Tooltip("Speed away from the surface when you let go (Ctrl), m/s.")]
        public float letGoSpeed = 1.5f;

        [Header("Camera")]
        [Tooltip("How fast the camera rolls to match the surface you're on.")]
        public float cameraTurnSharpness = 5f;
        [Tooltip("How fast the camera rolls back to level once you're swimming.")]
        public float cameraReturnSharpness = 1.8f;
    }
}
