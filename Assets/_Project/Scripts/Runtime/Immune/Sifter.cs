using Lysogenic.Audio;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The kidneys' boss (Phase 29.3): a mesangial cell. In a real kidney these sit between the filter's tiny blood vessels,
    /// hold them together, squeeze them and clear away what gets stuck. In its room:
    /// <list type="bullet">
    /// <item><b>Lunge</b>: a line shows where.</item>
    /// <item><b>Sift</b>: rings over its head show an order of sizes, then a wave goes through the room for each. Be the
    /// size a wave spares when it reaches you, or lose a plate. One wave in stage 1, two in stage 2, three in stage 3.</item>
    /// </list>
    /// </summary>
    public sealed class Sifter : Boss
    {
        public const string Id = "sifter";
        public const string WaveSource = "The Sifter";
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Later = new(0.95f, 0.92f, 1f);

        [Tooltip("The front of a wave: a sphere a metre across, scaled up as it spreads.")]
        [SerializeField] private Transform wave;
        [Tooltip("The rings over its head, one for each wave, in order from the left.")]
        [SerializeField] private Transform[] rings;

        private SifterMath.Move move;
        private Size[] order = { Size.Small };
        private int sifts, sent;
        private float reach = -1f;
        private bool hitYou;
        private Vector3 waveFrom;
        private Renderer[][] beads;
        private MaterialPropertyBlock block;

        /// <summary>The Sifter, if it's the boss here.</summary>
        public static new Sifter Current => Boss.Current as Sifter;

        public override string SaveId => Id;
        public override string Title => "The Sifter";
        public override string Name => "the Sifter";
        public override int RewardMaterial => SifterMath.RewardMaterial;
        public override string NotebookPage => NotebookCatalog.SifterPage;
        public override string AfterBeaten => "Nothing sorts the big from the small in here now.";
        public override DustKeeperMath.Move Pose => move == SifterMath.Move.Sift ? DustKeeperMath.Move.Breath : DustKeeperMath.Move.Lunge;

        public SifterMath.Move CurrentMove => move;
        /// <summary>The sizes this sift's waves spare, in order.</summary>
        public Size[] Order => order;
        /// <summary>Waves of this sift sent so far.</summary>
        public int Sent => sent;
        /// <summary>A wave is crossing the room.</summary>
        public bool WaveOut => reach >= 0f;
        private bool Lunges => move == SifterMath.Move.Lunge;
        private bool Sifting => !Lunges && (IsWarning || IsStriking);
        /// <summary>The wave to be ready for: the one that hasn't reached you yet, or the next one.</summary>
        private int Next => WaveOut && !hitYou ? sent - 1 : sent;
        /// <summary>The size to be for the next wave, or null if none is coming.</summary>
        public Size? BeNow => Sifting && Next < order.Length ? order[Next] : null;

        /// <summary>Seconds until it strikes.</summary>
        public float TimeLeft => IsWarning ? Mathf.Max(0f, SifterMath.WarnSeconds(move, order.Length) - ModeTime) : 0f;

        public override float AttackLength => Lunges ? lungeDistance : 0f;
        public override float WarnProgress => IsWarning ? Mathf.Clamp01(ModeTime / SifterMath.WarnSeconds(move, order.Length)) : 0f;
        public override bool AimLocked => IsWarning && Lunges && TimeLeft <= SifterMath.LockSeconds;
        public override float LookSwell => 1f + (Lunges ? 0f : 0.2f * WarnProgress);

        public void ConfigureWaves(Transform front, Transform[] signs)
        {
            wave = front;
            rings = signs;
            wave.gameObject.SetActive(false);
            foreach (Transform r in rings) r.gameObject.SetActive(false);
        }

        protected override void Awake()
        {
            base.Awake();
            block = new MaterialPropertyBlock();
            beads = new Renderer[rings.Length][];
            for (int i = 0; i < rings.Length; i++) beads[i] = rings[i].GetComponentsInChildren<Renderer>(true);
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            EndWave();
        }

        protected override void PickMove(int index)
        {
            move = SifterMath.MoveFor(Stage, index);
            sent = 0;
            if (Lunges) return;
            order = SifterMath.OrderFor(Stage, sifts++);
            LayRings();
        }

        protected override void CallOff()
        {
            sent = order.Length;
            EndWave();
        }

        protected override void Warn(float dt)
        {
            Stop(dt);
            ImmuneTarget player = ImmuneTarget.Current;
            if (!AimLocked && player != null && player.Visibility > 0f) AimAt(player.transform.position);
            Face(aim, dt, 10f);
            if (TimeLeft > 0f) return;
            if (Lunges) { StartLunge(); return; }
            SetMode(Mode.Lunge);
        }

        protected override void Strike(float dt)
        {
            if (Lunges) { LungeAlong(dt); return; }
            Stop(dt);
            if (sent < order.Length) { if (ModeTime >= sent * SifterMath.WaveGap) Send(); }
            else if (!WaveOut) StartStall();
        }

        private void Send()
        {
            sent++;
            hitYou = false;
            reach = 0f;
            waveFrom = transform.position;
            Sound.PlayNear(Sfx.Slam, waveFrom, 1f, 70f);
        }

        private void LateUpdate()
        {
            ShowRings();
            if (!WaveOut) return;
            if (IsPopped) { EndWave(); return; }
            reach += SifterMath.WaveSpeed * Time.deltaTime;
            wave.gameObject.SetActive(true);
            wave.position = waveFrom;
            wave.localScale = Vector3.one * (2f * reach);
            ImmuneTarget you = ImmuneTarget.Current;
            if (!hitYou && you != null && PlayerInArena && (you.transform.position - waveFrom).magnitude <= reach)
            {
                hitYou = true;
                if (BodySize.Now != order[sent - 1]) you.Strike(SifterMath.WaveDamage, WaveSource, waveFrom, 8f);
            }
            if (reach > arenaRadius * 2f) EndWave();
        }

        private void EndWave()
        {
            reach = -1f;
            if (wave != null) wave.gameObject.SetActive(false);
        }

        /// <summary>Draw each ring in tight for small or spread wide for big, as round the kidneys' cells.</summary>
        private void LayRings()
        {
            for (int i = 0; i < order.Length; i++)
            {
                bool big = order[i] == Size.Big;
                for (int k = 0; k < beads[i].Length; k++)
                {
                    float a = k * Mathf.PI * 2f / beads[i].Length;
                    beads[i][k].transform.localPosition = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * (big ? 1.5f : 0.55f);
                    beads[i][k].transform.localScale = Vector3.one * (big ? 0.55f : 0.28f);
                }
            }
        }

        /// <summary>The order hangs over its head, left to right as you see it; a ring goes once its wave has passed you.</summary>
        private void ShowRings()
        {
            Transform eye = Camera.main != null ? Camera.main.transform : null;
            for (int i = 0; i < rings.Length; i++)
            {
                bool show = Sifting && !IsPopped && i < order.Length && i >= Next;
                if (rings[i].gameObject.activeSelf != show) rings[i].gameObject.SetActive(show);
                if (!show) continue;
                Quaternion turn = eye != null ? eye.rotation : Quaternion.identity;
                Vector3 up = transform.position + Vector3.up * (bodyRadius + 2.6f);
                rings[i].SetPositionAndRotation(up + turn * Vector3.right * ((i - (order.Length - 1) * 0.5f) * 4.2f), turn);
                block.SetColor(BaseColor, i > Next ? Later : BodySize.Now == order[i] ? SizeFilter.Fit : SizeFilter.NoFit);
                foreach (Renderer b in beads[i]) b.SetPropertyBlock(block);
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
            if (IsBeaten || BeNow is not { } size) return null;
            string name = size == Size.Small ? "small" : "big";
            return BodySize.Now == size ? $"<b>You're {name}: right for this wave.</b>" : $"<b>This wave only spares the {name}: {{SwapSpike}}!</b>";
        }
    }
}
