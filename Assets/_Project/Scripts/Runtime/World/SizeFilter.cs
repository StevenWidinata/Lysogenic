using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// Phase 29.1: one of the kidneys' filters, right across a tube, that only lets one size through. Slits let the small
    /// slip between them; flaps only give to something big enough to lean on them. The lights round the rim are green when
    /// you'd fit and orange when you wouldn't. Only you are held up: it's open to everything else.
    /// </summary>
    public sealed class SizeFilter : MonoBehaviour
    {
        /// <summary>Metres from it that count as being at it.</summary>
        public const float Near = 9f;
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        public static readonly Color Fit = new(0.55f, 0.95f, 0.55f), NoFit = new(1f, 0.5f, 0.2f);
        private static readonly List<SizeFilter> All = new();

        [SerializeField] private Size lets = Size.Small;
        [SerializeField] private float radius = 4f;
        [Tooltip("The solid disc that holds you up when you're the wrong size.")]
        [SerializeField] private Collider door;
        [Tooltip("Flaps, hinged at the rim: they swing open for something big. Empty for slits.")]
        [SerializeField] private Transform[] flaps;
        [SerializeField] private Renderer[] lights;

        private MaterialPropertyBlock block;
        private Quaternion[] shut;
        private float open, toldAt = -100f;
        private int side;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        public static IReadOnlyList<SizeFilter> Filters => All;
        public Size Lets => lets;
        public bool Fits => BodySize.Now == lets;
        /// <summary>Times you've gone through it.</summary>
        public int Passed { get; private set; }

        public void Configure(Size size, float tubeRadius, Collider solid, Transform[] petals, Renderer[] rim)
        {
            lets = size;
            radius = tubeRadius;
            door = solid;
            flaps = petals;
            lights = rim;
        }

        private void OnEnable()
        {
            All.Add(this);
            block = new MaterialPropertyBlock();
            shut = new Quaternion[flaps.Length];
            for (int i = 0; i < flaps.Length; i++) shut[i] = flaps[i].localRotation;
            side = 0;
            Paint();
        }

        private void OnDisable() => All.Remove(this);

        /// <summary>The filter you're at that won't let you through at the size you are, or null.</summary>
        public static SizeFilter Blocking(Vector3 at)
        {
            foreach (SizeFilter f in All)
                if (!f.Fits && (f.transform.position - at).sqrMagnitude < Near * Near) return f;
            return null;
        }

        /// <summary>What to do about it, in words.</summary>
        public static string Ask(Size size) => size == Size.Small
            ? "These slits only let small things through. Press {SwapSpike} until you're small." : "These flaps only give to something big. Press {SwapSpike} until you're big.";

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            if (you == null) return;
            Vector3 local = transform.InverseTransformPoint(you.transform.position);
            float across = new Vector2(local.x, local.y).magnitude;
            bool near = across < radius + 1.5f && Mathf.Abs(local.z) < Near;
            bool blocks = near && !Fits;
            if (door.enabled != blocks) door.enabled = blocks;

            int now = !near ? 0 : local.z < 0f ? -1 : 1;
            if (side != 0 && now != 0 && now != side && across < radius)
            {
                Passed++;
                if (lets == Size.Small) Sound.Play(Sfx.Slip, 0.5f);
            }
            side = now;

            if (blocks && Mathf.Abs(local.z) < 1.6f && Time.time - toldAt > 6f)
            {
                toldAt = Time.time;
                Sound.Play(Sfx.Reject, 0.35f);
                Captions.Show("filter", lets == Size.Small ? "[the slits hold you back: too big]" : "[the flaps won't budge: too small]", 2.5f);
            }

            float want = near && Fits && Mathf.Abs(local.z) < 4.5f ? 1f : 0f;
            if (want > 0f && open <= 0f && flaps.Length > 0) Sound.Play(Sfx.Flaps, 0.5f);
            open = Mathf.MoveTowards(open, want, Time.deltaTime * 4f);
            for (int i = 0; i < flaps.Length; i++) flaps[i].localRotation = shut[i] * Quaternion.Euler(Mathf.SmoothStep(0f, 78f, open), 0f, 0f);
            Paint();
        }

        private void Paint()
        {
            block.SetColor(BaseColor, Fits ? Fit : NoFit);
            foreach (Renderer r in lights) r.SetPropertyBlock(block);
        }
    }
}
