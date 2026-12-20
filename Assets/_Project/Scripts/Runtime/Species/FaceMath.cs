using Lysogenic.Movement;
using UnityEngine;

namespace Lysogenic.Species
{
    /// <summary>The faces the player's germ pulls (Phase 20.3b).</summary>
    public enum Mood { Calm, Grin, Determined, Focused, Scared, Hurt }

    /// <summary>How one mood holds the eyes. The mouths, and the eyes squeezed shut when hurt, are models.</summary>
    public readonly struct EyePose
    {
        /// <summary>0 wide open, 1 shut.</summary>
        public readonly float Lid;
        /// <summary>Degrees the lids slope down towards the nose.</summary>
        public readonly float Slope;
        public readonly float Eye, Pupil;

        public EyePose(float lid, float slope, float eye, float pupil)
        {
            Lid = lid;
            Slope = slope;
            Eye = eye;
            Pupil = pupil;
        }

        public static EyePose Lerp(EyePose a, EyePose b, float t) => new(Mathf.Lerp(a.Lid, b.Lid, t), Mathf.Lerp(a.Slope, b.Slope, t),
            Mathf.Lerp(a.Eye, b.Eye, t), Mathf.Lerp(a.Pupil, b.Pupil, t));
    }

    /// <summary>Pure maths for the player's face, unit-tested.</summary>
    public static class FaceMath
    {
        public const float BlinkTime = 0.17f;

        /// <summary>
        /// The face for what the body is acting out. There's one rule for which wins when several things happen at once,
        /// and it's the body's (<see cref="PlayerVisual.Move"/>), so face and body always agree.
        /// <paramref name="pleased"/> is the moment after something went well (you broke free, you came out of a cell):
        /// it only shows when nothing else is going on.
        /// </summary>
        public static Mood For(BodyMove move, bool pleased)
        {
            switch (move)
            {
                case BodyMove.Swallowed:
                case BodyMove.Freeze: return Mood.Scared;
                case BodyMove.Hit:
                case BodyMove.Mucus: return Mood.Hurt;
                case BodyMove.WindUp:
                case BodyMove.Lunge:
                case BodyMove.Lash:
                case BodyMove.Dash: return Mood.Determined;
                case BodyMove.Dock:
                case BodyMove.Plant: return Mood.Focused;
                case BodyMove.Enter:
                case BodyMove.Eat: return Mood.Grin;
                case BodyMove.SlipIn: return Mood.Calm;
            }
            return pleased ? Mood.Grin : Mood.Calm;
        }

        public static EyePose Eyes(Mood mood) => mood switch
        {
            Mood.Grin => new EyePose(0f, 0f, 1.05f, 1.05f),
            Mood.Determined => new EyePose(0.47f, 22f, 1f, 1f),
            Mood.Focused => new EyePose(0.33f, 14f, 1f, 0.95f),
            Mood.Scared => new EyePose(0f, 0f, 1.13f, 0.64f),
            _ => new EyePose(0f, 0f, 1f, 1f),
        };

        /// <summary>The mouth model a mood wears (the end of its part's name).</summary>
        public static string Mouth(Mood mood) => mood switch
        {
            Mood.Grin => "MouthGrin",
            Mood.Determined or Mood.Focused => "MouthLine",
            Mood.Scared => "MouthO",
            Mood.Hurt => "MouthWobble",
            _ => "Mouth",
        };

        /// <summary>How shut a blink has the eyes, <paramref name="since"/> seconds after it began: down fast, up a little slower.</summary>
        public static float Blink(float since)
        {
            if (since <= 0f || since >= BlinkTime) return 0f;
            float t = since / BlinkTime;
            return t < 0.4f ? Mathf.SmoothStep(0f, 1f, t / 0.4f) : Mathf.SmoothStep(1f, 0f, (t - 0.4f) / 0.6f);
        }

        /// <summary>Wide-eyed or squeezed shut, you don't blink.</summary>
        public static bool Blinks(Mood mood) => mood != Mood.Scared && mood != Mood.Hurt;

        /// <summary>The lid's turn about the eye, degrees: folded back behind the eye when open, right down when shut.</summary>
        public static float LidAngle(float shut) => Mathf.LerpUnclamped(-75f, 64f, Mathf.Clamp01(shut));

        /// <summary>
        /// Where the pupils go to look along <paramref name="local"/> (in the face's own frame: x right, y up, z
        /// forward), -1 to 1 each way. Something behind you pulls them hard to its side.
        /// </summary>
        public static Vector2 Look(Vector3 local)
        {
            if (local.sqrMagnitude < 1e-6f) return Vector2.zero;
            local.Normalize();
            if (local.z < 0f)
            {
                var side = new Vector2(local.x, local.y);
                return side.sqrMagnitude > 1e-4f ? side.normalized : Vector2.zero;
            }
            return Vector2.ClampMagnitude(new Vector2(local.x, local.y) * 1.25f, 1f);
        }

        /// <summary>
        /// A pupil's place on the eyeball looking <paramref name="look"/>: slid across from <paramref name="rest"/>, and
        /// sunk back as the ball curves away. <paramref name="radii"/> is the eyeball's half size.
        /// </summary>
        public static Vector3 PupilAt(Vector3 rest, Vector3 radii, Vector2 look)
        {
            float x = rest.x + look.x * radii.x * 0.34f, y = rest.y + look.y * radii.y * 0.3f;
            float nx = x / Mathf.Max(1e-4f, radii.x), ny = y / Mathf.Max(1e-4f, radii.y);
            return new Vector3(x, y, rest.z * Mathf.Sqrt(Mathf.Max(0.1f, 1f - nx * nx - ny * ny)));
        }
    }
}
