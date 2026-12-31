using System;
using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The brain's finale (Phase 30.4): breaking out through the blood-brain barrier. Once enough of the brain is yours and
    /// the Pruner is beaten, go to the cortex and the barrier shuts the vein out of it. Three seams hold it. Ride a signal
    /// to the end of its nerve and its spark stays with you for a while: touch the barrier with it and a seam breaks. The
    /// way to bring one to the cortex is right round the brain's own loop, by the hippocampus and the thalamus. Small
    /// microglia sweep about in front of the barrier, one more for every seam broken, and snip some off a spark they touch.
    /// Take too long and a seam mends. Pop, and it all does. With the last one broken, swim out to the great sinus.
    /// </summary>
    public sealed class BrainRun : MonoBehaviour
    {
        public enum Phase { Spreading, WaitingForBoss, Ready, Running, Done }

        [SerializeField] private Zone zone;
        [Tooltip("The barrier: its up axis points out of the cortex.")]
        [SerializeField] private Transform barrier;
        [SerializeField] private GameObject[] seams;
        [SerializeField] private Transform[] guards;
        [Tooltip("The light round you while you carry a spark.")]
        [SerializeField] private Transform halo;
        [SerializeField, Range(0f, 1f)] private float threshold = BrainRunMath.Threshold;

        private float finishedAt = -100f, readyAt, clock, sinceBroken, snippedAt;
        private int popsAtStart;
        private NerveSignal riding;

        public static BrainRun Current { get; private set; }
        public static event Action<BrainRun> Finished;

        public Phase State { get; private set; }
        public float Threshold => threshold;
        public int Broken { get; private set; }
        /// <summary>Every seam is broken: the way out is open.</summary>
        public bool IsOpen => State == Phase.Running && Broken >= BrainRunMath.Seams;
        /// <summary>Seconds of spark left, 0 with none.</summary>
        public float Spark { get; private set; }
        /// <summary>Seconds a broken seam holds, and a spark lasts, at this difficulty. A spark never lasts less than on Normal: a slow germ needs all of it to reach the barrier.</summary>
        private static float MendTime => BrainRunMath.MendSeconds * DifficultyMath.RunTime(GameSettings.Difficulty);
        private static float SparkTime => BrainRunMath.SparkSeconds * Mathf.Max(1f, DifficultyMath.RunTime(GameSettings.Difficulty));
        /// <summary>Seconds until a broken seam mends, or null when none can.</summary>
        public float? MendsIn => State == Phase.Running && Broken > 0 && !IsOpen ? Mathf.Max(0f, MendTime - sinceBroken) : null;
        /// <summary>Times a spark was snipped this time through, seams mended, and times it went back to the start.</summary>
        public int Snipped { get; private set; }
        public int Mended { get; private set; }
        public int Misses { get; private set; }
        public Vector3 BarrierAt => barrier.position;
        public bool JustFinished => State == Phase.Done && Time.time - finishedAt < 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Finished = null;
        }

        public void Configure(Zone brain, Transform wall, GameObject[] junctions, Transform[] microglia, Transform light)
        {
            zone = brain;
            barrier = wall;
            seams = junctions;
            guards = microglia;
            halo = light;
            Show();
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            GameSession session = GameSession.Current;
            if (session != null && session.IsOrganFinished(BodyAtlas.Brain)) State = Phase.Done;
            Show();
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            BrainRoute route = BrainRoute.Current;
            if (route == null || zone == null || you == null || State == Phase.Done) return;
            switch (State)
            {
                case Phase.Spreading:
                case Phase.WaitingForBoss:
                    if (zone.CellCount == 0 || zone.InfectedShare < threshold - 1e-4f) { State = Phase.Spreading; break; }
                    if (Pruner.Current != null && !Pruner.Current.IsBeaten) { State = Phase.WaitingForBoss; break; }
                    State = Phase.Ready;
                    HostVoice.Say("What did I come in here for?", 3.5f);
                    break;

                case Phase.Ready:
                    JunctionChamber cortex = route.Chamber(BrainPart.Cortex);
                    if (Time.time >= readyAt && Free(you) && Vector3.Distance(you.transform.position, cortex.transform.position) < cortex.Radius - 2f) Begin(you);
                    break;

                case Phase.Running:
                    Run(you, route, Time.deltaTime);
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
            Broken = Snipped = Mended = 0;
            Spark = clock = sinceBroken = 0f;
            snippedAt = -10f;
            riding = null;
            popsAtStart = you.Pops;
            Show();
            Sound.Play(Sfx.Slam, 1f);
            Captions.Show("barrier", "[the barrier slams shut across the vein]", 4f);
            HostVoice.Say("My head is killing me. I'm lying down.", 3.5f);
        }

        private void Run(ImmuneTarget you, BrainRoute route, float dt)
        {
            if (you.Pops != popsAtStart) { Again(); return; }
            clock += dt;
            Vector3 at = you.transform.position;
            if (IsOpen)
            {
                JunctionChamber sinus = route.Chamber(BrainPart.Sinus);
                if (Free(you) && Vector3.Distance(at, sinus.transform.position) < sinus.Radius) Finish();
                return;
            }
            sinceBroken += dt;
            if (Broken > 0 && sinceBroken >= MendTime)
            {
                Broken--;
                Mended++;
                sinceBroken = 0f;
                Show();
                Sound.Play(Sfx.Reject, 0.5f);
                Captions.Show("barrier", "[a seam in the barrier knits shut]", 3f);
            }
            MoveGuards();
            CarrySpark(you, dt);
            if (Spark <= 0f || !Free(you)) return;
            for (int i = 0; clock - snippedAt > BrainRunMath.SnipAgain && i < BrainRunMath.GuardsFor(Broken); i++)
            {
                if ((guards[i].position - at).sqrMagnitude > BrainRunMath.GuardReach * BrainRunMath.GuardReach) continue;
                Spark = Mathf.Max(0f, Spark - BrainRunMath.SnipSeconds);
                Snipped++;
                snippedAt = clock;
                Sound.Play(Sfx.Snip, 0.8f);
                Captions.Show("snip", Spark > 0f ? "[snip: a microglia trims your spark]" : "[snip: a microglia takes the last of your spark]", 2.5f);
                return;
            }
            if (Touches(at)) Break();
        }

        /// <summary>Against the barrier, on the cortex's side.</summary>
        private bool Touches(Vector3 at)
        {
            Vector3 off = at - barrier.position;
            float before = -Vector3.Dot(off, barrier.up);
            return before < 2f && before > -1f && Vector3.ProjectOnPlane(off, barrier.up).magnitude < barrier.lossyScale.x * 0.5f;
        }

        private void Break()
        {
            Spark = 0f;
            sinceBroken = 0f;
            Broken++;
            Show();
            Sound.Play(Sfx.Seam, 0.9f);
            Captions.Show("barrier", IsOpen ? "[the barrier bursts open]" : "[a seam in the barrier snaps]", 3f);
            if (IsOpen) HostVoice.Say("Ow. Something just popped.", 3f);
        }

        /// <summary>Let go at the end of a nerve, you keep the signal's spark. Letting go early doesn't count.</summary>
        private void CarrySpark(ImmuneTarget you, float dt)
        {
            Spark = Mathf.Max(0f, Spark - dt);
            NerveSignal now = NerveSignal.Of(you.GetComponent<SwimController>().Riding);
            if (now == null && riding != null && (riding.State == NerveSignal.Phase.Resting || riding.Distance > riding.Nerve.Path.Length - NerveSignal.LetGo - 1f))
            {
                Spark = SparkTime;
                Sound.Play(Sfx.Spark, 0.6f);
            }
            riding = now;
            bool lit = Spark > 0f && !you.IsHidden;
            if (halo.gameObject.activeSelf != lit) halo.gameObject.SetActive(lit);
            if (!lit) return;
            halo.position = you.transform.position;
            // It shrinks as it runs down, and flickers at the end.
            float left = Spark / SparkTime;
            halo.localScale = Vector3.one * (Mathf.Lerp(1.5f, 2.6f, left) * (Spark < 3f ? 1f + 0.12f * Mathf.Sin(Spark * 14f) : 1f));
        }

        /// <summary>Where guard <paramref name="i"/> will be <paramref name="ahead"/> seconds from now.</summary>
        public Vector3 GuardAt(int i, float ahead = 0f)
        {
            Vector2 p = BrainRunMath.GuardAt(i, clock + ahead);
            return barrier.position - barrier.up * BrainRunMath.GuardsOff + barrier.right * p.x + barrier.forward * p.y;
        }

        private void MoveGuards()
        {
            for (int i = 0; i < guards.Length; i++)
            {
                if (!guards[i].gameObject.activeSelf) continue;
                guards[i].SetPositionAndRotation(GuardAt(i), Quaternion.Euler(clock * 40f + i * 60f, clock * 55f, 0f));
            }
        }

        /// <summary>Not this time: it all mends, and waits for you at the start.</summary>
        private void Again()
        {
            Misses++;
            State = Phase.Ready;
            Broken = 0;
            Spark = 0f;
            readyAt = Time.time + BrainRunMath.Breather;
            Show();
            HostVoice.Say("That's a bit better.", 3f);
        }

        private void Finish()
        {
            State = Phase.Done;
            finishedAt = Time.time;
            Show();
            GameSession.Current?.SetOrganFinished(BodyAtlas.Brain, true);
            Sound.Play(Sfx.OrganTaken, 0.8f);
            HostVoice.Say("I feel... like somebody else is driving.", 4.5f);
            Finished?.Invoke(this);
        }

        private void Show()
        {
            bool shut = State == Phase.Running && Broken < BrainRunMath.Seams;
            barrier.gameObject.SetActive(shut);
            for (int i = 0; i < seams.Length; i++) seams[i].SetActive(shut && i >= Broken);
            for (int i = 0; i < guards.Length; i++) guards[i].gameObject.SetActive(shut && i < BrainRunMath.GuardsFor(Broken));
            if (!shut || Spark <= 0f) halo.gameObject.SetActive(false);
        }
    }
}
