using System;
using Lysogenic.Body;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// Days pass while you play, and the body escalates as you take its organs (or as the days go by, if you're slow about
    /// it): fever, then antibodies, then T cells. The steps are in <see cref="BodyCalendar"/>.
    /// It also keeps the body's memory of your spike shapes: the one you show is learned over time and with every
    /// infection, and the ones you don't use are slowly forgotten. Swapping spikes is how you shake it off.
    /// </summary>
    public sealed class BodyClock : MonoBehaviour
    {
        public static BodyClock Current { get; private set; }

        [Tooltip("Real seconds in one body day.")]
        [SerializeField] private float secondsPerDay = 600f;
        [Tooltip("Days that count as much as taking an organ.")]
        [SerializeField] private float daysPerStep = BodyCalendar.DaysPerStep;
        [Header("Fever")]
        [Tooltip("Immune cells move and notice this much faster during a fever.")]
        [SerializeField] private float feverBoost = 0.2f;
        [SerializeField] private float feverHeart = 1.3f;
        [Header("Learning")]
        [Tooltip("How fast spikes are learned before the body makes antibodies, compared with after.")]
        [SerializeField, Range(0f, 1f)] private float earlyLearning = 0.4f;
        [Tooltip("Learned at once with every cell infected by a spike.")]
        [SerializeField] private float perInfection = 0.08f;
        [Tooltip("Learned per second while an immune cell is chasing you.")]
        [SerializeField] private float whileChased = 0.03f;

        /// <summary>Seconds from taking an organ to the body answering it: its finale has the screen to itself first.</summary>
        public const float ReactionSeconds = 8f;

        private int felt;
        private float reactIn;

        public float Day { get; private set; } = 1f;
        public int OrgansTaken { get; private set; }
        public BodyStage Stage { get; private set; }
        public SpikeMemory Memory { get; } = new();
        public float SecondsPerDay => secondsPerDay;
        /// <summary>How far along the body is, in organs (see <see cref="BodyCalendar"/>).</summary>
        public float Steps => BodyCalendar.Steps(Day, felt, daysPerStep);
        private static int Sooner => Core.RoundMath.StepsSooner(Core.RoundMath.Round) + Core.DifficultyMath.StepsSooner(Core.GameSettings.Difficulty);
        /// <summary>How many organs bring a stage, and the day it comes at the latest.</summary>
        public int StepOf(BodyStage stage) => BodyCalendar.StepOf(stage, Sooner);
        public float LatestDay(BodyStage stage) => BodyCalendar.LatestDay(stage, Sooner, daysPerStep);
        /// <summary>Every defence is out: there's no next stage.</summary>
        public bool IsLastStage => Stage == BodyStage.TCells;
        /// <summary>Organs you can still take before the next stage; 0 when it's on its way.</summary>
        public int OrgansToNext => IsLastStage ? 0 : Mathf.Max(0, StepOf(Stage + 1) - OrgansTaken);
        /// <summary>Multiplies immune cells' speed and alertness: higher during a fever.</summary>
        public float AgentBoost => Stage >= BodyStage.Fever ? 1f + feverBoost : 1f;

        /// <summary>The host's morning, afternoon, evening or night (31.1).</summary>
        public DayPart Part => HostDay.PartOf(Day);
        /// <summary>0 awake .. 1 fast asleep.</summary>
        public float Asleep => HostDay.Asleep(Day);
        /// <summary>Multiplies how soon immune cells notice you: higher while the host sleeps.</summary>
        public float NoticeBoost => HostDay.Notice(Day);

        /// <summary>A new stage has come (never one taken back by a gentler difficulty).</summary>
        public event Action<BodyStage> StageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(float dayLength, float daysForAStep = BodyCalendar.DaysPerStep)
        {
            secondsPerDay = dayLength;
            daysPerStep = daysForAStep;
        }

        private void OnEnable()
        {
            Current = this;
            HostCell.Taken += OnTaken;
            World.Colony.Planted += OnColony;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            HostCell.Taken -= OnTaken;
            World.Colony.Planted -= OnColony;
            if (BodyRhythm.Current != null) BodyRhythm.Current.ClearModifier(this);
        }

        /// <summary>A colony planted teaches the body the bacterium's coat, as a cell taken teaches it a spike.</summary>
        private void OnColony(World.Colony colony) => Memory.Expose(ReceptorShape.Coat, perInfection);

        /// <summary>A cell taken teaches the body its spike, unless New shape is on.</summary>
        private void OnTaken(HostCell cell, ReceptorShape spike)
        {
            if (!Disguise.AllFresh) Memory.Expose(spike, perInfection);
        }

        /// <summary>Jump to the next stage's latest day (dev key, tests).</summary>
        public void SkipToNextStage()
        {
            if (!IsLastStage) SetDay(LatestDay(Stage + 1));
        }

        /// <summary>How many organs are yours now. The body takes a moment to answer a new one.</summary>
        public void SetOrgansTaken(int organs)
        {
            if (organs == OrgansTaken) return;
            OrgansTaken = organs;
            if (organs > felt) reactIn = ReactionSeconds;
            else felt = organs;
        }

        public void SetDay(float day)
        {
            Day = day;
            UpdateStage();
        }

        /// <summary>Load a day and the organs taken without announcing the stage they land on (saves, restarting an organ).</summary>
        public void RestoreDay(float day, int organs = 0)
        {
            Day = Mathf.Max(1f, day);
            OrgansTaken = felt = organs;
            reactIn = 0f;
            Stage = BodyCalendar.StageAt(Steps, Sooner);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Day += dt / Mathf.Max(1f, secondsPerDay);
            if (reactIn > 0f && (reactIn -= dt) <= 0f) felt = OrgansTaken;
            // Not while paused: trying the difficulties in the settings would announce a stage at every click.
            if (dt > 0f) UpdateStage();

            ImmuneTarget player = ImmuneTarget.Current;
            if (player != null && player.Docker != null)
            {
                ReceptorShape spike = player.ShownShape;
                // While New shape is on, the body can't learn the shape it can't see.
                bool fresh = Disguise.AllFresh;
                Memory.Step(dt, spike, !player.IsHidden && !fresh, Stage >= BodyStage.Antibodies ? 1f : earlyLearning);
                if (!fresh && BeingChased()) Memory.Expose(spike, whileChased * dt);
            }

            if (BodyRhythm.Current != null)
            {
                float h = Stage >= BodyStage.Fever ? feverHeart : 1f;
                BodyRhythm.Current.SetModifier(this, h * HostDay.Heart(Day), Mathf.Lerp(1f, h, 0.5f) * HostDay.Breath(Day));
            }
        }

        private void UpdateStage()
        {
            BodyStage now = BodyCalendar.StageAt(Steps, Sooner);
            if (now == Stage) return;
            // A gentler difficulty can take a stage back. That's not news, so nobody announces it.
            bool further = now > Stage;
            Stage = now;
            if (further) StageChanged?.Invoke(now);
        }

        private static bool BeingChased()
        {
            foreach (ImmuneAgent a in ImmuneAgent.All)
                if (a.IsHunting && a.SeesPlayer) return true;
            return false;
        }
    }
}
