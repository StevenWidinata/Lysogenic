using UnityEngine;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Whether you slipped past one immune cell unseen (GDD 6.11), worked out from where you are next to it each
    /// frame. A pass starts when you come within <c>near</c> of it and ends when you're beyond <c>clear</c>. It pays if
    /// the cell never noticed you on the way, and you came out on another side of it from the one you came in on
    /// (turned at least <see cref="MinTurn"/> degrees around it), not just backed off. It pays once; a spoiled pass
    /// can be tried again. Pure, so it's unit-tested.
    /// </summary>
    public sealed class SneakPass
    {
        public enum Result
        {
            None,
            /// <summary>Past it, unseen: pay.</summary>
            Slipped,
            /// <summary>It noticed you on the way past.</summary>
            Spoiled,
            /// <summary>You backed off the way you came.</summary>
            TurnedBack,
        }

        /// <summary>Degrees you have to get round the cell, seen from it, for the pass to count.</summary>
        public const float MinTurn = 60f;

        private Vector3 cameFrom;
        private bool spoiled;

        /// <summary>Already paid this visit.</summary>
        public bool Paid { get; private set; }
        /// <summary>You're close to it right now, part way past.</summary>
        public bool Passing { get; private set; }

        /// <summary>
        /// One frame: <paramref name="offset"/> is you minus the cell, <paramref name="noticed"/> whether it has
        /// noticed you this frame. Only the frame the pass ends returns anything but <see cref="Result.None"/>.
        /// </summary>
        public Result Step(Vector3 offset, bool noticed, float near, float clear)
        {
            if (Paid) return Result.None;
            float d = offset.magnitude;
            if (!Passing)
            {
                if (d > near) return Result.None;
                Passing = true;
                spoiled = noticed;
                cameFrom = d > 1e-4f ? offset / d : Vector3.zero;
                return Result.None;
            }
            if (noticed) spoiled = true;
            if (d <= Mathf.Max(near, clear)) return Result.None;

            Passing = false;
            if (spoiled) return Result.Spoiled;
            if (Vector3.Dot(cameFrom, offset / d) > Mathf.Cos(MinTurn * Mathf.Deg2Rad)) return Result.TurnedBack;
            Paid = true;
            return Result.Slipped;
        }

        /// <summary>Forget the pass under way (you were popped or moved away at once).</summary>
        public void Cancel() => Passing = false;
    }
}
