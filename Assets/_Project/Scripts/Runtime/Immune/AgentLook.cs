using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// How an immune cell shows what it's thinking: its body warms from calm to alarmed as it notices you,
    /// it swells while it digests, and a faint cone shows where it's looking, so its route can be read and dodged.
    /// A line attack (the neutrophil's lunge, the T cell's jab) reads in three beats: a yellow glow and a shake with a
    /// line showing where it will go, the strike, then the stall. Whenever its weak spot is open (the stall, or a T
    /// cell checking one of your cells) its nucleus swells and glows.
    /// <para>
    /// Since Phase 20.4 it moves like itself: the macrophage oozes and reaches for its prey, the neutrophil twitches and
    /// charges, the T cell's receptors bristle, the dust keeper rears up, and they all blink, watch you and go
    /// swirl-eyed when dazed. The shapes are in <see cref="AgentMotion"/>; the arms and the bulge of a swallowed you are
    /// the toon shader's <c>_Reach</c> and <c>_Bulge</c>.
    /// </para>
    /// </summary>
    public sealed class AgentLook : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly int OutlineColor = Shader.PropertyToID("_OutlineColor"), OutlineWidth = Shader.PropertyToID("_OutlineWidth");
        /// <summary>An elite's outline: thick and pale, so you know it across a room whatever its mood.</summary>
        private static readonly Color EliteLine = new(1f, 0.96f, 0.84f);
        private const float EliteLineWidth = 6f;
        private static readonly int ReachId = Shader.PropertyToID("_Reach"), BulgeId = Shader.PropertyToID("_Bulge");
        private static Mesh coneMesh;

        [SerializeField] private ImmuneAgent agent;
        [SerializeField] private Renderer body;
        [SerializeField] private MeshFilter cone;
        [SerializeField] private Renderer coneRenderer;
        [SerializeField] private Color calm = new(0.85f, 0.86f, 0.8f);
        [SerializeField] private Color noticing = new(0.95f, 0.78f, 0.42f);
        [SerializeField] private Color chasing = new(0.92f, 0.36f, 0.32f);
        [SerializeField] private Color dazed = new(0.75f, 0.8f, 1f);
        [SerializeField] private Color warning = new(1f, 0.86f, 0.25f);
        [SerializeField] private Color weakSpot = new(1f, 0.95f, 0.55f);
        [Tooltip("The line its attack will take (shown during its warning). Found by name if not set.")]
        [SerializeField] private Transform lungeLine;
        [SerializeField] private Color coneCalm = new(1f, 1f, 0.9f, 0.05f);
        [SerializeField] private Color coneChasing = new(1f, 0.4f, 0.35f, 0.1f);

        [SerializeField] private AgentFace face = new();

        private MaterialPropertyBlock block, skin, flecks;
        private AgentKind kind;
        private AgentPose pose = AgentPose.Rest;
        private Vector3 reachTo = Vector3.forward;
        private Quaternion bodyTurn = Quaternion.identity;
        private float swellNow = 1f, clock;
        private Vector3 baseScale;
        private Vector3 bodyHome;
        private Renderer lineRenderer;
        private Transform[] nucleus = new Transform[0];
        private Vector3[] nucleusScale = new Vector3[0];
        private Renderer[] nucleusRenderers = new Renderer[0];

        public void Configure(ImmuneAgent owner, Renderer bodyRenderer, MeshFilter coneFilter, Color calmColor)
        {
            agent = owner;
            body = bodyRenderer;
            cone = coneFilter;
            coneRenderer = coneFilter != null ? coneFilter.GetComponent<Renderer>() : null;
            calm = calmColor;
        }

        /// <summary>Fit the eyelids and dizzy swirls, and find the mouth and receptors (the builder does).</summary>
        public void ConfigureFace(Mesh lid, Mesh lidEdge, Mesh swirl, Material ink)
        {
            if (body != null) face = AgentFace.Fit(body, lid, lidEdge, swirl, ink);
        }

        /// <summary>How it's holding itself right now.</summary>
        public AgentPose Pose => pose;
        public AgentFace Face => face;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            skin = new MaterialPropertyBlock();
            kind = agent is Neutrophil ? AgentKind.Neutrophil : agent is TCell ? AgentKind.TCell
                : agent is Boss ? AgentKind.DustKeeper : AgentKind.Macrophage;
            // Its own clock, so two of a kind never ooze in step.
            clock = Random.Range(0f, 60f);
            if (body != null)
            {
                baseScale = body.transform.localScale;
                bodyHome = body.transform.localPosition;
                bodyTurn = body.transform.localRotation;
                var lobes = new System.Collections.Generic.List<Transform>();
                foreach (Transform c in body.transform) if (c.name.StartsWith("Nucleus")) lobes.Add(c);
                nucleus = lobes.ToArray();
                nucleusScale = new Vector3[nucleus.Length];
                nucleusRenderers = new Renderer[nucleus.Length];
                for (int i = 0; i < nucleus.Length; i++)
                {
                    nucleusScale[i] = nucleus[i].localScale;
                    nucleusRenderers[i] = nucleus[i].GetComponent<Renderer>();
                }
            }
            if (cone != null) cone.sharedMesh = ConeMesh();
            if (lungeLine == null && agent != null) lungeLine = agent.transform.Find("Lunge Line");
            if (lungeLine != null)
            {
                lineRenderer = lungeLine.GetComponent<Renderer>();
                if (lineRenderer != null) lineRenderer.enabled = false;
            }
        }

        private void LateUpdate()
        {
            if (agent == null || agent.IsPopped)
            {
                if (lineRenderer != null) lineRenderer.enabled = false;
                face.Hide();
                pose = AgentPose.Rest;
                return;
            }
            bool chase = agent.IsHunting;
            float a = chase ? 1f : agent.Awareness;
            Color c = chase ? chasing : Color.Lerp(calm, noticing, Mathf.Clamp01(a * 1.5f));
            // Rammed: a white flash, then a pale daze.
            float sinceHit = Time.time - agent.LastHitAt;
            if (sinceHit < 0.12f) c = Color.white;
            else if (agent.IsStunned) c = Color.Lerp(c, dazed, 0.6f);
            bool warn = agent.IsWarning;
            bool stall = agent.IsRecovering;
            bool open = agent.WeakSpotOpen;
            if (warn) c = Color.Lerp(chasing, warning, 0.5f + 0.5f * Mathf.Sin(Time.time * 30f));
            else if (stall && sinceHit >= 0.12f) c = Color.Lerp(c, dazed, 0.5f);

            if (body != null)
            {
                // With you inside: bloated, and bulging harder the closer you are to breaking out.
                ImmuneTarget inside = agent.IsHolding ? ImmuneTarget.Current : null;
                float push = inside != null && inside.Struggle != null ? inside.Struggle.Progress : 0f;
                float swell = agent.IsHolding ? 1.22f + (0.04f + 0.08f * push) * Mathf.Sin(Time.time * (9f + 10f * push))
                    : agent.State == ImmuneAgent.Mode.Digest ? 1.18f + 0.05f * Mathf.Sin(Time.time * 5f)
                    : sinceHit < 0.25f ? 0.85f
                    : agent.IsStunned ? 1f + 0.06f * Mathf.Sin(Time.time * 14f) : agent.LookSwell;
                swellNow = Mathf.Lerp(swellNow, swell, 1f - Mathf.Exp(-6f * Time.deltaTime));
                Act(push);
                body.transform.localScale = Vector3.Scale(baseScale * swellNow, pose.Body.Scale);
                body.transform.localRotation = bodyTurn * Quaternion.Euler(pose.Body.Turn);
                // The warning shakes it, harder as the lunge gets closer.
                float shake = warn ? (0.02f + 0.05f * agent.WarnProgress) * (GameSettings.ReduceMotion ? 0.3f : 1f) : 0f;
                body.transform.localPosition = bodyHome + pose.Body.Offset + (shake > 0f ? Random.insideUnitSphere * shake : Vector3.zero);

                skin.SetColor(BaseColor, c);
                Outline();
                body.SetPropertyBlock(skin);
                Vector3? prey = agent.Prey;
                Vector3? looking = prey.HasValue && !agent.IsHolding ? body.transform.InverseTransformDirection(prey.Value - body.transform.position) : (Vector3?)null;
                face.Move(pose, looking, c, BaseColor, clock, Time.deltaTime);
            }

            // An open weak spot shows: the nucleus swells and glows.
            for (int i = 0; i < nucleus.Length; i++)
            {
                // One modelled round the body's own middle (the T cell's cap) would lift right off it: swell that less.
                float most = nucleus[i].localPosition.sqrMagnitude < 1e-4f ? 0.1f : 0.45f;
                float k = open ? 1f + most * (1f + 0.22f * Mathf.Sin(Time.time * 8f)) : 1f;
                nucleus[i].localScale = Vector3.Lerp(nucleus[i].localScale, nucleusScale[i] * k, 1f - Mathf.Exp(-10f * Time.deltaTime));
                if (nucleusRenderers[i] == null) continue;
                if (open) block.SetColor(BaseColor, weakSpot);
                else nucleusRenderers[i].SetPropertyBlock(null);
                if (open) nucleusRenderers[i].SetPropertyBlock(block);
            }

            if (lineRenderer != null)
            {
                // Only line attacks draw a line (not the dust keeper's slam or big breath).
                bool line = warn && agent.AttackLength > 0f;
                lineRenderer.enabled = line;
                if (line)
                {
                    Vector3 dir = agent.AttackDirection;
                    float len = agent.AttackLength;
                    float w = agent.AimLineWidth;
                    lungeLine.SetPositionAndRotation(agent.transform.position + dir * (len * 0.5f), Quaternion.LookRotation(dir, Vector3.up));
                    Vector3 s = lungeLine.parent != null ? lungeLine.parent.lossyScale : Vector3.one;
                    lungeLine.localScale = new Vector3(w / Mathf.Max(1e-3f, s.x), w / Mathf.Max(1e-3f, s.y), len / Mathf.Max(1e-3f, s.z));
                    block.SetColor(BaseColor, new Color(warning.r, warning.g, warning.b, agent.AimLocked ? 0.55f : 0.25f));
                    lineRenderer.SetPropertyBlock(block);
                }
            }

            if (cone != null)
            {
                // An elite is bigger, but it doesn't see further.
                float r = agent.SightRange / (agent.IsElite ? EliteMath.Size : 1f);
                float w = Mathf.Tan(agent.SightHalfAngle * Mathf.Deg2Rad) * r;
                cone.transform.localScale = new Vector3(w, w, r);
                bool show = agent.State != ImmuneAgent.Mode.Digest && !agent.IsHolding && !agent.IsStunned && !stall;
                coneRenderer.enabled = show;
                block.SetColor(BaseColor, chase ? coneChasing : Color.Lerp(coneCalm, coneChasing, a * 0.6f));
                coneRenderer.SetPropertyBlock(block);
            }
        }

        private bool outlined;

        private void Outline()
        {
            if (agent.IsElite == outlined) return;
            outlined = agent.IsElite;
            Material m = body.sharedMaterial;
            if (m == null || !m.HasProperty(OutlineColor)) return;
            skin.SetColor(OutlineColor, outlined ? EliteLine : m.GetColor(OutlineColor));
            skin.SetFloat(OutlineWidth, outlined ? EliteLineWidth : m.GetFloat(OutlineWidth));
        }

        /// <summary>Ease into the pose for what it's doing, and stretch its arms and sides to match.</summary>
        private void Act(float push)
        {
            float dt = Time.deltaTime;
            clock += dt;
            // Going after one of your copies looks like going after you.
            ImmuneAgent.Mode mode = agent is Macrophage { HuntingCopy: true } ? ImmuneAgent.Mode.Chase : agent.State;
            AgentPose want = AgentMotion.For(kind, new AgentMoment
            {
                Mode = mode, Since = agent.ModeTime, Warn = agent.WarnProgress, Time = clock, Stunned = agent.IsStunned,
                Move = agent is Boss boss ? boss.Pose : agent is Macrophage { IsSlamming: true } ? DustKeeperMath.Move.Slam : DustKeeperMath.Move.Lunge, Push = push,
                Guard = agent is Macrophage { IsGuarding: true },
            });
            // Attacks and quick little motions snap; the big slow ones flow.
            bool quick = kind == AgentKind.Neutrophil || mode is ImmuneAgent.Mode.Windup or ImmuneAgent.Mode.Lunge
                or ImmuneAgent.Mode.Hold or ImmuneAgent.Mode.Digest or ImmuneAgent.Mode.Inspect;
            pose = AgentPose.Lerp(pose, want, 1f - Mathf.Exp(-(quick ? 24f : 7f) * dt));

            if (kind is not (AgentKind.Macrophage or AgentKind.DustKeeper)) return;
            Vector3 along = want.ReachAlong;
            if (along.sqrMagnitude < 1e-4f)
            {
                Vector3? prey = agent.Prey;
                along = prey.HasValue ? body.transform.InverseTransformDirection(prey.Value - body.transform.position) : Vector3.forward;
            }
            reachTo = Vector3.Slerp(reachTo, along.normalized, 1f - Mathf.Exp(-10f * dt));
            skin.SetVector(ReachId, new Vector4(reachTo.x, reachTo.y, reachTo.z, pose.Reach));
            Vector3 bulge = AgentMotion.BulgeAt(clock);
            var swollen = new Vector4(bulge.x, bulge.y, bulge.z, agent.IsHolding ? AgentMotion.Bulge(clock, push) : 0f);
            skin.SetVector(BulgeId, swollen);
            if (face.Dust == null) return;
            // The dust lies on its skin: it goes where the skin goes.
            flecks ??= new MaterialPropertyBlock();
            flecks.SetVector(ReachId, new Vector4(reachTo.x, reachTo.y, reachTo.z, pose.Reach));
            flecks.SetVector(BulgeId, swollen);
            face.Dust.SetPropertyBlock(flecks);
        }

        /// <summary>An open cone, apex at the origin, opening along +Z to radius 1 at length 1. Drawn with an unlit material, both faces.</summary>
        private static Mesh ConeMesh()
        {
            if (coneMesh != null) return coneMesh;
            const int sides = 24;
            // Separate vertices per face, so the two faces never share (and cancel) normals.
            var v = new Vector3[(sides + 1) * 2];
            var t = new int[sides * 3 * 2];
            for (int f = 0; f < 2; f++)
            {
                int o = f * (sides + 1);
                v[o] = Vector3.zero;
                for (int i = 0; i < sides; i++)
                {
                    float ang = i / (float)sides * Mathf.PI * 2f;
                    v[o + i + 1] = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang), 1f);
                }
                for (int i = 0; i < sides; i++)
                {
                    int a = o + i + 1, b = o + (i + 1) % sides + 1, k = (f * sides + i) * 3;
                    t[k] = o;
                    t[k + 1] = f == 0 ? a : b;
                    t[k + 2] = f == 0 ? b : a;
                }
            }
            coneMesh = new Mesh { name = "Sight Cone", vertices = v, triangles = t };
            coneMesh.RecalculateNormals();
            coneMesh.RecalculateBounds();
            return coneMesh;
        }
    }
}
