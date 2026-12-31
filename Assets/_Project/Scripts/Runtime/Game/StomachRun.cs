using System;
using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The stomach's finale (Phase 26.4, GDD 6.12): meal time. Once enough of the stomach is yours and the Grumbler is
    /// beaten, the acid drains and stays down. Go to the antrum and a huge meal lands: the acid comes up after you, all
    /// the way to the top this time, with lumps of food sinking past (<see cref="SinkingMeal"/>). Get to the way out
    /// in the fundus ahead of it and the stomach is yours. Pop, or sit it out in a cell or the mucus, and it drains and
    /// waits for you to come back down.
    /// </summary>
    public sealed class StomachRun : MonoBehaviour
    {
        public enum Phase
        {
            /// <summary>Not enough cells yet.</summary>
            Spreading,
            /// <summary>Enough cells, but the Grumbler is still at it.</summary>
            WaitingForBoss,
            /// <summary>It starts as soon as you're in the antrum.</summary>
            Ready,
            Running,
            Done,
        }

        [SerializeField] private Zone zone;
        [SerializeField, Range(0f, 1f)] private float threshold = StomachRunMath.Threshold;

        private AcidTide acid;
        private float crestLeft, finishedAt = -100f;
        private int popsAtStart;

        public static StomachRun Current { get; private set; }
        public static event Action<StomachRun> Finished;

        public Phase State { get; private set; }
        public float Threshold => threshold;
        /// <summary>Seconds until the flood starts up, once the meal has landed.</summary>
        public float HeadStartLeft { get; private set; }
        /// <summary>Metres from the flood up to you (below 0: you're in it).</summary>
        public float Gap { get; private set; }
        /// <summary>How high it comes.</summary>
        public float Crest => StomachRoute.Current.WayOut.y - StomachRunMath.CrestBelowExit;
        /// <summary>Goes at it so far that ended back at the start.</summary>
        public int Misses { get; private set; }
        /// <summary>It ended a moment ago (not when the stomach was already taken from a save).</summary>
        public bool JustFinished => State == Phase.Done && Time.time - finishedAt < 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Finished = null;
        }

        public void Configure(Zone stomach) => zone = stomach;

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
            LetGo();
        }

        private void Start()
        {
            GameSession session = GameSession.Current;
            if (session != null && session.IsOrganFinished(BodyAtlas.Stomach)) State = Phase.Done;
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            StomachRoute route = StomachRoute.Current;
            if (route == null || zone == null || you == null || AcidTide.Current == null || State == Phase.Done) return;
            switch (State)
            {
                case Phase.Spreading:
                case Phase.WaitingForBoss:
                    if (zone.CellCount == 0 || zone.InfectedShare < threshold - 1e-4f) { State = Phase.Spreading; break; }
                    if (Grumbler.Current != null && !Grumbler.Current.IsBeaten) { State = Phase.WaitingForBoss; break; }
                    State = Phase.Ready;
                    HostVoice.Say("I'm starving. I could eat a horse.", 3.5f);
                    break;

                case Phase.Ready:
                    // An empty stomach: it stays down until the meal, so there's always a dry way to the antrum.
                    Drive(AcidTide.Current.Low, 25f);
                    if (Free(you) && acid.Level < acid.Low + 1f && route.PartAt(you.transform.position) == StomachPart.Antrum) Begin(you);
                    break;

                case Phase.Running:
                    Run(you, route);
                    break;
            }
        }

        /// <summary>Swimming or crawling about: not inside a cell, swallowed or held.</summary>
        private static bool Free(ImmuneTarget you)
        {
            var swim = you.GetComponent<SwimController>();
            return swim != null && !swim.IsHeld && !you.IsHidden && !you.IsSwallowed;
        }

        private void Begin(ImmuneTarget you)
        {
            State = Phase.Running;
            HeadStartLeft = StomachRunMath.HeadStart * DifficultyMath.RunTime(GameSettings.Difficulty);
            crestLeft = StomachRunMath.CrestSeconds;
            popsAtStart = you.Pops;
            Gap = you.transform.position.y - acid.Level;
            Sound.Play(Sfx.Slam, 1f);
            Captions.Show("acid", "[a huge meal lands: the acid is coming all the way up]", 4f);
            HostVoice.Say("One more burger. I've earned it.", 3.5f);
        }

        private void Run(ImmuneTarget you, StomachRoute route)
        {
            Vector3 at = you.transform.position;
            Gap = at.y - acid.Level;
            if (you.Pops != popsAtStart) { Again(); return; }
            if (Free(you) && Vector3.Distance(at, route.WayOut) < StomachRunMath.OutWithin) { Finish(); return; }
            HeadStartLeft = Mathf.Max(0f, HeadStartLeft - Time.deltaTime);
            if (HeadStartLeft > 0f) { Drive(acid.Low, 5f); return; }
            var swim = you.GetComponent<SwimController>();
            Drive(Crest, StomachRunMath.Rise(Gap, (swim != null ? swim.TopSpeed : 5.5f) * DifficultyMath.RunPace(GameSettings.Difficulty)));
            if (acid.Level < Crest - 0.05f) return;
            crestLeft -= Time.deltaTime;
            if (crestLeft <= 0f) Again();
        }

        /// <summary>Not this time: it drains, and the next meal waits for you in the antrum.</summary>
        private void Again()
        {
            Misses++;
            State = Phase.Ready;
            HostVoice.Say("Still hungry. Weird.", 3f);
        }

        private void Finish()
        {
            State = Phase.Done;
            finishedAt = Time.time;
            LetGo();
            GameSession.Current?.SetOrganFinished(BodyAtlas.Stomach, true);
            Sound.Play(Sfx.OrganTaken, 0.8f);
            HostVoice.Say("Ugh. I ate too much.", 4.5f);
            Finished?.Invoke(this);
        }

        private void Drive(float height, float speed)
        {
            acid = AcidTide.Current;
            acid.Drive(height, speed);
        }

        private void LetGo()
        {
            if (acid != null) acid.LetGo();
            acid = null;
        }
    }
}
