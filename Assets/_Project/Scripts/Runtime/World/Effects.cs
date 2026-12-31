using System.Collections.Generic;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// What things throw off when something happens (Phase 20.5): a cell bursting, the alarm spreading, a scan, the
    /// cough, hits, pops and exp. It only listens and draws; nothing here changes what happens. The bits are small
    /// Blender models in the same toon look as everything else (docs/art/effects.blend), thrown by a handful of
    /// particle systems the builder makes, plus a few pooled stars and rings that always face the camera. They shrink
    /// away rather than fade.
    /// </summary>
    public sealed class Effects : MonoBehaviour
    {
        public enum Bits { TissueDrops, MintDrops, PaleDrops, MucusDrops, Shreds, Chips, Beads, GoldSparks, MintSparks, Streaks }

        private sealed class Pop
        {
            public Transform Body;
            public Renderer Look;
            public float Began, Lasts, Size, Turn;
            public RingMesh Ring;
        }

        public static Effects Current { get; private set; }

        [Tooltip("One per kind of bit, in the order of Bits.")]
        [SerializeField] private ParticleSystem[] systems = new ParticleSystem[0];
        [SerializeField] private Mesh star;
        [SerializeField] private Material coral, violet, gold, cream, mint;

        private const int Pooled = 10;
        private readonly List<Pop> stars = new(), rings = new();
        private Pop sweep;
        private Scanner scanner;
        private GameObject player;
        private ImmuneTarget target;
        private SpikeRam ram;
        private Dash dash;
        private CoughBlast cough;
        private float streakDue;
        private Camera view;

        public int Alive(Bits kind) => (int)kind < systems.Length && systems[(int)kind] != null ? systems[(int)kind].particleCount : 0;
        /// <summary>Stars and rings showing right now.</summary>
        public int PopsShowing { get; private set; }
        /// <summary>The camera stars and rings turn to: the game's, unless a staged picture sets its own.</summary>
        public Camera Viewer { get; set; }
        public bool Scanning => sweep != null && sweep.Body.gameObject.activeSelf;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(GameObject playerObject, ParticleSystem[] bitSystems, Mesh starMesh,
            Material coralLook, Material violetLook, Material goldLook, Material creamLook, Material mintLook)
        {
            player = playerObject;
            systems = bitSystems;
            star = starMesh;
            coral = coralLook;
            violet = violetLook;
            gold = goldLook;
            cream = creamLook;
            mint = mintLook;
        }

        private void Awake()
        {
            for (int i = 0; i < Pooled; i++)
            {
                stars.Add(MakePop("Star", star));
                rings.Add(MakePop("Ring"));
            }
            sweep = MakePop("Scan Sweep");
            sweep.Look.sharedMaterial = mint;
        }

        /// <summary>One to reuse: a model, or (with none) a ring that draws itself.</summary>
        private Pop MakePop(string name, Mesh mesh = null)
        {
            RingMesh own = mesh == null ? new RingMesh() : null;
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = own != null ? own.Mesh : mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            go.SetActive(false);
            return new Pop { Body = go.transform, Look = r, Ring = own };
        }

        private void OnEnable()
        {
            Current = this;
            HostCell.BurstOpen += OnBurst;
            HostCell.AlarmRaised += OnAlarm;
            HostCell.Warned += OnWarned;
            ImmuneAgent.AnyPopped += OnPopped;
            ImmuneAgent.AnyChainBroken += OnChainBroken;
            Macrophage.SlamComing += OnSlamComing;
            Macrophage.Slammed += OnSlammed;
            ExpDrops.Collected += OnCollected;
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
            HostCell.BurstOpen -= OnBurst;
            HostCell.AlarmRaised -= OnAlarm;
            HostCell.Warned -= OnWarned;
            ImmuneAgent.AnyPopped -= OnPopped;
            ImmuneAgent.AnyChainBroken -= OnChainBroken;
            Macrophage.SlamComing -= OnSlamComing;
            Macrophage.Slammed -= OnSlammed;
            ExpDrops.Collected -= OnCollected;
            Unhook();
        }

        private void OnDestroy()
        {
            foreach (Pop p in rings) Destroy(p.Ring.Mesh);
            if (sweep != null) Destroy(sweep.Ring.Mesh);
        }

        private void Start()
        {
            // The player can be switched off on the title screen: find it either way.
            if (player == null)
            {
                SpikeRam any = FindAnyObjectByType<SpikeRam>(FindObjectsInactive.Include);
                player = any != null ? any.gameObject : null;
            }
            Hook();
        }

        private void Hook()
        {
            if (player == null || target != null) return;
            target = player.GetComponent<ImmuneTarget>();
            ram = player.GetComponent<SpikeRam>();
            dash = player.GetComponent<Dash>();
            scanner = player.GetComponent<Scanner>();
            if (ram != null) { ram.Landed += OnLanded; ram.Lashed += OnLashed; }
            if (dash != null) dash.PerfectDodged += OnPerfect;
            if (target != null) { target.Struck += OnStruck; target.SpatOut += OnStruck; target.Blocked += OnBlocked; target.BrokeFree += OnBrokeFree; }
            if (scanner != null) scanner.Scanned += OnScanned;
        }

        private void Unhook()
        {
            if (ram != null) { ram.Landed -= OnLanded; ram.Lashed -= OnLashed; }
            if (dash != null) dash.PerfectDodged -= OnPerfect;
            if (target != null) { target.Struck -= OnStruck; target.SpatOut -= OnStruck; target.Blocked -= OnBlocked; target.BrokeFree -= OnBrokeFree; }
            if (scanner != null) scanner.Scanned -= OnScanned;
            target = null;
        }

        // ---- Cells ----

        /// <summary>The membrane tears: shreds of it, the cell's juice, and mint where the copies come out.</summary>
        private void OnBurst(HostCell cell, int copies)
        {
            Vector3 at = cell.transform.position, way = cell.Receptor.forward;
            Throw(Bits.Shreds, at, way, 0.85f, 14, 3.5f, 8f, 1.1f);
            Throw(Bits.TissueDrops, at, way, 0.8f, 26, 5f, 12f, 0.9f);
            Throw(Bits.MintDrops, at, way, 0.45f, 12, 6f, 13f, 0.9f);
            Ring(at, 5.5f, 0.55f, cream);
            Ring(at, 3.4f, 0.4f, mint);
        }

        /// <summary>The alarm goes up: a gold ring off the cell that raised it.</summary>
        private void OnAlarm(HostCell cell)
        {
            Ring(cell.transform.position, 3.2f, 0.5f, gold);
            Burst(Bits.GoldSparks, cell.transform.position, 1.4f, 6, 1.5f, 3f);
        }

        /// <summary>Interferon on its way: a few gold beads fly from one cell to the neighbour it's warning.</summary>
        private void OnWarned(HostCell from, HostCell to)
        {
            ParticleSystem s = Get(Bits.Beads);
            if (s == null) return;
            Vector3 a = from.transform.position, b = to.transform.position;
            Vector3 side = Vector3.Cross(b - a, Vector3.up);
            side = side.sqrMagnitude > 1e-3f ? side.normalized : Vector3.right;
            for (int i = 0; i < 8; i++)
            {
                float life = 0.42f + 0.07f * i;
                Vector3 start = a + (b - a).normalized * 1.1f + side * (0.35f * Mathf.Sin(i * 2.1f)) + Vector3.up * (0.35f * Mathf.Cos(i * 2.1f));
                s.Emit(new ParticleSystem.EmitParams
                {
                    position = start, velocity = EffectMath.Reach(start, b, life), startLifetime = life, startSize = 0.4f - 0.025f * i,
                }, 1);
            }
        }

        // ---- Fights ----

        private void OnLanded(ImmuneAgent agent, RamStats stats, int hits)
        {
            Vector3 from = player.transform.position, to = agent.transform.position, way = (to - from).normalized;
            Vector3 at = to - way * agent.BodyRadius;
            bool weak = agent.LastHitWeakSpot;
            ReceptorShape spike = target != null && target.Docker != null ? target.Docker.Spike : ReceptorShape.Wedge;
            Material look = SpikeRam.TailLash ? mint : weak ? gold : spike == ReceptorShape.Block ? violet : spike == ReceptorShape.Star ? gold : coral;
            // A finisher is half as big again, pale so it stands out on a red cell, and throws a second ring.
            bool finisher = ram != null && ComboMath.EndsChain(ram.Move);
            Star(at, (weak ? 1.6f : SpikeRam.QuickJab ? 0.8f : 1.1f) * (finisher ? 1.5f : 1f), finisher ? 0.34f : 0.26f, finisher && !weak ? cream : look);
            if (finisher) Ring(at, Mathf.Max(3f, stats.Spread), 0.42f, cream);
            Throw(Bits.PaleDrops, at, way, 0.55f, weak ? 18 : 10, 4f, 9f, 0.7f);
            if (weak) Burst(Bits.GoldSparks, at, 0.4f, 8, 3f, 6f);
            // The Star's points, the Block's shove, the lash's sweep: a ring for the hits that reach past one cell.
            if (hits > 1 || spike == ReceptorShape.Block) Ring(at, hits > 1 ? Mathf.Max(2.5f, stats.Spread) : 2.4f, 0.35f, look);
        }

        private void OnLashed(Vector3 direction, int hits)
        {
            Throw(Bits.Streaks, player.transform.position + direction * 0.6f, direction, 0.6f, 9, 7f, 12f, 0.28f);
        }

        private void OnPerfect(ImmuneAgent attacker)
        {
            Ring(player.transform.position, 2.2f, 0.4f, mint);
            Burst(Bits.MintSparks, player.transform.position, 0.6f, 7, 1.5f, 3.5f);
        }

        /// <summary>You were hit: chips of your shell fly off, the way you were knocked.</summary>
        private void OnStruck()
        {
            // Popped by it: you're already back at a resting cell.
            if (Time.time - target.LastPoppedAt < 0.05f) return;
            ShellPlates plates = target.Plates;
            int lost = plates != null ? Mathf.Max(1, plates.LastHitPlates) : 1;
            Vector3 at = player.transform.position;
            Star(at - target.LastKnock * 0.5f, 1.2f, 0.24f, cream);
            Throw(Bits.Chips, at, target.LastKnock, 0.7f, 2 + 2 * lost, 3f, 6.5f, 1f);
            Throw(Bits.MintDrops, at, target.LastKnock, 0.7f, 6, 3f, 7f, 0.6f);
        }

        private void OnBlocked(string by)
        {
            Vector3 at = player.transform.position + target.ShieldDirection * 0.95f;
            Ring(at, 1.3f, 0.3f, mint);
            Throw(Bits.MucusDrops, at, target.ShieldDirection, 0.6f, 9, 2.5f, 6f, 0.7f);
        }

        /// <summary>A gold ring closes the chain you broke: it's open now.</summary>
        private void OnChainBroken(ImmuneAgent agent)
        {
            Ring(agent.transform.position, agent.BodyRadius * 2.2f, 0.4f, gold);
            Burst(Bits.GoldSparks, agent.transform.position, agent.BodyRadius, 8, 2f, 4.5f);
        }

        /// <summary>A coral ring grows to where the slam will reach, while it rears up.</summary>
        private void OnSlamComing(Macrophage m, float seconds) => Ring(m.transform.position, m.SlamRadius, seconds, coral);

        private void OnSlammed(Macrophage m)
        {
            Ring(m.transform.position, m.SlamRadius * 1.05f, 0.3f, cream);
            Throw(Bits.PaleDrops, m.transform.position, Vector3.up, 1f, 16, 4f, 9f, 0.6f, m.BodyRadius);
        }

        private void OnBrokeFree()
        {
            Ring(player.transform.position, 3f, 0.45f, cream);
            Throw(Bits.PaleDrops, player.transform.position, Vector3.up, 1f, 20, 4f, 10f, 0.8f);
        }

        /// <summary>It bursts like a bubble: a ring, drops of it, and (from <see cref="ExpDrops"/>) the gems.</summary>
        private void OnPopped(ImmuneAgent agent)
        {
            Vector3 at = agent.transform.position;
            float size = agent.BodyRadius;
            Ring(at, size * 3.2f, 0.45f, cream);
            Throw(Bits.PaleDrops, at, Vector3.up, 1f, Mathf.Clamp(Mathf.RoundToInt(22f * size), 14, 44), 3f, 8f, 0.9f, size * 0.7f);
        }

        // ---- Exp ----

        private void OnCollected(Vector3 at) => Burst(Bits.GoldSparks, at, 0.15f, 4, 0.8f, 2f);

        // ---- Scanning ----

        private void OnScanned(IScannable what, Vector3 centre, float radius)
        {
            Ring(centre, radius * 1.7f, 0.5f, mint);
            Burst(Bits.MintSparks, centre, radius, 9, 0.8f, 2f);
        }

        private void Sweep()
        {
            bool on = scanner != null && scanner.isActiveAndEnabled && scanner.Progress > 0f && scanner.Target != null;
            if (sweep.Body.gameObject.activeSelf != on) sweep.Body.gameObject.SetActive(on);
            if (!on || view == null) return;
            // A band that hugs the thing as it runs up and down it.
            float h = EffectMath.SweepHeight(scanner.Progress), r = scanner.TargetRadius * 1.12f, w = EffectMath.SweepWidth(h) * r;
            Vector3 up = view.transform.up;
            sweep.Body.SetPositionAndRotation(scanner.TargetCentre + up * (h * r), Quaternion.LookRotation(up, view.transform.forward));
            sweep.Ring.Shape(w, Mathf.Clamp(r * 0.035f, 0.02f, 0.07f));
        }

        // ---- The cough ----

        /// <summary>Air tearing past you while the cough blows, with flecks of mucus in it.</summary>
        private void Blow(float dt)
        {
            if (cough == null && Game.LungsCough.Current != null) cough = Game.LungsCough.Current.Blast;
            if (cough == null || cough.Strength <= 1f || player == null || !player.activeInHierarchy || view == null) return;
            streakDue += dt * Mathf.Lerp(20f, 110f, Mathf.Clamp01(cough.Strength / 22f));
            for (; streakDue >= 1f; streakDue -= 1f)
            {
                // Round the camera's view, a little upwind, so they come past rather than appear.
                Vector3 near = view.transform.position + view.transform.forward * Random.Range(1f, 9f) + Random.insideUnitSphere * 6f;
                if (!cough.TrySample(near, out Vector3 flow)) continue;
                Vector3 v = flow * Random.Range(0.9f, 1.4f);
                bool fleck = Random.value < 0.12f;
                ParticleSystem s = Get(fleck ? Bits.MucusDrops : Bits.Streaks);
                if (s == null) return;
                s.Emit(new ParticleSystem.EmitParams
                {
                    position = near - v * 0.12f, velocity = v, startLifetime = Random.Range(0.25f, 0.45f),
                    startSize = fleck ? Random.Range(0.12f, 0.3f) : Random.Range(1.4f, 2.8f),
                }, 1);
            }
        }

        // ---- Throwing things ----

        /// <summary>
        /// Draw one of every bit, star and ring for a couple of frames just in front of <paramref name="cam"/>, then
        /// clear them all. The session does this under the loading fade, so the browser compiles their shaders there
        /// and not the first time a cell bursts (Phase 20.6 found hitches of up to 0.2 s on that first time).
        /// </summary>
        public System.Collections.IEnumerator WarmUp(Camera cam)
        {
            if (cam == null) yield break;
            Transform c = cam.transform;
            Vector3 at = c.position + c.forward * 4f;
            foreach (ParticleSystem s in systems)
                if (s != null) s.Emit(new ParticleSystem.EmitParams { position = at, velocity = Vector3.zero, startLifetime = 1f }, 1);
            Material[] looks = { coral, violet, gold, cream, mint };
            for (int i = 0; i < looks.Length; i++)
            {
                if (looks[i] == null) continue;
                Vector3 side = c.right * (i - 2) * 0.6f;
                Star(at + side, 0.4f, 1f, looks[i]);
                Ring(at + side + c.up * 0.6f, 0.4f, 1f, looks[i]);
            }
            yield return null;
            yield return null;
            foreach (ParticleSystem s in systems)
                if (s != null) s.Clear();
            foreach (Pop p in stars) p.Body.gameObject.SetActive(false);
            foreach (Pop p in rings) p.Body.gameObject.SetActive(false);
            PopsShowing = 0;
        }

        private ParticleSystem Get(Bits kind) => (int)kind < systems.Length ? systems[(int)kind] : null;

        /// <summary>Throw <paramref name="count"/> bits from <paramref name="at"/> along <paramref name="way"/> (spread 1: every way).</summary>
        public void Throw(Bits kind, Vector3 at, Vector3 way, float spread, int count, float slow, float fast, float life, float within = 0.35f)
        {
            ParticleSystem s = Get(kind);
            if (s == null) return;
            for (int i = 0; i < count; i++)
            {
                Vector3 d = EffectMath.Spray(way, spread, Random.onUnitSphere);
                s.Emit(new ParticleSystem.EmitParams
                {
                    position = at + d * (within * Random.value), velocity = d * Random.Range(slow, fast),
                    startLifetime = life * Random.Range(0.65f, 1.15f),
                }, 1);
            }
        }

        /// <summary>Bits that puff out evenly from a ball of <paramref name="radius"/>.</summary>
        private void Burst(Bits kind, Vector3 at, float radius, int count, float slow, float fast) =>
            Throw(kind, at, Vector3.up, 1f, count, slow, fast, 0.7f, radius);

        public void Star(Vector3 at, float size, float seconds, Material look) => Begin(stars, at, size, seconds, look);

        public void Ring(Vector3 at, float radius, float seconds, Material look) => Begin(rings, at, radius, seconds, look);

        private void Begin(List<Pop> pool, Vector3 at, float size, float seconds, Material look)
        {
            // A free one, else the oldest.
            Pop use = pool[0];
            foreach (Pop p in pool)
            {
                if (!p.Body.gameObject.activeSelf) { use = p; break; }
                if (p.Began < use.Began) use = p;
            }
            use.Began = Time.time;
            use.Lasts = Mathf.Max(0.05f, seconds);
            use.Size = size;
            use.Turn = Random.Range(0f, 360f);
            use.Look.sharedMaterial = look;
            use.Body.position = at;
            if (use.Ring == null) use.Body.localScale = Vector3.one * 0.001f;
            else use.Ring.Shape(0.01f, 0.001f);
            use.Body.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (Viewer != null) view = Viewer;
            else if (view == null || !view.isActiveAndEnabled) view = Camera.main;
            PopsShowing = 0;
            Show(stars);
            Show(rings);
            Sweep();
            Blow(Time.deltaTime);
        }

        /// <summary>A hoop whose line stays as thin as it's told however wide it gets. It lies facing +Z.</summary>
        private sealed class RingMesh
        {
            private const int Around = 44, Across = 6;
            private readonly Vector3[] verts = new Vector3[Around * Across], outs = new Vector3[Around * Across];
            public readonly Mesh Mesh;

            public RingMesh()
            {
                var tris = new int[Around * Across * 6];
                for (int i = 0, k = 0; i < Around; i++)
                for (int j = 0; j < Across; j++)
                {
                    float a = i * Mathf.PI * 2f / Around, b = j * Mathf.PI * 2f / Across;
                    outs[i * Across + j] = new Vector3(Mathf.Cos(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(b));
                    int n = (i + 1) % Around, m = (j + 1) % Across;
                    int p = i * Across + j, q = n * Across + j, r = n * Across + m, s = i * Across + m;
                    tris[k++] = p; tris[k++] = q; tris[k++] = r;
                    tris[k++] = p; tris[k++] = r; tris[k++] = s;
                }
                Mesh = new Mesh { name = "Ring", vertices = verts, normals = outs, triangles = tris };
                Mesh.MarkDynamic();
            }

            public void Shape(float radius, float thick)
            {
                for (int i = 0; i < Around; i++)
                {
                    float a = i * Mathf.PI * 2f / Around;
                    var mid = new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
                    for (int j = 0; j < Across; j++) verts[i * Across + j] = mid + outs[i * Across + j] * thick;
                }
                Mesh.vertices = verts;
                Mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (2f * (radius + thick)));
            }
        }

        private void Show(List<Pop> pool)
        {
            foreach (Pop p in pool)
            {
                if (!p.Body.gameObject.activeSelf) continue;
                float t = (Time.time - p.Began) / p.Lasts;
                // (A ring goes a moment early: thinner than its outline, it would end as a bare black line.)
                if (t >= (p.Ring != null ? 0.8f : 1f)) { p.Body.gameObject.SetActive(false); continue; }
                PopsShowing++;
                if (view != null) p.Body.rotation = Quaternion.LookRotation(view.transform.position - p.Body.position, view.transform.up) * Quaternion.Euler(0f, 0f, p.Turn);
                if (p.Ring != null) p.Ring.Shape(p.Size * EffectMath.RingRadius(t), Mathf.Clamp(p.Size * 0.035f, 0.04f, 0.13f) * EffectMath.RingThickness(t));
                else p.Body.localScale = Vector3.one * Mathf.Max(0.001f, p.Size * EffectMath.Star(t));
            }
        }
    }
}
