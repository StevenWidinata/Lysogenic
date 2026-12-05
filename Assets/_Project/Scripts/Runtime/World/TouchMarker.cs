using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>Grey-box goal: lights up the first time the player touches it. The test course counts them.</summary>
    [RequireComponent(typeof(Collider))]
    public sealed class TouchMarker : MonoBehaviour
    {
        private static readonly List<TouchMarker> All = new();

        [SerializeField] private Renderer display;
        [SerializeField] private Material touchedMaterial;

        public static int Total => All.Count;
        public static int Touched { get; private set; }
        public bool IsTouched { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            All.Clear();
            Touched = 0;
        }

        public void Configure(Renderer renderer, Material onMaterial)
        {
            display = renderer;
            touchedMaterial = onMaterial;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        private void OnTriggerEnter(Collider other)
        {
            if (IsTouched || other.attachedRigidbody == null || !other.attachedRigidbody.CompareTag("Player")) return;
            IsTouched = true;
            Touched++;
            if (display != null && touchedMaterial != null) display.sharedMaterial = touchedMaterial;
        }
    }
}
