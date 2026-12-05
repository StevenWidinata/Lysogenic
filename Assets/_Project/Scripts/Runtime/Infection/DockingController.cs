using Lysogenic.Audio;
using Lysogenic.Cameras;
using Lysogenic.Movement;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Infection
{
    /// <summary>
    /// The receptor lock. Near a scanned cell whose receptor matches your spike, press Dock: you're held beside
    /// the socket and turn your spike (A/D) to fit it while it swings and jolts on the heartbeat. Fit long enough
    /// and you slip inside; take too long and the cell throws you off and raises the alarm.
    /// Inside, Dock again leaves. The last cell you infected is your respawn point (R).
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    public sealed class DockingController : MonoBehaviour
    {
        public enum Phase { None, Docking, Entering, Inside }

        [SerializeField] private ReceptorShape spike = ReceptorShape.Wedge;
        [Tooltip("How close to a receptor you must be to dock, m.")]
        [SerializeField] private float reach = 2.4f;
        [Tooltip("Fastest spike turn, degrees per second.")]
        [SerializeField] private float turnSpeed = 170f;
        [SerializeField] private float turnSharpness = 14f;
        [SerializeField] private float entryTime = 0.45f;
        [SerializeField] private ThirdPersonCamera followCamera;

        private SwimController swimmer;
        private InputAction move;
        private Transform carrier;
        private HostCell cell;
        private DockingMeter meter;
        private float keyAngle, keyVelocity, entryT;

        public Phase State { get; private set; }
        public ReceptorShape Spike => spike;
        /// <summary>The cell you're docking with or inside.</summary>
        public HostCell Cell => cell;
        /// <summary>The nearest cell in reach while you're free, for prompts.</summary>
        public HostCell Candidate { get; private set; }
        public string Prompt { get; private set; } = "";
        public float Lock => meter?.Lock ?? 0f;
        public float Suspicion => meter?.Suspicion ?? 0f;
        public bool Fits { get; private set; }
        public HostCell LastInfected { get; private set; }
        public bool IsInside => State == Phase.Inside;
        /// <summary>Which way the body should face while held.</summary>
        public Vector3 Facing { get; private set; } = Vector3.forward;

        public void Configure(ThirdPersonCamera cam) => followCamera = cam;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            move = InputSystem.actions.FindAction("Player/Move", true);
            carrier = new GameObject("Dock Carrier").transform;
            if (followCamera == null && Camera.main != null) followCamera = Camera.main.GetComponent<ThirdPersonCamera>();
        }

        private void OnDestroy()
        {
            if (carrier != null) Destroy(carrier.gameObject);
        }

        /// <summary>Called by <see cref="SwimController"/> when Dock is pressed. Returns true if docking used the press.</summary>
        public bool HandleDockPress()
        {
            switch (State)
            {
                case Phase.Docking: BackOff(); return true;
                case Phase.Entering: return true;
                case Phase.Inside: Leave(); return true;
            }
            if (Candidate == null || WhyNot(Candidate) != null) return false;
            Begin(Candidate);
            return true;
        }

        /// <summary>Drop out of any docking state at once (teleports).</summary>
        public void ForceEnd()
        {
            if (State == Phase.None) return;
            if (State == Phase.Docking && cell != null) cell.EndDock();
            State = Phase.None;
            cell = null;
            meter = null;
            swimmer.ReleaseHold(Vector3.zero);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (State == Phase.None)
            {
                Candidate = HostCell.Nearest(transform.position, reach);
                Prompt = Candidate == null ? "" : WhyNot(Candidate) ?? $"<b>E</b> dock with the {Candidate.ScanName.ToLowerInvariant()}";
                Keyboard k = Keyboard.current;
                if (k != null && k.rKey.wasPressedThisFrame && LastInfected != null) swimmer.Teleport(LastInfected.ExitPoint);
                return;
            }
            if (cell == null) { ForceEnd(); return; }
            Candidate = null;
            Prompt = "";

            switch (State)
            {
                case Phase.Docking: Dock(dt); break;
                case Phase.Entering:
                    entryT = Mathf.Min(1f, entryT + dt / entryTime);
                    carrier.position = Vector3.Lerp(cell.DockPoint.position, cell.transform.position, Mathf.SmoothStep(0f, 1f, entryT));
                    if (entryT >= 1f) State = Phase.Inside;
                    break;
                case Phase.Inside:
                    carrier.position = cell.transform.position;
                    break;
            }
        }

        private void Dock(float dt)
        {
            // The alarm reached this cell while we were on it: its shield pushes us off.
            if (cell.State != HostCell.CellState.Healthy)
            {
                Vector3 push = cell.Receptor.forward * 3f;
                cell.EndDock();
                End(push);
                PlaceholderSfx.Play(Sfx.Reject, 0.4f);
                return;
            }

            carrier.position = cell.DockPoint.position;
            Facing = -cell.Receptor.forward;
            if (followCamera != null) followCamera.RequestLook(-cell.Receptor.forward);

            // D turns the spike clockwise as you see it.
            float input = move.ReadValue<Vector2>().x;
            keyVelocity = Mathf.Lerp(keyVelocity, input * turnSpeed, 1f - Mathf.Exp(-turnSharpness * dt));
            keyAngle += keyVelocity * dt;
            cell.SetKeyAngle(keyAngle);

            bool wasFitting = Fits;
            Fits = Mathf.Abs(ReceptorMath.AngleError(keyAngle, cell.SocketAngle, cell.Type.receptor)) <= cell.Type.fitTolerance;
            if (Fits && !wasFitting) PlaceholderSfx.Play(Sfx.Fit, 0.35f);

            switch (meter.Step(dt, Fits))
            {
                case DockOutcome.Entered:
                    cell.EndDock();
                    cell.Infect();
                    LastInfected = cell;
                    State = Phase.Entering;
                    entryT = 0f;
                    PlaceholderSfx.Play(Sfx.Enter, 0.7f);
                    break;
                case DockOutcome.Rejected:
                    Vector3 push = cell.Receptor.forward * 4.5f;
                    cell.EndDock();
                    cell.Reject();
                    End(push);
                    PlaceholderSfx.Play(Sfx.Reject, 0.6f);
                    break;
            }
        }

        /// <summary>Null if you can dock with <paramref name="c"/> now, otherwise the reason you can't.</summary>
        private string WhyNot(HostCell c)
        {
            string n = c.ScanName.ToLowerInvariant();
            if (!Encyclopedia.IsKnown(c.Entry)) return $"Scan the {n} first: hold <b>right mouse</b> on it.";
            if (c.State == HostCell.CellState.Infected) return $"This {n} is already yours.";
            if (!ReceptorMath.Fits(spike, c.Type.receptor)) return $"Its receptor is a {c.Type.receptor}. Your spike is a {spike}: it won't fit.";
            if (c.State == HostCell.CellState.Shielded) return $"Shielded by the alarm for {Mathf.CeilToInt(c.ShieldTimeLeft)} s.";
            return null;
        }

        private void Begin(HostCell c)
        {
            cell = c;
            c.BeginDock();
            meter = new DockingMeter(c.Type.lockTime, c.Type.suspicionTime);
            // Start clearly out of fit, so every dock is a little turn.
            float sym = ReceptorMath.SymmetryAngle(c.Type.receptor);
            keyAngle = c.SocketAngle + (Random.value < 0.5f ? -1f : 1f) * Random.Range(c.Type.fitTolerance + 15f, sym * 0.5f);
            keyVelocity = 0f;
            Fits = false;
            c.SetKeyAngle(keyAngle);
            carrier.position = c.DockPoint.position;
            Facing = -c.Receptor.forward;
            swimmer.HoldAt(carrier);
            State = Phase.Docking;
        }

        private void BackOff()
        {
            Vector3 push = cell.Receptor.forward * 2f;
            cell.EndDock();
            End(push);
        }

        private void Leave()
        {
            Vector3 exit = cell.ExitPoint, push = cell.Receptor.forward * 1.5f;
            State = Phase.None;
            cell = null;
            meter = null;
            swimmer.ReleaseHold(push, exit);
        }

        private void End(Vector3 push)
        {
            State = Phase.None;
            cell = null;
            meter = null;
            Fits = false;
            swimmer.ReleaseHold(push);
        }
    }
}
