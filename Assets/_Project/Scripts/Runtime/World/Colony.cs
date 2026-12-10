using System;
using System.Collections.Generic;
using Lysogenic.Audio;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The bacterium's safe room (GDD 3.3): a blob of biofilm it plants on a wall by holding E while crawling. It works
    /// like the virus's infected cells: slip in (E) to hide, regrow plates slowly and spend genetic material (G), and
    /// the last one you rested in is where you come back when popped (decided 2026-12-10). Colonies sit at least
    /// <see cref="MinSpacing"/> apart.
    ///
    /// Phase 16.4 (decided 2026-12-10): it starts as a seedling and grows a size (mound, then mat) every minute you play
    /// in its zone; a mat buds a new seedling on the wall nearby every 90 s, up to <see cref="ColonyMath.MaxPerZone"/>
    /// in a zone. It counts towards the organ's control like a taken cell (a mat like two). Neutrophils scrape it down
    /// a size and macrophages eat seedlings; a scraped seedling is gone. Numbers are in <see cref="ColonyMath"/>.
    /// </summary>
    public sealed class Colony : MonoBehaviour
    {
        /// <summary>Colonies can't be planted closer together than this, m.</summary>
        public const float MinSpacing = 6f;
        /// <summary>Seconds of holding E to plant one (1 with Quick planting: <see cref="PlantSeconds"/>).</summary>
        public const float PlantTime = 2f;
        /// <summary>Seconds of holding E to plant one now.</summary>
        public static float PlantSeconds => Progression.Genome.PlantSeconds;

        /// <summary>Where a colony came from.</summary>
        public enum Origin { Loaded, Planted, Budded, Spore }

        private static readonly List<Colony> AllColonies = new();
        /// <summary>Spores still flying: their landing spots are taken already.</summary>
        private static readonly List<(Vector3 point, Infection.Zone zone)> Landing = new();

        [SerializeField] private Vector3 normal = Vector3.up;
        [SerializeField] private string key;
        [SerializeField, Range(ColonyMath.Seedling, ColonyMath.Mat)] private int size = ColonyMath.Seedling;
        [SerializeField] private float growth;

        private Infection.Zone zone;
        private Material material;
        private Transform look;
        private float scrapeProgress;

        public static IReadOnlyList<Colony> All => AllColonies;
        /// <summary>The colony you rested in most recently: where the bacterium comes back when popped.</summary>
        public static Colony Last { get; set; }
        /// <summary>You planted a new colony (not one loaded from a save).</summary>
        public static event Action<Colony> Planted;
        /// <summary>A new colony grew from a bud or a Bloom spore (it pays nothing, but counts and is saved).</summary>
        public static event Action<Colony> Spread;
        /// <summary>A colony grew or was scraped down a size.</summary>
        public static event Action<Colony> Resized;
        /// <summary>A colony was scraped away or eaten: the colony, and the name of what did it.</summary>
        public static event Action<Colony, string> Lost;

        /// <summary>Out from the wall, the way you slip in and come back out.</summary>
        public Vector3 Normal => normal;
        /// <summary>Its id in the save (zone/colony-N), given by the game session; empty in tests.</summary>
        public string Key { get => key; set => key = value; }
        public Vector3 Door => transform.position + normal * 0.5f;
        public Vector3 ExitPoint => transform.position + normal * 1.6f;
        /// <summary>Where you sit while inside: just under the biofilm.</summary>
        public Vector3 Inside => transform.position + normal * 0.15f;
        /// <summary>Seedling (1), mound (2) or mat (3).</summary>
        public int Size => size;
        /// <summary>Planted on a golden patch (18.3): it pays like a jackpot.</summary>
        public bool Golden { get; private set; }
        public bool IsSeedling => size <= ColonyMath.Seedling;
        public bool IsMat => size >= ColonyMath.Mat;
        /// <summary>Seconds grown towards the next size (or a mat's next bud).</summary>
        public float Growth => growth;
        /// <summary>Seconds until it grows a size, or a mat buds.</summary>
        public float NextIn => ColonyMath.Until(size, growth, Progression.Genome.GrowthTimeShare);
        /// <summary>What it counts for towards the organ's control, in taken cells.</summary>
        public int Points => ColonyMath.Points(size);
        /// <summary>The zone it's in (can be null in tests with no zone).</summary>
        public Infection.Zone Zone => zone;
        /// <summary>The immune cell scraping it right now, or null. It doesn't grow meanwhile.</summary>
        public Component Scraper { get; private set; }
        public bool BeingScraped => Scraper != null;
        /// <summary>0..1 through the scrape going on.</summary>
        public float ScrapeProgress => BeingScraped ? scrapeProgress : 0f;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            AllColonies.Clear();
            Landing.Clear();
            Last = null;
            Planted = null;
            Spread = null;
            Resized = null;
            Lost = null;
        }

        private void OnEnable() => AllColonies.Add(this);

        private void OnDisable()
        {
            AllColonies.Remove(this);
            if (Last == this) Last = null;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return;
            if (BeingScraped)
            {
                // Wobbling as it's scraped; it doesn't grow meanwhile.
                if (look != null) look.localScale = Vector3.one * (1f + 0.08f * Mathf.Sin(Time.time * 30f));
                return;
            }
            if (look != null) look.localScale = Vector3.one;
            Advance(dt);
        }

        /// <summary>
        /// <paramref name="seconds"/> of growing (the colony's own Update calls this; tests can too): a size every
        /// minute, then a mat buds now and then.
        /// </summary>
        public void Advance(float seconds)
        {
            int was = size;
            int buds = ColonyMath.Grow(ref size, ref growth, seconds, Progression.Genome.GrowthTimeShare);
            if (size != was) OnResized();
            for (int i = 0; i < buds; i++) Bud();
        }

        /// <summary>Grow <paramref name="steps"/> sizes at once (Bloom). True if it grew.</summary>
        public bool GrowBy(int steps)
        {
            int was = size;
            size = Mathf.Min(ColonyMath.Mat, size + Mathf.Max(0, steps));
            if (size == was) return false;
            growth = 0f;
            OnResized();
            return true;
        }

        /// <summary>Send a bud to a spot on the wall nearby, if the zone has room. True if one is on its way.</summary>
        public bool Bud()
        {
            if (!ZoneHasRoom(zone)) return false;
            if (!FindSpot(transform.position, normal, ColonyMath.BudMin, ColonyMath.BudMax, out Vector3 p, out Vector3 n)) return false;
            Throw(p, n, Origin.Budded);
            return true;
        }

        /// <summary>
        /// Throw a spore from this colony to <paramref name="point"/> on a wall facing <paramref name="wallNormal"/>,
        /// where it grows into a seedling when it lands.
        /// </summary>
        public void Throw(Vector3 point, Vector3 wallNormal, Origin origin)
        {
            var spot = (point, zone);
            Material mat = material;
            Landing.Add(spot);
            ColonySpore.Launch(Door, point, wallNormal, mat, landed =>
            {
                Landing.Remove(spot);
                if (!landed) return;
                Create(point, wallNormal, mat, origin, null, ColonyMath.Seedling);
                PlaceholderSfx.PlayNear(Sfx.Enter, point, 0.35f, 25f);
            });
        }

        // ---- Scraping ----

        /// <summary>An immune cell starts scraping it. False if another is already at it.</summary>
        public bool Claim(Component by)
        {
            if (by == null || (Scraper != null && Scraper != by)) return false;
            if (Scraper == by) return true;
            Scraper = by;
            scrapeProgress = 0f;
            return true;
        }

        /// <summary>The scraper's progress, 0..1.</summary>
        public void SetScrapeProgress(Component by, float progress)
        {
            if (Scraper == by) scrapeProgress = Mathf.Clamp01(progress);
        }

        /// <summary>The scraper stopped (rammed, lashed, distracted): the colony keeps its size.</summary>
        public void Release(Component by)
        {
            if (Scraper != by) return;
            Scraper = null;
            scrapeProgress = 0f;
            if (look != null) look.localScale = Vector3.one;
        }

        /// <summary>Scraped down a size by <paramref name="by"/> (its name). True if that was the last of it.</summary>
        public bool ScrapeDown(string by)
        {
            Scraper = null;
            scrapeProgress = 0f;
            growth = 0f;
            size--;
            if (size <= ColonyMath.Gone)
            {
                Remove(by);
                return true;
            }
            OnResized();
            PlaceholderSfx.PlayNear(Sfx.Hit, transform.position, 0.4f, 25f);
            return false;
        }

        /// <summary>Gone at once: eaten, or scraped away.</summary>
        public void Remove(string by)
        {
            if (!isActiveAndEnabled) return;
            Scraper = null;
            size = ColonyMath.Gone;
            PlaceholderSfx.PlayNear(Sfx.Pop, transform.position, 0.5f, 25f);
            gameObject.SetActive(false);
            Lost?.Invoke(this, by);
            Destroy(gameObject);
        }

        // ---- Making them ----

        /// <summary>
        /// Grow a colony on the wall at <paramref name="point"/> facing out along <paramref name="wallNormal"/>, in the
        /// scene of the zone it's in (so it unloads with it). <paramref name="planted"/>: a new one (pays and saves),
        /// not one loaded from a save.
        /// </summary>
        public static Colony Create(Vector3 point, Vector3 wallNormal, Material look, bool planted, string saveKey = null) =>
            Create(point, wallNormal, look, planted ? Origin.Planted : Origin.Loaded, saveKey, ColonyMath.Seedling);

        /// <summary>
        /// A colony of <paramref name="startSize"/> with <paramref name="grown"/> seconds towards its next size.
        /// <see cref="Origin.Planted"/> fires <see cref="Planted"/>; a bud or spore fires <see cref="Spread"/>.
        /// </summary>
        public static Colony Create(Vector3 point, Vector3 wallNormal, Material look, Origin origin, string saveKey, int startSize, float grown = 0f,
            bool golden = false)
        {
            Vector3 n = wallNormal.sqrMagnitude > 1e-6f ? wallNormal.normalized : Vector3.up;
            var go = new GameObject("Colony");
            go.transform.SetPositionAndRotation(point, Quaternion.FromToRotation(Vector3.up, n));
            Infection.Zone z = Infection.Zone.At(point);
            if (z != null && go.scene != z.gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, z.gameObject.scene);
            Colony c = go.AddComponent<Colony>();
            c.normal = n;
            c.key = saveKey;
            c.zone = z;
            c.material = look;
            c.size = ColonyMath.Clamp(startSize);
            c.growth = Mathf.Max(0f, grown);
            c.Golden = golden;
            c.BuildLook(look);
            if (origin == Origin.Planted) Planted?.Invoke(c);
            else if (origin != Origin.Loaded) Spread?.Invoke(c);
            return c;
        }

        /// <summary>Whether a new colony can go at <paramref name="point"/>: none of yours within <see cref="MinSpacing"/>.</summary>
        public static bool RoomFor(Vector3 point, out Colony tooClose)
        {
            tooClose = null;
            float best = MinSpacing * MinSpacing;
            foreach (Colony c in AllColonies)
            {
                float sq = (c.transform.position - point).sqrMagnitude;
                if (sq < best) { best = sq; tooClose = c; }
            }
            if (tooClose != null) return false;
            foreach ((Vector3 p, Infection.Zone _) in Landing)
                if ((p - point).sqrMagnitude < MinSpacing * MinSpacing) return false;
            return true;
        }

        /// <summary>The colony whose door is nearest <paramref name="position"/>, within <paramref name="reach"/>.</summary>
        public static Colony Nearest(Vector3 position, float reach, out float distance)
        {
            Colony best = null;
            float bestSq = reach * reach;
            foreach (Colony c in AllColonies)
            {
                float sq = (c.Door - position).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = c; }
            }
            distance = best != null ? Mathf.Sqrt(bestSq) : float.MaxValue;
            return best;
        }

        /// <summary>Colonies in <paramref name="z"/>, counting spores still on their way there.</summary>
        public static int CountIn(Infection.Zone z)
        {
            int n = 0;
            foreach (Colony c in AllColonies) if (c.zone == z) n++;
            foreach ((Vector3 _, Infection.Zone lz) in Landing) if (lz == z) n++;
            return n;
        }

        /// <summary>Buds and spores stop once a zone holds <see cref="ColonyMath.MaxPerZone"/> colonies.</summary>
        public static bool ZoneHasRoom(Infection.Zone z) => CountIn(z) < ColonyMath.MaxPerZone;

        /// <summary>What the colonies in <paramref name="z"/> count for towards its control, in taken cells.</summary>
        public static int PointsIn(Infection.Zone z)
        {
            int n = 0;
            foreach (Colony c in AllColonies) if (c.zone == z) n += c.Points;
            return n;
        }

        private static readonly RaycastHit[] Hits = new RaycastHit[8];

        /// <summary>
        /// A free spot on crawlable wall <paramref name="min"/> to <paramref name="max"/> m from <paramref name="from"/>
        /// (a point on a wall facing <paramref name="wallNormal"/>), in the same zone, in open water's reach of it and
        /// with room for a colony.
        /// </summary>
        public static bool FindSpot(Vector3 from, Vector3 wallNormal, float min, float max, out Vector3 point, out Vector3 normalAt)
        {
            point = normalAt = default;
            Vector3 n = wallNormal.sqrMagnitude > 1e-6f ? wallNormal.normalized : Vector3.up;
            Infection.Zone home = Infection.Zone.At(from);
            Vector3 lifted = from + n * 1.2f;
            for (int i = 0; i < 48; i++)
            {
                RaycastHit hit;
                if (i % 2 == 0)
                {
                    Vector3 t = Vector3.ProjectOnPlane(UnityEngine.Random.onUnitSphere, n);
                    if (t.sqrMagnitude < 1e-3f) continue;
                    t.Normalize();
                    float d = UnityEngine.Random.Range(min, max);
                    // Along the wall, then back down onto it; if the wall curves away, straight along to where it meets us.
                    if (!WallHit(lifted + t * d, -n, 3f, out hit) && !WallHit(lifted, t, d + 1f, out hit)) continue;
                }
                // In a narrow or capped tube the wall isn't flat: look any way from just off it, out to the far side.
                else if (!WallHit(lifted, UnityEngine.Random.onUnitSphere, max + 2f, out hit)) continue;
                float away = Vector3.Distance(hit.point, from);
                if (away < min - 0.5f || away > max + 1f) continue;
                if (home != null && Infection.Zone.At(hit.point) != home) continue;
                if (!RoomFor(hit.point, out _)) continue;
                // Through open water from here, not through a wall.
                if (Physics.Linecast(lifted, hit.point + hit.normal * 0.6f, out _, ~0, QueryTriggerInteraction.Ignore)) continue;
                point = hit.point;
                normalAt = hit.normal;
                return true;
            }
            return false;
        }

        /// <summary>The nearest crawlable wall (tissue) along a ray, not anything with a body of its own.</summary>
        private static bool WallHit(Vector3 origin, Vector3 dir, float distance, out RaycastHit best)
        {
            best = default;
            int count = Physics.RaycastNonAlloc(origin, dir, Hits, distance, ~0, QueryTriggerInteraction.Ignore);
            float bestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                RaycastHit h = Hits[i];
                if (h.distance <= 0f || h.distance >= bestDistance) continue;
                bestDistance = h.distance;
                best = h;
            }
            return bestDistance < float.MaxValue && best.rigidbody == null && CrawlSurface.IsCrawlable(best.collider);
        }

        // ---- Look ----

        private void OnResized()
        {
            ApplySize();
            Resized?.Invoke(this);
        }

        /// <summary>Bigger with each size: a small seedling, a mound, a wide mat.</summary>
        private void ApplySize()
        {
            if (look == null) return;
            float s = size >= ColonyMath.Mat ? 1.25f : size == ColonyMath.Mound ? 0.85f : 0.55f;
            look.parent.localScale = new Vector3(s, Mathf.Lerp(s, 1f, 0.4f), s);
        }

        /// <summary>Grey box: a flat slimy mound with a few lumps on it. The real art comes in Phase 19.</summary>
        private void BuildLook(Material mat)
        {
            var sizer = new GameObject("Size").transform;
            sizer.SetParent(transform, false);
            look = new GameObject("Biofilm").transform;
            look.SetParent(sizer, false);
            Lump(Vector3.zero, new Vector3(1.7f, 0.4f, 1.5f), mat);
            Lump(new Vector3(0.45f, 0.14f, 0.2f), Vector3.one * 0.45f, mat);
            Lump(new Vector3(-0.35f, 0.12f, -0.3f), Vector3.one * 0.38f, mat);
            Lump(new Vector3(-0.1f, 0.16f, 0.42f), Vector3.one * 0.32f, mat);
            Lump(new Vector3(0.2f, 0.1f, -0.5f), Vector3.one * 0.26f, mat);
            ApplySize();
        }

        private void Lump(Vector3 at, Vector3 lumpSize, Material mat)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            p.name = "Lump";
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(look, false);
            p.transform.localPosition = at;
            p.transform.localScale = lumpSize;
            Renderer r = p.GetComponent<Renderer>();
            if (mat != null) r.sharedMaterial = mat;
        }
    }
}
