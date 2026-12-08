using UnityEngine;

namespace Lysogenic.Combat
{
    /// <summary>
    /// A short slow-motion moment (the perfect dodge). Time is slowed for a set time in real seconds, then put back.
    /// If a menu stops time meanwhile, the moment simply ends (menus put time back to normal).
    /// </summary>
    public sealed class SlowMotion : MonoBehaviour
    {
        private static SlowMotion runner;
        private static float until, scale = 1f, baseFixed = 0.02f;

        public static bool Active { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            runner = null;
            Active = false;
            scale = 1f;
        }

        /// <summary>Slow time to <paramref name="timeScale"/> for <paramref name="realSeconds"/>. Ignored while time is stopped.</summary>
        public static void Trigger(float timeScale, float realSeconds)
        {
            if (Time.timeScale <= 0f) return;
            if (runner == null)
            {
                var go = new GameObject("Slow Motion") { hideFlags = HideFlags.HideAndDontSave };
                DontDestroyOnLoad(go);
                runner = go.AddComponent<SlowMotion>();
            }
            if (!Active) baseFixed = Time.fixedDeltaTime;
            Active = true;
            scale = Mathf.Clamp(timeScale, 0.05f, 1f);
            until = Time.unscaledTime + realSeconds;
            Time.timeScale = scale;
            Time.fixedDeltaTime = baseFixed * scale;
        }

        /// <summary>Back to normal time now.</summary>
        public static void End()
        {
            if (!Active) return;
            Active = false;
            Time.fixedDeltaTime = baseFixed;
            if (Time.timeScale > 0f) Time.timeScale = 1f;
        }

        private void Update()
        {
            if (!Active) return;
            // A menu stopped time (or put it back to normal): the moment is over.
            if (!Mathf.Approximately(Time.timeScale, scale)) { Active = false; Time.fixedDeltaTime = baseFixed; return; }
            if (Time.unscaledTime >= until) End();
        }

        private void OnDestroy()
        {
            if (runner == this) End();
        }
    }
}
