using System;
using System.Collections.Generic;
using Lysogenic.Immune;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Progression
{
    /// <summary>
    /// Exp from fights (GDD 6.11): a popped immune cell bursts into little glowing bits that hang where it was and
    /// drift to you once you swim close. The first pop of the cell at a post pays its full worth, the next half, then
    /// nothing until you leave the zone (a new visit brings fresh cells). Lives on the player. Bits left behind
    /// vanish when their zone unloads.
    /// </summary>
    public sealed class ExpDrops : MonoBehaviour
    {
        [SerializeField] private Material look;
        [Tooltip("A bit's model (a little gold gem). Empty: a plain ball.")]
        [SerializeField] private Mesh shape;
        [Tooltip("Bits start drifting to you within this distance, m.")]
        [SerializeField] private float attractRange = 7f;
        [Tooltip("Picked up within this distance, m.")]
        [SerializeField] private float collectRange = 0.7f;
        [Tooltip("Exp per bit (a pop worth 25 bursts into 5).")]
        [SerializeField] private int expPerBit = 5;
        [SerializeField] private int maxBits = 8;
        [SerializeField] private float driftSpeed = 12f;

        private sealed class Bit
        {
            public Transform Body;
            public Vector3 Velocity;
            public int Value;
            public string Why;
            public Scene Scene;
            public float Phase;
            /// <summary>A coin (Phase 36), not exp.</summary>
            public bool Coin;
        }

        private const float Size = 0.27f;
        private readonly List<Bit> bits = new();

        /// <summary>Exp bits waiting to be picked up.</summary>
        public int Count => bits.Count - CoinCount;
        /// <summary>Coins waiting to be picked up.</summary>
        public int CoinCount { get { int n = 0; foreach (Bit b in bits) if (b.Coin) n++; return n; } }
        /// <summary>A cell popped and paid this much exp (0: it's been popped too often here to pay).</summary>
        public static event Action<ImmuneAgent, int> Rewarded;
        /// <summary>You picked one up: where it was.</summary>
        public static event Action<Vector3> Collected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Rewarded = null;
            Collected = null;
        }

        public void Configure(Material bitLook, Mesh bitShape = null)
        {
            look = bitLook;
            shape = bitShape;
        }

        private void OnEnable()
        {
            ImmuneAgent.AnyPopped += OnPopped;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
        }

        private void OnDisable()
        {
            ImmuneAgent.AnyPopped -= OnPopped;
            SceneManager.sceneUnloaded -= OnSceneUnloaded;
        }

        private void OnDestroy()
        {
            foreach (Bit b in bits) if (b.Body != null) Destroy(b.Body.gameObject);
            bits.Clear();
        }

        private void OnPopped(ImmuneAgent agent)
        {
            int reward = agent.PaysNothing ? 0 : LevelMath.PopReward(agent.Worth, agent.TimesPopped - 1);
            Rewarded?.Invoke(agent, reward);
            if (reward <= 0) return;
            Spawn(agent.transform.position, reward, agent.ScanName.ToLowerInvariant(), agent.gameObject.scene);
            SpawnCoins(agent.transform.position, Wallet.CoinsFor(reward), agent.ScanName.ToLowerInvariant(), agent.gameObject.scene);
        }

        /// <summary>Throw <paramref name="worth"/> coins out at <paramref name="at"/>, in up to six pieces.</summary>
        public void SpawnCoins(Vector3 at, int worth, string why, Scene scene)
        {
            if (worth <= 0) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(worth / 2f), 1, 6);
            int each = worth / n, extra = worth - each * n;
            for (int i = 0; i < n; i++)
            {
                var go = new GameObject("Coin");
                go.transform.SetPositionAndRotation(at, UnityEngine.Random.rotation);
                go.AddComponent<MeshFilter>().sharedMesh = Species.AccessoryShapes.Coin;
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.sharedMaterial = Species.AccessoryShapes.CoinPaint;
                bits.Add(new Bit
                {
                    Body = go.transform,
                    Velocity = UnityEngine.Random.onUnitSphere * 3.2f,
                    Value = each + (i < extra ? 1 : 0),
                    Why = why,
                    Scene = scene,
                    Phase = UnityEngine.Random.value * 6.28f,
                    Coin = true,
                });
            }
        }

        /// <summary>Burst <paramref name="exp"/> into bits at <paramref name="at"/> (also tests and other sources).</summary>
        public void Spawn(Vector3 at, int exp, string why, Scene? scene = null)
        {
            if (exp <= 0) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(exp / (float)Mathf.Max(1, expPerBit)), 1, Mathf.Max(1, maxBits));
            int each = exp / n, extra = exp - each * n;
            for (int i = 0; i < n; i++)
            {
                GameObject go;
                if (shape != null)
                {
                    go = new GameObject("Exp Bit");
                    go.AddComponent<MeshFilter>().sharedMesh = shape;
                    go.AddComponent<MeshRenderer>();
                    go.transform.localScale = Vector3.one * Size;
                    go.transform.rotation = UnityEngine.Random.rotation;
                }
                else
                {
                    go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                    go.name = "Exp Bit";
                    Destroy(go.GetComponent<Collider>());
                    go.transform.localScale = Vector3.one * 0.22f;
                }
                go.transform.position = at;
                var r = go.GetComponent<Renderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (look != null) r.sharedMaterial = look;
                bits.Add(new Bit
                {
                    Body = go.transform,
                    Velocity = UnityEngine.Random.onUnitSphere * 2.5f,
                    Value = each + (i < extra ? 1 : 0),
                    Why = why,
                    Scene = scene ?? go.scene,
                    Phase = UnityEngine.Random.value * 6.28f,
                });
            }
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            Vector3 me = transform.position;
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                Bit b = bits[i];
                if (b.Body == null) { bits.RemoveAt(i); continue; }
                Vector3 to = me - b.Body.position;
                float d = to.magnitude;
                if (d <= collectRange)
                {
                    if (b.Coin) Wallet.Earn(b.Value, b.Why); else Experience.Gain(b.Value, b.Why);
                    Collected?.Invoke(b.Body.position);
                    Destroy(b.Body.gameObject);
                    bits.RemoveAt(i);
                    continue;
                }
                if (d <= attractRange)
                {
                    // Pulled in, faster the closer it gets.
                    float speed = driftSpeed * (1.5f - d / attractRange);
                    b.Velocity = Vector3.Lerp(b.Velocity, to / d * speed, 1f - Mathf.Exp(-8f * dt));
                }
                else
                {
                    // Hanging where the cell popped, bobbing gently.
                    b.Velocity = Vector3.Lerp(b.Velocity, Vector3.up * (0.25f * Mathf.Sin(Time.time * 2f + b.Phase)), 1f - Mathf.Exp(-3f * dt));
                }
                b.Body.position += b.Velocity * dt;
                // Turning, so its faces catch the light; quicker as it flies to you.
                if (shape != null || b.Coin) b.Body.Rotate(new Vector3(0.3f, 1f, 0f), (90f + 60f * b.Velocity.magnitude) * dt, Space.World);
            }
        }

        private void OnSceneUnloaded(Scene scene)
        {
            for (int i = bits.Count - 1; i >= 0; i--)
            {
                if (bits[i].Scene != scene) continue;
                if (bits[i].Body != null) Destroy(bits[i].Body.gameObject);
                bits.RemoveAt(i);
            }
        }
    }
}
