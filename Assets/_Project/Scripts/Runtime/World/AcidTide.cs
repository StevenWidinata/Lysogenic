using System;
using Lysogenic.Audio;
using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The stomach's acid (Phase 26.1): one flat surface that rises and falls through every chamber to
    /// <see cref="AcidMath"/>'s clock, growling before it comes up. In it you burn: a plate after a moment, then another
    /// every couple of seconds, unless a coat of mucus covers you (<see cref="MucusCoat"/>), you're inside a cell or you
    /// ride a crumb on top (<see cref="FloatingCrumb"/>). Every so often the stomach squeezes, and the squeeze pushes
    /// anything loose down towards the bottom; a crawler's grip holds.
    /// </summary>
    [DefaultExecutionOrder(-50)]
    public sealed class AcidTide : MonoBehaviour, IFlowSource
    {
        public const string Source = "Stomach acid";

        [Tooltip("Heights of the surface at low and high acid, in the world.")]
        [SerializeField] private float low = -45f, high = -6f;
        [Tooltip("The flat surface; it's moved up and down.")]
        [SerializeField] private Transform surface;
        [SerializeField] private float squeezeSpeed = 3f;
        [Tooltip("The fog while the camera is under the surface.")]
        [SerializeField] private Color underFog = new(0.42f, 0.62f, 0.12f);
        [SerializeField] private float underDensity = 0.075f;

        private float burn;
        private int burnt;
        private bool warned, under;
        private float squeezeClock;
        private bool settling;
        private float drivenTo, drivenSpeed;

        public static AcidTide Current { get; private set; }

        /// <summary>Seconds into the acid's cycle.</summary>
        public float Clock { get; private set; }
        public AcidMath.Stage Stage => AcidMath.StageAt(Clock);
        public bool Warning => !IsDriven && AcidMath.Warning(Clock);
        /// <summary>The Grumbler has hold of it (26.3): the clock waits at the start of its low spell.</summary>
        public bool IsDriven { get; private set; }
        /// <summary>How high the surface is now, in the world.</summary>
        public float Level { get; private set; }
        public float Low => low;
        public float High => high;
        /// <summary>Seconds until the acid covers a height, or -1 if that's more than <paramref name="most"/> away.</summary>
        public float SecondsUntil(float height, float most) => AcidMath.SecondsUntil(Clock, (height - low) / (high - low), most);
        /// <summary>It's coming, or already up: somewhere below the high mark is no place to be.</summary>
        public bool Flooding => Warning || Stage == AcidMath.Stage.Rising || Stage == AcidMath.Stage.High;
        /// <summary>You're in it with nothing to protect you.</summary>
        public bool Burning { get; private set; }
        /// <summary>You'd be burning, but a coat of mucus covers you.</summary>
        public bool Sheltered { get; private set; }
        /// <summary>How close the next plate is to going, 0 to 1.</summary>
        public float Burn => Mathf.Clamp01(burn / AcidMath.Needed(burnt));
        /// <summary>How hard the stomach is squeezing, 0 to 1.</summary>
        public float Squeeze => IsDriven ? 0f : AcidMath.Squeeze(squeezeClock);

        /// <summary>The growl: the acid is about to come up.</summary>
        public event Action Growled;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(float lowest, float highest, Transform flat)
        {
            low = lowest;
            high = highest;
            surface = flat;
        }

        private void OnEnable()
        {
            Current = this;
            Level = low;
            FlowField.Register(this);
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            FlowField.Unregister(this);
            if (under && ZoneLook.Active != null) ZoneLook.Active.ApplySceneSettings();
        }

        /// <summary>Take it off the clock and move it to a height, at this speed. Call it every frame, or whenever that changes.</summary>
        public void Drive(float height, float speed)
        {
            IsDriven = true;
            drivenTo = height;
            drivenSpeed = speed;
            Clock = 0f;
        }

        /// <summary>Back to the clock: it runs off quickly to where that says, with a whole low spell ahead.</summary>
        public void LetGo()
        {
            settling = IsDriven;
            IsDriven = false;
        }

        /// <summary>Jump the clock to where <paramref name="stage"/> starts, or some seconds into it (tests, and the finale).</summary>
        public void SkipTo(AcidMath.Stage stage, float secondsIn = 0f)
        {
            Clock = AcidMath.StartOf(stage) + secondsIn;
            Level = Mathf.Lerp(low, high, AcidMath.Fill(Clock));
            warned = settling = false;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (!IsDriven) Clock = Mathf.Repeat(Clock + dt, AcidMath.Cycle);
            squeezeClock += dt;
            float byClock = Mathf.Lerp(low, high, AcidMath.Fill(Clock));
            if (IsDriven) Level = Mathf.MoveTowards(Level, drivenTo, drivenSpeed * dt);
            else if (settling)
            {
                Level = Mathf.MoveTowards(Level, byClock, 25f * dt);
                settling = Level != byClock;
            }
            else Level = byClock;
            if (surface != null)
            {
                Vector3 p = surface.position;
                surface.position = new Vector3(p.x, Level, p.z);
            }
            if (Warning != warned)
            {
                warned = Warning;
                if (warned)
                {
                    Sound.Play(Sfx.StomachGrowl, 0.9f);
                    Captions.Show("acid", "[the stomach growls: acid is coming up]", AcidMath.WarnSeconds);
                    Growled?.Invoke();
                }
            }
            StepBurn(dt);
        }

        private void StepBurn(float dt)
        {
            ImmuneTarget you = ImmuneTarget.Current;
            // Hidden (in a cell), swallowed or just back from popping, it can't touch you.
            bool inIt = you != null && you.isActiveAndEnabled && !you.IsHidden && !you.IsSwallowed && you.transform.position.y < Level;
            Sheltered = inIt && MucusCoat.Covers(you.transform.position);
            Burning = inIt && !Sheltered;
            if (!AcidMath.Step(ref burn, ref burnt, Burning, dt) || you.Burn(1, Source)) return;
            // Just hit by something else, or mid-dash: it isn't let off, the plate goes as soon as it can.
            burnt--;
            burn = AcidMath.Needed(burnt);
        }

        private void LateUpdate()
        {
            // Under the surface the world goes green and close.
            Camera cam = Camera.main;
            bool now = cam != null && cam.transform.position.y < Level && ZoneLook.Active != null;
            if (now)
            {
                RenderSettings.fogColor = underFog;
                RenderSettings.fogDensity = underDensity;
                cam.backgroundColor = underFog;
            }
            else if (under && ZoneLook.Active != null) ZoneLook.Active.ApplySceneSettings();
            under = now;
        }

        /// <summary>The squeeze: everything loose in the stomach is pushed down.</summary>
        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.down * (squeezeSpeed * Squeeze);
            return flow.y < -0.01f;
        }
    }
}
