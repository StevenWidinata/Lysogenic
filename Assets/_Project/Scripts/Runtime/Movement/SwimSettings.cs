using UnityEngine;

namespace Lysogenic.Movement
{
    /// <summary>Every number that decides how swimming feels, in one asset you can tweak in play mode.</summary>
    [CreateAssetMenu(fileName = "SwimSettings", menuName = "Lysogenic/Swim Settings")]
    public sealed class SwimSettings : ScriptableObject
    {
        [Header("Speed")]
        [Tooltip("Top swimming speed relative to the fluid, m/s.")]
        public float maxSpeed = 5.5f;
        [Tooltip("How fast you reach the speed you're steering for. Higher = snappier.")]
        public float acceleration = 3.2f;
        [Tooltip("How fast you settle into the current when you let go of the controls.")]
        public float coastDrag = 1.1f;

        [Header("Stroke")]
        [Tooltip("Strokes per second while swimming at full input.")]
        public float strokeFrequency = 2.1f;
        [Tooltip("How much each stroke surges the speed (0.15 = plus or minus 15%).")]
        [Range(0f, 0.5f)] public float strokeAmount = 0.16f;

        [Header("Riding")]
        [Tooltip("How close a red blood cell has to be to grab it, m.")]
        public float rideReach = 1.8f;
        [Tooltip("Speed added in the camera's direction when you let go of a ride, m/s.")]
        public float releaseBoost = 2.5f;
    }
}
