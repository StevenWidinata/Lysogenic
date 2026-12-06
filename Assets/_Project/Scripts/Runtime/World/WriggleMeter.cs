using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// How close you are to wriggling out of mucus. Each fresh tap of a move key, or a sharp change of direction,
    /// counts as a wriggle; holding one key down does almost nothing. Copies of you nearby tug from outside.
    /// Plain C#, so it can be tested without a scene.
    /// </summary>
    public sealed class WriggleMeter
    {
        private readonly int wrigglesNeeded;
        private readonly float helpPerCopy;
        private Vector2 lastDir;
        private bool wasPressed;

        /// <summary>0 = just stuck, 1 = free.</summary>
        public float Progress { get; private set; }
        public bool Free => Progress >= 1f;

        public WriggleMeter(int wriggles = 7, float helpPerCopyPerSecond = 0.12f)
        {
            wrigglesNeeded = Mathf.Max(1, wriggles);
            helpPerCopy = helpPerCopyPerSecond;
        }

        public void Reset()
        {
            Progress = 0f;
            lastDir = Vector2.zero;
            wasPressed = false;
        }

        /// <summary>Feed this frame's move input. <paramref name="helpers"/> counts copies close enough to tug (up to 3).</summary>
        public void Feed(Vector2 move, float dt, int helpers)
        {
            bool pressed = move.magnitude > 0.5f;
            if (pressed)
            {
                Vector2 dir = move.normalized;
                bool fresh = !wasPressed;
                bool turned = wasPressed && Vector2.Dot(dir, lastDir) < 0.3f;
                if (fresh || turned) Wriggle();
                lastDir = dir;
            }
            wasPressed = pressed;
            Progress = Mathf.Min(1f, Progress + helpPerCopy * Mathf.Clamp(helpers, 0, 3) * dt);
        }

        /// <summary>One wriggle (also how tests and other inputs push it along).</summary>
        public void Wriggle() => Progress = Mathf.Min(1f, Progress + 1f / wrigglesNeeded);
    }
}
