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
        // Every entry the loaded world has, so ids from a save can be turned back into entries.
        private static readonly Dictionary<string, EncyclopediaEntry> Registered = new();

        public static event Action<EncyclopediaEntry> Learned;
        public static IReadOnlyList<EncyclopediaEntry> Entries => Known;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Known.Clear();
            KnownIds.Clear();
            Registered.Clear();
            Learned = null;
        }

        public static IEnumerable<string> KnownIdList => KnownIds;

        /// <summary>Something scannable exists. If a save already knew it, it shows up in the notebook.</summary>
        public static void Register(EncyclopediaEntry entry)
        {
            if (entry == null || string.IsNullOrEmpty(entry.id)) return;
            Registered[entry.id] = entry;
            if (KnownIds.Contains(entry.id) && !Known.Contains(entry)) AddKnown(entry);
        }

        /// <summary>Forget everything (new game), or replace it with a save's ids, without cards popping up.</summary>
        public static void Restore(IEnumerable<string> ids)
        {
            Known.Clear();
            KnownIds.Clear();
            if (ids == null) return;
            foreach (string id in ids)
            {
                if (string.IsNullOrEmpty(id) || !KnownIds.Add(id)) continue;
                if (Registered.TryGetValue(id, out EncyclopediaEntry e)) AddKnown(e);
            }
        }

        private static void AddKnown(EncyclopediaEntry entry)
        {
            foreach (EncyclopediaEntry k in Known) if (k.id == entry.id) return;
            Known.Add(entry);
        }

        public static bool IsKnown(EncyclopediaEntry entry) => entry != null && KnownIds.Contains(entry.id);

        /// <summary>Returns true if this was new.</summary>
        public static bool Learn(EncyclopediaEntry entry)
        {
            if (entry == null) return false;
            if (!string.IsNullOrEmpty(entry.id)) Registered[entry.id] = entry;
            if (!KnownIds.Add(entry.id)) return false;
            Known.Add(entry);
            Learned?.Invoke(entry);
            return true;
        }
    }
}
