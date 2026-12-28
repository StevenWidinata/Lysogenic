using System;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>How big you've made yourself. You're Usual until you change it, and in every zone but the kidneys.</summary>
    public enum Size { Usual, Small, Big }

    /// <summary>
    /// Phase 29.1: shrinking and swelling. One press turns you small, the next big, and so on. Small is harder to see but
    /// every current carries you off faster; big stands up to a current but everything sees it coming. The body only looks
    /// a different size: walls and crawling treat you as before, and the kidneys' filters go by the size you chose.
    /// Starting numbers.
    /// </summary>
    public static class BodySize
    {
        /// <summary>Seconds a change takes, for the eye. The filters go by it at once.</summary>
        public const float ChangeSeconds = 0.25f;

        /// <summary>You're somewhere that lets you: in the kidneys, or anywhere once they're yours.</summary>
        public static bool Can => Here || Everywhere;
        /// <summary>The kidneys are loaded.</summary>
        public static bool Here { get; private set; }
        /// <summary>The kidneys are yours, so it works in every zone.</summary>
        public static bool Everywhere
        {
            get => everywhere;
            set { everywhere = value; if (!Can) Set(Size.Usual); }
        }
        private static bool everywhere;
        public static Size Now { get; private set; }
        /// <summary>The scale to draw you at, on its way to the size you chose.</summary>
        public static float Shown { get; private set; } = 1f;

        /// <summary>What the change you just made sounds like (29.6).</summary>
        public static Lysogenic.Audio.Sfx Heard => Now == Size.Big ? Lysogenic.Audio.Sfx.Swell : Lysogenic.Audio.Sfx.Shrink;

        public static event Action Changed;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Here = everywhere = false;
            Now = Size.Usual;
            Shown = 1f;
            Changed = null;
        }

        public static float ScaleOf(Size size) => size switch { Size.Small => 0.6f, Size.Big => 1.5f, _ => 1f };
        /// <summary>How visible you are, compared with your usual size.</summary>
        public static float SeenOf(Size size) => size switch { Size.Small => 0.7f, Size.Big => 1.35f, _ => 1f };
        /// <summary>How much of a current you feel.</summary>
        public static float FlowOf(Size size) => size switch { Size.Small => 1.5f, Size.Big => 0.4f, _ => 1f };
        /// <summary>What the next press makes you: small first, then back and forth.</summary>
        public static Size After(Size size) => size == Size.Small ? Size.Big : Size.Small;

        public static float Seen => SeenOf(Now);
        public static float Flow => FlowOf(Now);

        /// <summary>Change size, if you can here. False if you can't.</summary>
        public static bool Change()
        {
            if (!Can) return false;
            // Outside the kidneys nothing asks for a size, so it comes back round to your usual one.
            Set(!Here && Now == Size.Big ? Size.Usual : After(Now));
            return true;
        }

        public static void Set(Size size)
        {
            if (size == Now) return;
            Now = size;
            Changed?.Invoke();
        }

        /// <summary>The kidneys loaded or went. Leaving puts you back to your usual size.</summary>
        public static void Enter(bool here)
        {
            Here = here;
            if (!here) Set(Size.Usual);
        }

        public static void Step(float dt)
        {
            float want = ScaleOf(Now);
            Shown = Mathf.MoveTowards(Shown, want, dt * 0.9f / ChangeSeconds);
        }
    }
}
