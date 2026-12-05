using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// A playable area (a room now, an organ's zone later). Cells under it count toward its infection percentage,
    /// which will open the organ's set piece once it passes a threshold.
    /// </summary>
    public sealed class Zone : MonoBehaviour
    {
        private static readonly List<Zone> All = new();

        [SerializeField] private string displayName = "Zone";
        [Tooltip("Size of the box (centred on this object) that counts as being in the zone.")]
        [SerializeField] private Vector3 size = new(40f, 20f, 40f);

        public string DisplayName => displayName;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        public void Configure(string zoneName, Vector3 boxSize)
        {
            displayName = zoneName;
            size = boxSize;
        }

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public static Zone At(Vector3 position)
        {
            foreach (Zone z in All)
            {
                Vector3 local = z.transform.InverseTransformPoint(position);
                if (Mathf.Abs(local.x) <= z.size.x * 0.5f && Mathf.Abs(local.y) <= z.size.y * 0.5f && Mathf.Abs(local.z) <= z.size.z * 0.5f)
                    return z;
            }
            return null;
        }

        public int CellCount => Count(false);
        public int TakenCount => Count(true);
        public float InfectedShare => CellCount == 0 ? 0f : TakenCount / (float)CellCount;

        private int Count(bool takenOnly)
        {
            int n = 0;
            foreach (HostCell c in HostCell.Cells)
                if (c.Zone == this && (!takenOnly || c.IsTaken)) n++;
            return n;
        }

        /// <summary>Every sleeping cell in this zone, for "wake them all".</summary>
        public void Sleeping(List<HostCell> into)
        {
            into.Clear();
            foreach (HostCell c in HostCell.Cells)
                if (c.Zone == this && c.State == HostCell.CellState.Sleeping) into.Add(c);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.color = new Color(0.55f, 0.95f, 0.78f, 0.5f);
            Gizmos.DrawWireCube(Vector3.zero, size);
        }
    }
}
