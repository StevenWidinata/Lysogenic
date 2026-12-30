using System;
using Lysogenic.Body;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// Days pass while you play, and the body escalates on set days: fever, then antibodies, then T cells.
    /// It also keeps the body's memory of your spike shapes: the one you show is learned over time and with every
    /// infection, and the ones you don't use are slowly forgotten. Swapping spikes is how you shake it off.
    /// </summary>
    public sealed class BodyClock : MonoBehaviour
    {
        public static BodyClock Current { get; private set; }

        [Tooltip("Real seconds in one body day.")]
        [SerializeField] private float secondsPerDay = 600f;
        [SerializeField] private float feverDay = 3f;
        [SerializeField] private float antibodyDay = 5f;
        [SerializeField] private float tCellDay = 7f;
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

        public float Day { get; private set; } = 1f;
        public BodyStage Stage { get; private set; }
        public SpikeMemory Memory { get; } = new();
        public float SecondsPerDay => secondsPerDay;
        /// <summary>The days the fever, antibodies and T cells arrive, for the body map's timeline.</summary>
        public float FeverDay => feverDay - Core.RoundMath.DaysSooner(Core.RoundMath.Round);
        public float AntibodyDay => antibodyDay - Core.RoundMath.DaysSooner(Core.RoundMath.Round);
        public float TCellDay => tCellDay - Core.RoundMath.DaysSooner(Core.RoundMath.Round);
        public float NextStageDay => Stage switch
        {
            BodyStage.Innate => FeverDay,
            BodyStage.Fever => AntibodyDay,
            BodyStage.Antibodies => TCellDay,
            _ => -1f,
        };
        /// <summary>Multiplies immune cells' speed and alertness: higher during a fever.</summary>
        public float AgentBoost => Stage >= BodyStage.Fever ? 1f + feverBoost : 1f;

        /// <summary>The host's morning, afternoon, evening or night (31.1).</summary>
        public DayPart Part => HostDay.PartOf(Day);
        /// <summary>0 awake .. 1 fast asleep.</summary>
        public float Asleep => HostDay.Asleep(Day);
        /// <summary>Multiplies how soon immune cells notice you: higher while the host sleeps.</summary>
        public float NoticeBoost => HostDay.Notice(Day);

        public event Action<BodyStage> StageChanged;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(float dayLength, float fever, float antibodies, float tCells)
        {
            secondsPerDay = dayLength;
            feverDay = fever;
            antibodyDay = antibodies;
            tCellDay = tCells;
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

        /// <summary>Jump to the next stage's day (dev key, tests).</summary>
        public void SkipToNextStage()
        {
            float next = NextStageDay;
            if (next > 0f) SetDay(next);
        }

        public void SetDay(float day)
        {
            Day = day;
            UpdateStage();
        }

        /// <summary>Load a day without announcing the stage it lands on (saves, restarting an organ).</summary>
        public void RestoreDay(float day)
        {
            Day = Mathf.Max(1f, day);
            Stage = BodyCalendar.StageOn(Day, FeverDay, AntibodyDay, TCellDay);
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Day += dt / Mathf.Max(1f, secondsPerDay);
            UpdateStage();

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
            BodyStage now = BodyCalendar.StageOn(Day, FeverDay, AntibodyDay, TCellDay);
            if (now == Stage) return;
            Stage = now;
            StageChanged?.Invoke(now);
        }

        private static bool BeingChased()
        {
            foreach (ImmuneAgent a in ImmuneAgent.All)
                if (a.IsHunting && a.SeesPlayer) return true;
            return false;
        }
    }
}
