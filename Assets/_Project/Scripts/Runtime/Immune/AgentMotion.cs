using Lysogenic.Movement;
using Lysogenic.Species;
using UnityEngine;

namespace Lysogenic.Immune
{
    public enum AgentKind { Macrophage, Neutrophil, TCell, DustKeeper }

    /// <summary>What an immune cell is up to, as far as its looks care.</summary>
    public struct AgentMoment
    {
        public ImmuneAgent.Mode Mode;
        /// <summary>Seconds in this mode, and 0..1 through a warning.</summary>
        public float Since, Warn;
        /// <summary>A running clock, its own for each cell so they never move in step.</summary>
        public float Time;
        public bool Stunned;
        /// <summary>The dust keeper's move (lunge, slam or big breath).</summary>
        public DustKeeperMath.Move Move;
        /// <summary>0..1: how close the one it swallowed is to breaking out.</summary>
        public float Push;
        /// <summary>A macrophage braced in your way while others attack.</summary>
        public bool Guard;
    }

    /// <summary>
    /// How an immune cell holds itself. Offsets are in its model's own size (its round body is about a metre across).
    /// </summary>
    public struct AgentPose
    {
        public BodyPose Body;
        /// <summary>How far the arms stretch towards what it's after (below 0: hugged in). Only bodies with arms.</summary>
        public float Reach;
        /// <summary>Which way they stretch, in the body's own frame; zero for "at what it's after".</summary>
        public Vector3 ReachAlong;
        /// <summary>The mouth's size against its modelled one: below 1 closing, above gaping.</summary>
        public float Mouth;
        /// <summary>The T cell's receptors: above 1 they stand out.</summary>
        public float Bristle;
        public EyePose Eyes;
        /// <summary>Swirls for eyes.</summary>
        public bool Dizzy;

        public static AgentPose Rest => new() { Body = BodyPose.Rest, Mouth = 1f, Bristle = 1f, Eyes = FaceMath.Eyes(Mood.Calm) };

        public static AgentPose Lerp(AgentPose a, AgentPose b, float t) => new()
        {
            Body = BodyPose.Lerp(a.Body, b.Body, t),
            Reach = Mathf.Lerp(a.Reach, b.Reach, t),
            ReachAlong = Vector3.Lerp(a.ReachAlong, b.ReachAlong, t),
            Mouth = Mathf.Lerp(a.Mouth, b.Mouth, t),
            Bristle = Mathf.Lerp(a.Bristle, b.Bristle, t),
            Eyes = EyePose.Lerp(a.Eyes, b.Eyes, t),
            Dizzy = b.Dizzy,
        };
    }

    /// <summary>
    /// Phase 20.4: the immune cells' body language, as pure maths (unit-tested). Looks only: where a cell is, how fast
    /// its attack comes and how long its weak spot stays open are decided elsewhere and don't change here. Every attack
    /// still reads in three beats: it draws back, it goes, it sags with its nucleus showing.
    /// </summary>
    public static class AgentMotion
    {
        private static readonly EyePose Wide = new(0f, 0f, 1.08f, 0.82f);
        private static readonly EyePose Hungry = new(0.12f, 14f, 1.06f, 1.08f);
        private static readonly EyePose Set = new(0.42f, 20f, 1f, 1f);
        private static readonly EyePose Content = new(0.56f, -10f, 1f, 1f);
        private static readonly EyePose Straining = new(0.66f, 18f, 1f, 0.9f);
        private static readonly EyePose Level = new(0.2f, 4f, 1f, 1f);

