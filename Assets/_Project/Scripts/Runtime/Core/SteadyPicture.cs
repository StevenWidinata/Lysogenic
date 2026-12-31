using UnityEngine;

namespace Lysogenic.Core
{
    /// <summary>
    /// Keeps the browser build near 60 fps by drawing a little less when frames are slow (Phase 32.3), unit-tested. On a
    /// laptop's own graphics the number of pixels sets the pace: a tenth off the resolution saves about 2 ms a frame.
    /// It looks at a second at a time. Two slow ones in a row take a step down; a long enough steady spell tries a step
    /// back up, and waits twice as long before the next try if that was too much. If two steps down didn't help, the
    /// processor is what's slow: the picture goes back to full and stays there for a while.
    /// </summary>
    public sealed class SteadyPicture
    {
        /// <summary>Slower than this on average is slow, ms (57 fps); quicker than <see cref="Steady"/> is steady.</summary>
        public const float Slow = 17.4f, Steady = 16.9f;
        public const float StepSize = 0.05f;
        private const float WindowMs = 1000f, Hitch = 250f, Helped = 0.04f;
        private const int FirstPatience = 6, MostPatience = 48, Rest = 30;

        private float most = 1f, least = 1f;
        private float total, before;
        private int frames, slow, steady, patience = FirstPatience, resting, stepsDown, sinceUp = 1000;

        public float Scale { get; private set; } = 1f;

        public void Reset(float mostScale, float leastScale)
        {
            most = mostScale;
            least = Mathf.Min(mostScale, leastScale);
            Scale = most;
            patience = FirstPatience;
            resting = 0;
            sinceUp = 1000;
            StartOver();
            NewWindow();
        }

        private void StartOver()
        {
            slow = steady = stepsDown = 0;
            before = 0f;
        }

        private void NewWindow()
        {
            total = 0f;
            frames = 0;
        }

        /// <summary>One frame took <paramref name="ms"/>. True when <see cref="Scale"/> just changed.</summary>
        public bool Frame(float ms)
        {
            // Loading, or a tab that was in the background: says nothing about drawing.
            if (ms > Hitch) { NewWindow(); return false; }
            total += ms;
            frames++;
            if (total < WindowMs) return false;
            float average = total / frames;
            NewWindow();
            return Second(average);
        }

        private bool Second(float average)
        {
            sinceUp++;
            if (resting > 0) { resting--; return false; }
            slow = average > Slow ? slow + 1 : 0;
            steady = average < Steady ? steady + 1 : 0;
            if (slow >= 2)
            {
                slow = 0;
                if (stepsDown == 0) before = average;
                else if (stepsDown >= 2 && average > before * (1f - Helped))
                {
                    // Drawing less didn't make it any quicker.
                    bool changed = !Mathf.Approximately(Scale, most);
                    Scale = most;
                    resting = Rest;
                    StartOver();
                    return changed;
                }
                if (Scale <= least + 1e-3f) return false;
                if (sinceUp <= 4) patience = Mathf.Min(MostPatience, patience * 2);
                stepsDown++;
                Scale = Mathf.Max(least, Scale - StepSize);
                return true;
            }
            if (steady < patience || Scale >= most - 1e-3f) return false;
            StartOver();
            sinceUp = 0;
            Scale = Mathf.Min(most, Scale + StepSize);
            return true;
        }
    }

    /// <summary>Feeds the game's frames to <see cref="SteadyPicture"/>. Only made in a browser.</summary>
    internal sealed class SteadyPictureRunner : MonoBehaviour
    {
        private void Update() => WebQuality.Frame(Time.unscaledDeltaTime * 1000f);
    }
}
