using Lysogenic.Audio;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The brain's boss (Phase 30.3): a microglia. In a real brain these feel about with their branches and prune away
    /// connections between neurons that stay quiet. In its room:
    /// <list type="bullet">
    /// <item><b>Lunge</b>: a line shows where.</item>
    /// <item><b>Listen</b>: beads over its head fire a pattern. Tap it back on Dock, as with a neuron, and it takes you for
    /// one and stalls. Stay quiet, or get it wrong twice, and it prunes the whole room: a plate. A spike more each stage.</item>
    /// </list>
    /// </summary>
    public sealed class Pruner : Boss
    {
        public const string Id = "pruner";
        public const string WaveSource = "The Pruner";
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Idle = new(0.42f, 0.4f, 0.62f), Flash = Color.white, Yours = new(0.55f, 0.95f, 0.55f), Wrong = new(1f, 0.5f, 0.2f);
        private const float Bead = 0.9f, QuickStep = 1.3f, LongStep = 3.2f, Fade = 0.3f, WrongFor = 0.45f;

        [Tooltip("The front of its pruning: a sphere a metre across, scaled up as it spreads.")]
        [SerializeField] private Transform wave;
        [Tooltip("The beads over its head, one for each spike, and what holds them.")]
        [SerializeField] private Transform sign;
        [SerializeField] private Renderer[] beads;

        private PrunerMath.Move move;
        private FiringLock pattern;
        private string gaps = "sl";
        private int listens;
        private float waited, reach = -1f, wrongAt = -10f;
        private float[] flashed;
        private bool hitYou;
        private Vector3 waveFrom;
        private MaterialPropertyBlock block;

        /// <summary>The Pruner, if it's the boss here.</summary>
        public static new Pruner Current => Boss.Current as Pruner;

        public override string SaveId => Id;
        public override string Title => "The Pruner";
        public override string Name => "the Pruner";
        public override int RewardMaterial => PrunerMath.RewardMaterial;
        public override string NotebookPage => NotebookCatalog.PrunerPage;
        public override string AfterBeaten => "Nothing trims the quiet ones in here now.";
        public override DustKeeperMath.Move Pose => Lunges ? DustKeeperMath.Move.Lunge : DustKeeperMath.Move.Breath;

        public PrunerMath.Move CurrentMove => move;
        /// <summary>The gaps of the pattern it fires: 's' quick, 'l' long.</summary>
        public string Gaps => gaps;
        /// <summary>The pattern it's firing or waiting to hear, or null.</summary>
        public FiringLock Pattern => IsWarning && !IsPopped ? pattern : null;
        /// <summary>Its pruning is crossing the room.</summary>
        public bool WaveOut => reach >= 0f;
        private bool Lunges => move == PrunerMath.Move.Lunge;

        /// <summary>Seconds until it lunges.</summary>
        public float TimeLeft => IsWarning && Lunges ? Mathf.Max(0f, PrunerMath.WarnSeconds - ModeTime) : 0f;

        public override float AttackLength => Lunges ? lungeDistance : 0f;
        public override float WarnProgress => !IsWarning ? 0f : Lunges ? Mathf.Clamp01(ModeTime / PrunerMath.WarnSeconds) : Mathf.Clamp01(waited / PrunerMath.WaitSeconds);
        public override bool AimLocked => IsWarning && Lunges && TimeLeft <= PrunerMath.LockSeconds;

        public void ConfigureListening(Transform front, Transform holder, Renderer[] row)
        {
            wave = front;
            sign = holder;
            beads = row;
            wave.gameObject.SetActive(false);
            sign.gameObject.SetActive(false);
        }

        protected override void Awake()
        {
            base.Awake();
            block = new MaterialPropertyBlock();
            flashed = new float[beads.Length];
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EndWave();
            if (sign != null) sign.gameObject.SetActive(false);
        }

        protected override void PickMove(int index)
        {
            move = PrunerMath.MoveFor(Stage, index);
            pattern = null;
            waited = 0f;
            if (Lunges) return;
            gaps = PrunerMath.PatternFor(Stage, listens++);
            // The quick-lock mutation helps here as it does with a neuron.
            pattern = new FiringLock(gaps, 1f / Mathf.Max(0.1f, Genome.LockTime));
            wrongAt = -10f;
            LayBeads();
        }

        protected override void CallOff()
        {
            pattern = null;
            EndWave();
        }

        protected override void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f) AimAt(player.transform.position);
            Face(aim, dt, 10f);
            if (Lunges)
            {
                if (TimeLeft <= 0f) StartLunge();
                return;
            }
            if (pattern.Step(dt, out bool gaveUp))
            {
                flashed[pattern.Fired - 1] = Time.time;
                Sound.PlayNear(Sfx.Spike, transform.position, 0.9f, 60f);
            }
            if (gaveUp) Missed();
            waited = pattern.Listening && pattern.Copied == 0 ? waited + dt : 0f;
            if (waited >= PrunerMath.WaitSeconds || pattern.Misses >= PrunerMath.Tries) Prune();
        }

        /// <summary>Dock pressed in its room while it's at this: a tap of yours. False if it isn't listening for one.</summary>
        public bool TakePress()
        {
            if (Pattern == null || !PlayerInArena) return false;
            FiringPress press = pattern.Press(true);
            if (press is FiringPress.Right or FiringPress.Open) Sound.Play(Sfx.Spike, 0.6f);
            else if (press is FiringPress.TooSoon or FiringPress.TooLate) Missed();
            if (press == FiringPress.Open) StartStall();
            return true;
        }

        private void Missed()
        {
            wrongAt = Time.time;
            Sound.Play(Sfx.Reject, 0.3f);
        }

        private void Prune()
        {
            hitYou = false;
            reach = 0f;
            waveFrom = transform.position;
            Sound.PlayNear(Sfx.Snip, waveFrom, 1f, 70f);
            Sound.PlayNear(Sfx.Slam, waveFrom, 0.8f, 70f);
            SetMode(Mode.Lunge);
        }

        protected override void Strike(float dt)
        {
            if (Lunges) { LungeAlong(dt); return; }
            Stop(dt);
            if (!WaveOut) StartStall();
        }

        private void LateUpdate()
        {
            ShowBeads();
            if (!WaveOut) return;
            if (IsPopped) { EndWave(); return; }
            reach += PrunerMath.WaveSpeed * Time.deltaTime;
            wave.gameObject.SetActive(true);
            wave.position = waveFrom;
            wave.localScale = Vector3.one * (2f * reach);
            ImmuneTarget you = ImmuneTarget.Current;
            if (!hitYou && you != null && PlayerInArena && (you.transform.position - waveFrom).magnitude <= reach)
            {
                hitYou = true;
                you.Strike(PrunerMath.WaveDamage, WaveSource, waveFrom, 8f);
            }
            if (reach > arenaRadius * 2f) EndWave();
        }

        private void EndWave()
        {
            reach = -1f;
            if (wave != null) wave.gameObject.SetActive(false);
        }

        /// <summary>Close together for a quick gap, far apart for a long one, as over a neuron.</summary>
        private void LayBeads()
        {
            float width = 0f;
            foreach (char g in gaps) width += StepFor(g);
            float x = -width * 0.5f;
            for (int i = 0; i < beads.Length; i++)
            {
                flashed[i] = -10f;
                beads[i].gameObject.SetActive(i <= gaps.Length);
                beads[i].transform.localPosition = new Vector3(x, 0f, 0f);
                if (i < gaps.Length) x += StepFor(gaps[i]);
            }
        }

        /// <summary>How bead <paramref name="i"/> looks now: flashing as it fires, green once you've copied it, orange on a miss.</summary>
        public Color ColourOf(int i)
        {
            if (Time.time - wrongAt < WrongFor) return Wrong;
            if (Pattern is { } p && i < p.Copied) return Yours;
            return Color.Lerp(Idle, Flash, Mathf.Clamp01(1f - (Time.time - flashed[i]) / Fade));
        }

        private static float StepFor(char gap) => gap == 'l' ? LongStep : QuickStep;

        private void ShowBeads()
        {
            FiringLock now = Pattern;
            bool show = now != null;
            if (sign.gameObject.activeSelf != show) sign.gameObject.SetActive(show);
            if (!show) return;
            // Just over its brow and on your side of it, below what the boss bar covers.
            Transform eye = Camera.main != null ? Camera.main.transform : null;
            Vector3 near = eye != null ? (eye.position - transform.position).normalized * (bodyRadius * 0.6f) : Vector3.zero;
            sign.SetPositionAndRotation(transform.position + near + Vector3.up * (bodyRadius + 0.4f), eye != null ? eye.rotation : Quaternion.identity);
            for (int i = 0; i <= gaps.Length; i++)
            {
                float lit = Mathf.Clamp01(1f - (Time.time - flashed[i]) / Fade);
                bool copied = i < now.Copied;
                block.SetColor(BaseColor, ColourOf(i));
                beads[i].SetPropertyBlock(block);
                beads[i].transform.localScale = Vector3.one * (Bead * (1f + 0.6f * lit + (copied ? 0.2f : 0f)));
            }
        }

        public override bool ThreatensPerfectDodge(Vector3 at)
        {
            if (!Lunges) return false;
            if (IsWarning) return TimeLeft <= perfectWindow && OnTheLine(at, 3f);
            if (IsStriking) return (at - transform.position).sqrMagnitude < Sq(bodyRadius + 3f) && OnTheLine(at, 2.5f);
            return false;
        }

        public override string MoveHint()
        {
            if (Pattern is not { } p) return null;
            if (p.Listening) return "<b>Your turn: tap {Dock} the same way, or be pruned!</b>";
            return p.Misses > 0 ? "<b>Not quite. Watch again: this is your last try.</b>" : "<b>It's firing. Watch the gaps.</b>";
        }
    }
}
