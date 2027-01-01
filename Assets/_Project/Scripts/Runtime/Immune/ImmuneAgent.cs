using Lysogenic.Core;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Infection;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// What every immune cell shares: eyes (a sight cone that needs a clear line), ears (noise within earshot),
    /// an awareness meter that fills before it gives chase (the "?" moment), catching you on contact (a macrophage
    /// swallows you whole and you have to break out; the others knock a plate off and shove you away), and sliding
    /// movement that doesn't pass through walls. The zone's alert makes it quicker and sharper-eyed.
    /// Each kind decides what to do with all that in <see cref="Think"/>.
    /// Your spike ram knocks it back and leaves it dizzy for a moment; enough hits pop it, and a new one swims in at
    /// its post about a minute later.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public abstract class ImmuneAgent : MonoBehaviour, IScannable
    {
        /// <summary>
        /// Windup, Lunge and Stall are a line attack (the neutrophil's lunge, the T cell's jab): the warning, the
        /// strike, the opening. Hold is a macrophage with you inside it, while you struggle to break out. Scrape is a
        /// neutrophil going to one of the bacterium's colonies and scraping it down a size.
        /// </summary>
        public enum Mode { Patrol, Suspicious, Investigate, Chase, Search, Digest, Rest, Inspect, Windup, Lunge, Stall, Hold, Scrape }

        public static readonly List<ImmuneAgent> All = new();

        [SerializeField] private string displayName = "Immune cell";
        [SerializeField] private EncyclopediaEntry entry;
        [Header("Senses")]
        [SerializeField] protected float sightRange = 14f;
        [SerializeField] protected float sightHalfAngle = 50f;
        [Tooltip("Seconds of looking straight at you, mid-range and in the open, before it gives chase.")]
        [SerializeField] protected float noticeTime = 1.2f;
        [Tooltip("Multiplies how far noise carries to this cell.")]
        [SerializeField] protected float hearing = 1f;
        [Header("Body")]
        [SerializeField] protected float bodyRadius = 0.8f;
        [SerializeField] protected float turnSharpness = 4f;
        [Tooltip("At full zone alert, speeds and sight range are this much bigger.")]
        [SerializeField] protected float alertBoost = 0.35f;
        [Header("Fighting")]
        [Tooltip("Damage it takes to pop. 0 uses the kind's own number (neutrophil 6, T cell 8, macrophage 12).")]
        [SerializeField] protected int toughness;
        [Tooltip("Seconds after it pops before a new one swims in at its post.")]
        [SerializeField] protected float returnTime = 60f;
        [Tooltip("Plates knocked off when you touch it (cells that don't swallow you whole).")]
        [SerializeField] protected int contactDamage = 1;
        [Tooltip("How hard touching it shoves you away, m/s.")]
        [SerializeField] protected float contactPush = 7f;

        [SerializeField, HideInInspector] private bool elite;

        private readonly RaycastHit[] hits = new RaycastHit[16];
        private Rigidbody body;
        private Collider[] ownColliders;
        private Vector3 velocity;
        private Vector3 knock;
        private Vector3 home;
        private Quaternion homeRotation;
        private float stunnedUntil = -1f;
        private Renderer[] renderers;
        private Collider[] colliders;

        public string ScanName => elite ? EliteName : displayName;
        /// <summary>A stronger one of its kind (Phase 33.4). The next one to swim in at its post is ordinary again.</summary>
        public bool IsElite => elite;
        protected virtual string EliteName => displayName;
        public EncyclopediaEntry Entry => entry;
        public Mode State { get; private set; }
        /// <summary>0..1: how sure it is that it saw you. At 1 it chases.</summary>
        public float Awareness { get; protected set; }
        public bool SeesPlayer { get; private set; }
        public Zone Zone { get; private set; }
        public Vector3 Interest { get; protected set; }
        public float ModeTime { get; private set; }
        public float SightRange => sightRange * Boost;
        public float SightHalfAngle => sightHalfAngle;
        public float BodyRadius => bodyRadius;

        private Renderer[] shown;

        /// <summary>
        /// A cell the camera is inside of isn't drawn: from in there its ink line fills the whole screen. The camera calls this
        /// every frame with where it is.
        /// </summary>
        public static void KeepClearOf(Vector3 eye)
        {
            foreach (ImmuneAgent a in All)
            {
                if (a == null) continue;
                float reach = a.bodyRadius * 1.15f + (a.shown != null ? 0.35f : 0.2f);
                bool inside = (a.transform.position - eye).sqrMagnitude < reach * reach;
                if (inside == (a.shown != null)) continue;
                Renderer[] looks = inside ? a.GetComponentsInChildren<Renderer>(true) : a.shown;
                foreach (Renderer r in looks) if (r != null) r.forceRenderingOff = inside;
                a.shown = inside ? looks : null;
            }
        }
        /// <summary>
        /// Damage it takes to pop. Doubled in Phase 33.1, so a whole chain fits in a fight: the hits come about twice as
        /// fast as before, so a fight lasts about as long.
        /// </summary>
        public int MaxHealth => elite ? EliteMath.Health(OrdinaryHealth) : OrdinaryHealth;
        private int OrdinaryHealth => (toughness > 0 ? toughness : DefaultToughness) + (this is Boss ? 0 : 2 * RoundMath.ExtraHits(RoundMath.Round));
        public int Health { get; private set; }
        /// <summary>Dizzy from a ram: it can't see, move by itself or swallow.</summary>
        public bool IsStunned => Time.time < stunnedUntil;
        /// <summary>Popped and gone until a new one swims in.</summary>
        public bool IsPopped { get; private set; }
        public float PoppedAt { get; private set; } = -100f;
        public float LastHitAt { get; private set; } = -100f;
        /// <summary>The last ram landed on the open weak spot.</summary>
        public bool LastHitWeakSpot { get; private set; }
        public float ReturnTime => returnTime;
        /// <summary>Somewhere you can aim at and ram.</summary>
        public bool CanBeHit => isActiveAndEnabled && !IsPopped;
        protected virtual int DefaultToughness => 6;
        /// <summary>Exp its first pop at this post pays (GDD 6.11); later pops pay less.</summary>
        public virtual int ExpWorth => 10;
        /// <summary>What it pays as it is now: an elite pays more.</summary>
        public int Worth => elite ? ExpWorth * EliteMath.Exp : ExpWorth;
        /// <summary>Times it's been popped at this post this visit (counting the pop just now).</summary>
        public int TimesPopped { get; private set; }
        /// <summary>Touching it gets you swallowed whole (and you have to break out), not just knocked away.</summary>
        public virtual bool SwallowsWhole => false;
        /// <summary>The sound it makes when it notices something (Phase 21.4).</summary>
        public virtual Sfx NoticeSound => Sfx.Notice;
        /// <summary>You're inside it, struggling.</summary>
        public bool IsHolding => State == Mode.Hold;
        /// <summary>After you, or attacking you right now.</summary>
        public bool IsHunting => State == Mode.Chase || State == Mode.Windup || State == Mode.Lunge;
        /// <summary>In a fight with you: hunting you, getting over an attack, holding you, or dizzy from your ram.</summary>
        public bool IsAfterYou => IsHunting || IsRecovering || IsHolding || IsStunned;
        /// <summary>What it has its eye on (and its arms out for), or null when it's only drifting about. Looks only.</summary>
        public virtual Vector3? Prey
        {
            get
            {
                ImmuneTarget player = ImmuneTarget.Current;
                if (player != null && (SeesPlayer || IsHunting)) return player.transform.position;
                return State is Mode.Investigate or Mode.Suspicious ? Interest : (Vector3?)null;
            }
        }
        /// <summary>Its weak spot is showing: rams do <see cref="WeakSpotMultiplier"/> times the damage.</summary>
        public virtual bool WeakSpotOpen => false;
        public virtual int WeakSpotMultiplier => 2;
        /// <summary>Only a hit on the open weak spot hurts it (the dust keeper); anywhere else does nothing.</summary>
        protected virtual bool OnlyWeakSpotHurts => false;
        /// <summary>Share of a ram's shove it feels (a giant barely moves).</summary>
        protected virtual float KnockShare => 1f;
        /// <summary>Share of a ram's daze it feels: at 0 a ram never dazes it, so it can't break off what it's doing.</summary>
        protected virtual float StunShare => 1f;
        /// <summary>
        /// One of its attacks is about to land on someone at <paramref name="at"/>: a dash now is a perfect dodge.
        /// </summary>
        public virtual bool ThreatensPerfectDodge(Vector3 at) => false;
        /// <summary>Warning that a line attack is coming: the yellow glow, the shake and the aiming line.</summary>
        public bool IsWarning => State == Mode.Windup;
        /// <summary>Going through with the attack, along the line.</summary>
        public bool IsStriking => State == Mode.Lunge;
        /// <summary>Getting over the attack, open to a hit.</summary>
        public bool IsRecovering => State == Mode.Stall;
        /// <summary>0..1 through the warning.</summary>
        public virtual float WarnProgress => 0f;
        /// <summary>The aiming line no longer follows you: it's set where the attack will go.</summary>
        public virtual bool AimLocked => false;
        /// <summary>Where the line attack will go (and is going).</summary>
        public virtual Vector3 AttackDirection => Forward;
        /// <summary>How far the line attack reaches, m.</summary>
        public virtual float AttackLength => 0f;
        /// <summary>How thick its aiming line is drawn, m (thicker once set).</summary>
        public virtual float AimLineWidth => AimLocked ? 0.22f : 0.1f;
        /// <summary>How much bigger its body is drawn right now (the dust keeper drawing breath). 1 = its usual size.</summary>
        public virtual float LookSwell => 1f;

        /// <summary>You broke its chain of attacks with a perfect dodge or a block, so it's open for longer.</summary>
        public bool ChainBroken { get; private set; }
        public float ChainBrokenAt { get; private set; } = -100f;
        /// <summary>Its attack is a chain that a perfect dodge or a block breaks (bosses keep to their own rules).</summary>
        protected virtual bool HasChain => false;

        // ---- Taking turns (Phase 33.3) ----

        private float askedAt = -100f;
        /// <summary>When its last attack ended: whoever has waited longest goes next.</summary>
        public float LastTurnAt { get; private set; } = -100f;
        /// <summary>Close, after you, and waiting for its turn to attack.</summary>
        public bool IsWaiting => State == Mode.Chase && !IsStunned && Time.time - askedAt < 0.2f;

        /// <summary>It's ready to attack the player: true if it's its turn, false if it has to wait.</summary>
        protected bool AskTurn(ImmuneTarget player)
        {
            if (FightTurns.Mine(this, player.transform.position)) return true;
            askedAt = Time.time;
            return false;
        }

        /// <summary>Waiting: it circles to its place round you, eyes on you.</summary>
        protected void Flank(ImmuneTarget player, float speed, float dt)
        {
            Vector3 you = player.transform.position;
            MoveToward(FightTurns.WaitAt(this, you), speed, dt, 1.5f);
            Face(you - transform.position, dt, 14f);
        }

        /// <summary>A cell's chain of attacks was broken.</summary>
        public static event System.Action<ImmuneAgent> AnyChainBroken;
        /// <summary>A cell was rammed: the cell, the damage.</summary>
        public static event System.Action<ImmuneAgent, int> AnyHit;
        public static event System.Action<ImmuneAgent> AnyPopped;
        /// <summary>They notice you sooner while the host sleeps (31.1), but they're no faster.</summary>
        private static float NoticeBoost => BodyClock.Current != null ? BodyClock.Current.NoticeBoost : 1f;
        protected float Boost => (1f + alertBoost * (Zone != null ? Zone.Alert : 0f)) * (BodyClock.Current != null ? BodyClock.Current.AgentBoost : 1f);
        protected Vector3 Forward => transform.forward;
        /// <summary>Whether it bothers with you at all: noticing you, chasing you, catching you on contact.</summary>
        protected virtual bool CaresAboutPlayer => true;
        /// <summary>It's on the lookout for you (a T cell isn't while your spike is fresh): slipping past it counts.</summary>
        public bool WatchesForYou => CaresAboutPlayer;
        protected Vector3 Velocity => velocity;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            AnyHit = null;
            AnyPopped = null;
            AnyChainBroken = null;
        }

        public void ConfigureBase(string scanName, EncyclopediaEntry notebook, float radius)
        {
            displayName = scanName;
            entry = notebook;
            bodyRadius = radius;
        }

        /// <summary>Tuning and tests: how many ram hits it takes to pop, and how long until a new one swims in.</summary>
        public void ConfigureFight(int hitsToPop, float returnSeconds)
        {
            toughness = Mathf.Max(1, hitsToPop);
            returnTime = Mathf.Max(0f, returnSeconds);
            Health = MaxHealth;
        }

        /// <summary>Turn it into an elite, or back into an ordinary one. It's at full health after.</summary>
        public void MakeElite(bool on)
        {
            if (on == elite || this is Boss) return;
            elite = on;
            float k = on ? EliteMath.Size : 1f / EliteMath.Size;
            transform.localScale *= k;
            bodyRadius *= k;
            Health = MaxHealth;
        }

        /// <summary>Only here to practise on: popping it pays no exp and no coins (Phase 39).</summary>
        public bool PaysNothing { get; set; }

        /// <summary>A copy starts ordinary, in view and at full health, whatever the one it was copied from was up to.</summary>
        public void StartFresh()
        {
            MakeElite(false);
            Health = MaxHealth;
            SetShown(true);
        }

        /// <summary>Told where you are: it comes to look, and is nearly sure already. Not if it's busy with you or getting over something.</summary>
        public void SendAfter(Vector3 at)
        {
            if (!CanBeHit || IsAfterYou || State is Mode.Digest or Mode.Rest) return;
            Interest = at;
            Awareness = Mathf.Max(Awareness, 0.8f);
            SetMode(Mode.Investigate);
            RestartMode();
        }

        protected virtual void Awake()
        {
            Encyclopedia.Register(entry);
            body = GetComponent<Rigidbody>();
            body.isKinematic = true;
            ownColliders = GetComponentsInChildren<Collider>();
            colliders = ownColliders;
            renderers = GetComponentsInChildren<Renderer>();
            Health = MaxHealth;
        }

        protected virtual void Start()
        {
            Zone = Zone.At(transform.position);
            home = transform.position;
            homeRotation = transform.rotation;
        }

        protected virtual void OnEnable()
        {
            All.Add(this);
            NoiseEvents.Heard += OnNoise;
        }

        protected virtual void OnDisable()
        {
            All.Remove(this);
            NoiseEvents.Heard -= OnNoise;
            EndScrape();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (Zone == null) Zone = Zone.At(transform.position);
            if (IsPopped)
            {
                if (Time.time - PoppedAt >= returnTime) Return();
                return;
            }
            if (knock.sqrMagnitude > 0.01f)
            {
                Slide(knock * dt);
                knock = Vector3.Lerp(knock, Vector3.zero, 1f - Mathf.Exp(-5f * dt));
            }
            if (IsStunned)
            {
                // Dizzy: a slow spin, eyes off you.
                transform.Rotate(0f, 240f * dt, 0f, Space.World);
                SeesPlayer = false;
                return;
            }
            if (stunnedUntil > 0f) WakeFromStun();
            ModeTime += dt;
            Perceive(dt);
            Think(dt);
        }

        /// <summary>
        /// Rammed by the player from <paramref name="from"/>: loses <paramref name="damage"/> health, is knocked away at
        /// <paramref name="knockback"/> m/s and is dizzy for <paramref name="stun"/> seconds. At no health it pops.
        /// An elite only budges for a <paramref name="heavy"/> hit, or while its weak spot is open.
        /// </summary>
        public void TakeRam(int damage, Vector3 from, float knockback, float stun, bool heavy = true)
        {
            if (!CanBeHit) return;
            if (OnlyWeakSpotHurts && !WeakSpotOpen) damage = 0;
            if (WeakSpotOpen) damage *= WeakSpotMultiplier;
            LastHitWeakSpot = WeakSpotOpen;
            bool braced = EliteMath.Braces(elite, heavy, WeakSpotOpen);
            Health = Mathf.Max(0, Health - Mathf.Max(0, damage));
            LastHitAt = Time.time;
            Vector3 away = transform.position - from;
            if (away.sqrMagnitude < 1e-4f) away = -Forward;
            knock = away.normalized * knockback * KnockShare * (braced ? EliteMath.LightPush : 1f);
            velocity = Vector3.zero;
            if (!braced && stun * StunShare > 0f) stunnedUntil = Mathf.Max(stunnedUntil, Time.time + stun * StunShare);
            Interest = from;
            // Knocked off a colony it was scraping: the colony keeps its size.
            if (State == Mode.Scrape) SetMode(Mode.Search);
            AnyHit?.Invoke(this, damage);
            OnRammed();
            if (Health <= 0) Pop();
        }

        /// <summary>Leave it dizzy for <paramref name="seconds"/> without a hit (a popped decoy, a sticky shield). An elite shakes it off.</summary>
        public void Daze(float seconds)
        {
            if (!CanBeHit || elite || seconds * StunShare <= 0f) return;
            stunnedUntil = Mathf.Max(stunnedUntil, Time.time + seconds * StunShare);
            velocity = Vector3.zero;
            if (State == Mode.Scrape) SetMode(Mode.Search);
        }

        /// <summary>Poison eats <paramref name="damage"/> of its health where it is. It does nothing to what only its weak spot can hurt.</summary>
        public void Poison(int damage)
        {
            if (!CanBeHit || OnlyWeakSpotHurts || damage <= 0) return;
            Health = Mathf.Max(0, Health - damage);
            AnyHit?.Invoke(this, damage);
            if (Health <= 0) Pop();
        }

        /// <summary>
        /// One of your copies attacking from <paramref name="from"/> reached it. Return true if this cell dealt with it
        /// itself (the dust keeper is distracted, not hurt); false and the copy rams it like a tiny you.
        /// </summary>
        public virtual bool TakeCopyHit(Vector3 from) => false;

        /// <summary>A perfect dodge or a block, while it warns or strikes: what's left of its chain never comes.</summary>
        public void BreakChain()
        {
            if (!HasChain || ChainBroken || IsPopped || !(IsWarning || IsStriking)) return;
            ChainBroken = true;
            ChainBrokenAt = Time.time;
            AnyChainBroken?.Invoke(this);
        }

        /// <summary>A fresh chain begins.</summary>
        protected void BeginChain() => ChainBroken = false;

        /// <summary>
        /// One strike of its chain at the player: true if it landed. A block breaks the chain. Once the chain is broken
        /// nothing more of it can land, so a perfect dodge always gets you clear.
        /// </summary>
        protected bool ChainStrike(ImmuneTarget player, int damage, float push)
        {
            if (ChainBroken) return false;
            if (player.Strike(damage, ScanName, transform.position, push)) return true;
            if (JustBlockedBy(player)) BreakChain();
            return false;
        }

        /// <summary>The player's shield stopped something this very frame.</summary>
        protected static bool JustBlockedBy(ImmuneTarget player) => player != null && player.LastBlockedAt >= Time.time;

        /// <summary>A ram just landed on it (it's already dizzy).</summary>
        protected virtual void OnRammed() { }

        /// <summary>Set its health directly (a boss healing, or being weakened). At 0 it pops.</summary>
        protected void SetHealth(int health)
        {
            if (IsPopped) return;
            Health = Mathf.Clamp(health, 0, MaxHealth);
            if (Health <= 0) Pop();
        }

        /// <summary>Out of the fight: it bursts like a bubble and drifts off. A new one swims in later.</summary>
        public void Pop()
        {
            if (IsPopped) return;
            IsPopped = true;
            TimesPopped++;
            PoppedAt = Time.time;
            Health = 0;
            stunnedUntil = -1f;
            knock = velocity = Vector3.zero;
            Awareness = 0f;
            SeesPlayer = false;
            SetMode(Mode.Patrol);
            SetShown(false);
            Sound.PlayNear(Sfx.Pop, transform.position, 0.7f, 35f);
            NoiseEvents.Emit(transform.position, NoiseEvents.Popped);
            AnyPopped?.Invoke(this);
        }

        /// <summary>A new one arrives at the post the popped one held, calm and at full health.</summary>
        public void Return()
        {
            IsPopped = false;
            MakeElite(false);
            Health = MaxHealth;
            transform.SetPositionAndRotation(home, homeRotation);
            Awareness = 0f;
            SetMode(Mode.Patrol);
            RestartMode();
            SetShown(true);
        }

        private void WakeFromStun()
        {
            stunnedUntil = -1f;
            // It knows exactly who did that.
            ImmuneTarget player = ImmuneTarget.Current;
            if (player != null && player.Visibility > 0f)
            {
                Awareness = 1f;
                Interest = player.transform.position;
                SetMode(Mode.Chase);
            }
            else SetMode(Mode.Search);
        }

        private void SetShown(bool shown)
        {
            if (renderers != null) foreach (Renderer r in renderers) if (r != null) r.enabled = shown;
            if (colliders != null) foreach (Collider c in colliders) if (c != null) c.enabled = shown;
        }

        /// <summary>Decide and move. Called every frame after the senses update.</summary>
        protected abstract void Think(float dt);

        protected void SetMode(Mode mode)
        {
            if (mode == State) return;
            Mode was = State;
            if (was == Mode.Scrape) EndScrape();
            State = mode;
            ModeTime = 0f;
            if (was is Mode.Windup or Mode.Lunge or Mode.Hold && mode is not (Mode.Windup or Mode.Lunge or Mode.Hold)) LastTurnAt = Time.time;
            if (mode == Mode.Chase) Sound.PlayNear(Sfx.Spotted, transform.position, 0.6f, 30f);
            else if (mode == Mode.Suspicious && was == Mode.Patrol)
            {
                // Each kind's own "hm?", over the shared one, so you can tell who noticed you without looking.
                Sound.PlayNear(Sfx.Notice, transform.position, 0.3f, 25f);
                if (NoticeSound != Sfx.Notice) Sound.PlayNear(NoticeSound, transform.position, 0.6f, 35f);
            }
        }

        protected void RestartMode() => ModeTime = 0f;

        private void Perceive(float dt)
        {
            ImmuneTarget player = ImmuneTarget.Current;
            SeesPlayer = player != null && CanSee(player);
            if (SeesPlayer && CaresAboutPlayer)
            {
                float d = Vector3.Distance(transform.position, player.transform.position);
                Awareness = Mathf.Min(1f, Awareness + Perception.NoticeRate(d, SightRange, noticeTime / (Boost * NoticeBoost), player.Visibility) * DifficultyMath.Notice(GameSettings.Difficulty) * RoundMath.Notice(RoundMath.Round) * dt);
                Interest = player.transform.position;
                if (State == Mode.Chase && Zone != null) Zone.ReportSeen();
            }
            else if (State != Mode.Chase)
            {
                Awareness = Mathf.Max(0f, Awareness - dt / (noticeTime * 4f));
            }
        }

        /// <summary>In the cone, in range, a clear line, and the player isn't hidden.</summary>
        public bool CanSee(ImmuneTarget player)
        {
            if (player.Visibility <= 0f) return false;
            Vector3 eye = transform.position, at = player.transform.position;
            if (!Perception.InCone(eye, Forward, at, SightRange, sightHalfAngle)) return false;
            return ClearLine(eye, at, player.GetComponent<Rigidbody>());
        }

        /// <summary>Nothing solid between, skipping this cell's own body and the target's.</summary>
        protected bool ClearLine(Vector3 from, Vector3 to, Rigidbody targetBody)
        {
            Vector3 d = to - from;
            float len = d.magnitude;
            if (len < 1e-3f) return true;
            int n = Physics.RaycastNonAlloc(from, d / len, hits, len, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                if (IsOwn(hits[i].collider)) continue;
                if (targetBody != null && hits[i].rigidbody == targetBody) continue;
                return false;
            }
            return true;
        }

        private void OnNoise(Noise noise)
        {
            if (State == Mode.Chase || State == Mode.Digest || State == Mode.Windup || State == Mode.Lunge || State == Mode.Stall || State == Mode.Hold) return;
            if (IsPopped || IsStunned) return;
            if ((noise.Position - transform.position).sqrMagnitude > Sq(noise.Radius * hearing * Boost)) return;
            Interest = noise.Position;
            Awareness = Mathf.Max(Awareness, 0.35f);
            SetMode(Mode.Investigate);
        }

        /// <summary>
        /// Swallow any copies in reach, and catch the player if they're touching: a cell that <see cref="SwallowsWhole"/>
        /// takes you inside and holds you while you struggle; any other knocks <see cref="contactDamage"/> plates off
        /// and shoves you away. Returns true if the player was caught.
        /// </summary>
        protected bool TryCatch(float extraReach = 0.2f)
        {
            SwarmController swarm = SwarmController.Current;
            int decoysEaten = 0;
            if (swarm != null && swarm.EatWithin(transform.position, bodyRadius + 0.2f + extraReach, out decoysEaten) > 0)
            {
                Sound.PlayNear(Sfx.Swallowed, transform.position, 0.35f);
                OnAteCopies();
            }
            // Popping decoys: it goes off inside.
            if (decoysEaten > 0 && Progression.Genome.DecoyDaze > 0f)
            {
                Daze(Progression.Genome.DecoyDaze);
                return false;
            }
            ImmuneTarget player = ImmuneTarget.Current;
            if (player == null || !player.CanBeCaught || !CaresAboutPlayer) return false;
            if ((player.transform.position - transform.position).sqrMagnitude > Sq(bodyRadius + player.Radius + extraReach)) return false;
            if (SwallowsWhole)
            {
                if (!player.Swallow(this)) return false;
                Sound.Play(Sfx.Swallowed, 0.8f);
                Awareness = 0f;
                velocity = knock = Vector3.zero;
                SetMode(Mode.Hold);
                return true;
            }
            int pops = player.Pops;
            if (!player.Strike(contactDamage, ScanName, transform.position, contactPush)) return false;
            Sound.Play(Sfx.Hurt, 0.7f);
            Awareness = 0f;
            // That popped you: the zone has calmed and this cell is already back on its patrol.
            if (player.Pops == pops) OnCaughtPlayer();
            return true;
        }

        /// <summary>
        /// You burst out of it in <paramref name="outward"/>: it reels the other way, dizzy for <paramref name="stun"/>
        /// seconds, like after a ram (but it loses no health).
        /// </summary>
        public void BrokenOutOf(Vector3 outward, float stun)
        {
            if (State == Mode.Hold) SetMode(Mode.Search);
            velocity = Vector3.zero;
            knock = -outward.normalized * 3f;
            stunnedUntil = Mathf.Max(stunnedUntil, Time.time + stun);
        }

        /// <summary>You didn't get out in time: it spits you out and settles down for a moment.</summary>
        public void SpatOut()
        {
            if (State == Mode.Hold) OnCaughtPlayer();
        }

        /// <summary>You left it some other way (a teleport, being popped): it stops holding and looks around.</summary>
        public void LostHold()
        {
            if (State == Mode.Hold) SetMode(Mode.Search);
        }

        /// <summary>The zone calmed down (you were popped): forget you and go back to the patrol.</summary>
        public void ReturnToPatrol()
        {
            if (IsPopped) return;
            stunnedUntil = -1f;
            knock = Vector3.zero;
            Awareness = 0f;
            SetMode(Mode.Patrol);
        }

        protected virtual void OnAteCopies() { }
        protected virtual void OnCaughtPlayer() => SetMode(Mode.Rest);

        /// <summary>Steer toward a point at up to <paramref name="speed"/> (boosted by the alert), sliding along walls.</summary>
        protected void MoveToward(Vector3 target, float speed, float dt, float arriveDistance = 1f)
        {
            Vector3 to = target - transform.position;
            float d = to.magnitude;
            float s = speed * Boost * DifficultyMath.Speed(GameSettings.Difficulty) * Mathf.Clamp01(d / Mathf.Max(0.01f, arriveDistance));
            Vector3 want = d > 1e-3f ? to / d * s : Vector3.zero;
            velocity = Vector3.Lerp(velocity, want, 1f - Mathf.Exp(-3f * dt));
            Slide(velocity * dt);
            if (want.sqrMagnitude > 0.01f) Face(want, dt);
        }

        protected void Stop(float dt) => velocity = Vector3.Lerp(velocity, Vector3.zero, 1f - Mathf.Exp(-4f * dt));

        protected void Face(Vector3 direction, float dt, float sharpness = -1f)
        {
            if (direction.sqrMagnitude < 1e-6f) return;
            Quaternion want = Quaternion.LookRotation(direction.normalized, Vector3.up);
            float k = sharpness > 0f ? sharpness : turnSharpness;
            transform.rotation = Quaternion.Slerp(transform.rotation, want, 1f - Mathf.Exp(-k * dt));
        }

        /// <summary>Move by <paramref name="delta"/> without passing through walls. Returns how far it really went.</summary>
        protected float SlideBy(Vector3 delta)
        {
            Vector3 was = transform.position;
            Slide(delta);
            return Vector3.Distance(was, transform.position);
        }

        private void Slide(Vector3 delta)
        {
            Vector3 pos = transform.position;
            for (int pass = 0; pass < 2; pass++)
            {
                float d = delta.magnitude;
                if (d < 1e-5f) break;
                Vector3 dir = delta / d;
                int n = Physics.SphereCastNonAlloc(pos, bodyRadius * 0.9f, dir, hits, d, ~0, QueryTriggerInteraction.Ignore);
                float allowed = d;
                Vector3 normal = Vector3.zero;
                for (int i = 0; i < n; i++)
                {
                    if (hits[i].distance <= 0f || IsOwn(hits[i].collider)) continue;
                    if (hits[i].rigidbody != null && hits[i].rigidbody.GetComponent<ImmuneTarget>() != null) continue;
                    if (hits[i].distance < allowed) { allowed = hits[i].distance; normal = hits[i].normal; }
                }
                if (normal == Vector3.zero) { pos += delta; break; }
                pos += dir * Mathf.Max(0f, allowed - 0.02f);
                delta = Vector3.ProjectOnPlane(dir * (d - allowed), normal);
                velocity = Vector3.ProjectOnPlane(velocity, normal);
            }
            transform.position = pos;
        }

        /// <summary>Put the cell somewhere at once (tests, setup).</summary>
        public void Place(Vector3 position, Vector3 facing)
        {
            transform.SetPositionAndRotation(position, Quaternion.LookRotation(facing, Vector3.up));
            velocity = knock = Vector3.zero;
        }

        private bool IsOwn(Collider c)
        {
            foreach (Collider own in ownColliders) if (own == c) return true;
            return false;
        }

        protected static float Sq(float x) => x * x;

        // ---- The bacterium's colonies (Phase 16.4, decided 2026-12-10) ----

        private Colony scraping;
        private float scrapeT;
        private float leaveColoniesUntil = -100f;

        /// <summary>The colony it's going to scrape or scraping, or null.</summary>
        public Colony Scraping => State == Mode.Scrape ? scraping : null;

        /// <summary>
        /// A colony in its view to go after: within <see cref="ColonyMath.ScrapeSight"/> (further as the zone alert
        /// rises), in its sight cone with a clear line, and no other cell already at it. Not for a while after the last.
        /// </summary>
        protected bool SpotColony(out Colony found, bool seedlingsOnly = false)
        {
            found = null;
            if (Time.time < leaveColoniesUntil || Colony.All.Count == 0) return false;
            float range = ColonyMath.ScrapeSight(Zone != null ? Zone.Alert : 0f);
            float best = range * range;
            Vector3 eye = transform.position;
            foreach (Colony c in Colony.All)
            {
                if (c.BeingScraped || (seedlingsOnly && !c.IsSeedling)) continue;
                Vector3 at = c.Door;
                float sq = (at - eye).sqrMagnitude;
                if (sq >= best) continue;
                if (!Perception.InCone(eye, Forward, at, range, sightHalfAngle) || !ClearLine(eye, at, null)) continue;
                best = sq;
                found = c;
            }
            return found != null;
        }

        /// <summary>Go and scrape <paramref name="c"/>.</summary>
        protected void BeginScrape(Colony c)
        {
            if (c == null || !c.Claim(this)) return;
            scraping = c;
            scrapeT = 0f;
            SetMode(Mode.Scrape);
        }

        /// <summary>
        /// Swim up to the colony at <paramref name="speed"/>, then scrape it for <see cref="ColonyMath.ScrapeTime"/>
        /// seconds: it goes down a size (a seedling is gone). Rammed, lashed or pulled away, the colony keeps its size.
        /// </summary>
        protected void ScrapeStep(float dt, float speed)
        {
            if (scraping == null || !scraping.isActiveAndEnabled || scraping.Scraper != this)
            {
                SetMode(Mode.Search);
                return;
            }
            Vector3 spot = scraping.transform.position + scraping.Normal * (bodyRadius + 0.3f);
            if ((spot - transform.position).sqrMagnitude > 0.7f * 0.7f && scrapeT <= 0f)
            {
                MoveToward(spot, speed, dt, 0.5f);
                // Can't get to it: give up.
                if (ModeTime > 12f) SetMode(Mode.Search);
                return;
            }
            Stop(dt);
            Face(-scraping.Normal, dt, 8f);
            scrapeT += dt;
            float scrapeTime = Lysogenic.Progression.Genome.ScrapeSeconds;
            scraping.SetScrapeProgress(this, scrapeT / scrapeTime);
            if (scrapeT < scrapeTime) return;
            Colony c = scraping;
            scraping = null;
            scrapeT = 0f;
            c.ScrapeDown(ScanName);
            leaveColoniesUntil = Time.time + ColonyMath.ScrapeRest;
            SetMode(Mode.Search);
        }

        /// <summary>A seedling colony it's touching: eaten whole. True if it ate one.</summary>
        protected bool TryEatSeedling()
        {
            if (Time.time < leaveColoniesUntil) return false;
            Colony eat = null;
            foreach (Colony c in Colony.All)
                if (c.IsSeedling && (c.transform.position - transform.position).sqrMagnitude <= Sq(bodyRadius + 1f)) { eat = c; break; }
            if (eat == null) return false;
            eat.Remove(ScanName);
            leaveColoniesUntil = Time.time + ColonyMath.ScrapeRest;
            return true;
        }

        private void EndScrape()
        {
            if (scraping != null) scraping.Release(this);
            scraping = null;
            scrapeT = 0f;
        }
    }
}
