using System;
using Lysogenic.Audio;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Combat
{
    /// <summary>
    /// The current virus's basic attack: a short dash that hits with your spike, at the soft-locked cell (or straight
    /// ahead). The first cell it meets is knocked back and left dizzy, and you bounce off. How it hits depends on the
    /// spike you're wearing (<see cref="CombatMath.Ram"/>): the Wedge pierces, the Block shoves, the Star spreads.
    /// The ram winds up for a tenth of a second first (decided 2026-12-17): you pull back, then lunge at wherever the
    /// cell is by then. A dash, a hit or anything grabbing you during the wind-up calls it off, with no cooldown.
    /// The shape-shifter does a <b>quick jab</b> instead: faster, shorter and quicker to repeat, for a point of
    /// damage with any spike (<see cref="CombatMath.Jab"/>). The jab and the bacterium's tail lash go off at once.
    ///
    /// <b>Combos</b> (Phase 33.1): hits that land chain into each other, and what you do next picks the move
    /// (<see cref="ComboMath.Next"/>): four clicks end in a flurry, a hold after none, one, two or three of them is a
    /// different finisher each time, and a click just after a dash or a jump is its own move. Holding only counts once
    /// the button has been down for <see cref="holdTime"/>, so a tap is as quick as it ever was. A click while you're
    /// still busy with the last hit is remembered for a moment.
    /// </summary>
    [RequireComponent(typeof(SwimController))]
    public sealed class SpikeRam : MonoBehaviour
    {
        [SerializeField] private Transform cameraTransform;
        [Tooltip("Seconds the ram pulls back before it goes (the jab and the tail lash don't).")]
        [SerializeField] private float windUp = 0.1f;
        [Tooltip("How fast the ram carries you, m/s.")]
        [SerializeField] private float speed = 14f;
        [Tooltip("How long the ram lasts if it hits nothing, s.")]
        [SerializeField] private float duration = 0.25f;
        [Tooltip("Seconds after a ram before the next.")]
        [SerializeField] private float cooldown = 0.45f;
        [Tooltip("How far past touching your spike reaches, m.")]
        [SerializeField] private float reach = 0.4f;
        [Tooltip("How fast you bounce back off what you hit, m/s.")]
        [SerializeField] private float bounce = 4f;
        [Tooltip("Seconds nothing can catch you after a ram lands.")]
        [SerializeField] private float landedGrace = 0.5f;
        [Header("Quick jab (the shape-shifter)")]
        [Tooltip("Faster and shorter than the ram: about 2.8 m against 3.5 m.")]
        [SerializeField] private float jabSpeed = 20f;
        [SerializeField] private float jabDuration = 0.14f;
        [SerializeField] private float jabCooldown = 0.25f;
        [Header("Tail lash (the bacterium)")]
        [Tooltip("Seconds after a lash before the next.")]
        [SerializeField] private float lashCooldown = 0.6f;
        [Header("Combos")]
        [Tooltip("Seconds the button is down before it's a hold.")]
        [SerializeField] private float holdTime = 0.22f;
        [Tooltip("Seconds a held attack pulls back before it goes.")]
        [SerializeField] private float heavyWindUp = 0.28f;
        [Tooltip("Seconds after a hit of the chain before the next (the lash, which has no lunge, waits a little longer).")]
        [SerializeField] private float chainCooldown = 0.12f;
        [SerializeField] private float lashChainCooldown = 0.3f;
        [Tooltip("Seconds after a finisher before the next attack: the cell's turn.")]
        [SerializeField] private float finisherCooldown = 0.55f;
        [Tooltip("Seconds you have to carry the chain on.")]
        [SerializeField] private float chainWindow = 1.1f;
        [Tooltip("A click this soon after a dash or a jump is their own move, s.")]
        [SerializeField] private float followWindow = 0.45f;
        [Tooltip("A click this much too early still counts, s.")]
        [SerializeField] private float buffer = 0.3f;
        [Tooltip("Once a chain is going, how far a lunge will carry you to the locked cell, m.")]
        [SerializeField] private float chainReach = 7f;
        [Tooltip("How fast you bounce off a hit in the middle of a chain, m/s.")]
        [SerializeField] private float chainBounce = 1.5f;

        private SwimController swimmer;
        private DockingController docker;
        private ImmuneTarget target;
        private SoftLock softLock;
        private InputAction ram, rise;
        private Dash dash;
        private readonly ComboRun run = new();
        private ComboMove pending;
        private int step;
        private float chainUntil = -1f, jumpedAt = -100f, lastRise, windLength;
        private bool pressed, fromInput, heldNow;
        private float pressedAt = -100f, bufferedUntil = -1f, struckSeen = -100f;
        private Vector3 direction;
        private float endsAt = -1f;
        private float readyAt;
        private bool winding;
        private float windStartedAt = -100f;

        public bool IsRamming => Time.time < endsAt;
        /// <summary>Pulling back, about to lunge (the ram only).</summary>
        public bool IsWindingUp => winding;
        public float WindUpTime => windUp;
        /// <summary>0..1 through the wind-up, or 0 when there isn't one.</summary>
        public float WindUpProgress => winding ? Mathf.Clamp01((Time.time - windStartedAt) / Mathf.Max(0.001f, windLength)) : 0f;
        /// <summary>How long the lunge (or jab) under way lasts if it hits nothing, s.</summary>
        public float LungeTime { get; private set; } = 0.25f;
        /// <summary>The attack under way, or the last one.</summary>
        public ComboMove Move => pending;
        /// <summary>How many hits of the chain have landed, 0 to 3. Back to 0 when you wait too long.</summary>
        public int Step => Time.time <= chainUntil ? step : 0;
        /// <summary>Hits in a row, for the counter: it ends when you stop hitting or get hit.</summary>
        public int Hits => run.HitsAt(Time.time);
        /// <summary>1 just after a hit, down to 0 when the run ends.</summary>
        public float RunLeft => run.LeftAt(Time.time);
        /// <summary>The last finisher (or dash strike) that landed, and when.</summary>
        public ComboMove LastFinisher { get; private set; }
        public float LastFinisherAt { get; private set; } = -100f;
        /// <summary>Which way you're ramming, or last did.</summary>
        public Vector3 Direction => direction;
        /// <summary>1 or -1: which side the last lash whipped round to. It alternates.</summary>
        public float LashSide { get; private set; } = -1f;
        public bool IsReady => Time.time >= readyAt && !IsRamming && !winding;
        public float ReadyAt => readyAt;
        public float Cooldown => QuickJab ? jabCooldown : TailLash ? lashCooldown : cooldown;
        /// <summary>You're the shape-shifter: your basic attack is the quick jab.</summary>
        public static bool QuickJab => PlayerSpecies.Current.Attack == BasicAttack.QuickJab;
        /// <summary>You're the bacterium: your basic attack is the tail lash, a sweep where you are.</summary>
        public static bool TailLash => PlayerSpecies.Current.Attack == BasicAttack.TailLash;
        /// <summary>A lash went off: which way, and how many immune cells it caught.</summary>
        public event Action<Vector3, int> Lashed;
        public float LastLashAt { get; private set; } = -100f;
        public float LastRamAt { get; private set; } = -100f;
        /// <summary>The cell your last ram hit first, and when.</summary>
        public ImmuneAgent LastHit { get; private set; }
        public float LastHitAt { get; private set; } = -100f;
        /// <summary>An immune cell took a hit that hurt, one event for each cell.</summary>
        public event Action<ImmuneAgent> Hurt;
        /// <summary>A ram landed: the cell it hit first, how it hit, and how many cells it hit in all.</summary>
        public event Action<ImmuneAgent, RamStats, int> Landed;

        public void Configure(Transform cam) => cameraTransform = cam;

        private void Awake()
        {
            swimmer = GetComponent<SwimController>();
            docker = GetComponent<DockingController>();
            target = GetComponent<ImmuneTarget>();
            softLock = GetComponent<SoftLock>();
            dash = GetComponent<Dash>();
            ram = InputSystem.actions.FindAction("Player/Ram", false);
            rise = InputSystem.actions.FindAction("Player/Vertical", false);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        private void Update()
        {
            if (rise != null)
            {
                float up = rise.ReadValue<float>();
                if (up > 0.5f && lastRise <= 0.5f) Jumped();
                lastRise = up;
            }
            if (ram != null)
            {
                if (ram.WasPressedThisFrame()) { Press(); fromInput = true; }
                else if (pressed && fromInput && !ram.IsPressed()) LetGo();
            }
            // Hit: the run and the chain are over.
            if (target != null && target.LastStruckAt > struckSeen)
            {
                struckSeen = target.LastStruckAt;
                if (Time.time - struckSeen < 0.5f) { run.Break(); chainUntil = -1f; }
            }
            Holding();
            if (Time.time <= bufferedUntil)
            {
                if (Busy) bufferedUntil = -1f;
                else if (TryRam()) bufferedUntil = -1f;
            }
        }

        private void OnDisable()
        {
            winding = pressed = false;
            bufferedUntil = -1f;
        }

        /// <summary>You jumped (or pushed off upwards): a click right after it is a dive.</summary>
        public void Jumped() => jumpedAt = Time.time;

        /// <summary>The attack button went down. A ram starts pulling back at once; what it becomes is settled by letting go.</summary>
        public void Press()
        {
            pressed = true;
            fromInput = heldNow = false;
            pressedAt = Time.time;
            bufferedUntil = -1f;
            if (!TailLash && !QuickJab) TryRam();
        }

        /// <summary>The attack button came up: a tap, unless it was down long enough to be a hold.</summary>
        public void LetGo()
        {
            if (!pressed) return;
            pressed = false;
            // This press already became something: a hold, a ram on its way, or one that went.
            if (heldNow || (winding && windStartedAt >= pressedAt) || LastRamAt >= pressedAt) return;
            if (!TryRam()) bufferedUntil = Time.time + buffer;
        }

        /// <summary>Down long enough: the attack turns into the chain's held move, as soon as you're free for it.</summary>
        private void Holding()
        {
            if (!pressed || heldNow || Time.time - pressedAt < holdTime) return;
            if (winding)
            {
                heldNow = true;
                Wind(NextMove(true), heavyWindUp);
            }
            else if (TryHeavy()) heldNow = true;
        }

        private ComboMove NextMove(bool held) => ComboMath.Next(Step, held,
            dash != null && Time.time - dash.LastDashAt <= followWindow, Time.time - jumpedAt <= followWindow);

        /// <summary>Start a held attack if you can. Returns true if it started.</summary>
        public bool TryHeavy()
        {
            if (!IsReady || Busy || swimmer.IsBursting) return false;
            Aim();
            Wind(NextMove(true), heavyWindUp);
            return true;
        }

        private void Wind(ComboMove move, float seconds)
        {
            pending = move;
            winding = true;
            windLength = seconds;
            windStartedAt = Time.time;
            readyAt = windStartedAt + seconds + duration + cooldown;
        }

        private void FixedUpdate()
        {
            if (winding) WindUpStep();
            if (!IsRamming) return;
            ImmuneAgent first = FirstInReach();
            if (first != null) Land(first);
        }

        /// <summary>Start a ram if you can (free, swimming or crawling, not on cooldown). Returns true if it started.</summary>
        public bool TryRam()
        {
            if (!IsReady || Busy) return false;
            Aim();
            ComboMove move = NextMove(false);
            if (TailLash) { pending = move; return Lash(); }
            if (swimmer.IsBursting) return false;
            if (QuickJab || windUp <= 0f || move == ComboMove.DashStrike) { pending = move; return Launch(); }
            Wind(move, windUp);
            return true;
        }

        /// <summary>At the soft-locked cell, or where the camera looks.</summary>
        private void Aim()
        {
            Transform cam = cameraTransform != null ? cameraTransform : transform;
            if (softLock != null) softLock.Refresh();
            ImmuneAgent locked = softLock != null ? softLock.Target : null;
            direction = CombatMath.RamDirection(transform.position, locked != null ? (Vector3?)locked.transform.position : null, cam.forward);
        }

        private void WindUpStep()
        {
            // Something got in first: you dashed, were hit, grabbed or popped, or started docking.
            bool off = Busy || swimmer.IsBursting
                || (target != null && (target.LastStruckAt >= windStartedAt || target.LastPoppedAt >= windStartedAt));
            if (!off && Time.time < windStartedAt + windLength) return;
            // Still down, and not yet long enough to tell a tap from a hold.
            if (!off && pressed && !heldNow && Time.time - pressedAt < holdTime) return;
            winding = false;
            if (!off)
            {
                Aim();
                if (TailLash ? Lash() : Launch()) return;
            }
            readyAt = Time.time;
        }

        private bool Launch()
        {
            bool jab = QuickJab;
            float howFast = jab ? jabSpeed : speed, howLong = jab ? jabDuration : duration;
            if (pending == ComboMove.DashStrike || pending == ComboMove.Skewer) howFast = Mathf.Max(howFast, 22f);
            // Past the first hit, the lunge goes as far as the cell you knocked away.
            ImmuneAgent locked = softLock != null ? softLock.Target : null;
            if (locked != null && (Step > 0 || pending != ComboMove.Hit))
            {
                float gap = Vector3.Distance(transform.position, locked.transform.position) - locked.BodyRadius;
                if (gap <= chainReach) howLong = Mathf.Max(howLong, gap / howFast + 0.05f);
            }
            if (swimmer.IsBursting || !swimmer.Burst(direction * howFast, howLong)) return false;
            LungeTime = howLong;
            endsAt = Time.time + howLong;
            readyAt = endsAt + (jab ? jabCooldown : cooldown) * Genome.AttackWait;
            LastRamAt = Time.time;
            Sound.Play(Sfx.Ram, jab ? 0.35f : 0.5f);
            return true;
        }

        /// <summary>
        /// The tail lash: no dash, a wide sweep where you are. Every immune cell in the arc takes a point of damage
        /// and a big shove (<see cref="CombatMath.Lash"/>); the nearest counts as the one you hit.
        /// </summary>
        private bool Lash()
        {
            RamStats stats = LevelMath.Ram(ComboMath.Shape(CombatMath.Lash, pending, Hits), Experience.Level);
            (float sweepReach, float halfAngle) = ComboMath.Sweep(pending);
            sweepReach += Genome.LashExtra;
            Vector3 from = transform.position;
            ImmuneAgent first = null;
            float firstD = float.MaxValue;
            int hitCount = 0;
            var all = new System.Collections.Generic.List<ImmuneAgent>(ImmuneAgent.All);
            foreach (ImmuneAgent a in all)
            {
                if (a == null || !a.CanBeHit) continue;
                if (!CombatMath.InArc(from, direction, a.transform.position, a.BodyRadius + (target != null ? target.Radius : 0.45f),
                        sweepReach, halfAngle)) continue;
                Strike(a, stats, from, 1f);
                hitCount++;
                float d = (a.transform.position - from).sqrMagnitude;
                if (d < firstD) { firstD = d; first = a; }
            }
            LashSide = -LashSide;
            readyAt = Time.time + lashCooldown;
            LastRamAt = LastLashAt = Time.time;
            Sound.Play(Sfx.Ram, 0.45f);
            Lashed?.Invoke(direction, hitCount);
            if (first == null) return true;
            if (target != null) target.SafeFor(landedGrace * 0.5f);
            LastHit = first;
            LastHitAt = Time.time;
            Sound.Play(first.LastHitWeakSpot ? Sfx.WeakHit : Sfx.Hit, 0.7f);
            NoiseEvents.Emit(first.transform.position, NoiseEvents.Rammed);
            CarryOn(lashChainCooldown);
            Landed?.Invoke(first, stats, hitCount);
            return true;
        }

        private bool Busy => swimmer.IsHeld || swimmer.Riding != null
            || (target != null && (target.IsSwallowed || target.JustBrokeFree))
            || (docker != null && docker.IsBusy);

        private ImmuneAgent FirstInReach()
        {
            float me = target != null ? target.Radius : 0.45f;
            ImmuneAgent best = null;
            float bestD = float.MaxValue;
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (a == null || !a.CanBeHit) continue;
                float d = Vector3.Distance(transform.position, a.transform.position);
                if (d > a.BodyRadius + me + reach || d >= bestD) continue;
                best = a;
                bestD = d;
            }
            return best;
        }

        private void Land(ImmuneAgent first)
        {
            ReceptorShape spike = docker != null ? docker.Spike : ReceptorShape.Wedge;
            RamStats stats = LevelMath.Ram(ComboMath.Shape(CombatMath.Hit(spike, QuickJab), pending, Hits), Experience.Level);
            Vector3 from = transform.position;
            Vector3 at = first.transform.position;
            Strike(first, stats, from, 1f);
            int hitCount = 1;
            if (pending == ComboMove.Skewer)
            {
                // Straight through: everything behind it in line takes it too.
                float me = target != null ? target.Radius : 0.45f;
                var line = new System.Collections.Generic.List<ImmuneAgent>(ImmuneAgent.All);
                foreach (ImmuneAgent a in line)
                {
                    if (a == null || a == first || !a.CanBeHit) continue;
                    if (!CombatMath.OnLine(from, direction, ComboMath.SkewerLength, me, a.transform.position, a.BodyRadius)) continue;
                    Strike(a, stats, from, 1f);
                    hitCount++;
                }
            }
            else if (stats.Spread > 0f)
            {
                // The Star's points catch the cells beside it too, a little more gently.
                var others = new System.Collections.Generic.List<ImmuneAgent>(ImmuneAgent.All);
                foreach (ImmuneAgent a in others)
                {
                    if (a == null || a == first || !a.CanBeHit) continue;
                    if ((a.transform.position - at).sqrMagnitude > stats.Spread * stats.Spread) continue;
                    Strike(a, stats, from, 0.75f);
                    hitCount++;
                }
            }
            endsAt = -1f;
            swimmer.EndBurst(-direction * (ComboMath.EndsChain(pending) ? bounce : chainBounce));
            if (target != null) target.SafeFor(landedGrace);
            LastHit = first;
            LastHitAt = Time.time;
            Sound.Play(first.LastHitWeakSpot ? Sfx.WeakHit : Sfx.Hit, 0.7f);
            NoiseEvents.Emit(at, NoiseEvents.Rammed);
            CarryOn(chainCooldown);
            Landed?.Invoke(first, stats, hitCount);
        }

        /// <summary>
        /// The infected cell you could burst as a finisher right now: the nearest sleeping one close by, once your run is
        /// long enough. Null if there isn't one.
        /// </summary>
        public HostCell BurstReady
        {
            get
            {
                if (Hits < ComboMath.CellBurstFrom || Busy) return null;
                HostCell best = null;
                float near = ComboMath.CellBurstNear * ComboMath.CellBurstNear;
                foreach (HostCell c in HostCell.Cells)
                {
                    if (c.State != HostCell.CellState.Sleeping) continue;
                    float d = (c.transform.position - transform.position).sqrMagnitude;
                    if (d < near) { near = d; best = c; }
                }
                return best;
            }
        }

        /// <summary>Burst <see cref="BurstReady"/>: your copies pour out, and every immune cell round it is thrown off, dizzy.</summary>
        public bool BurstCell()
        {
            HostCell cell = BurstReady;
            if (cell == null) return false;
            Vector3 at = cell.transform.position;
            if (!cell.Burst()) return false;
            winding = false;
            endsAt = -1f;
            pending = ComboMove.CellBurst;
            ReceptorShape spike = docker != null ? docker.Spike : ReceptorShape.Wedge;
            RamStats stats = LevelMath.Ram(ComboMath.Shape(CombatMath.Hit(spike, QuickJab), pending, Hits), Experience.Level);
            ImmuneAgent first = null;
            float nearest = float.MaxValue;
            int hitCount = 0;
            foreach (ImmuneAgent a in new System.Collections.Generic.List<ImmuneAgent>(ImmuneAgent.All))
            {
                if (a == null || !a.CanBeHit) continue;
                float d = Vector3.Distance(a.transform.position, at);
                if (d > ComboMath.CellBurstReach + a.BodyRadius) continue;
                Strike(a, stats, at, 1f);
                hitCount++;
                if (d < nearest) { nearest = d; first = a; }
            }
            if (target != null) target.SafeFor(landedGrace);
            CarryOn(chainCooldown);
            if (first == null) return true;
            LastHit = first;
            LastHitAt = Time.time;
            Sound.Play(Sfx.Hit, 0.7f);
            Landed?.Invoke(first, stats, hitCount);
            return true;
        }

        /// <summary>One cell takes the hit. Only a hit that hurts counts for the run and fills your ultimate.</summary>
        private void Strike(ImmuneAgent a, RamStats stats, Vector3 from, float share)
        {
            // An uppercut comes from under it, so it goes up.
            if (pending == ComboMove.Uppercut)
            {
                float d = Mathf.Max(0.5f, Vector3.Distance(from, a.transform.position));
                from = a.transform.position - (Vector3.up * 0.85f + direction * 0.4f).normalized * d;
            }
            int before = a.Health;
            a.TakeRam(Damage(a, stats.Damage), from, stats.Knockback * share, stats.Stun, ComboMath.EndsChain(pending));
            if (a.CanBeHit && a.Health >= before) return;
            run.Add(1, Time.time);
            PlayerSpecies.AddCharge(ComboMath.Charge(Hits));
            Hurt?.Invoke(a);
        }

        private float counteredAt = -100f;

        /// <summary>What a hit does to <paramref name="a"/> with what your germ has grown.</summary>
        private int Damage(ImmuneAgent a, int damage)
        {
            if (damage <= 0) return damage;
            damage += Genome.QuorumDamage;
            if (ComboMath.EndsChain(pending)) damage += Genome.FinisherDamage;
            // Counter: once for each perfect dodge, while it still counts.
            if (Genome.CounterDamage > 0 && dash != null && dash.LastPerfectAt > counteredAt && Time.time - dash.LastPerfectAt <= ComboMath.CounterWindow)
            {
                counteredAt = Time.time;
                damage += Genome.CounterDamage;
            }
            if (Genome.Ambushes && !a.IsAfterYou && a.Awareness < 1f && a.Health >= a.MaxHealth) damage *= 2;
            return damage;
        }

        /// <summary>A hit landed: the chain goes on, or a finisher closes it and the cell gets its turn.</summary>
        private void CarryOn(float soon)
        {
            bool ends = ComboMath.EndsChain(pending);
            step = ComboMath.StepAfter(pending, Step);
            chainUntil = ends ? -1f : Time.time + chainWindow;
            readyAt = Time.time + (ends ? finisherCooldown : soon) * Genome.AttackWait;
            if (pending == ComboMove.Hit) return;
            LastFinisher = pending;
            LastFinisherAt = Time.time;
            if (!ends) return;
            // A finisher lands with weight: time catches for a blink and the view jolts.
            if (!SlowMotion.Active) SlowMotion.Trigger(0.2f, 0.07f);
            Cameras.CameraShake.Kick(pending is ComboMove.Slam or ComboMove.CellBurst ? 0.9f : 0.55f);
        }
    }
}
