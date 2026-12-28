using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// One of the liver's enzyme stores (Phase 28.4): what it breaks medicine down with. Each runs on one nutrient. Bring
    /// it that and it gets to work, and swells.
    /// </summary>
    public sealed class EnzymeStore : MonoBehaviour
    {
        [SerializeField] private FoodChest.Nutrient wants;
        [SerializeField] private LiverPart part;
        [SerializeField] private Transform body;
        [Tooltip("What it wants, hanging over it. Only shown while it's hungry.")]
        [SerializeField] private Transform sign;
        [Tooltip("Shown once it's at work.")]
        [SerializeField] private GameObject working;

        private float swell;

        public FoodChest.Nutrient Wants => wants;
        public LiverPart Part => part;
        public bool Fed { get; private set; }

        public void Configure(FoodChest.Nutrient food, LiverPart where, Transform mound, Transform over, GameObject atWork)
        {
            wants = food;
            part = where;
            body = mound;
            sign = over;
            working = atWork;
            sign.gameObject.SetActive(false);
            working.SetActive(false);
        }

        /// <summary>Set by the finale: whether it's the one asking now, and whether it has had what it needs.</summary>
        public void Set(bool asking, bool fed)
        {
            Fed = fed;
            sign.gameObject.SetActive(asking);
            working.SetActive(fed);
        }

        private void Update()
        {
            swell = Mathf.MoveTowards(swell, Fed ? 1f : 0f, Time.deltaTime * 2f);
            body.localScale = Vector3.one * (1f + 0.25f * swell + (sign.gameObject.activeSelf ? 0.06f * Mathf.Sin(Time.time * 6f) : 0f));
            if (sign.gameObject.activeSelf) sign.Rotate(0f, 80f * Time.deltaTime, 0f, Space.World);
        }
    }
}
