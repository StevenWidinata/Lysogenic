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
    /// The heart's finale (Phase 25.4, decided 2026-12-25): all four chambers on one beat sequence. Once enough of the
    /// heart is yours and the Pacekeeper is beaten, the heart makes its last stand: go back to the right atrium and it
    /// starts. Each chamber's valve stays shut for a count of beats, then opens once. Get through and the next count
    /// begins; miss it and the backwash carries you to the start of the chamber you're in, and only that one. The vessel
    /// through the lungs is a rest. Out through the aortic valve, the heart is yours.
    /// </summary>
    public sealed class HeartRun : MonoBehaviour
    {
        public enum Phase
        {
            /// <summary>Not enough cells yet.</summary>
            Spreading,
            /// <summary>Enough cells, but the Pacekeeper is still at it.</summary>
            WaitingForBoss,
            /// <summary>It starts as soon as you're in the right atrium.</summary>
            Ready,
            Running,
            Done,
        }

        private static readonly HeartPart[] Chambers = { HeartPart.RightAtrium, HeartPart.RightVentricle, HeartPart.LeftAtrium, HeartPart.LeftVentricle };

        [SerializeField] private Zone zone;
        [SerializeField, Range(0f, 1f)] private float threshold = HeartRunMath.Threshold;

        private HeartRoute route;
        private BodyRhythm body;
        private Transform carrier;
        private int beatsLeft, total;
        private bool opened, wasOpen, leftIt;
        private float washT = -1f, finishedAt = -100f;
        private Vector3 washFrom, washTo;

        public static HeartRun Current { get; private set; }
        /// <summary>You missed a valve and were carried back to the start of this chamber.</summary>
        public static event Action<HeartRun, HeartPart> WashedBack;
        public static event Action<HeartRun> Finished;

        public Phase State { get; private set; }
        public float Threshold => threshold;
        /// <summary>The chamber you're counting beats in, 0 to 3 (4: through them all), while it's running.</summary>
        public int Chamber { get; private set; }
        public HeartPart Part => Chambers[Mathf.Min(Chamber, Chambers.Length - 1)];
        /// <summary>Beats until this chamber's valve opens (0: open now, or about to on this very beat).</summary>
        public int BeatsLeft => beatsLeft;
        /// <summary>Beats this chamber's count started from.</summary>
        public int TotalBeats => total;
        /// <summary>A count is going: you're in the chamber it's for.</summary>
        public bool Counting => State == Phase.Running && !leftIt && !Washing;
        /// <summary>The backwash has you.</summary>
        public bool Washing => washT >= 0f;
        /// <summary>Times you've been carried back this run.</summary>
        public int Misses { get; private set; }
        /// <summary>It ended a moment ago (not when the heart was already taken from a save).</summary>
        public bool JustFinished => State == Phase.Done && Time.time - finishedAt < 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            WashedBack = null;
            Finished = null;
        }

        public void Configure(Zone heart, HeartRoute way)
        {
            zone = heart;
            route = way;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
            LetGo();
        }

        private void Start()
        {
            if (route == null) route = GetComponent<HeartRoute>();
            GameSession session = GameSession.Current;
            if (session != null && session.IsOrganFinished(BodyAtlas.Heart)) State = Phase.Done;
        }

        private void Hook(BodyRhythm r)
        {
            if (body == r) return;
            if (body != null)
            {
                body.Beat -= OnBeat;
                body.ClearModifier(this);
            }
            body = r;
            if (body != null) body.Beat += OnBeat;
        }

        private void Update()
        {
            Hook(BodyRhythm.Current);
            ImmuneTarget you = ImmuneTarget.Current;
            if (route == null || zone == null || you == null || State == Phase.Done) return;
            switch (State)
            {
                case Phase.Spreading:
                case Phase.WaitingForBoss:
                    if (zone.CellCount == 0 || zone.InfectedShare < threshold - 1e-4f) { State = Phase.Spreading; break; }
                    if (Pacekeeper.Current != null && !Pacekeeper.Current.IsBeaten) { State = Phase.WaitingForBoss; break; }
                    State = Phase.Ready;
                    HostVoice.Say("My heart's doing something weird.", 3.5f);
                    break;

                case Phase.Ready:
                    if (Free(you) && route.PartAt(you.transform.position) == HeartPart.RightAtrium) Begin(you);
                    break;

                case Phase.Running:
                    Run(you);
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
            Misses = 0;
            if (body != null) body.SetModifier(this, HeartRunMath.HeartSpeed, 1f);
            Enter(0, you.transform.position, you);
        }

        /// <summary>The count for chamber <paramref name="i"/> starts, from where you are.</summary>
        private void Enter(int i, Vector3 from, ImmuneTarget you)
        {
            Release();
            Chamber = i;
            leftIt = opened = wasOpen = false;
            HeartValve valve = Valve;
            var swim = you.GetComponent<SwimController>();
            float rate = Mathf.Max(body != null ? body.HeartRate : 0f, (body != null ? body.BaseHeartRate : 72f) * HeartRunMath.HeartSpeed);
            total = beatsLeft = HeartRunMath.BeatsFor(Vector3.Distance(from, valve.transform.position), swim != null ? swim.TopSpeed : 5.5f, rate, GameSettings.Difficulty);
            valve.Hold(0f);
        }

        private HeartValve Valve => route.ValveOutOf(Part);

        /// <summary>No valve is held shut any more: they all go back to opening on every beat.</summary>
        private void Release()
        {
            if (route == null) return;
            foreach (HeartPart p in Chambers)
            {
                HeartValve v = route.ValveOutOf(p);
                if (v != null) v.LetOpen();
            }
        }

        private void OnBeat()
        {
            if (!Counting || beatsLeft <= 0) return;
            beatsLeft--;
            if (beatsLeft > 0)
            {
                Valve.Hold(1f - beatsLeft / (float)total);
                return;
            }
            opened = true;
            Valve.LetOpen();
        }

        private void Run(ImmuneTarget you)
        {
            if (Washing) { Wash(you); return; }
            HeartPart at = route.PartAt(you.transform.position);
            if (leftIt)
            {
                // Between chambers: the ride round the lungs, or the last valve behind you.
                if (at == HeartPart.Aorta && Chamber == 3) { Finish(); return; }
                int next = Array.IndexOf(Chambers, at);
                if (next == Chamber + 1 || next == Chamber) Enter(next, you.transform.position, you);
                else if (next >= 0) Restart(next, you);
                return;
            }
            if (at != Part)
            {
                int now = Array.IndexOf(Chambers, at);
                if (now >= 0 && now != Chamber + 1) { Restart(now, you); return; }
                // Through. (The last valve and the lung vessel aren't chambers.)
                leftIt = true;
                Release();
                Sound.Play(Sfx.Perfect, 0.6f);
                return;
            }
            if (!opened) return;
            bool open = Valve.IsOpen;
            if (wasOpen && !open) Missed(you);
            wasOpen = open;
        }

        /// <summary>Popped, or back the wrong way: carry on from an earlier chamber you're now in.</summary>
        private void Restart(int chamber, ImmuneTarget you)
        {
            if (chamber <= Chamber) Enter(chamber, you.transform.position, you);
        }

        private void Missed(ImmuneTarget you)
        {
            Misses++;
            // Inside a cell or a macrophage the backwash can't reach you: the count just starts over.
            if (!Free(you)) { Enter(Chamber, you.transform.position, you); return; }
            JunctionChamber room = route.Chamber(Part);
            Vector3 centre = room.transform.position, valve = Valve.transform.position;
            washFrom = you.transform.position;
            washTo = centre + (centre - valve).normalized * (room.Radius * 0.55f);
            washT = 0f;
            Valve.Hold(0f);
            you.SafeFor(HeartRunMath.WashTime + 1f);
            if (carrier == null)
            {
                carrier = new GameObject("Backwash").transform;
                carrier.SetParent(transform, false);
            }
            carrier.position = washFrom;
            you.GetComponent<SwimController>().HoldAt(carrier);
            Sound.Play(Sfx.CoughBlast, 0.5f);
            WashedBack?.Invoke(this, Part);
        }

        private void Wash(ImmuneTarget you)
        {
            var swim = you.GetComponent<SwimController>();
            washT += Time.deltaTime;
            float k = Mathf.Clamp01(washT / HeartRunMath.WashTime);
            // Straight back through the middle: fast at first, easing out.
            carrier.position = Vector3.Lerp(washFrom, washTo, 1f - (1f - k) * (1f - k));
            bool lost = swim == null || swim.HeldBy != carrier;
            if (k < 1f && !lost) return;
            washT = -1f;
            if (!lost) swim.ReleaseHold(Vector3.zero, washTo);
            Enter(Chamber, you.transform.position, you);
        }

        private void Finish()
        {
            State = Phase.Done;
            Chamber = Chambers.Length;
            finishedAt = Time.time;
            LetGo();
            GameSession.Current?.SetOrganFinished(BodyAtlas.Heart, true);
            Sound.Play(Sfx.OrganTaken, 0.8f);
            HostVoice.Say("Whoa. Okay. I should sit down for a bit.", 4.5f);
            Finished?.Invoke(this);
        }

        private void LetGo()
        {
            Release();
            Hook(null);
            if (Washing && carrier != null && ImmuneTarget.Current != null)
            {
                var swim = ImmuneTarget.Current.GetComponent<SwimController>();
                if (swim != null && swim.HeldBy == carrier) swim.ReleaseHold(Vector3.zero);
            }
            washT = -1f;
        }
    }
}
