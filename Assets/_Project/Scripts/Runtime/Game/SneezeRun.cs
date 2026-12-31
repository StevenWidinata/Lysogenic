using Lysogenic.Audio;
using Lysogenic.Body;
using Lysogenic.Cameras;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The loud ending (Phase 31.3): riding a sneeze out to a new host. With every organ yours, and played more loud than
    /// quiet, three spots in the airways turn ticklish. Touch them one after another and the host draws a long breath in,
    /// which pulls you down to the carina; then they sneeze. Ride it up the trachea and out of the throat before it dies
    /// away, past gobs of mucus that shelter you from the wind when you hit one. Miss it and they lose the sneeze: start over.
    /// </summary>
    public sealed class SneezeRun : MonoBehaviour, IFlowSource
    {
        public enum Phase { Waiting, Tickling, Inhale, Blast, Out, Done }

        public const string EndingId = "sneeze";

        [SerializeField] private ProceduralTube trachea;
        [SerializeField] private JunctionChamber carina;
        [Tooltip("The cap over the throat: it opens for the sneeze.")]
        [SerializeField] private GameObject cap;
        [SerializeField] private CoughBlast blast;
        [SerializeField] private Transform[] spots;
        [Tooltip("Row by row, SneezeMath.PerRow in each.")]
        [SerializeField] private Transform[] gobs;

        [Header("The throat, as it looks")]
        [SerializeField] private Transform folds;
        [SerializeField] private Transform air;
        [SerializeField] private Vector3 airShutAt, airShutSize, airOpenAt, airOpenSize;

        private float clock, readyAt, hitAt = -10f, breath;
        private int popsAtStart;

        public static SneezeRun Current { get; private set; }

        public Phase State { get; private set; }
        /// <summary>Spots touched so far.</summary>
        public int Touched { get; private set; }
        /// <summary>Gobs hit in this sneeze, and sneezes missed.</summary>
        public int Hits { get; private set; }
        public int Misses { get; private set; }
        /// <summary>Seconds into the phase.</summary>
        public float Clock => clock;
        /// <summary>Behind a gob, out of the wind.</summary>
        public bool IsStuck => State == Phase.Blast && clock - hitAt < SneezeMath.StuckSeconds;
        /// <summary>The host is busy with it: they say nothing else.</summary>
        public bool IsBusy => State is Phase.Inhale or Phase.Blast or Phase.Out;
        public Vector3? NextSpot => State == Phase.Tickling && Touched < spots.Length ? spots[Touched].position : null;
        public ProceduralTube Trachea => trachea;
        public Vector3 Carina => carina.transform.position;
        /// <summary>The black over the screen as you leave the throat, 0..1.</summary>
        public float Veil => State == Phase.Out ? Mathf.Clamp01(clock / 0.5f) : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(ProceduralTube airway, JunctionChamber fork, GameObject throat, CoughBlast air, Transform[] ticklish, Transform[] mucus)
        {
            trachea = airway;
            carina = fork;
            cap = throat;
            blast = air;
            spots = ticklish;
            gobs = mucus;
            Show();
        }

        /// <summary>The vocal folds, and the light of the outside air behind them: the sneeze blows them open.</summary>
        public void SetThroat(Transform vocalFolds, Transform outside, Vector3 openAt, Vector3 openSize)
        {
            folds = vocalFolds;
            air = outside;
            airShutAt = outside.localPosition;
            airShutSize = outside.localScale;
            airOpenAt = openAt;
            airOpenSize = openSize;
        }

        /// <summary>0 the folds are shut .. 1 blown open.</summary>
        public float ThroatOpen { get; private set; }

        private void OpenThroat(float open)
        {
            ThroatOpen = open;
            if (folds == null || air == null) return;
            folds.gameObject.SetActive(open <= 0f);
            air.localPosition = Vector3.Lerp(airShutAt, airOpenAt, open);
            air.localScale = Vector3.Lerp(airShutSize, airOpenSize, open);
        }

        /// <summary>Every organ is taken, and you've been more loud than quiet.</summary>
        public static bool IsOpen(GameSession session) => session != null && session.AllOrgansFinished && session.Style.IsLoud;

        private void OnEnable()
        {
            Current = this;
            FlowField.Register(this);
        }

        private void OnDisable()
        {
            FlowField.Unregister(this);
            Calm();
            if (Current == this) Current = null;
        }

        private void Start()
        {
            if (GameSession.Current != null && GameSession.Current.HasEnding(EndingId)) State = Phase.Done;
            Show();
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            GameSession session = GameSession.Current;
            if (you == null || session == null || session.State != GameSession.Mode.Playing) return;
            clock += Time.deltaTime;
            switch (State)
            {
                case Phase.Waiting:
                    // How you've played can still change, so it's asked now and then rather than once.
                    if (Time.time < readyAt) break;
                    readyAt = Time.time + 1f;
                    LungsCough cough = LungsCough.Current;
                    if ((cough != null && cough.State is LungsCough.Phase.Warning or LungsCough.Phase.Coughing) || !IsOpen(session)) break;
                    Enter(Phase.Tickling);
                    Touched = 0;
                    Show();
                    HostVoice.Say("My nose is itching.", 3f);
                    break;

                case Phase.Tickling:
                    if (Time.time < readyAt || !Free(you)) break;
                    if (Vector3.Distance(you.transform.position, spots[Touched].position) < SneezeMath.TouchReach) Tickle(you);
                    break;

                case Phase.Inhale:
                    if (you.Pops != popsAtStart) { Again(); break; }
                    breath = Mathf.Clamp01(clock / SneezeMath.InhaleSeconds);
                    BodyRhythm.Current?.SetBreathOverride(Mathf.Lerp(0.4f, 1f, breath), 0.8f);
                    CameraShake.Amount = 0.25f * breath;
                    MoveGobs();
                    if (clock >= SneezeMath.InhaleSeconds) Sneeze();
                    break;

                case Phase.Blast:
                    if (you.Pops != popsAtStart) { Again(); break; }
                    Ride(you);
                    break;

                case Phase.Out:
                    if (clock >= SneezeMath.OutSeconds) Finish(session, you);
                    break;
            }
        }

        private static bool Free(ImmuneTarget you)
        {
            var swim = you.GetComponent<SwimController>();
            return swim != null && !swim.IsHeld && !you.IsHidden && !you.IsSwallowed;
        }

        private void Enter(Phase phase)
        {
            State = phase;
            clock = 0f;
        }

        private void Tickle(ImmuneTarget you)
        {
            Touched++;
            Sound.Play(Sfx.Fit, 0.7f);
            if (Touched < spots.Length)
            {
                HostVoice.Say(Touched == 1 ? "Ah..." : "Ah... ah... no. It's gone.", 2.5f);
                Show();
                return;
            }
            popsAtStart = you.Pops;
            Hits = 0;
            hitAt = -10f;
            Enter(Phase.Inhale);
            Show();
            Sound.Play(Sfx.Wheeze, 0.9f);
            HostVoice.Say("Ah... AH...", SneezeMath.InhaleSeconds);
        }

        private void Sneeze()
        {
            Enter(Phase.Blast);
            Show();
            SwarmController.Current?.Scatter();
            Sound.Play(Sfx.CoughBlast, 1f);
            HostVoice.Say("CHOO!", 3f);
        }

        private void Ride(ImmuneTarget you)
        {
            float wind = SneezeMath.Wind(clock);
            OpenThroat(Mathf.SmoothStep(0f, 1f, clock / SneezeMath.ThroatSeconds));
            blast.Strength = IsStuck ? 0f : wind;
            BodyRhythm.Current?.SetBreathOverride(Mathf.Lerp(1f, 0.1f, clock / SneezeMath.BlastSeconds), -1f);
            CameraShake.Amount = 0.6f * wind / SneezeMath.BlastSpeed;
            MoveGobs();
            Vector3 at = you.transform.position;
            TubePath.Sample s = trachea.Path.Nearest(at);
            // The trachea's path starts at the throat.
            if (s.Distance < SneezeMath.ThroatReach && Vector3.Distance(at, s.Position) < s.Radius + 1f)
            {
                Enter(Phase.Out);
                CameraShake.Amount = 0f;
                HostVoice.Say($"Oh, no. Sorry, {HostLines.Friend}.", 3f);
                return;
            }
            if (clock >= SneezeMath.BlastSeconds) { Again(); return; }
            if (clock - hitAt < SneezeMath.HitAgain) return;
            foreach (Transform gob in gobs)
            {
                if ((gob.position - at).sqrMagnitude > SneezeMath.GobReach * SneezeMath.GobReach) continue;
                hitAt = clock;
                Hits++;
                you.GetComponent<SwimController>().EndBurst(Vector3.zero);
                Sound.Play(Sfx.Reject, 0.8f);
                Captions.Show("gob", "[splat: a gob of mucus stops you]", 2f);
                break;
            }
        }

        /// <summary>Where gob <paramref name="i"/> of <paramref name="row"/> will be <paramref name="ahead"/> seconds from now.</summary>
        public Vector3 GobAt(int row, int i, float ahead = 0f)
        {
            float t = (State == Phase.Blast ? SneezeMath.InhaleSeconds : 0f) + clock + ahead;
            Vector2 p = SneezeMath.GobAt(row, i, t * DifficultyMath.RunPace(GameSettings.Difficulty));
            TubePath.Sample s = trachea.Path.Evaluate(SneezeMath.RowAt(row));
            return s.Position + s.Normal * p.x + s.Binormal * p.y;
        }

        private void MoveGobs()
        {
            for (int n = 0; n < gobs.Length; n++) gobs[n].position = GobAt(n / SneezeMath.PerRow, n % SneezeMath.PerRow);
        }

        /// <summary>They lost it: the first spot itches again in a moment.</summary>
        private void Again()
        {
            Misses++;
            Calm();
            Touched = 0;
            Enter(Phase.Tickling);
            readyAt = Time.time + SneezeMath.Breather;
            Show();
            HostVoice.Say("I hate it when that happens.", 3.5f);
        }

        private void Finish(GameSession session, ImmuneTarget you)
        {
            Calm();
            Enter(Phase.Done);
            Show();
            // Back inside before it saves, so playing on carries on from somewhere sensible.
            you.GetComponent<SwimController>().Teleport(carina.transform.position);
            session.ReachEnding(EndingId);
            if (EndingScreen.Current != null) EndingScreen.Current.Open(EndingId);
        }

        private void Calm()
        {
            bool blowing = IsBusy;
            if (blast != null && blowing) blast.Strength = 0f;
            if (!blowing) return;
            CameraShake.Amount = 0f;
            BodyRhythm.Current?.ClearBreathOverride();
        }

        private void Show()
        {
            for (int i = 0; i < spots.Length; i++) spots[i].gameObject.SetActive(State == Phase.Tickling && i == Touched);
            bool gobsOut = State is Phase.Inhale or Phase.Blast;
            foreach (Transform gob in gobs) gob.gameObject.SetActive(gobsOut);
            if (gobsOut) MoveGobs();
            cap.SetActive(State is not (Phase.Blast or Phase.Out));
            if (State is not (Phase.Blast or Phase.Out)) OpenThroat(0f);
        }

        /// <summary>
        /// The breath in, down the trachea to the bottom of the carina; and in the sneeze, the carina's air drawing together
        /// into the trachea (<see cref="CoughBlast"/> does the rest).
        /// </summary>
        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (State != Phase.Inhale && (State != Phase.Blast || IsStuck)) return false;
            Vector3 off = position - carina.transform.position;
            bool inCarina = off.sqrMagnitude < carina.Radius * carina.Radius * 1.1f;
            if (State == Phase.Blast)
            {
                if (!inCarina) return false;
                Vector3 mouth = trachea.Path.Evaluate(trachea.Path.Length).Position;
                flow = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(mouth - position, Vector3.up) * 2f, SneezeMath.BlastSpeed * 0.8f);
                return true;
            }
            float pull = SneezeMath.InhaleSpeed * Mathf.Clamp01(clock / 0.6f);
            if (inCarina)
            {
                Vector3 to = Vector3.down * (carina.Radius * 0.5f) - off;
                flow = Vector3.ClampMagnitude(to * 3f, pull);
                return true;
            }
            if (trachea.Path.BeyondEnds(position) > 0.25f) return false;
            TubePath.Sample s = trachea.Path.Nearest(position);
            if (Vector3.Distance(position, s.Position) > s.Radius * 1.1f) return false;
            flow = s.Tangent * pull;
            return true;
        }
    }
}
