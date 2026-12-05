using UnityEngine;

namespace Lysogenic.Cameras
{
    /// <summary>Put on the camera's target to tell it which way is "up" (world up when swimming, the surface when crawling).</summary>
    public interface ICameraUpSource
    {
        Vector3 CameraUp { get; }
        /// <summary>How fast the camera should roll toward <see cref="CameraUp"/>.</summary>
        float CameraUpSharpness { get; }
    }
}
