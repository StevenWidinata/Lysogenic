using System;
using System.Collections.Generic;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The places you've been (Phase 38): every chamber and vessel you've swum into, kept in the save, so the map only draws
    /// what you've found. Also the names places go by on the map and when you first swim in.
    /// </summary>
    public static class Explored
    {
        private static readonly HashSet<string> Keys = new();

        /// <summary>A place seen for the first time.</summary>
        public static event Action<string, string> Found;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Keys.Clear();
            Found = null;
        }

        public static IEnumerable<string> All => Keys;
        public static int Count => Keys.Count;
        public static bool Has(string zone, string piece) => Keys.Contains(GameState.CellKey(zone, piece));

        public static void Restore(IEnumerable<string> keys)
        {
            Keys.Clear();
            if (keys != null) foreach (string k in keys) if (!string.IsNullOrEmpty(k)) Keys.Add(k);
        }

        /// <summary>You're here. True the first time.</summary>
        public static bool Mark(string zone, string piece, bool quiet = false)
        {
            if (string.IsNullOrEmpty(zone) || string.IsNullOrEmpty(piece) || !Keys.Add(GameState.CellKey(zone, piece))) return false;
            if (!quiet) Found?.Invoke(zone, piece);
            return true;
        }

        /// <summary>What a chamber or a statue's place is called, or null for one with no name of its own (a side room, a vessel).</summary>
        public static string NameOf(string zone, string piece)
        {
            if (string.IsNullOrEmpty(piece)) return null;
            int colon = piece.IndexOf(": ", StringComparison.Ordinal);
            if (colon >= 0) piece = piece.Substring(colon + 2);
            if (piece == "Body" && zone == GoalLine.StomachZone) return "Stomach Body";
            if (piece.EndsWith(" Room") && !piece.EndsWith("'s Room")) return null;
            return piece;
        }

        /// <summary>Whether <paramref name="at"/> is inside this chamber.</summary>
        public static bool Inside(JunctionChamber c, Vector3 at)
        {
            float r = c.Radius + 0.5f;
            return (at - c.transform.position).sqrMagnitude <= r * r;
        }

        /// <summary>Whether <paramref name="at"/> is inside this vessel.</summary>
        public static bool Inside(ProceduralTube t, Vector3 at)
        {
            if (t.Path == null) return false;
            TubePath.Sample s = t.Path.Nearest(at);
            float r = s.Radius + 0.5f;
            return (at - s.Position).sqrMagnitude <= r * r && t.Path.BeyondEnds(at, s) <= 0.5f;
        }
    }
}
