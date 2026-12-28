using System;
using Lysogenic.Audio;
using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// Phase 28.2: nutrients drifting through the liver. Swim into one and it wraps round you: the liver stops breaking
    /// you down, you're harder to notice, and the cells that take that nutrient open for you whatever their receptor. A
    /// hit knocks it off, getting into a cell uses it up, and it wears off by itself.
    /// </summary>
    public sealed class FoodCoat : MonoBehaviour
    {
        [SerializeField] private Transform[] motes;
        [SerializeField] private FoodChest.Nutrient[] kinds;
        [Tooltip("What wraps round you, in the order of the nutrients.")]
        [SerializeField] private GameObject[] coats;

        private Vector3[] homes;
        private float[] backAt;
        private ShellPlates plates;
        private float left;

        public static FoodCoat Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        /// <summary>What you're dressed as, if anything.</summary>
        public static FoodChest.Nutrient? Worn => Current != null && Current.left > 0f ? Current.worn : null;
        public static float SecondsLeft => Current != null ? Current.left : 0f;
        private FoodChest.Nutrient worn;

        public event Action PutOn, CameOff;

        /// <summary>Does what you're wearing open this cell?</summary>
        public static bool Opens(HostCell cell) => cell != null && cell.Type != null && Worn != null && FoodCoatMath.Wants(cell.Type.entry.id) == Worn;

        /// <summary>You're in: it has done its job.</summary>
        public static void Use()
        {
            if (Worn != null) Current.TakeOff();
        }

        public void Configure(Transform[] views, FoodChest.Nutrient[] what, GameObject[] wraps)
        {
            motes = views;
            kinds = what;
            coats = wraps;
        }

        private void OnEnable()
        {
            Current = this;
            homes = new Vector3[motes.Length];
            backAt = new float[motes.Length];
            for (int i = 0; i < motes.Length; i++) homes[i] = motes[i].position;
        }

        private void OnDisable()
        {
            if (plates != null) plates.Hit -= OnHit;
            plates = null;
            if (Current == this) Current = null;
        }

        /// <summary>The nearest of a food that's drifting about now, among the places that count, or null.</summary>
        public Vector3? Nearest(FoodChest.Nutrient kind, Vector3 at, Func<Vector3, bool> counts)
        {
            Vector3? best = null;
            for (int i = 0; i < motes.Length; i++)
            {
                if (kinds[i] != kind || !motes[i].gameObject.activeSelf || !counts(motes[i].position)) continue;
                if (best == null || (motes[i].position - at).sqrMagnitude < (best.Value - at).sqrMagnitude) best = motes[i].position;
            }
            return best;
        }

        private void OnHit(int _) => TakeOff();

        private void TakeOff()
        {
            if (left <= 0f) return;
            left = 0f;
            foreach (GameObject c in coats) c.SetActive(false);
            CameOff?.Invoke();
        }

        private void Wear(int i)
        {
            worn = kinds[i];
            left = FoodCoatMath.Lasts;
            backAt[i] = Time.time + FoodCoatMath.Back;
            motes[i].gameObject.SetActive(false);
            for (int k = 0; k < coats.Length; k++) coats[k].SetActive(k == (int)worn);
            Sound.Play(Sfx.Absorb, 0.7f);
            PutOn?.Invoke();
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            if (you == null) return;
            if (plates == null && you.TryGetComponent(out plates)) plates.Hit += OnHit;
            bool out_ = you.isActiveAndEnabled && !you.IsHidden && !you.IsSwallowed;
            Vector3 at = you.transform.position;

            if (left > 0f)
            {
                left -= Time.deltaTime;
                if (left <= 0f) { left = 0.001f; TakeOff(); }
                else
                {
                    Transform coat = coats[(int)worn].transform;
                    if (coat.gameObject.activeSelf != out_) coat.gameObject.SetActive(out_);
                    // It flickers as it's about to go.
                    float size = left < 5f ? 1f + 0.12f * Mathf.Sin(left * 14f) : 1f;
                    coat.SetPositionAndRotation(at, Quaternion.Euler(0f, Time.time * 40f, 12f));
                    coat.localScale = Vector3.one * size;
                }
            }

            for (int i = 0; i < motes.Length; i++)
            {
                Transform m = motes[i];
                if (!m.gameObject.activeSelf)
                {
                    if (Time.time >= backAt[i] && (at - homes[i]).sqrMagnitude > 36f) m.gameObject.SetActive(true);
                    continue;
                }
                float t = Time.time + i * 2.3f;
                m.position = homes[i] + new Vector3(Mathf.Sin(t * 0.5f), Mathf.Sin(t * 0.8f) * 0.6f, Mathf.Cos(t * 0.4f)) * 0.6f;
                m.Rotate(0f, 35f * Time.deltaTime, 12f * Time.deltaTime, Space.World);
                bool same = left > 0f && worn == kinds[i];
                if (out_ && (!same || left < FoodCoatMath.Lasts * 0.5f) && (m.position - at).sqrMagnitude < FoodCoatMath.Reach * FoodCoatMath.Reach) Wear(i);
            }
        }
    }
}
