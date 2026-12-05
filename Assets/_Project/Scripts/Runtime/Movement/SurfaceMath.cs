using UnityEngine;

namespace Lysogenic.Movement
{
    /// <summary>Pure vector helpers for moving on surfaces at any angle. No scene access, so they are unit-tested.</summary>
    public static class SurfaceMath
    {
        /// <summary>
        /// Camera-relative steering flattened onto a surface: W moves toward the top of the screen as it lies
        /// on the surface, D to the right. Falls back to the camera's up when looking straight at the surface.
        /// Returns a vector in the surface plane with length 0 to 1.
        /// </summary>
        public static Vector3 MoveOnSurface(Vector3 camForward, Vector3 camUp, Vector3 normal, Vector2 input)
        {
            if (input.sqrMagnitude < 1e-4f) return Vector3.zero;
            Vector3 forward = Vector3.ProjectOnPlane(camForward, normal);
            if (forward.sqrMagnitude < 0.04f) forward = Vector3.ProjectOnPlane(camUp, normal);
            if (forward.sqrMagnitude < 1e-6f) return Vector3.zero;
            forward.Normalize();
            Vector3 right = Vector3.Cross(normal, forward);
            return Vector3.ClampMagnitude(forward * input.y + right * input.x, 1f);
        }

        /// <summary>
        /// Turns unit vector <paramref name="from"/> toward <paramref name="to"/> by fraction t (0..1).
        /// When the two point in opposite directions it turns through <paramref name="tieBreak"/> instead of
        /// an arbitrary axis, so a flip from floor to ceiling always rolls the same, predictable way.
        /// </summary>
        public static Vector3 StepToward(Vector3 from, Vector3 to, float t, Vector3 tieBreak)
        {
            if (Vector3.Dot(from, to) < -0.995f)
            {
                Vector3 side = Vector3.ProjectOnPlane(tieBreak, from);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.ProjectOnPlane(Vector3.right, from);
                if (side.sqrMagnitude < 1e-4f) side = Vector3.ProjectOnPlane(Vector3.forward, from);
                to = (to + side.normalized * 0.2f).normalized;
            }
            Vector3 result = Vector3.Slerp(from, to, Mathf.Clamp01(t));
            return result.sqrMagnitude > 1e-6f ? result.normalized : to;
        }

        /// <summary>True when the player is steering into a surface firmly enough to grab it.</summary>
        public static bool WantsToGrab(Vector3 intent, Vector3 surfaceNormal, float minDot, float minIntent = 0.2f)
        {
            if (intent.magnitude < minIntent) return false;
            return Vector3.Dot(intent.normalized, -surfaceNormal) >= minDot;
        }
    }
}
