using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Movement
{
    /// <summary>
    /// Grey-box body language. Swimming: face where you're going, stretch with speed, legs trail and flick
    /// on each stroke. Crawling: stand on the surface, squash a little, legs reach down and walk in diagonal pairs.
    /// The collider never rotates; only this visual does.
    /// </summary>
    public sealed class PlayerVisual : MonoBehaviour
    {
        [SerializeField] private SwimController swimmer;
        [SerializeField] private CrawlController crawler;
        [SerializeField] private DockingController docker;
        [SerializeField] private Transform[] legs = new Transform[0];
        [SerializeField] private float turnSharpness = 7f;
        [SerializeField] private float upSharpness = 9f;
        [SerializeField] private float modeBlendSpeed = 6f;

        [Header("Swimming")]
        [SerializeField] private float stretchAtFullSpeed = 0.18f;
        [SerializeField] private float legTrailAngle = 150f;
        [SerializeField] private float legFlapAngle = 22f;

        [Header("Crawling")]
        [SerializeField] private Vector3 crawlSquash = new(1.1f, 0.82f, 1.06f);
        [SerializeField] private float legStepAngle = 28f;

        private Vector3 facing = Vector3.forward, up = Vector3.up;
        private float crawlBlend;
        private Renderer[] renderers = new Renderer[0];
        private bool hidden;

        private void Awake()
        {
            if (transform.parent != null) facing = transform.parent.forward;
            renderers = GetComponentsInChildren<Renderer>(true);
            if (docker == null) docker = GetComponentInParent<DockingController>();
        }

        public void Configure(SwimController swimController, CrawlController crawlController, Transform[] legPivots)
        {
            swimmer = swimController;
            crawler = crawlController;
            legs = legPivots;
        }

        private void LateUpdate()
        {
            if (swimmer == null) return;
            float dt = Time.deltaTime;
            // Inside a cell (or a resting cell) there's nothing to see.
            bool inside = docker != null && (docker.IsInside || docker.IsRestingInside || docker.IsInColonyInside);
            if (inside != hidden)
            {
                hidden = inside;
                // Mutation parts can be added after Awake, so look again each time.
                renderers = GetComponentsInChildren<Renderer>(true);
                foreach (Renderer r in renderers) r.enabled = !inside;
            }

            bool held = swimmer.IsHeld;
            bool riding = swimmer.Riding != null || held;
            bool crawling = !riding && crawler != null && crawler.IsCrawling;
            crawlBlend = Mathf.MoveTowards(crawlBlend, crawling ? 1f : 0f, modeBlendSpeed * dt);

            Vector3 wantUp = crawling ? crawler.SurfaceNormal : Vector3.up;
            up = SurfaceMath.StepToward(up, wantUp, 1f - Mathf.Exp(-upSharpness * dt), facing);

            // What to face: the ride's direction, the way you're walking, or the way you're swimming.
            Vector3 want;
            if (held) want = docker != null ? docker.Facing : facing;
            else if (riding) want = swimmer.Riding.Velocity;
            else if (crawling) want = crawler.MoveDirection.sqrMagnitude > 0.01f ? crawler.MoveDirection : Vector3.ProjectOnPlane(facing, up);
            else want = swimmer.Intent.sqrMagnitude > 0.01f ? swimmer.Intent : swimmer.Velocity - swimmer.Flow;
            if (want.sqrMagnitude > 0.04f)
                facing = Vector3.Slerp(facing, want.normalized, 1f - Mathf.Exp(-turnSharpness * dt));

            Vector3 upHint = Mathf.Abs(Vector3.Dot(facing.normalized, up)) > 0.95f && transform.parent != null
                ? transform.parent.forward : up;
            if (facing.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(facing, upHint);

            float swimSpeed01 = Mathf.Clamp01((swimmer.Velocity - swimmer.Flow).magnitude / swimmer.Settings.maxSpeed);
            float pulse = Mathf.Sin(swimmer.StrokePhase * Mathf.PI * 2f);
            float stretch = 1f + stretchAtFullSpeed * swimSpeed01 + 0.05f * pulse * swimSpeed01;
            float thin = 1f / Mathf.Sqrt(stretch);
            transform.localScale = Vector3.Lerp(new Vector3(thin, thin, stretch), crawlSquash, crawlBlend);

            float walk01 = crawler != null ? Mathf.Clamp01(crawler.SurfaceSpeed / crawler.Settings.crawlSpeed) : 0f;
            float stride = crawler != null ? crawler.StridePhase : 0f;
            for (int i = 0; i < legs.Length; i++)
            {
                if (legs[i] == null) continue;
                float side = i % 2 == 0 ? 1f : -1f;

                // Swimming: legs trail behind and flap with each stroke.
                float spread = riding ? 55f : Mathf.Lerp(18f, 10f, swimSpeed01);
                float flap = riding ? 0f : pulse * legFlapAngle * Mathf.Lerp(0.4f, 1f, swimSpeed01);
                float trail = riding ? 100f : legTrailAngle;
                Quaternion swim = Quaternion.Euler(trail + flap, side * spread, 0f);

                // Crawling: lower pair reaches forward-down, upper pair back-down; diagonal pairs step together.
                bool lower = i < 2;
                float diagonal = (i == 0 || i == 3) ? 0f : 0.5f;
                float step = Mathf.Sin((stride + diagonal) * Mathf.PI * 2f) * legStepAngle * walk01;
                float pitch = (lower ? 62f : 112f) + step;
                float splay = lower ? 55f : 32f;
                Quaternion crawl = Quaternion.AngleAxis(side * splay, Vector3.forward) * Quaternion.Euler(pitch, 0f, 0f);

                legs[i].localRotation = Quaternion.Slerp(swim, crawl, crawlBlend);
            }
        }
    }
}
