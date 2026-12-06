using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// The cough's air: while <see cref="Strength"/> is up, everything in the airways is blasted back towards the
    /// throat, down each tube's length and out of each chamber through the way it came in. Crawlers grip the wall, so
    /// it only moves swimmers (and copies); they end up piled against the top of the trachea, unharmed.
    /// </summary>
    public sealed class CoughBlast : MonoBehaviour, IFlowSource
    {
        [SerializeField] private ProceduralTube[] airways;
        [SerializeField] private JunctionChamber[] chambers;
        [Tooltip("For each chamber, the world direction towards the throat.")]
        [SerializeField] private Vector3[] chamberOut;

        /// <summary>Speed of the blast right now, m/s. 0 = no cough.</summary>
        public float Strength { get; set; }

        public void Configure(ProceduralTube[] tubes, JunctionChamber[] rooms, Vector3[] outward)
        {
            airways = tubes;
            chambers = rooms;
            chamberOut = outward;
        }

        private void OnEnable() => FlowField.Register(this);

        private void OnDisable()
        {
            FlowField.Unregister(this);
            Strength = 0f;
        }

        public bool TrySample(Vector3 position, out Vector3 flow)
        {
            flow = Vector3.zero;
            if (Strength <= 0.01f) return false;
            if (airways != null)
            {
                foreach (ProceduralTube tube in airways)
                {
                    if (tube == null || tube.Path == null) continue;
                    if (tube.Path.BeyondEnds(position) > 0.25f) continue;
                    TubePath.Sample s = tube.Path.Nearest(position);
                    if ((position - s.Position).sqrMagnitude > s.Radius * s.Radius * 1.2f) continue;
                    // Every airway runs from the throat end, so back along it is out.
                    flow = -s.Tangent * Strength;
                    return true;
                }
            }
            if (chambers != null)
            {
                for (int i = 0; i < chambers.Length; i++)
                {
                    JunctionChamber c = chambers[i];
                    if (c == null || chamberOut == null || i >= chamberOut.Length) continue;
                    if ((position - c.transform.position).sqrMagnitude > c.Radius * c.Radius * 1.1f) continue;
                    flow = chamberOut[i].normalized * Strength;
                    return true;
                }
            }
            return false;
        }
    }
}
