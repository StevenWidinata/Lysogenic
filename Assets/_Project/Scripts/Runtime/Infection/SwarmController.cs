using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Immune;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Infection
{
    /// <summary>Pure maths for where copies sit around you. Unit-tested.</summary>
    public static class SwarmMath
    {
        private static readonly float GoldenAngle = Mathf.PI * (3f - Mathf.Sqrt(5f));

        /// <summary>Evenly spread direction <paramref name="index"/> of <paramref name="count"/> on a sphere, flattened a little so the cloud is wider than tall.</summary>
        public static Vector3 SlotDirection(int index, int count)
        {
            count = Mathf.Max(1, count);
            float y = 1f - (index + 0.5f) / count * 2f;
            float r = Mathf.Sqrt(Mathf.Max(0f, 1f - y * y));
            float a = GoldenAngle * index;
            return new Vector3(Mathf.Cos(a) * r, y * 0.6f, Mathf.Sin(a) * r).normalized;
        }
    }

    /// <summary>
    /// The copies a burst releases. They follow you in a loose cloud; Send (tap) throws one at whatever is in the
    /// middle of the screen, hold Send throws them all, Recall brings them back. Sent at a cell your spike fits,
    /// copies dock and infect it quietly (several at once for cells that need more virions). Sent anywhere else,
    /// they wait there: decoys for the immune system. Copies fade after a while.
    /// </summary>
    public sealed class SwarmController : MonoBehaviour
    {
        /// <summary>What one copy knocks off an immune cell: a sixth of a macrophage.</summary>
        private const int CopyDamage = 2;
        /// <summary>Attacking: the lytic storm sent it at an immune cell, which it rams and is spent on.</summary>
        public enum CopyState { Following, Travelling, Docking, Waiting, Attacking }

        private sealed class Copy
        {
            public Transform Body;
            public Vector3 Velocity;
            public CopyState State;
            public HostCell Cell;
            public Vector3 Point;
            public float Born, DockTimer;
            public int Slot;
            /// <summary>Seconds it lasts (decoys from the skill don't last long).</summary>
            public float Life;
            /// <summary>Shed by the decoys skill: it only waits to be chased, never follows you or docks.</summary>
            public bool Decoy;
            public ImmuneAgent Target;
            public float AttackUntil;
            /// <summary>What its ram knocks off, against the usual.</summary>
            public int Strength;
        }

        [SerializeField] private Transform cameraTransform;
        [SerializeField] private Material copyMaterial;
        [SerializeField] private Material spikeMaterial;
        [Tooltip("A mini virus each copy is made from (inactive, kept under the player). Empty: a grey-box ball.")]
        [SerializeField] private GameObject copyModel;
        [Tooltip("The copy model's shell, by name, for the mutation look's tint.")]
        [SerializeField] private string copyShellName = "VR_Head";
        [Tooltip("A copy's size against yours.")]
        [SerializeField] private float copyScale = 0.4f;
        [SerializeField] private int maxCopies = 30;
        [Tooltip("Seconds a copy lasts before it falls apart.")]
        [SerializeField] private float lifetime = 120f;
        [SerializeField] private float speed = 9f;
        [SerializeField] private float steerSharpness = 5f;
        [Tooltip("Seconds a copy spends docking before it gets in.")]
        [SerializeField] private float copyDockTime = 1.5f;
        [SerializeField] private float holdToSendAll = 0.35f;
        [SerializeField] private float sendRange = 40f;
        [Header("Skill and ultimate")]
        [Tooltip("Seconds a decoy from the skill lasts.")]
        [SerializeField] private float decoyLife = 15f;
        [Tooltip("How fast copies rush at immune cells in the lytic storm, times their usual speed.")]
        [SerializeField] private float attackSpeed = 1.8f;

        private readonly List<Copy> copies = new();
        /// <summary>The player's mutation look, which every copy wears too.</summary>
        private MutationLook look;
        private readonly List<Copy> stepping = new();
        private readonly RaycastHit[] hits = new RaycastHit[16];
        private InputAction send, recall;
        private DockingController docker;
        private Rigidbody ownBody;
        private float sendPressedAt;
        private bool sentAllThisPress;

        public static SwarmController Current { get; private set; }

        public int Count => copies.Count;
        public int FollowingCount => CountState(CopyState.Following);
        public int WaitingCount => CountState(CopyState.Waiting);
        public int BusyCount => CountState(CopyState.Travelling) + CountState(CopyState.Docking);
        public int AttackingCount => CountState(CopyState.Attacking);
        /// <summary>Decoys from the skill still out there.</summary>
        public int DecoyCount
        {
            get
            {
                int n = 0;
                foreach (Copy c in copies) if (c.Decoy) n++;
                return n;
            }
        }

        public void Configure(Transform cam, Material body, Material spike)
        {
            cameraTransform = cam;
            copyMaterial = body;
            spikeMaterial = spike;
        }

        /// <summary>Make copies from <paramref name="model"/>, a full-size virus kept inactive: each copy is a small clone of it.</summary>
        public void ConfigureModel(GameObject model, string shellName)
        {
            copyModel = model;
            copyShellName = shellName;
        }

        private void Awake()
        {
            send = InputSystem.actions.FindAction("Player/SwarmSend", true);
            recall = InputSystem.actions.FindAction("Player/SwarmRecall", true);
            docker = GetComponent<DockingController>();
            ownBody = GetComponent<Rigidbody>();
            look = GetComponentInChildren<MutationLook>(true);
            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void OnEnable()
        {
            Current = this;
            HostCell.BurstOpen += OnBurst;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            HostCell.BurstOpen -= OnBurst;
            foreach (Copy c in copies) if (c.Body != null) Destroy(c.Body.gameObject);
            copies.Clear();
        }

        private void OnBurst(HostCell cell, int count) => Spawn(cell.transform.position, count);

        /// <summary>Release <paramref name="count"/> copies at <paramref name="position"/>, flying outward, then following you.</summary>
        public void Spawn(Vector3 position, int count)
        {
            for (int i = 0; i < count && copies.Count < maxCopies; i++)
            {
                var copy = new Copy
                {
                    Body = MakeBody(),
                    Velocity = Random.onUnitSphere * Random.Range(4f, 7f),
                    State = CopyState.Following,
                    Born = Time.time,
                    Slot = FreeSlot(),
                    Life = lifetime,
                };
                copy.Body.position = position;
                copies.Add(copy);
            }
        }

        /// <summary>
        /// The virus's skill: shed <paramref name="count"/> short-lived decoys at <paramref name="from"/> that swim off
        /// about <paramref name="distance"/> in different directions and wait there for immune cells to chase. They
        /// don't follow you or get into cells, and don't count against your copies. Returns how many.
        /// </summary>
        public int ShedDecoys(Vector3 from, int count, float distance)
        {
            float turn = Random.value * 360f;
            for (int i = 0; i < count; i++)
            {
                Vector3 dir = Quaternion.Euler(Random.Range(-25f, 25f), turn + i * 360f / count, 0f) * Vector3.forward;
                Vector3 to = from + dir * distance;
                if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) && hit.rigidbody != ownBody)
                    to = hit.point + hit.normal * 0.6f;
                var copy = new Copy
                {
                    Body = MakeBody(),
                    Velocity = dir * speed,
                    State = CopyState.Travelling,
                    Point = to,
                    Born = Time.time,
                    Slot = FreeSlot(),
                    Life = decoyLife,
                    Decoy = true,
                };
                copy.Body.position = from;
                copies.Add(copy);
            }
            return count;
        }

        /// <summary>
        /// The lytic storm: every copy rushes the nearest immune cell within <paramref name="range"/> and rams it
        /// (1 damage each), spent as it hits. Copies with nothing to attack carry on. Returns how many went.
        /// </summary>
        public int Storm(float range, float seconds)
        {
            int n = 0;
            foreach (Copy c in copies)
            {
                ImmuneAgent t = NearestAgent(c.Body.position, range);
                if (t == null) continue;
                c.State = CopyState.Attacking;
                c.Target = t;
                c.Cell = null;
                c.AttackUntil = Time.time + seconds;
                c.Strength = Genome.StormDamage;
                n++;
            }
            return n;
        }

        /// <summary>Pack hunt: up to <paramref name="count"/> copies following you rush at <paramref name="at"/>. Returns how many went.</summary>
        public int Hunt(ImmuneAgent at, int count)
        {
            if (at == null || !at.CanBeHit) return 0;
            int n = 0;
            foreach (Copy c in new List<Copy>(NearestFollowing(at.transform.position, count)))
            {
                c.State = CopyState.Attacking;
                c.Target = at;
                c.Cell = null;
                c.AttackUntil = Time.time + 6f;
                c.Strength = 1;
                n++;
            }
            return n;
        }

        private static ImmuneAgent NearestAgent(Vector3 from, float range)
        {
            ImmuneAgent best = null;
            float bd = range * range;
            foreach (ImmuneAgent a in ImmuneAgent.All)
            {
                if (a == null || !a.CanBeHit) continue;
                float d = (a.transform.position - from).sqrMagnitude;
                if (d < bd) { bd = d; best = a; }
            }
            return best;
        }

        /// <summary>Send up to <paramref name="count"/> following copies at a cell. Returns how many went.</summary>
        public int SendTo(HostCell cell, int count)
        {
            int sent = 0;
            foreach (Copy c in NearestFollowing(cell.Receptor.position, count))
            {
                c.State = CopyState.Travelling;
                c.Cell = cell;
                sent++;
            }
            return sent;
        }

        /// <summary>Send up to <paramref name="count"/> following copies to wait at a point (decoys).</summary>
        public int SendTo(Vector3 point, int count)
        {
            int sent = 0;
            foreach (Copy c in NearestFollowing(point, count))
            {
                c.State = CopyState.Travelling;
                c.Cell = null;
                c.Point = point + Random.insideUnitSphere * 0.8f;
                sent++;
            }
            return sent;
        }

        /// <summary>All copies fall apart at once (changing zone, loading).</summary>
        public void Clear()
        {
            foreach (Copy c in copies) if (c.Body != null) Destroy(c.Body.gameObject);
            copies.Clear();
        }

        /// <summary>You travelled: the copies that follow you come along, round <paramref name="at"/>.</summary>
        public void Bring(Vector3 at)
        {
            RecallAll();
            foreach (Copy c in copies)
            {
                if (c.Decoy || c.Body == null) continue;
                c.Body.position = at + Random.insideUnitSphere * 0.8f;
                c.Velocity = Vector3.zero;
            }
        }

        public void RecallAll()
        {
            foreach (Copy c in copies)
            {
                if (c.Decoy) continue;
                c.State = CopyState.Following;
                c.Cell = null;
                c.Target = null;
                c.DockTimer = 0f;
            }
        }

        /// <summary>
        /// A cough: every copy not already docking is flung along the air and left waiting where it lands, loose but
        /// not lost (recall brings them back). Returns how many scattered.
        /// </summary>
        public int Scatter()
        {
            int n = 0;
            foreach (Copy c in copies)
            {
                if (c.State == CopyState.Docking) continue;
                Vector3 from = c.Body.position;
                Vector3 flow = FlowField.Sample(from);
                Vector3 dir = flow.sqrMagnitude > 0.01f ? flow.normalized : Random.onUnitSphere;
                dir = (dir + Random.insideUnitSphere * 0.45f).normalized;
                Vector3 to = from + dir * Random.Range(4f, 9f);
                if (Physics.Linecast(from, to, out RaycastHit hit, ~0, QueryTriggerInteraction.Ignore) && hit.rigidbody != ownBody)
                    to = hit.point + hit.normal * 0.6f;
                c.State = CopyState.Waiting;
                c.Cell = null;
                c.DockTimer = 0f;
                c.Point = to;
                c.Velocity = dir * 12f;
                n++;
            }
            return n;
        }

        public int CountFollowingNear(Vector3 position, float radius)
        {
            int n = 0;
            float r2 = radius * radius;
            foreach (Copy c in copies)
                if (c.State == CopyState.Following && (c.Body.position - position).sqrMagnitude <= r2) n++;
            return n;
        }

        /// <summary>Use up following copies near a cell: they went in with you.</summary>
        public void Consume(Vector3 near, int count)
        {
            foreach (Copy c in NearestFollowing(near, count)) Remove(c);
        }

        /// <summary>The nearest copy to <paramref name="from"/> within <paramref name="range"/>. Waiting decoys count double as close: they sit still and stand out.</summary>
        public bool NearestCopy(Vector3 from, float range, out Vector3 position, bool waitingOnly = false)
        {
            position = default;
            float best = float.MaxValue, r2 = range * range;
            foreach (Copy c in copies)
            {
                if (waitingOnly && c.State != CopyState.Waiting) continue;
                float d2 = (c.Body.position - from).sqrMagnitude;
                if (d2 > r2) continue;
                float score = c.State == CopyState.Waiting ? d2 * 0.25f : d2;
                if (score < best) { best = score; position = c.Body.position; }
            }
            return best < float.MaxValue;
        }

        /// <summary>An immune cell swallows every copy within <paramref name="radius"/> (not ones attacking it). Returns how many.</summary>
        public int EatWithin(Vector3 at, float radius) => EatWithin(at, radius, out _);

        /// <summary>The same, and how many of them were decoys from your skill.</summary>
        public int EatWithin(Vector3 at, float radius, out int decoysEaten)
        {
            int n = 0;
            decoysEaten = 0;
            float r2 = radius * radius;
            for (int i = copies.Count - 1; i >= 0; i--)
            {
                // Copies charging in the lytic storm hit before they can be eaten.
                if (copies[i].State == CopyState.Attacking) continue;
                if ((copies[i].Body.position - at).sqrMagnitude > r2) continue;
                if (copies[i].Decoy) decoysEaten++;
                Remove(copies[i]);
                n++;
            }
            return n;
        }

        /// <summary>Where copies are waiting as decoys (for the immune system to go after).</summary>
        public void DecoyPositions(List<Vector3> into)
        {
            into.Clear();
            foreach (Copy c in copies) if (c.State == CopyState.Waiting) into.Add(c.Body.position);
        }

        private void Update()
        {
            HandleInput();
            float dt = Time.deltaTime;
            // Step a snapshot: copies going into a cell together remove each other.
            stepping.Clear();
            stepping.AddRange(copies);
            foreach (Copy c in stepping)
            {
                if (!copies.Contains(c)) continue;
                float age = Time.time - c.Born;
                if (age > c.Life) { Remove(c); continue; }
                if (!Step(c, dt)) continue;
                // Shrink away over the last few seconds of life.
                float fade = Mathf.Clamp01((c.Life - age) / 4f);
                c.Body.localScale = Vector3.one * Mathf.Lerp(0.15f, 1f, fade);
            }
        }

        private void HandleInput()
        {
            bool busy = docker != null && docker.State != DockingController.Phase.None;
            if (recall.WasPressedThisFrame()) RecallAll();
            if (busy || FollowingCount == 0) { sentAllThisPress = true; return; }

            if (send.WasPressedThisFrame())
            {
                sendPressedAt = Time.time;
                sentAllThisPress = false;
            }
            if (send.IsPressed() && !sentAllThisPress && Time.time - sendPressedAt >= holdToSendAll)
            {
                SendAtAim(FollowingCount);
                sentAllThisPress = true;
            }
            if (send.WasReleasedThisFrame() && !sentAllThisPress) SendAtAim(1);
        }

        private void SendAtAim(int count)
        {
            if (cameraTransform == null) return;
            Vector3 origin = cameraTransform.position, dir = cameraTransform.forward;
            int n = Physics.RaycastNonAlloc(origin, dir, hits, sendRange, ~0, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            RaycastHit hit = default;
            for (int i = 0; i < n; i++)
            {
                if (ownBody != null && hits[i].rigidbody == ownBody) continue;
                if (hits[i].distance < best) { best = hits[i].distance; hit = hits[i]; }
            }

            int sent;
            HostCell cell = best < float.MaxValue ? hit.collider.GetComponentInParent<HostCell>() : null;
            if (cell != null && CanInfect(cell)) sent = SendTo(cell, count);
            else if (best < float.MaxValue) sent = SendTo(hit.point + hit.normal * 0.8f, count);
            else sent = SendTo(origin + dir * sendRange * 0.5f, count);
            if (sent > 0) Sound.Play(Sfx.Send, 0.4f);
        }

        private bool CanInfect(HostCell cell)
        {
            ReceptorShape spike = docker != null ? docker.Spike : ReceptorShape.Wedge;
            return cell.State == HostCell.CellState.Healthy && Encyclopedia.IsKnown(cell.Entry) && ReceptorMath.Fits(spike, cell.Type.receptor);
        }

        /// <summary>Moves one copy. Returns false if it was used up or removed.</summary>
        private bool Step(Copy c, float dt)
        {
            Vector3 target;
            switch (c.State)
            {
                case CopyState.Following:
                    float spin = Time.time * 25f + c.Slot * 3f;
                    Vector3 slot = Quaternion.Euler(0f, spin, 0f) * SwarmMath.SlotDirection(c.Slot, maxCopies);
                    float radius = 1.5f + 0.3f * (c.Slot % 3);
                    target = transform.position + slot * radius + Vector3.up * (0.2f * Mathf.Sin(Time.time * 2f + c.Slot));
                    break;
                case CopyState.Travelling:
                    if (c.Cell != null && !CanInfect(c.Cell)) { c.State = CopyState.Following; c.Cell = null; return true; }
                    target = c.Cell != null ? DockSpot(c) : c.Point;
                    if ((target - c.Body.position).sqrMagnitude < 0.25f)
                    {
                        c.State = c.Cell != null ? CopyState.Docking : CopyState.Waiting;
                        c.DockTimer = 0f;
                    }
                    break;
                case CopyState.Docking:
                    if (c.Cell == null || c.Cell.State != HostCell.CellState.Healthy)
                    {
                        c.State = CopyState.Following;
                        c.Cell = null;
                        return true;
                    }
                    target = DockSpot(c);
                    c.DockTimer += dt;
                    if (c.DockTimer >= copyDockTime * Genome.CopyDockTime && TryEnter(c)) return false;
                    break;
                case CopyState.Attacking:
                    if (c.Target == null || !c.Target.CanBeHit) c.Target = NearestAgent(c.Body.position, 25f);
                    if (c.Target == null || Time.time > c.AttackUntil)
                    {
                        c.State = CopyState.Following;
                        c.Target = null;
                        return true;
                    }
                    target = c.Target.transform.position;
                    if ((target - c.Body.position).sqrMagnitude <= Sq(c.Target.BodyRadius + 0.6f))
                    {
                        // The dust keeper is distracted by copies rather than hurt (17.4).
                        if (!c.Target.TakeCopyHit(c.Body.position)) c.Target.TakeRam(CopyDamage * Mathf.Max(1, c.Strength), c.Body.position, 4f, 0.8f, heavy: false);
                        Sound.PlayNear(Sfx.Hit, c.Body.position, 0.3f);
                        Remove(c);
                        return false;
                    }
                    break;
                default:
                    target = c.Point;
                    break;
            }

            float top = c.State == CopyState.Attacking ? speed * attackSpeed : speed;
            Vector3 want = Vector3.ClampMagnitude((target - c.Body.position) * 3f, top);
            c.Velocity = Vector3.Lerp(c.Velocity, want, 1f - Mathf.Exp(-steerSharpness * dt));
            Move(c, c.Velocity * dt);
            if (c.Velocity.sqrMagnitude > 0.05f) c.Body.rotation = Quaternion.LookRotation(c.Velocity);
            return true;
        }

        /// <summary>Copies docked on a cell that have waited long enough go in together, if there are enough of them.</summary>
        private bool TryEnter(Copy entering)
        {
            HostCell cell = entering.Cell;
            var ready = new List<Copy> { entering };
            foreach (Copy o in copies)
                if (o != entering && o.State == CopyState.Docking && o.Cell == cell && o.DockTimer >= copyDockTime * Genome.CopyDockTime) ready.Add(o);
            if (ready.Count < cell.VirionsNeeded || !cell.InfectBySwarm(docker != null ? docker.Spike : ReceptorShape.Wedge)) return false;

            for (int i = 0; i < cell.VirionsNeeded; i++) Remove(ready[i]);
            Sound.PlayNear(Sfx.Enter, cell.transform.position, 0.5f);
            return true;
        }

        /// <summary>Copies crowd round the receptor, each in its own spot.</summary>
        private static Vector3 DockSpot(Copy c)
        {
            Transform r = c.Cell.Receptor;
            float a = c.Slot * 2.4f;
            return r.position + r.forward * 0.45f + (r.right * Mathf.Cos(a) + r.up * Mathf.Sin(a)) * 0.45f;
        }

        private void Move(Copy c, Vector3 delta)
        {
            float d = delta.magnitude;
            if (d < 1e-5f) return;
            Vector3 dir = delta / d;
            int n = Physics.SphereCastNonAlloc(c.Body.position, 0.18f, dir, hits, d, ~0, QueryTriggerInteraction.Ignore);
            float allowed = d;
            Vector3 normal = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                if (hits[i].distance <= 0f || (ownBody != null && hits[i].rigidbody == ownBody)) continue;
                if (hits[i].distance < allowed) { allowed = hits[i].distance; normal = hits[i].normal; }
            }
            bool blocked = normal != Vector3.zero;
            // Keep a 1 cm gap only when something is actually in the way (at high frame rates a step is under 1 cm).
            c.Body.position += dir * (blocked ? Mathf.Max(0f, allowed - 0.01f) : d);
            if (blocked) c.Velocity = Vector3.ProjectOnPlane(c.Velocity, normal);
        }

        private IEnumerable<Copy> NearestFollowing(Vector3 position, int count)
        {
            var pool = new List<Copy>();
            foreach (Copy c in copies) if (c.State == CopyState.Following) pool.Add(c);
            pool.Sort((a, b) => (a.Body.position - position).sqrMagnitude.CompareTo((b.Body.position - position).sqrMagnitude));
            for (int i = 0; i < pool.Count && i < count; i++) yield return pool[i];
        }

        private static float Sq(float x) => x * x;

        private int CountState(CopyState state)
        {
            int n = 0;
            foreach (Copy c in copies) if (c.State == state) n++;
            return n;
        }

        private int FreeSlot()
        {
            for (int s = 0; s < maxCopies; s++)
            {
                bool used = false;
                foreach (Copy c in copies) if (c.Slot == s) { used = true; break; }
                if (!used) return s;
            }
            return Random.Range(0, maxCopies);
        }

        private void Remove(Copy c)
        {
            if (c.Body != null) Destroy(c.Body.gameObject);
            copies.Remove(c);
        }

        private Transform MakeBody()
        {
            if (copyModel != null) return MakeModelCopy();
            var root = new GameObject("Swarm Copy");
            var body = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(body.GetComponent<Collider>());
            body.transform.SetParent(root.transform, false);
            body.transform.localScale = Vector3.one * 0.36f;
            if (copyMaterial != null) body.GetComponent<Renderer>().sharedMaterial = copyMaterial;
            var spike = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(spike.GetComponent<Collider>());
            spike.transform.SetParent(root.transform, false);
            spike.transform.localPosition = new Vector3(0f, 0.22f, 0f);
            spike.transform.localScale = new Vector3(0.04f, 0.08f, 0.04f);
            if (spikeMaterial != null) spike.GetComponent<Renderer>().sharedMaterial = spikeMaterial;
            // Copies are clones: they wear the same mutations, at their size (a copy's body is 0.4 of yours).
            MutationLook.Dress(root, body.GetComponent<Renderer>(), look, spikeMaterial, 0.4f);
            return root.transform;
        }

        /// <summary>A mini virus: the model at a copy's size, wearing the same mutations.</summary>
        private Transform MakeModelCopy()
        {
            var root = new GameObject("Swarm Copy");
            GameObject model = Instantiate(copyModel, root.transform);
            model.name = "Model";
            model.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
            model.transform.localScale = Vector3.one * copyScale;
            model.SetActive(true);
            Renderer shell = null;
            foreach (Renderer r in model.GetComponentsInChildren<Renderer>(true))
                if (r.name == copyShellName) shell = r;
            MutationLook.Dress(root, shell, look, spikeMaterial, copyScale);
            return root.transform;
        }
    }
}
