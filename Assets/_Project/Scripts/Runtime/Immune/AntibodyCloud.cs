using System.Collections.Generic;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// Once the body makes antibodies, a zone fills with them: small Y shapes drifting about. They only notice you
    /// if the body has learned the spike you're wearing; then they home in and stick. Each one stuck slows you and
    /// makes you easier to spot. They drop off after a while, when you're caught, or at once when you swap spikes.
    /// </summary>
    [RequireComponent(typeof(Zone))]
    public sealed class AntibodyCloud : MonoBehaviour
    {
        private enum AState { Drifting, Homing, Stuck }

        private sealed class Antibody
        {
            public Transform Body;
            public AState State;
            public Vector3 Velocity, Offset;
            public float StuckUntil;
        }

        [SerializeField] private int count = 16;
        [Tooltip("Local box the antibodies drift in.")]
        [SerializeField] private Vector3 areaCentre = new(0f, 9f, 0f);
        [SerializeField] private Vector3 areaSize = new(32f, 16f, 32f);
        [SerializeField] private float senseRange = 8f;
        [SerializeField] private float driftSpeed = 0.8f;
        [Tooltip("Homing speed when the body barely knows your spike, and when it knows it fully.")]
        [SerializeField] private Vector2 homingSpeed = new(2f, 5f);
        [SerializeField] private float stickTime = 15f;
        [SerializeField] private Material material;

        private readonly List<Antibody> antibodies = new();
        private ImmuneTarget subscribed;

        public int Count => antibodies.Count;
        public int StuckCount
        {
            get
            {
                int n = 0;
                foreach (Antibody a in antibodies) if (a.State == AState.Stuck) n++;
                return n;
            }
        }

        public void Configure(int howMany, Vector3 centre, Vector3 size, Material mat)
        {
            count = howMany;
            areaCentre = centre;
            areaSize = size;
            material = mat;
        }

        private void OnDisable()
        {
            if (subscribed != null) subscribed.ShedAntibodies -= Release;
            subscribed = null;
            foreach (Antibody a in antibodies) if (a.Body != null) Destroy(a.Body.gameObject);
            antibodies.Clear();
        }

        private void Update()
        {
            BodyClock clock = BodyClock.Current;
            if (clock == null || clock.Stage < BodyStage.Antibodies) return;
            while (antibodies.Count < count) antibodies.Add(Make(RandomPoint()));

            ImmuneTarget player = ImmuneTarget.Current;
            if (player != subscribed)
            {
                if (subscribed != null) subscribed.ShedAntibodies -= Release;
                subscribed = player;
                if (player != null) player.ShedAntibodies += Release;
            }

            float known = 0f;
            bool grips = false;
            if (player != null && player.Docker != null)
            {
                ReceptorShape spike = player.Docker.Spike;
                known = clock.Memory[spike];
                // The shape-shifter's Shift and New shape throw them off for a while.
                grips = Disguise.Recognises(clock.Memory, spike) && player.CanBeCaught && !Disguise.AntibodiesLost;
            }

            float dt = Time.deltaTime;
            foreach (Antibody a in antibodies) Step(a, player, grips, known, dt);
        }

        private void Step(Antibody a, ImmuneTarget player, bool grips, float known, float dt)
        {
            switch (a.State)
            {
                case AState.Stuck:
                    if (player == null || Time.time >= a.StuckUntil)
                    {
                        if (player != null) player.Unstick();
                        a.State = AState.Drifting;
                        a.Velocity = Random.onUnitSphere * 2f;
                        break;
                    }
                    a.Body.position = player.transform.position + a.Offset;
                    a.Body.rotation = Quaternion.LookRotation(-a.Offset);
                    return;

                case AState.Homing:
                    if (!grips || player == null || (player.transform.position - a.Body.position).sqrMagnitude > Sq(senseRange * 1.5f))
                    {
                        a.State = AState.Drifting;
                        break;
                    }
                    Vector3 to = player.transform.position - a.Body.position;
                    float speed = Mathf.Lerp(homingSpeed.x, homingSpeed.y, Mathf.InverseLerp(SpikeMemory.LearnedAt, 1f, known));
                    a.Velocity = Vector3.Lerp(a.Velocity, to.normalized * speed, 1f - Mathf.Exp(-3f * dt));
                    if (to.sqrMagnitude < Sq(player.Radius + 0.25f))
                    {
                        a.State = AState.Stuck;
                        a.Offset = Random.onUnitSphere * (player.Radius + 0.1f);
                        a.StuckUntil = Time.time + stickTime;
                        player.Stick();
                        return;
                    }
                    break;

                default:
                    if (grips && player != null && (player.transform.position - a.Body.position).sqrMagnitude < Sq(senseRange))
                    {
                        a.State = AState.Homing;
                        break;
                    }
                    // Wander, and turn back toward the middle of the area at its edges.
                    Vector3 local = transform.InverseTransformPoint(a.Body.position) - areaCentre;
                    Vector3 pull = Vector3.zero;
                    for (int i = 0; i < 3; i++)
                        if (Mathf.Abs(local[i]) > areaSize[i] * 0.5f) pull[i] = -Mathf.Sign(local[i]);
                    a.Velocity += (Random.insideUnitSphere * 1.5f + transform.TransformDirection(pull) * 2f) * dt;
                    a.Velocity = Vector3.ClampMagnitude(a.Velocity, driftSpeed);
                    break;
            }
            a.Body.position += a.Velocity * dt;
            a.Body.Rotate(40f * dt, 70f * dt, 0f, Space.Self);
        }

        /// <summary>Everything stuck falls off and drifts away.</summary>
        private void Release()
        {
            foreach (Antibody a in antibodies)
            {
                if (a.State != AState.Stuck && a.State != AState.Homing) continue;
                a.State = AState.Drifting;
                a.Velocity = a.Offset.sqrMagnitude > 0f ? a.Offset.normalized * 3f : Random.onUnitSphere * 3f;
            }
        }

        private Vector3 RandomPoint()
        {
            var r = new Vector3(Random.value - 0.5f, Random.value - 0.5f, Random.value - 0.5f);
            return transform.TransformPoint(areaCentre + Vector3.Scale(r, areaSize));
        }

        private Antibody Make(Vector3 at)
        {
            var root = new GameObject("Antibody").transform;
            root.SetParent(transform, true);
            root.position = at;
            root.localScale = Vector3.one * 1.6f;
            // A Y: a stem and two arms.
            Part(root, new Vector3(0f, -0.09f, 0f), Vector3.zero);
            Part(root, new Vector3(-0.07f, 0.08f, 0f), new Vector3(0f, 0f, 35f));
            Part(root, new Vector3(0.07f, 0.08f, 0f), new Vector3(0f, 0f, -35f));
            return new Antibody { Body = root, Velocity = Random.onUnitSphere * driftSpeed };
        }

        private void Part(Transform root, Vector3 pos, Vector3 euler)
        {
            var p = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(p.GetComponent<Collider>());
            p.transform.SetParent(root, false);
            p.transform.SetLocalPositionAndRotation(pos, Quaternion.Euler(euler));
            p.transform.localScale = new Vector3(0.05f, 0.09f, 0.05f);
            Renderer r = p.GetComponent<Renderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            if (material != null) r.sharedMaterial = material;
        }

        private static float Sq(float x) => x * x;
    }
}
