using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// Something scannable that covers part of a bigger scannable, like a stripe of cilia on a bronchus wall. When the
    /// scan lands on the bigger one, the scanner asks every region whether it covers the point it hit.
    /// </summary>
    public interface IScanRegion : IScannable
    {
        bool Covers(Vector3 point);
    }

    /// <summary>
    /// Makes a structure of the body scannable (a wall of the trachea, an air sac, a red blood cell), with its text
    /// from the <see cref="NotebookCatalog"/>. Put it on the object with the collider, or on a parent of it.
    /// </summary>
    public sealed class NotebookScanTarget : MonoBehaviour, IScannable
    {
        private static readonly List<IScanRegion> Regions = new();

        [Tooltip("A catalogue id, e.g. trachea.")]
        [SerializeField] private string entryId;

        public string EntryId => entryId;
        public EncyclopediaEntry Entry => NotebookCatalog.EntryFor(entryId);
        public string ScanName => Entry != null ? Entry.title : name;

        public void Configure(string id) => entryId = id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Regions.Clear();

        public static void AddRegion(IScanRegion region)
        {
            if (region != null && !Regions.Contains(region)) Regions.Add(region);
        }

        public static void RemoveRegion(IScanRegion region) => Regions.Remove(region);

        /// <summary>What a scan that hit <paramref name="hit"/> at <paramref name="point"/> is really looking at.</summary>
        public static IScannable Resolve(IScannable hit, Vector3 point)
        {
            if (hit is not NotebookScanTarget) return hit;
            foreach (IScanRegion r in Regions)
                if (r.Covers(point)) return r;
            return hit;
        }
    }
}
