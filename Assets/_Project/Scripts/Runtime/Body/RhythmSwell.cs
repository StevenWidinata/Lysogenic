using UnityEngine;

namespace Lysogenic.Body
{
    /// <summary>Grows and shrinks between two scales: air sacs filling, a wall swelling shut.</summary>
    public sealed class RhythmSwell : RhythmReactor
    {
        [SerializeField] private Vector3 restScale = Vector3.one;
        [SerializeField] private Vector3 fullScale = Vector3.one * 1.5f;

        public void Configure(Vector3 rest, Vector3 full)
        {
            restScale = rest;
            fullScale = full;
        }

        private void FixedUpdate() => transform.localScale = Vector3.LerpUnclamped(restScale, fullScale, Sample());
    }
}