        private static float Smooth(float t) => Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t));

        public static AgentPose For(AgentKind kind, AgentMoment m)
        {
            if (m.Stunned) return Dazed(m);
            switch (kind)
            {
                case AgentKind.Neutrophil: return Neutrophil(m);
                case AgentKind.TCell: return TCell(m);
                case AgentKind.DustKeeper: return DustKeeper(m);
                default: return Macrophage(m);
            }
        }

        /// <summary>Rammed, or wobbly after its own attack: sagging, swaying, eyes going round.</summary>
        public static AgentPose Dazed(AgentMoment m)
        {
            AgentPose p = AgentPose.Rest;
            float t = m.Time;
            p.Body.Turn = new Vector3(7f + 4f * Mathf.Sin(t * 4.3f), 0f, 11f * Mathf.Sin(t * 5.1f));
            p.Body.Scale = new Vector3(1.07f, 0.88f, 1.05f);
            p.Body.Offset = new Vector3(0.03f * Mathf.Sin(t * 5.1f), -0.04f, 0f);
            p.Reach = 0.1f;
            p.ReachAlong = Vector3.down;
            p.Mouth = 0.7f;
            p.Bristle = 0.9f;
            p.Dizzy = true;
            return p;
        }

        // ---- The macrophage: an amoeba that oozes about and reaches for whatever it fancies ----

        private static AgentPose Macrophage(AgentMoment m)
        {
            float t = m.Time;
            AgentPose p = AgentPose.Rest;
            // It flows rather than swims: one way fat, then the other.
            float ooze = Mathf.Sin(t * 1.7f);
            p.Body.Scale = new Vector3(1f + 0.055f * ooze, 1f - 0.05f * ooze, 1f + 0.04f * Mathf.Sin(t * 1.7f + 1.4f));
            p.Body.Turn = new Vector3(0f, 0f, 3.5f * Mathf.Sin(t * 1.1f));
            p.Mouth = 0.85f + 0.1f * ooze;
            switch (m.Mode)
            {
                case ImmuneAgent.Mode.Chase when m.Guard:
                    // Braced: squat and wide, arms spread, mouth shut.
                    p.Body.Scale = new Vector3(1.2f, 0.94f, 0.9f);
                    p.Body.Turn = Vector3.zero;
                    p.Reach = 0.16f;
                    p.ReachAlong = new Vector3(Mathf.Sin(t * 1.4f), 0.1f, 0.45f);
                    p.Mouth = 0.45f;
                    p.Eyes = Set;
                    return p;
                case ImmuneAgent.Mode.Chase:
                    p.Reach = 0.3f + 0.09f * Mathf.Sin(t * 5.5f);
                    p.Body.Turn += new Vector3(8f, 0f, 0f);
                    p.Mouth = 1.35f + 0.1f * Mathf.Sin(t * 5.5f);
                    p.Eyes = Hungry;
                    return p;
                case ImmuneAgent.Mode.Investigate:
                    p.Reach = 0.2f + 0.05f * Mathf.Sin(t * 3f);
                    p.Eyes = Level;
                    return p;
                case ImmuneAgent.Mode.Suspicious:
                    p.Reach = 0.12f;
                    p.Body.Turn += new Vector3(-6f, 0f, 0f);
                    p.Mouth = 0.6f;
                    p.Eyes = Wide;
                    return p;
                case ImmuneAgent.Mode.Hold:
                    // Arms hugged in and jaw clamped shut on you.
                    p.Reach = -0.12f;
                    p.Body.Scale = Vector3.one;
                    p.Body.Turn = new Vector3(5f * Mathf.Sin(t * 8f), 0f, (4f + 9f * m.Push) * Mathf.Sin(t * 10f));
                    p.Mouth = 0.3f;
                    p.Eyes = Straining;
                    return p;
                case ImmuneAgent.Mode.Digest:
                    p.Reach = -0.05f;
                    p.Mouth = 0.4f + 0.5f * Mathf.Abs(Mathf.Sin(t * 4.5f));
                    p.Eyes = Content;
                    return p;
                case ImmuneAgent.Mode.Windup:
                    // The slam rears up just as the dust keeper's does. The grab: arms drawn in and body sunk back.
                    if (m.Move == DustKeeperMath.Move.Slam) return DustKeeperWarns(m);
                    p = DrawBack(m.Warn, 0.24f);
                    p.Reach = -0.1f * Smooth(m.Warn);
                    p.Mouth = Mathf.Lerp(0.8f, 1.5f, Smooth(m.Warn));
                    return p;
                case ImmuneAgent.Mode.Lunge:
                    if (m.Move == DustKeeperMath.Move.Slam) return DustKeeperStrikes(m);
                    p = Charge(1.22f);
                    p.Reach = 0.6f;
                    p.ReachAlong = Vector3.forward;
                    p.Mouth = 1.6f;
                    return p;
                case ImmuneAgent.Mode.Stall:
                    return Dazed(m);
                default:
                    // Feeling its way: the arms paddle slowly round.
                    p.Reach = 0.1f;
                    p.ReachAlong = new Vector3(Mathf.Sin(t * 0.9f), 0.35f * Mathf.Sin(t * 1.3f), 0.8f);
                    return p;
            }
        }

        // ---- The neutrophil: small, quick, never quite still ----

        /// <summary>
        /// Its twitch: a jerk to one side that dies away, at uneven moments. -1 to 1; <paramref name="rate"/> is twitches a
        /// second.
        /// </summary>
        public static float Twitch(float time, float rate)
        {
            float beat = Mathf.Floor(time * rate), f = time * rate - beat;
            float r = Mathf.Repeat(Mathf.Sin(beat * 12.9898f) * 43758.547f, 1f) * 2f - 1f;
            float fall = 1f - f;
            return r * Mathf.Clamp01(f * 14f) * fall * fall * fall;
        }

        private static AgentPose Neutrophil(AgentMoment m)
        {
            float t = m.Time;
            AgentPose p = AgentPose.Rest;
            bool busy = m.Mode is ImmuneAgent.Mode.Chase or ImmuneAgent.Mode.Investigate or ImmuneAgent.Mode.Suspicious;
            float jerk = Twitch(t, busy ? 3.2f : 1.7f), nod = Twitch(t + 37f, busy ? 2.6f : 1.3f);
            p.Body.Turn = new Vector3(10f * nod, 20f * jerk, -9f * jerk);
            p.Body.Scale = MotionMath.Stretch(1.05f + 0.1f * Mathf.Abs(jerk));
            p.Mouth = 0.75f;
            p.Eyes = Level;
            switch (m.Mode)
            {
                case ImmuneAgent.Mode.Chase:
                    p.Body.Scale = MotionMath.Stretch(1.16f + 0.06f * Mathf.Sin(t * 13f));
                    p.Mouth = 1.1f;
                    p.Eyes = Set;
                    return p;
                case ImmuneAgent.Mode.Suspicious:
                    p.Eyes = Wide;
                    return p;
                case ImmuneAgent.Mode.Windup:
                    return DrawBack(m.Warn, 0.26f);
                case ImmuneAgent.Mode.Lunge:
                    return Charge(1.5f);
                case ImmuneAgent.Mode.Stall:
                    return Dazed(m);
                case ImmuneAgent.Mode.Scrape:
                    // Scrubbing at the colony.
                    p.Body.Offset = new Vector3(0f, 0f, 0.07f * Mathf.Sin(t * 15f));
                    p.Body.Turn = new Vector3(8f, 10f * Mathf.Sin(t * 7.5f), 0f);
                    p.Eyes = Set;
                    return p;
            }
            return p;
        }

        /// <summary>Coiling up to spring: back and squashed flat, further as the warning runs out.</summary>
        private static AgentPose DrawBack(float warn, float far)
        {
            float k = Smooth(warn);
            AgentPose p = AgentPose.Rest;
            p.Body.Offset = new Vector3(0f, 0f, -far * k);
            p.Body.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.15f, 1.1f, 0.72f), k);
            p.Body.Turn = new Vector3(-9f * k, 0f, 0f);
            p.Mouth = Mathf.Lerp(1f, 0.55f, k);
            p.Eyes = Set;
            return p;
        }

        private static AgentPose Charge(float stretch)
        {
            AgentPose p = AgentPose.Rest;
            p.Body.Scale = MotionMath.Stretch(stretch);
            p.Body.Offset = new Vector3(0f, 0f, 0.08f);
            p.Mouth = 1.5f;
            p.Bristle = 0.75f;
            p.Eyes = Set;
            return p;
        }

        // ---- The T cell: calm and exact; its receptors do the talking ----

        private static AgentPose TCell(AgentMoment m)
        {
            float t = m.Time;
            AgentPose p = AgentPose.Rest;
            p.Body.Offset = new Vector3(0f, 0.02f * Mathf.Sin(t * 1.4f), 0f);
            p.Bristle = 1f + 0.035f * Mathf.Sin(t * 1.4f);
            p.Eyes = Level;
            switch (m.Mode)
            {
                case ImmuneAgent.Mode.Inspect:
                    // Reading the cell: leaning in, receptors out, dabbing at it.
                    float dab = Mathf.Max(0f, Mathf.Sin(t * 6.5f));
                    p.Body.Offset = new Vector3(0f, 0f, 0.05f + 0.07f * dab);
                    p.Body.Turn = new Vector3(6f * dab, 0f, 0f);
                    p.Bristle = 1.14f + 0.12f * dab;
                    p.Eyes = new EyePose(0.3f, 8f, 1f, 0.95f);
                    return p;
                case ImmuneAgent.Mode.Chase:
                    p.Bristle = 1.12f;
                    p.Body.Scale = MotionMath.Stretch(1.08f);
                    p.Eyes = Set;
                    return p;
                case ImmuneAgent.Mode.Windup:
                    // It goes quite still and narrows to a point, receptors laid flat, then all on end just before.
                    float k = Smooth(m.Warn), last = Smooth((m.Warn - 0.72f) / 0.28f);
                    p.Body.Offset = new Vector3(0f, 0f, -0.16f * k);
                    p.Body.Scale = Vector3.Lerp(Vector3.one, new Vector3(0.92f, 0.92f, 1.1f), k);
                    p.Bristle = Mathf.Lerp(Mathf.Lerp(1f, 0.82f, k), 1.28f, last);
                    p.Eyes = new EyePose(Mathf.Lerp(0.25f, 0.52f, k), 12f, 1f, 0.8f);
                    return p;
                case ImmuneAgent.Mode.Lunge:
                    return Charge(1.62f);
                case ImmuneAgent.Mode.Stall:
                    return Dazed(m);
                case ImmuneAgent.Mode.Rest:
                    p.Eyes = Content;
                    return p;
            }
            return p;
        }

        // ---- The dust keeper: everything the macrophage does, slower and much bigger ----

        private static AgentPose DustKeeper(AgentMoment m)
        {
            float t = m.Time;
            AgentPose p = AgentPose.Rest;
            float heave = Mathf.Sin(t * 1.1f);
            p.Body.Scale = new Vector3(1f + 0.035f * heave, 1f - 0.03f * heave, 1f + 0.03f * heave);
            p.Mouth = 0.6f + 0.06f * heave;
            p.Reach = 0.06f;
            p.ReachAlong = new Vector3(Mathf.Sin(t * 0.6f), 0.3f * Mathf.Sin(t * 0.8f), 0.7f);
            p.Eyes = Level;
            switch (m.Mode)
            {
                case ImmuneAgent.Mode.Chase:
                    p.Reach = 0.22f + 0.05f * Mathf.Sin(t * 3.2f);
                    p.ReachAlong = Vector3.zero;
                    p.Mouth = 0.95f;
                    p.Eyes = Set;
                    return p;
                case ImmuneAgent.Mode.Suspicious:
                    p.Eyes = Wide;
                    return p;
                case ImmuneAgent.Mode.Hold:
                    p.Reach = -0.1f;
                    p.ReachAlong = Vector3.zero;
                    p.Body.Turn = new Vector3(0f, 0f, (3f + 6f * m.Push) * Mathf.Sin(t * 8f));
                    p.Mouth = 0.25f;
                    p.Eyes = Straining;
                    return p;
                case ImmuneAgent.Mode.Windup: return DustKeeperWarns(m);
                case ImmuneAgent.Mode.Lunge: return DustKeeperStrikes(m);
                case ImmuneAgent.Mode.Stall: return Dazed(m);
            }
            return p;
        }

        private static AgentPose DustKeeperWarns(AgentMoment m)
        {
            float k = Smooth(m.Warn);
            switch (m.Move)
            {
                case DustKeeperMath.Move.Slam:
                {
                    // Rearing up, arms over its head.
                    AgentPose p = AgentPose.Rest;
                    p.Body.Turn = new Vector3(-40f * k, 0f, 0f);
                    p.Body.Offset = new Vector3(0f, 0.16f * k, -0.14f * k);
                    p.Body.Scale = Vector3.Lerp(Vector3.one, new Vector3(0.94f, 1.16f, 0.95f), k);
                    p.Reach = 0.34f * k;
                    p.ReachAlong = new Vector3(0f, 1f, 0.35f);
                    p.Mouth = Mathf.Lerp(0.7f, 1.2f, k);
                    p.Eyes = Set;
                    return p;
                }
                case DustKeeperMath.Move.Breath:
                {
                    // Head back, mouth opening, arms swept wide behind it.
                    AgentPose p = AgentPose.Rest;
                    p.Body.Turn = new Vector3(-15f * k, 0f, 2f * Mathf.Sin(m.Time * 9f) * k);
                    p.Reach = 0.2f * k;
                    p.ReachAlong = new Vector3(0f, 0.2f, -1f);
                    p.Mouth = Mathf.Lerp(0.7f, 1.5f, k);
                    p.Eyes = new EyePose(0f, 0f, 1.06f, 0.85f);
                    return p;
                }
                default:
                {
                    AgentPose p = DrawBack(m.Warn, 0.22f);
                    p.Mouth = Mathf.Lerp(0.8f, 1.4f, k); // mouth open: this one swallows
                    p.Reach = 0.16f * k;
                    p.ReachAlong = Vector3.back;
                    return p;
                }
            }
        }

        private static AgentPose DustKeeperStrikes(AgentMoment m)
        {
            switch (m.Move)
            {
                case DustKeeperMath.Move.Slam:
                {
                    // Down flat against the wall in a sixth of a second, then pushing itself up again while the ring runs.
                    float hit = Smooth(m.Since / 0.16f), up = Smooth((m.Since - 0.45f) / 0.9f);
                    float k = hit * (1f - up);
                    AgentPose p = AgentPose.Rest;
                    p.Body.Turn = new Vector3(Mathf.Lerp(-40f, 24f, hit) * (1f - up), 0f, 0f);
                    p.Body.Offset = new Vector3(0f, 0f, 0.2f * k);
                    p.Body.Scale = Vector3.Lerp(Vector3.one, new Vector3(1.2f, 1.12f, 0.66f), k);
                    p.Reach = 0.3f * k;
                    p.ReachAlong = new Vector3(0f, 0.2f, 1f);
                    p.Mouth = 0.6f;
                    p.Eyes = Straining;
                    return p;
                }
                case DustKeeperMath.Move.Breath:
                {
                    // Everything goes towards the mouth, arms and all.
                    AgentPose p = AgentPose.Rest;
                    p.Body.Turn = new Vector3(6f, 0f, 2.5f * Mathf.Sin(m.Time * 13f));
                    p.Mouth = 1.75f + 0.1f * Mathf.Sin(m.Time * 13f);
                    p.Reach = 0.26f + 0.05f * Mathf.Sin(m.Time * 13f);
                    p.ReachAlong = Vector3.forward;
                    p.Eyes = Hungry;
                    return p;
                }
                default:
                {
                    AgentPose p = Charge(1.28f);
                    p.Mouth = 1.7f;
                    p.Reach = 0.25f;
                    p.ReachAlong = Vector3.forward;
                    return p;
                }
            }
        }

        /// <summary>
        /// Where a swallowed player's shoving bulges the body out: it wanders, and stays off the face. Unit length, in the
        /// body's own frame.
        /// </summary>
        public static Vector3 BulgeAt(float time)
        {
            var d = new Vector3(Mathf.Sin(time * 2.3f), 0.8f * Mathf.Sin(time * 1.9f + 1f), -0.35f + 0.5f * Mathf.Sin(time * 1.3f + 2f));
            return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.up;
        }

        /// <summary>How far it bulges: in shoves, harder the closer you are to breaking out.</summary>
        public static float Bulge(float time, float push) =>
            (0.13f + 0.2f * Mathf.Clamp01(push)) * (0.45f + 0.55f * Mathf.Abs(Mathf.Sin(time * (5f + 4f * Mathf.Clamp01(push)))));
    }
}
