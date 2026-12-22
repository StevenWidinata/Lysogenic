using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The opening (Phase 22.4): a new game starts at the top of the trachea as the host takes a deep breath in, and
    /// the air carries you down the airway for a few seconds. You can look and steer the whole time; nothing is taken
    /// away. Once only: a save continued later starts where you were.
    /// </summary>
    public sealed class BreathedIn : MonoBehaviour, IFlowSource
    {
        public const string DoneId = "breathed-in";
        public const string Entrance = "start";

        [SerializeField] private GameSession session;
        [SerializeField] private SwimController swimmer;
        [SerializeField] private DockingController docker;
        [Tooltip("How long the breath carries you, seconds.")]
        [SerializeField] private float rideSeconds = 5f;
        [Tooltip("Speed of the air down the middle of the airway at its strongest, m/s.")]
        [SerializeField] private float peakSpeed = 6.5f;

        private ProceduralTube tube;
        private float t = -1f;
        private bool overriding;
        private bool spoke;
        private Vector3 lastAt;

        public static BreathedIn Current { get; private set; }

        /// <summary>The breath is carrying you right now.</summary>
        public bool Riding => t >= 0f;
        public float RideTime => Mathf.Max(0f, t);
        public float RideSeconds => rideSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(GameSession gameSession, SwimController swim, DockingController dock)
        {
            session = gameSession;
            swimmer = swim;
            docker = dock;
        }

        private void OnEnable()
        {
            Current = this;
            if (session != null) session.ZoneLoaded += OnZoneLoaded;
            FlowField.Register(this);
        }

        private void OnDisable()
        {
            if (session != null) session.ZoneLoaded -= OnZoneLoaded;
            FlowField.Unregister(this);
            End();
            if (Current == this) Current = null;
        }

        private void OnZoneLoaded(string zone)
        {
            End();
            if (session == null || swimmer == null || session.HintDone(DoneId)) return;
            ZoneEntrance start = ZoneEntrance.Find(Entrance);
            if (start == null || Vector3.Distance(start.transform.position, swimmer.transform.position) > 3f) return;
            tube = NearestTube(swimmer.transform.position);
            if (tube == null) return;
            session.MarkHintDone(DoneId);
            t = 0f;
            spoke = false;
            lastAt = swimmer.transform.position;
            Sound.Play(Sfx.BigBreath, 0.9f);
        }

        private void Update()
        {
            if (!Riding) return;
            t += Time.deltaTime;
            bool coughing = LungsCough.Current != null && LungsCough.Current.State != LungsCough.Phase.Spreading;
            bool busy = docker != null && docker.IsBusy;
            Vector3 at = swimmer.transform.position;
            bool away = tube == null || !Inside(at, 1.5f);
            // Moved somewhere else at once (a respawn, a checkpoint): the breath isn't carrying you any more.
            bool jumped = (at - lastAt).sqrMagnitude > 16f;
            lastAt = at;
            if (t >= rideSeconds || coughing || busy || away || jumped || session.State != GameSession.Mode.Playing)
            {
                End();
                return;
            }
            // The lungs fill as you're drawn in; the air slows as the breath tops out.
            BodyRhythm body = BodyRhythm.Current;
            if (body != null && (!body.BreathOverridden || overriding))
            {
                body.SetBreathOverride(BreathedInMath.Fullness(t, rideSeconds), BreathedInMath.Flow(t, rideSeconds));
                overriding = true;
            }
            if (!spoke && t > 1.6f)
            {
                spoke = true;
                HostVoice.Say("(sniffing) Ugh. Something in my throat.", 3f);
            }
        }

        /// <summary>Let go of you now (tests that are about the breathing itself, not the opening).</summary>
        public void Stop() => End();

        private void End()
        {
            if (overriding && BodyRhythm.Current != null && (LungsCough.Current == null || LungsCough.Current.State == LungsCough.Phase.Spreading))
                BodyRhythm.Current.ClearBreathOverride();
            overriding = false;
            t = -1f;
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (!Riding || tube == null || !Inside(position, 0.5f)) return false;
            TubePath.Sample s = tube.Path.Nearest(position);
            float off = s.Radius > 0f ? Vector3.Distance(position, s.Position) / s.Radius : 0f;
            flow = s.Tangent * (BreathedInMath.Speed(t, rideSeconds, peakSpeed) * (1f - 0.4f * off * off));
            return true;
        }

        private bool Inside(Vector3 position, float slack)
        {
            TubePath.Sample s = tube.Path.Nearest(position);
            return Vector3.Distance(position, s.Position) < s.Radius + slack && tube.Path.BeyondEnds(position) < slack;
        }

        private static ProceduralTube NearestTube(Vector3 at)
        {
            ProceduralTube best = null;
            float bestGap = float.MaxValue;
            foreach (ProceduralTube p in FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None))
            {
                if (p.Path == null || p.Path.Closed) continue;
                TubePath.Sample s = p.Path.Nearest(at);
                float gap = Vector3.Distance(at, s.Position) - s.Radius;
                if (gap < bestGap) { bestGap = gap; best = p; }
            }
            return bestGap < 1f ? best : null;
        }
    }

    /// <summary>The opening breath's curves, kept apart so they can be tested.</summary>
    public static class BreathedInMath
    {
        /// <summary>The air's speed: up quickly, held, then easing off over the last third.</summary>
        public static float Speed(float t, float seconds, float peak)
        {
            if (t < 0f || t >= seconds) return 0f;
            float up = Mathf.SmoothStep(0f, 1f, t / 0.5f);
            float down = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(seconds * 0.64f, seconds, t));
            return peak * up * down;
        }

        /// <summary>How full the lungs are: from a quarter to full over the ride.</summary>
        public static float Fullness(float t, float seconds) => Mathf.Lerp(0.25f, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(t / (seconds * 0.9f))));

        /// <summary>The breath's flow: all the way in, then slowing to nothing as it tops out.</summary>
        public static float Flow(float t, float seconds) => 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(seconds * 0.7f, seconds, t));

        /// <summary>How far the air alone carries a swimmer that lets it, metres (it follows the air's speed closely).</summary>
        public static float Carry(float seconds, float peak, int steps = 200)
        {
            float d = 0f, dt = seconds / steps;
            for (int i = 0; i < steps; i++) d += Speed((i + 0.5f) * dt, seconds, peak) * dt;
            return d;
        }
    }
}
