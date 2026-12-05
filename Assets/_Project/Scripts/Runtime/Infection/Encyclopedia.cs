using System;
using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>One notebook entry. Every entry has the same three short parts, and the last one is always a gameplay hint.</summary>
    [Serializable]
    public sealed class EncyclopediaEntry
    {
        [Tooltip("Stable id for saves, e.g. lining-cell.")]
        public string id;
        public string title;
        [TextArea] public string whatItIs;
        [TextArea] public string whatItDoes;
        [TextArea] public string whatItMeansForYou;
    }

    /// <summary>Something the virus can scan: a cell now, immune agents and structures later.</summary>
    public interface IScannable
    {
        string ScanName { get; }
        EncyclopediaEntry Entry { get; }
    }

    /// <summary>
    /// What the player has scanned this session. Placeholder until the notebook UI (Phase 17) and saving (Phase 10).
    /// </summary>
    public static class Encyclopedia
    {
        private static readonly List<EncyclopediaEntry> Known = new();
        private static readonly HashSet<string> KnownIds = new();

        public static event Action<EncyclopediaEntry> Learned;
        public static IReadOnlyList<EncyclopediaEntry> Entries => Known;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Known.Clear();
            KnownIds.Clear();
            Learned = null;
        }

        public static bool IsKnown(EncyclopediaEntry entry) => entry != null && KnownIds.Contains(entry.id);

        /// <summary>Returns true if this was new.</summary>
        public static bool Learn(EncyclopediaEntry entry)
        {
            if (entry == null || !KnownIds.Add(entry.id)) return false;
            Known.Add(entry);
            Learned?.Invoke(entry);
            return true;
        }
    }
}
