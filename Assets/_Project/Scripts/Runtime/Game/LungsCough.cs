using System;
using Lysogenic.Body;
using Lysogenic.Cameras;
using Lysogenic.Core;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The lungs' set piece. Once enough of the lungs is infected, the host's chest tightens: the breathing goes ragged
    /// and the airways tremble for a few seconds (time to grab a wall). Then a fit of coughs: each one a sharp breath in
    /// and a blast that throws every swimmer and loose copy back up towards the throat. Crawlers hold their place. When
    /// it's over the lungs are yours and the way out to the bloodstream opens.
    /// </summary>
    public sealed class LungsCough : MonoBehaviour
    {
        public enum Phase { Spreading, Warning, Coughing, Done }

        [SerializeField] private Zone zone;
        [SerializeField] private string organ = "Lungs";
        [Tooltip("Share of the lungs' cells that must be infected to set off the cough.")]
        [SerializeField, Range(0f, 1f)] private float threshold = 0.6f;
        [SerializeField] private float warningTime = 8f;
        [SerializeField] private int blasts = 3;
        [Tooltip("Speed of the air at the peak of each blast, m/s.")]
        [SerializeField] private float blastSpeed = 22f;
        [SerializeField] private CoughBlast blast;

        private float phaseTime, finishedAt = -100f;
        private bool wasInBlast, saidWheeze;

        public static LungsCough Current { get; private set; }
        public static event Action<LungsCough> Started, Finished;

        public Phase State { get; private set; }
        public float PhaseTime => phaseTime;
        public float Threshold => threshold;
        /// <summary>Enough of the lungs is taken, but the dust keeper isn't beaten yet: the cough waits for it (Phase 17).</summary>
        public bool WaitingForBoss { get; private set; }
        public int Blasts => blasts;
        /// <summary>The air it moves.</summary>
        public CoughBlast Blast => blast;
        /// <summary>Seconds to grab a wall before the first cough, at this difficulty.</summary>
        public float WarningTime => warningTime * DifficultyMath.RunTime(GameSettings.Difficulty);
        /// <summary>The cough ended a moment ago (not when the lungs were already taken from a save).</summary>
        public bool JustFinished => State == Phase.Done && Time.time - finishedAt < 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Started = null;
            Finished = null;
        }

        public void Configure(Zone lungs, string organName, float share, CoughBlast air)
        {
            zone = lungs;
            organ = organName;
            threshold = share;
            blast = air;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
            Calm();
        }

        private void Start()
        {
            GameSession session = GameSession.Current;
            if (session != null && session.IsOrganFinished(organ)) State = Phase.Done;
        }

        /// <summary>Dev: start the warning now, whatever the infection.</summary>
        public void StartNow()
        {
            if (State == Phase.Spreading) BeginWarning();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            phaseTime += dt;
            switch (State)
            {
                case Phase.Spreading:
                    WaitingForBoss = false;
                    if (zone == null || zone.CellCount == 0 || zone.InfectedShare < threshold - 1e-4f) break;
                    if (Immune.DustKeeper.Current != null && !Immune.DustKeeper.Current.IsBeaten) { WaitingForBoss = true; break; }
                    BeginWarning();
                    break;

                case Phase.Warning:
                    CameraShake.Amount = Mathf.Lerp(0.05f, 0.35f, phaseTime / WarningTime);
                    if (!saidWheeze && phaseTime > WarningTime * 0.55f)
                    {
                        saidWheeze = true;
                        Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.Wheeze, 0.7f);
                        HostVoice.Say("(wheezing) Hang on... I think I'm going to...", 3.5f);
                    }
                    if (phaseTime >= WarningTime) BeginCough();
                    break;

                case Phase.Coughing:
                    CoughMath.Frame f = CoughMath.At(phaseTime, blasts);
                    BodyRhythm.Current?.SetBreathOverride(f.Fullness, f.Flow);
                    if (blast != null) blast.Strength = blastSpeed * f.Blast;
                    CameraShake.Amount = 0.2f + 0.8f * f.Blast;
                    if (f.InBlast && !wasInBlast)
                    {
                        SwarmController.Current?.Scatter();
                        Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.CoughBlast, 0.9f);
                    }
                    wasInBlast = f.InBlast;
                    if (phaseTime >= CoughMath.Duration(blasts)) Finish();
                    break;
            }
        }

        private void BeginWarning()
        {
            State = Phase.Warning;
            phaseTime = 0f;
            saidWheeze = false;
            // Ragged, fast breathing while it builds.
            BodyRhythm.Current?.SetModifier(this, 1.2f, 2.4f);
            HostVoice.Say("Ugh. My chest feels tight.", 3.5f);
            Started?.Invoke(this);
        }

        private void BeginCough()
        {
            State = Phase.Coughing;
            phaseTime = 0f;
            wasInBlast = false;
            BodyRhythm.Current?.ClearModifier(this);
            HostVoice.Say("(coughing hard)", CoughMath.Duration(blasts));
        }

        private void Finish()
        {
            State = Phase.Done;
            phaseTime = 0f;
            finishedAt = Time.time;
            Calm();
            GameSession.Current?.SetOrganFinished(organ, true);
            Lysogenic.Audio.Sound.Play(Lysogenic.Audio.Sfx.OrganTaken, 0.8f);
            HostVoice.Say("Ugh. That's better. I hope I'm not coming down with something.", 4.5f);
            Finished?.Invoke(this);
        }

        private void Calm()
        {
            BodyRhythm body = BodyRhythm.Current;
            if (body != null)
            {
                body.ClearModifier(this);
                body.ClearBreathOverride();
            }
            if (blast != null) blast.Strength = 0f;
            CameraShake.Amount = 0f;
        }
    }
}
