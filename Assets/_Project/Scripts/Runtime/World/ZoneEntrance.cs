using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>A named place where you arrive in a zone: from a gate, or when the game starts.</summary>
    public sealed class ZoneEntrance : MonoBehaviour
    {
        private static readonly List<ZoneEntrance> All = new();

        [SerializeField] private string id = "start";

        public string Id => id;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => All.Clear();

        public void Configure(string entranceId) => id = entranceId;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public static ZoneEntrance Find(string entranceId)
        {
            foreach (ZoneEntrance e in All) if (e.id == entranceId) return e;
            return null;
        }
    }
}
