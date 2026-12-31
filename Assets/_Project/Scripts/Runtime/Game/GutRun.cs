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
    /// The gut's finale (Phase 27.5): the bacteria change sides. Once enough of the gut is yours and the Gardener is
    /// beaten, nobody keeps order any more. Go to the cecum and it starts: the Locals dig in at five patches down the
    /// large intestine, phages flock to you, and the gut squeezes hard to flush everyone out. Bring the phages to each
    /// patch before the clock runs out; every patch won adds time. Run out, or pop, and the Locals take the last one
    /// back; get near one that's left and it goes on.
    /// </summary>
    public sealed class GutRun : MonoBehaviour
    {
        public enum Phase { Spreading, WaitingForBoss, Ready, Running, Done }

        [SerializeField] private Zone zone;
        [Tooltip("The five patches, in the order food passes them.")]
        [SerializeField] private GutCrowd[] patches;
        [SerializeField] private Peristalsis[] squeezes;
        [SerializeField, Range(0f, 1f)] private float threshold = GutRunMath.Threshold;

        private bool begun;
        private int popsAtStart, lastWon = -1;
        private bool[] won;
        private float finishedAt = -100f;

        public static GutRun Current { get; private set; }
        public static event Action<GutRun> Finished;

        public Phase State { get; private set; }
        public float Threshold => threshold;
        public float SecondsLeft { get; private set; }
        public int Patches => patches.Length;
        public int Won
        {
            get
            {
                int n = 0;
                if (won != null) foreach (bool w in won) if (w) n++;
                return n;
            }
        }
        public int Misses { get; private set; }
        public bool JustFinished => State == Phase.Done && Time.time - finishedAt < 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Finished = null;
        }

        public void Configure(Zone gut, GutCrowd[] strongholds, Peristalsis[] stretches)
        {
            zone = gut;
            patches = strongholds;
            squeezes = stretches;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            won = new bool[patches.Length];
            GameSession session = GameSession.Current;
            if (session != null && session.IsOrganFinished(BodyAtlas.Intestines)) State = Phase.Done;
        }

        /// <summary>The first patch still to win, or null before it has begun and once it's over.</summary>
        public GutCrowd Next
        {
            get
            {
                if (!begun || State == Phase.Done) return null;
                for (int i = 0; i < patches.Length; i++) if (!won[i]) return patches[i];
                return null;
            }
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            GutRoute route = GutRoute.Current;
            if (route == null || zone == null || you == null || State == Phase.Done) return;
            switch (State)
            {
                case Phase.Spreading:
                case Phase.WaitingForBoss:
                    if (zone.CellCount == 0 || zone.InfectedShare < threshold - 1e-4f) { State = Phase.Spreading; break; }
                    if (Gardener.Current != null && !Gardener.Current.IsBeaten) { State = Phase.WaitingForBoss; break; }
                    State = Phase.Ready;
                    HostVoice.Say("My stomach feels funny. No, lower.", 3.5f);
                    break;

                case Phase.Ready:
                    if (Free(you) && StartsHere(you.transform.position, route)) Begin(you);
                    break;

                case Phase.Running:
                    Run(you);
                    break;
            }
        }

        private bool StartsHere(Vector3 at, GutRoute route)
        {
            if (!begun) return route.PartAt(at) == GutPart.Cecum && route.Chamber(GutPart.Cecum).Radius > Vector3.Distance(at, route.Chamber(GutPart.Cecum).transform.position);
            for (int i = 0; i < patches.Length; i++)
                if (!won[i] && Vector3.Distance(at, patches[i].transform.position) < GutRunMath.AgainWithin) return true;
            return false;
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
            // Whoever held them before, the Locals dig in for this.
            for (int i = 0; i < patches.Length; i++) if (!begun || !won[i]) patches[i].DigIn();
            if (!begun)
            {
                Captions.Show("gut", "[the gut clenches: the Locals are digging in]", 4f);
                HostVoice.Say("Where's the bathroom?", 3.5f);
            }
            begun = true;
            lastWon = -1;
            SecondsLeft = GutRunMath.StartSeconds * DifficultyMath.RunTime(GameSettings.Difficulty);
            popsAtStart = you.Pops;
            PhagePack.Current?.Call(GutRunMath.Phages, you.transform.position);
            Squeeze(GutRunMath.Squeeze);
            Sound.Play(Sfx.Slam, 1f);
        }

        private void Run(ImmuneTarget you)
        {
            if (you.Pops != popsAtStart) { Again(); return; }
            for (int i = 0; i < patches.Length; i++)
            {
                if (won[i] || patches[i].Holds != GutCrowd.Side.Squatters) continue;
                won[i] = true;
                lastWon = i;
                SecondsLeft = GutRunMath.AfterPatch(SecondsLeft, DifficultyMath.RunTime(GameSettings.Difficulty));
                Sound.Play(Sfx.Gem, 0.9f);
            }
            if (Won == patches.Length) { Finish(); return; }
            SecondsLeft = Mathf.Max(0f, SecondsLeft - Time.deltaTime);
            if (SecondsLeft <= 0f) Again();
        }

        /// <summary>Not this time: the Locals take the last patch back, and it goes on when you're near one.</summary>
        private void Again()
        {
            Misses++;
            State = Phase.Ready;
            Squeeze(1f);
            if (lastWon >= 0)
            {
                won[lastWon] = false;
                patches[lastWon].DigIn();
            }
            lastWon = -1;
            HostVoice.Say("False alarm.", 3f);
        }

        private void Finish()
        {
            State = Phase.Done;
            finishedAt = Time.time;
            Squeeze(1f);
            GameSession.Current?.SetOrganFinished(BodyAtlas.Intestines, true);
            Sound.Play(Sfx.OrganTaken, 0.8f);
            HostVoice.Say("I'm never eating there again.", 4.5f);
            Finished?.Invoke(this);
        }

        private void Squeeze(float strength)
        {
            foreach (Peristalsis p in squeezes) if (p != null) p.Strength = strength;
        }
    }
}
