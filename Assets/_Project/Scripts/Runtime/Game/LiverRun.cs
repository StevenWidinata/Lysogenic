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
    /// The liver's finale (Phase 28.4): the host takes medicine and the liver turns hostile. Once enough of the liver is
    /// yours and the Inspector is beaten, go to the portal vein and it starts: beads of medicine stream through, the liver
    /// breaks you down twice as fast, and looking like food no longer stops it. What saves you is what breaks medicine
    /// down in a real liver, its enzymes: bring each of three stores the food it runs on, dressed in it, before the
    /// medicine is at full strength. Run out, or pop, and the last store stops; get near the next one and it goes on.
    /// </summary>
    public sealed class LiverRun : MonoBehaviour
    {
        public enum Phase { Spreading, WaitingForBoss, Ready, Running, Done }

        [SerializeField] private Zone zone;
        [Tooltip("In the order they have to be fed.")]
        [SerializeField] private EnzymeStore[] stores;
        [SerializeField] private MedicineFlow medicine;
        [SerializeField, Range(0f, 1f)] private float threshold = LiverRunMath.Threshold;

        private bool begun;
        private int popsAtStart, fedSinceStart;
        private float finishedAt = -100f;

        public static LiverRun Current { get; private set; }
        public static event Action<LiverRun> Finished;

        public Phase State { get; private set; }
        public float Threshold => threshold;
        public float SecondsLeft { get; private set; }
        public int Stores => stores.Length;
        /// <summary>Stores fed. They go in order.</summary>
        public int Fed { get; private set; }
        public int Misses { get; private set; }
        public bool JustFinished => State == Phase.Done && Time.time - finishedAt < 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Finished = null;
        }

        public void Configure(Zone liver, EnzymeStore[] three, MedicineFlow beads)
        {
            zone = liver;
            stores = three;
            medicine = beads;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current != this) return;
            Current = null;
            Detox.Rush = 1f;
        }

        private void Start()
        {
            GameSession session = GameSession.Current;
            if (session == null || !session.IsOrganFinished(BodyAtlas.Liver)) return;
            State = Phase.Done;
            Fed = stores.Length;
            Show();
        }

        /// <summary>The store to feed next, or null before it has begun and once it's over.</summary>
        public EnzymeStore Next => begun && State != Phase.Done ? stores[Fed] : null;

        /// <summary>
        /// Where to go for the next store: the nearest of the food it wants if you aren't wearing it, then the store itself.
        /// In another part of the liver, that's the way there, by the side where what drifts about is the same food.
        /// </summary>
        public Vector3? Target(Vector3 at)
        {
            if (Next == null) return null;
            LiverRoute route = LiverRoute.Current;
            FoodChest.Nutrient food = Next.Wants;
            bool dressed = FoodCoat.Worn == food;
            Vector3? goal = dressed ? Next.transform.position : FoodCoat.Current.Nearest(food, at, route.Holds);
            if (goal == null) return null;
            LiverPart there = dressed ? Next.Part : route.PartAt(goal.Value);
            return route.PartAt(at) == there ? goal : route.Toward(there, at, food == FoodChest.Nutrient.Sugar);
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            LiverRoute route = LiverRoute.Current;
            if (route == null || zone == null || you == null || State == Phase.Done) return;
            switch (State)
            {
                case Phase.Spreading:
                case Phase.WaitingForBoss:
                    if (zone.CellCount == 0 || zone.InfectedShare < threshold - 1e-4f) { State = Phase.Spreading; break; }
                    if (Inspector.Current != null && !Inspector.Current.IsBeaten) { State = Phase.WaitingForBoss; break; }
                    State = Phase.Ready;
                    HostVoice.Say("I feel awful. Where did I put those tablets?", 3.5f);
                    break;

                case Phase.Ready:
                    if (Free(you) && StartsHere(you.transform.position, route)) Begin(you);
                    break;

                case Phase.Running:
                    Run(you);
                    break;
            }
        }

        private bool StartsHere(Vector3 at, LiverRoute route)
        {
            if (begun) return Vector3.Distance(at, Next.transform.position) < LiverRunMath.AgainWithin;
            JunctionChamber portal = route.Chamber(LiverPart.PortalVein);
            return Vector3.Distance(at, portal.transform.position) < portal.Radius;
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
            if (!begun)
            {
                Captions.Show("medicine", "[rattling: medicine is pouring in from the gut]", 4f);
                HostVoice.Say("Two of these should do it.", 3.5f);
            }
            begun = true;
            fedSinceStart = 0;
            SecondsLeft = LiverRunMath.StartSeconds * DifficultyMath.RunTime(GameSettings.Difficulty);
            popsAtStart = you.Pops;
            medicine.On = true;
            Detox.Rush = LiverRunMath.Rush;
            Show();
            Sound.Play(Sfx.Slam, 1f);
        }

        private void Run(ImmuneTarget you)
        {
            if (you.Pops != popsAtStart) { Again(); return; }
            if (Free(you) && FoodCoat.Worn == Next.Wants && Vector3.Distance(you.transform.position, Next.transform.position) < LiverRunMath.FeedWithin)
            {
                FoodCoat.Use();
                Fed++;
                fedSinceStart++;
                SecondsLeft = LiverRunMath.AfterStore(SecondsLeft, DifficultyMath.RunTime(GameSettings.Difficulty));
                Sound.Play(Sfx.Gem, 0.9f);
                if (Fed == stores.Length) { Finish(); return; }
                Show();
            }
            SecondsLeft = Mathf.Max(0f, SecondsLeft - Time.deltaTime);
            if (SecondsLeft <= 0f) Again();
        }

        /// <summary>Not this time: the last store fed stops working, and it goes on when you're near the next one.</summary>
        private void Again()
        {
            Misses++;
            State = Phase.Ready;
            if (fedSinceStart > 0) Fed--;
            Calm();
            Show();
            HostVoice.Say("Maybe one more tablet.", 3f);
        }

        private void Finish()
        {
            State = Phase.Done;
            finishedAt = Time.time;
            Calm();
            Show();
            GameSession.Current?.SetOrganFinished(BodyAtlas.Liver, true);
            Sound.Play(Sfx.OrganTaken, 0.8f);
            HostVoice.Say("Those tablets do nothing.", 4.5f);
            Finished?.Invoke(this);
        }

        private void Calm()
        {
            medicine.On = false;
            Detox.Rush = 1f;
        }

        private void Show()
        {
            for (int i = 0; i < stores.Length; i++) stores[i].Set(begun && State != Phase.Done && i == Fed, i < Fed);
        }
    }
}
