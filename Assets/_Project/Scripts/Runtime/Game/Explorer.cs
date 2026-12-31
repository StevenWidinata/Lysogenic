using System.Collections.Generic;
using Lysogenic.Immune;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Notes where you've been as you swim (for the map), and says a place's name the first time you come into it, in big
    /// letters for a moment.
    /// </summary>
    public sealed class Explorer : MonoBehaviour
    {
        private const float Every = 0.3f, NameSeconds = 2.6f;

        private readonly List<JunctionChamber> chambers = new();
        private readonly List<ProceduralTube> tubes = new();
        private string zone, saying;
        private float nextLook, saidAt = -100f;

        /// <summary>The place's name on screen now, or null.</summary>
        public string Saying => Time.unscaledTime - saidAt < NameSeconds ? saying : null;
        /// <summary>The chamber or vessel you're in, by its object's name.</summary>
        public string Here { get; private set; }

        private void OnEnable() => Explored.Found += OnFound;
        private void OnDisable() => Explored.Found -= OnFound;

        private void OnFound(string where, string piece)
        {
            string name = Explored.NameOf(where, piece);
            // Vessels have names too, but they're ways through, not places.
            bool chamber = false;
            foreach (JunctionChamber c in chambers) if (c != null && c.name == piece) chamber = true;
            if (name == null || !chamber) return;
            saying = name;
            saidAt = Time.unscaledTime;
        }

        private void Update()
        {
            GameSession session = GameSession.Current;
            if (session == null || session.State != GameSession.Mode.Playing || Time.timeScale <= 0f || Time.time < nextLook) return;
            nextLook = Time.time + Every;
            ImmuneTarget you = ImmuneTarget.Current;
            if (you == null) return;
            if (zone != session.ZoneName || (chambers.Count > 0 && chambers[0] == null)) Learn(session);
            Look(you.transform.position);
        }

        /// <summary>The zone's chambers and vessels. The places its lit statues stand in count as seen, and a finished organ is all seen.</summary>
        private void Learn(GameSession session)
        {
            zone = session.ZoneName;
            chambers.Clear();
            tubes.Clear();
            chambers.AddRange(FindObjectsByType<JunctionChamber>(FindObjectsSortMode.None));
            tubes.AddRange(FindObjectsByType<ProceduralTube>(FindObjectsSortMode.None));
            foreach (RestingCell r in RestingCell.All) if (r.IsLit) Look(r.ExitPoint, quiet: true);
            BodyPart part = BodyAtlas.ForZone(zone);
            if (part == null || part.Kind != BodyPartKind.Organ || !session.IsOrganFinished(part.Id)) return;
            foreach (JunctionChamber c in chambers) Explored.Mark(zone, c.name, quiet: true);
            foreach (ProceduralTube t in tubes) Explored.Mark(zone, t.name, quiet: true);
        }

        private void Look(Vector3 at, bool quiet = false)
        {
            foreach (ProceduralTube t in tubes)
                if (t != null && Explored.Inside(t, at)) { Explored.Mark(zone, t.name, quiet); if (!quiet) Here = t.name; }
            // A chamber wins over the end of a vessel that pokes into it.
            foreach (JunctionChamber c in chambers)
                if (c != null && Explored.Inside(c, at)) { Explored.Mark(zone, c.name, quiet); if (!quiet) Here = c.name; }
        }

        private void OnGUI()
        {
            string name = Saying;
            if (name == null || Event.current.type != EventType.Repaint || Time.timeScale <= 0f || GuidedStart.Active) return;
            // Not over a boss's bar or in the middle of a fight.
            if (Lysogenic.Dev.BossHud.BarUp) return;
            UiStyle.Begin();
            float t = Time.unscaledTime - saidAt;
            float a = Mathf.Clamp01(t / 0.25f) * Mathf.Clamp01((NameSeconds - t) / 0.5f);
            Color was = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            UiStyle.InkedHeadline(new Rect(0f, Screen.height * 0.27f, Screen.width, 60f), name, 40, UiStyle.Paper);
            GUI.color = was;
        }
    }
}
