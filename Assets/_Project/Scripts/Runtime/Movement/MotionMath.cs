using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Movement
{
    /// <summary>
    /// What the player's body is acting out, on top of swimming or crawling. Later beats earlier when several happen
    /// at once: being hit shows over docking, being swallowed over everything.
    /// </summary>
    public enum BodyMove { None, Freeze, Mucus, Eat, Plant, SlipIn, Dock, Enter, Dash, Lash, WindUp, Lunge, Hit, Swallowed }

    /// <summary>
    /// One pose of the body, relative to the way it faces: x right, y up, z forward. Everything but
    /// <see cref="Spin"/> is eased from pose to pose; a spin is a full turn, so it starts and ends where it began.
    /// </summary>
    public struct BodyPose
    {
        /// <summary>How far the body is drawn from where it really is, m.</summary>
        public Vector3 Offset;
        /// <summary>Pitch (positive tips the spike forward), yaw and roll, degrees.</summary>
        public Vector3 Turn;
        public Vector3 Scale;
        /// <summary>0..1: legs swept straight back, folded in under the body, or kicking.</summary>
        public float Sweep, Tuck, Flail;
        /// <summary>0..1: a fine, fast tremble.</summary>
        public float Shake;
        /// <summary>Extra roll, degrees, shown as it is (a star ram's spin, a perfect dodge's twirl).</summary>
        public float Spin;

        public static BodyPose Rest => new() { Scale = Vector3.one };

        public static BodyPose Lerp(BodyPose a, BodyPose b, float t) => new()
        {
            Offset = Vector3.Lerp(a.Offset, b.Offset, t),
            Turn = Vector3.Lerp(a.Turn, b.Turn, t),
            Scale = Vector3.Lerp(a.Scale, b.Scale, t),
            Sweep = Mathf.Lerp(a.Sweep, b.Sweep, t),
            Tuck = Mathf.Lerp(a.Tuck, b.Tuck, t),
            Flail = Mathf.Lerp(a.Flail, b.Flail, t),
            Shake = Mathf.Lerp(a.Shake, b.Shake, t),
            Spin = b.Spin,
        };
    }

    /// <summary>A springy number: it overshoots and settles, which is what makes a squash read as a pop.</summary>
    public struct BodySpring
    {
        public float Value, Velocity;

        public void Step(float target, float stiffness, float damping, float dt)
        {
            // Small steps, so a slow frame can't make it blow up.
            while (dt > 0f)
            {
                float h = Mathf.Min(dt, 1f / 120f);
                Velocity += ((target - Value) * stiffness - Velocity * damping) * h;
                Value += Velocity * h;
                dt -= h;
            }
        }
    }

    /// <summary>
    /// Phase 20.3: the shapes of the player's moves, as pure maths (unit-tested). Times called <c>t</c> run 0 to 1
    /// through a move; <c>time</c> is a running clock in seconds for moves that loop. Looks only: nothing here
    /// changes where the body really is.
    /// </summary>
    public static class MotionMath
    {
        // ---- Building blocks ----

        /// <summary>Longer by <paramref name="k"/> and thinner to match, so it keeps its volume.</summary>
        public static Vector3 Stretch(float k)
        {
            k = Mathf.Clamp(k, 0.3f, 3f);
            float thin = 1f / Mathf.Sqrt(k);
            return new Vector3(thin, thin, k);
        }

        private static float EaseOut(float t) { t = Mathf.Clamp01(t); return 1f - (1f - t) * (1f - t); }
        private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));
        /// <summary>Up over the first <paramref name="rise"/> of the move, down over the last <paramref name="fall"/>.</summary>
        private static float Envelope(float t, float rise, float fall) => Mathf.Min(Smooth(t / rise), Smooth((1f - t) / fall));

        // ---- Getting about ----

        /// <summary>
        /// How tight the gap is, 0 (room to spare) to 1 (as narrow as you are), from the free distance between the
        /// walls on two opposite sides, m. The body is 0.9 m across.
        /// </summary>
        public static float Tightness(float gap, float loose = 2.6f, float tight = 1.15f) =>
            float.IsNaN(gap) ? 0f : Mathf.Clamp01((loose - gap) / Mathf.Max(0.01f, loose - tight));

        /// <summary>
        /// The bacterium's crawl, after the jerky "twitching" real <i>Pseudomonas</i> moves with: it hangs back for most
        /// of a stride, then snaps forward. -0.5 to 0.5 of a stride ahead of where it really is.
        /// </summary>
        public static float Twitch(float phase)
        {
            phase -= Mathf.Floor(phase);
            const float hang = 0.72f;
            return phase < hang ? Mathf.Lerp(0.5f, -0.5f, phase / hang) : Mathf.Lerp(-0.5f, 0.5f, Smooth((phase - hang) / (1f - hang)));
        }

        /// <summary>1 in the middle of the snap forward, 0 while it hangs back.</summary>
        public static float TwitchSnap(float phase)
        {
            phase -= Mathf.Floor(phase);
            const float hang = 0.72f;
            return phase < hang ? 0f : Mathf.Sin((phase - hang) / (1f - hang) * Mathf.PI);
        }

        // ---- Fighting ----

        /// <summary>Pulling back before a ram: the further through the wind-up, the more it's coiled.</summary>
        public static BodyPose WindUp(ReceptorShape spike, float t)
        {
            float k = EaseOut(t);
            BodyPose p = BodyPose.Rest;
            p.Offset = new Vector3(0f, 0f, -0.3f * k);
            p.Tuck = 0.5f * k;
            switch (spike)
            {
                case ReceptorShape.Block: // hunkers down to shove
                    p.Turn = new Vector3(-12f * k, 0f, 0f);
                    p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.22f, 1.05f, 0.74f), k);
                    break;
                case ReceptorShape.Star: // twists round, to spin
                    p.Turn = new Vector3(-10f * k, 0f, -65f * k);
                    p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.12f, 1.12f, 0.8f), k);
                    break;
                default: // cocks the spike back, to stab
                    p.Turn = new Vector3(-28f * k, 0f, 0f);
                    p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.14f, 1.14f, 0.77f), k);
                    break;
            }
            return p;
        }

        /// <summary>The lunge: the Wedge goes long and spike first, the Block wide and flat, the Star spinning.</summary>
        public static BodyPose Lunge(ReceptorShape spike, float t)
        {
            float k = Envelope(t, 0.12f, 0.3f);
            BodyPose p = BodyPose.Rest;
            p.Sweep = k;
            p.Offset = new Vector3(0f, 0f, 0.12f * k);
            switch (spike)
            {
                case ReceptorShape.Block:
                    p.Turn = new Vector3(42f * k, 0f, 0f);
                    p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.2f, 1f, 0.94f), k);
                    break;
                case ReceptorShape.Star:
                    p.Turn = new Vector3(48f * k, 0f, 0f);
                    p.Scale = Vector3.Lerp(Vector3.one, Stretch(1.15f), k);
                    p.Spin = 360f * Smooth(t);
                    break;
                default:
                    p.Turn = new Vector3(68f * k, 0f, 0f);
                    // Pitched this far over, its own "up" points ahead: stretch it that way.
                    p.Scale = Vector3.Lerp(Vector3.one, new Vector3(0.84f, 1.32f, 0.9f), k);
                    break;
            }
            return p;
        }

        /// <summary>
        /// The quick jab: no real wind-up (it hits as fast as ever), so the pull-back is squeezed into its first
        /// moments. <paramref name="side"/> (1 or -1) alternates, like two fists.
        /// </summary>
        public static BodyPose Jab(float t, float side)
        {
            const float pull = 0.28f;
            BodyPose p = BodyPose.Rest;
            if (t < pull)
            {
                float k = Mathf.Sin(t / pull * Mathf.PI);
                p.Offset = new Vector3(0f, 0f, -0.2f * k);
                p.Turn = new Vector3(-14f * k, -10f * side * k, 0f);
                p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.12f, 1.12f, 0.8f), k);
                return p;
            }
            float j = Envelope((t - pull) / (1f - pull), 0.2f, 0.35f);
            p.Offset = new Vector3(0f, 0f, 0.15f * j);
            p.Turn = new Vector3(52f * j, 14f * side * j, -20f * side * j);
            p.Scale = Vector3.Lerp(Vector3.one, Stretch(1.25f), j);
            p.Sweep = j;
            return p;
        }

        /// <summary>
        /// The tail lash's swing: 0, coiled back to -1, whipped round to 1, then settling on 0. The tail and the body
        /// both follow it. The hit itself lands at once, as before.
        /// </summary>
        public static float LashSwing(float t)
        {
            t = Mathf.Clamp01(t);
            if (t < 0.2f) return -Smooth(t / 0.2f);
            if (t < 0.6f) return Mathf.Lerp(-1f, 1f, Smooth((t - 0.2f) / 0.4f));
            return 1f - Smooth((t - 0.6f) / 0.4f);
        }

        public static BodyPose Lash(float t, float side)
        {
            float s = LashSwing(t);
            BodyPose p = BodyPose.Rest;
            p.Turn = new Vector3(0f, 55f * s * side, -16f * s * side);
            p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.1f, 1.1f, 0.84f), Mathf.Max(0f, -s));
            return p;
        }

        /// <summary>A dash: long and thin, legs swept back. A perfect dodge adds a twirl.</summary>
        public static BodyPose Dash(float t, bool perfect)
        {
            float k = Envelope(t, 0.1f, 0.45f);
            BodyPose p = BodyPose.Rest;
            p.Scale = Vector3.Lerp(Vector3.one, Stretch(1.34f), k);
            p.Sweep = k;
            if (perfect) p.Spin = 360f * EaseOut(t);
            return p;
        }

        /// <summary>Degrees tumbled head over heels after a hit: fast at first, one whole turn in all.</summary>
        public static float Tumble(float t)
        {
            float u = 1f - Mathf.Clamp01(t);
            return 360f * (1f - u * u * u);
        }

        /// <summary>The flinch a hit starts with, curled up and kicking.</summary>
        public static BodyPose Hit(float t)
        {
            float k = Envelope(t, 0.06f, 0.6f);
            BodyPose p = BodyPose.Rest;
            p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.1f, 0.8f, 0.84f), k);
            p.Flail = k;
            return p;
        }

        /// <summary>Inside a macrophage: balled up, thrashing.</summary>
        public static BodyPose Swallowed(float time, float ease)
        {
            BodyPose p = BodyPose.Rest;
            p.Turn = new Vector3(Mathf.Sin(time * 9.1f) * 24f, Mathf.Sin(time * 7.3f + 1f) * 30f, Mathf.Sin(time * 11.7f + 2f) * 20f) * ease;
            p.Offset = new Vector3(Mathf.Sin(time * 8.3f), Mathf.Sin(time * 6.7f + 0.6f), Mathf.Sin(time * 9.7f + 1.9f)) * (0.05f * ease);
            p.Scale = Vector3.Lerp(Vector3.one, new Vector3(0.92f, 0.84f, 0.88f), ease);
            p.Flail = ease;
            return p;
        }

        /// <summary>Stuck in mucus: slow, gluey twisting and pulling, harder as it comes loose.</summary>
        public static BodyPose Mucus(float time, float progress, float ease)
        {
            float a = Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(progress)) * ease;
            BodyPose p = BodyPose.Rest;
            p.Turn = new Vector3(Mathf.Sin(time * 3.9f) * 8f, Mathf.Sin(time * 5.1f) * 22f, Mathf.Sin(time * 4.3f + 1.2f) * 14f) * a;
            p.Scale = Vector3.Lerp(Vector3.one, Stretch(1f + 0.2f * Mathf.Sin(time * 5.7f)), a);
            p.Flail = 0.45f * a;
            return p;
        }

        // ---- Quiet things ----

        /// <summary>Frozen while an immune cell drifts by: low, legs folded in, with a little shiver now and then.</summary>
        public static BodyPose Freeze(float time, float ease)
        {
            BodyPose p = BodyPose.Rest;
            p.Offset = new Vector3(0f, -0.05f * ease, 0f);
            p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.06f, 0.83f, 1f), ease);
            p.Tuck = ease;
            float burst = Mathf.Max(0f, Mathf.Sin(time * 2.2f));
            p.Shake = 0.45f * burst * burst * ease;
            return p;
        }

        /// <summary>How much a cell's suspicion makes you tremble: nothing until it's half way to throwing you off.</summary>
        public static float Tremble(float suspicion) => Mathf.Clamp01((suspicion - 0.5f) / 0.5f);

        /// <summary>
        /// At a receptor: leaning in, spike first, twisting with the spike, wiggling while it fits, closer as the lock
        /// fills, trembling as the cell gets suspicious.
        /// </summary>
        public static BodyPose Dock(float time, float lockShare, bool fits, float turning, float suspicion, float ease)
        {
            float l = Mathf.Clamp01(lockShare);
            BodyPose p = BodyPose.Rest;
            p.Offset = new Vector3(0f, 0f, (0.08f + 0.1f * l) * ease);
            float wiggle = fits ? Mathf.Sin(time * 17f) * Mathf.Lerp(5f, 9f, l) : 0f;
            p.Turn = new Vector3(26f + 8f * l, fits ? Mathf.Sin(time * 17f + 1.4f) * 4f : 0f, wiggle - 12f * Mathf.Clamp(turning, -1f, 1f)) * ease;
            p.Scale = Vector3.Lerp(Vector3.one, Stretch(1.06f), ease);
            p.Shake = Tremble(suspicion) * ease;
            return p;
        }

        /// <summary>The way in: a crouch, a hop, then squeezing down small as it slips through.</summary>
        public static BodyPose HopIn(float t)
        {
            t = Mathf.Clamp01(t);
            BodyPose p = BodyPose.Rest;
            float crouch = t < 0.25f ? Mathf.Sin(t / 0.25f * Mathf.PI) : 0f;
            float air = Mathf.Clamp01((t - 0.18f) / 0.82f);
            p.Offset = new Vector3(0f, 0.42f * Mathf.Sin(air * Mathf.PI) - 0.08f * crouch, 0f);
            p.Turn = new Vector3(Mathf.Lerp(26f, 85f, Smooth(air)), 0f, 0f);
            float small = Mathf.Lerp(1f, 0.4f, Smooth((t - 0.55f) / 0.45f));
            p.Scale = Vector3.Scale(new Vector3(1f + 0.18f * crouch, 1f - 0.28f * crouch, 1f + 0.1f * crouch), new Vector3(0.94f, 1.1f, 0.94f)) * small;
            p.Tuck = 0.4f * crouch;
            p.Sweep = Smooth(air * 2f);
            return p;
        }

        /// <summary>Slipping into a resting cell or a colony: head first with a wriggle, at ease.</summary>
        public static BodyPose SlipIn(float t)
        {
            t = Mathf.Clamp01(t);
            BodyPose p = BodyPose.Rest;
            float w = Mathf.Sin(t * Mathf.PI * 4f) * (1f - t);
            p.Turn = new Vector3(18f * Smooth(t * 3f), 16f * w, 12f * w);
            p.Scale = Stretch(1f + 0.18f * Mathf.Sin(t * Mathf.PI)) * Mathf.Lerp(1f, 0.5f, Smooth((t - 0.4f) / 0.6f));
            p.Sweep = Smooth(t * 3f);
            return p;
        }

        /// <summary>At a food chest: gulp, gulp, a little rounder with each one.</summary>
        public static BodyPose Eat(float time, float progress, float ease)
        {
            float gulp = Mathf.Max(0f, Mathf.Sin(time * 11f));
            gulp *= gulp;
            float full = 0.12f * Mathf.Clamp01(progress);
            BodyPose p = BodyPose.Rest;
            p.Offset = new Vector3(0f, 0f, (0.1f + 0.09f * gulp) * ease);
            p.Turn = new Vector3((16f + 9f * gulp) * ease, 0f, 0f);
            p.Scale = Vector3.Lerp(Vector3.one, new Vector3(1f + full + 0.18f * gulp, 1f + full - 0.1f * gulp, 1f + 0.06f * gulp), ease);
            return p;
        }

        /// <summary>Planting a colony, nose to the wall: screwing itself in, pressing harder towards the end.</summary>
        public static BodyPose Plant(float time, float progress, float ease)
        {
            float press = 0.5f + 0.5f * Mathf.Sin(time * 8f);
            BodyPose p = BodyPose.Rest;
            p.Offset = new Vector3(0f, 0f, (0.04f + 0.08f * press) * ease);
            p.Turn = new Vector3(0f, 0f, 32f * Mathf.Sin(time * 4f) * ease);
            p.Scale = Vector3.Lerp(Vector3.one, Stretch(1f - 0.16f * press), ease);
            p.Shake = 0.5f * Mathf.Clamp01((progress - 0.6f) / 0.4f) * ease;
            return p;
        }
    }
}
