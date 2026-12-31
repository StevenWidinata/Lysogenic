using System;
using System.Collections.Generic;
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
    /// The kidneys' finale (Phase 29.4): the filtration chase. Once enough of the kidneys is yours and the Sifter is beaten,
    /// go to the glomerulus and the host drinks a great deal of water: a flood of it comes through the nephron behind you.
    /// Two more filters shut for the chase, so every one you meet wants the other size from the last. Get back into the
    /// blood at the renal vein ahead of it. If it catches you it costs a plate and washes you back to the last chamber you
    /// got to. Pop, or let it go by from inside a cell, and it waits for you at the start.
    /// </summary>
    public sealed class KidneyRun : MonoBehaviour
    {
        public enum Phase { Spreading, WaitingForBoss, Ready, Running, Done }

        public const string FloodSource = "The flood";

        [SerializeField] private Zone zone;
        [Tooltip("Filters that are only there during the chase.")]
        [SerializeField] private SizeFilter[] extra;
        [Tooltip("The flood, front first: balls that fill the tube, one behind the other.")]
        [SerializeField] private Transform[] water;
        [SerializeField, Range(0f, 1f)] private float threshold = KidneyRunMath.Threshold;

        private static readonly KidneyPart[] Stops = { KidneyPart.Glomerulus, KidneyPart.Capsule, KidneyPart.LoopOfHenle, KidneyPart.DistalTubule };
        private readonly List<Vector4> way = new();
        private readonly float[] stopAt = new float[4];
        private float finishedAt = -100f, holdLeft, readyAt;
        private int popsAtStart;

        public static KidneyRun Current { get; private set; }
        public static event Action<KidneyRun> Finished;

        public Phase State { get; private set; }
        public float Threshold => threshold;
        /// <summary>Metres along the way through, a metre a point: where the flood's front is, and where you are.</summary>
        public float Front { get; private set; }
        public float Along { get; private set; }
        /// <summary>Metres from the flood to you.</summary>
        public float Gap => Along - Front;
        /// <summary>Times it caught you this time through.</summary>
        public int Caught { get; private set; }
        /// <summary>Times it went back to the start.</summary>
        public int Misses { get; private set; }
        public bool JustFinished => State == Phase.Done && Time.time - finishedAt < 10f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Finished = null;
        }

        public void Configure(Zone kidneys, SizeFilter[] chaseOnly, Transform[] flood)
        {
            zone = kidneys;
            extra = chaseOnly;
            water = flood;
            Show(false);
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void Start()
        {
            LayWay(KidneyRoute.Current);
            Show(false);
            GameSession session = GameSession.Current;
            if (session != null && session.IsOrganFinished(BodyAtlas.Kidneys)) State = Phase.Done;
        }

        /// <summary>The middle of the way through and how wide it is, about a metre a point.</summary>
        private void LayWay(KidneyRoute route)
        {
            way.Clear();
            Vector3 last = route.Chamber(KidneyPart.Glomerulus).transform.position;
            void To(Vector3 p, float wide)
            {
                float d = Vector3.Distance(last, p);
                int n = Mathf.Max(1, Mathf.RoundToInt(d));
                for (int i = 1; i <= n; i++) { Vector3 q = Vector3.Lerp(last, p, i / (float)n); way.Add(new Vector4(q.x, q.y, q.z, wide)); }
                last = p;
            }
            for (KidneyPart part = KidneyPart.Glomerulus; part <= KidneyPart.RenalVein; part++)
            {
                if (part is KidneyPart.Glomerulus or KidneyPart.Capsule or KidneyPart.LoopOfHenle or KidneyPart.DistalTubule or KidneyPart.RenalVein)
                {
                    JunctionChamber room = route.Chamber(part);
                    To(room.transform.position, room.Radius);
                    int stop = Array.IndexOf(Stops, part);
                    if (stop >= 0) stopAt[stop] = way.Count - 1;
                    continue;
                }
                TubePath path = route.Tube(part).Path;
                for (float d = 0f; d < path.Length; d += 1f) To(path.Evaluate(d).Position, path.Evaluate(d).Radius);
            }
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            KidneyRoute route = KidneyRoute.Current;
            if (route == null || zone == null || you == null || State == Phase.Done) return;
            Vector3 at = you.transform.position;
            switch (State)
            {
                case Phase.Spreading:
                case Phase.WaitingForBoss:
                    if (zone.CellCount == 0 || zone.InfectedShare < threshold - 1e-4f) { State = Phase.Spreading; break; }
                    if (Sifter.Current != null && !Sifter.Current.IsBeaten) { State = Phase.WaitingForBoss; break; }
                    State = Phase.Ready;
                    HostVoice.Say("I'm so thirsty. Where's the big bottle?", 3.5f);
                    break;

                case Phase.Ready:
                    JunctionChamber first = route.Chamber(KidneyPart.Glomerulus);
                    if (Time.time >= readyAt && Free(you) && Vector3.Distance(at, first.transform.position) < first.Radius) Begin(you);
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
            Caught = 0;
            popsAtStart = you.Pops;
            Along = PointAt(you.transform.position);
            Hold(0);
            Show(true);
            Sound.Play(Sfx.Slam, 1f);
            Captions.Show("flood", "[a rush of water behind you]", 4f);
            HostVoice.Say("Two litres in one go. Watch this.", 3.5f);
        }

        /// <summary>The flood waits a moment, a little way behind a stop.</summary>
        private void Hold(int stop)
        {
            Front = stopAt[stop] - KidneyRunMath.StartBehind;
            holdLeft = KidneyRunMath.HeadStart * DifficultyMath.RunTime(GameSettings.Difficulty);
        }

        private void Run(ImmuneTarget you, KidneyRoute route)
        {
            if (you.Pops != popsAtStart) { Again(); return; }
            Vector3 at = you.transform.position;
            Along = PointAt(at);
            JunctionChamber vein = route.Chamber(KidneyPart.RenalVein);
            if (Free(you) && Vector3.Distance(at, vein.transform.position) < vein.Radius) { Finish(); return; }
            holdLeft -= Time.deltaTime;
            if (holdLeft <= 0f)
            {
                var swim = you.GetComponent<SwimController>();
                Front += KidneyRunMath.Speed(Gap, (swim != null ? swim.TopSpeed : 5.5f) * DifficultyMath.RunPace(GameSettings.Difficulty), swim != null ? swim.Flow.magnitude : 0f) * Time.deltaTime;
            }
            Pour();
            if (Gap > KidneyRunMath.Catches) return;
            if (!Free(you)) { Again(); return; }
            Catch(you, route);
        }

        /// <summary>It has you: a plate, and back to the last chamber you got to.</summary>
        private void Catch(ImmuneTarget you, KidneyRoute route)
        {
            Caught++;
            Vector3 at = you.transform.position;
            you.Strike(KidneyRunMath.CatchDamage, FloodSource, at, 0f);
            if (you.Pops != popsAtStart) { Again(); return; }
            int stop = KidneyRunMath.StopBefore(stopAt, Along);
            you.GetComponent<SwimController>().Teleport(route.Chamber(Stops[stop]).transform.position);
            Along = stopAt[stop];
            Hold(stop);
            Pour();
            Sound.Play(Sfx.Slam, 0.8f);
            Captions.Show("flood", "[the flood washes you back]", 3f);
        }

        /// <summary>Not this time: it drains away, and waits for you at the start.</summary>
        private void Again()
        {
            Misses++;
            State = Phase.Ready;
            readyAt = Time.time + KidneyRunMath.Breather;
            Show(false);
            HostVoice.Say("Still thirsty, somehow.", 3f);
        }

        private void Finish()
        {
            State = Phase.Done;
            finishedAt = Time.time;
            Show(false);
            GameSession.Current?.SetOrganFinished(BodyAtlas.Kidneys, true);
            Sound.Play(Sfx.OrganTaken, 0.8f);
            HostVoice.Say("Where's the bathroom?", 4.5f);
            Finished?.Invoke(this);
        }

        private void Show(bool on)
        {
            foreach (SizeFilter f in extra) f.gameObject.SetActive(on);
            foreach (Transform w in water) w.gameObject.SetActive(false);
        }

        private int PointAt(Vector3 at)
        {
            int best = 0;
            float nearest = float.MaxValue;
            for (int i = 0; i < way.Count; i++)
            {
                float d = ((Vector3)way[i] - at).sqrMagnitude;
                if (d < nearest) { nearest = d; best = i; }
            }
            return best;
        }

        private void Pour()
        {
            for (int i = 0; i < water.Length; i++)
            {
                float d = Front - i * 2.5f;
                bool on = d >= 0f;
                if (water[i].gameObject.activeSelf != on) water[i].gameObject.SetActive(on);
                if (!on) continue;
                int k = Mathf.Min((int)d, way.Count - 1), next = Mathf.Min(k + 1, way.Count - 1);
                Vector4 p = Vector4.Lerp(way[k], way[next], d - (int)d);
                water[i].position = p;
                // Tumbling, so the foam churns.
                water[i].rotation = Quaternion.Euler(Time.time * 95f + i * 70f, i * 50f, Time.time * 40f);
                // Its front face is at the front, not its middle.
                water[i].localScale = Vector3.one * (2f * p.w * (0.94f + 0.05f * Mathf.Sin(Time.time * 5f + i)));
            }
        }
    }
}
