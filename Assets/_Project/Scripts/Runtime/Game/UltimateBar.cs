using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Progression;
using Lysogenic.Species;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// Your skill and your ultimate along the bottom of the screen (the owner's playtest, 2026-12-31): the ultimate is a
    /// long bar with how full it is in numbers, gold once it's ready, and it runs down while a lasting one is on. What you
    /// just earned shows pale for a moment before the bar catches up. The skill beside it fills as it comes back.
    /// Drawn by the plates HUD.
    /// </summary>
    public static class UltimateBar
    {
        public const float Height = 36f, Wide = 500f;
        /// <summary>Room kept for the attack and dodge plates on the left, and for the alert on the right.</summary>
        private const float LeftRoom = 306f, RightRoom = 246f, Gap = 6f;
        private const float CatchUp = 0.6f, FlashTime = 0.5f;

        private static float shown, readyAt = -10f;
        private static bool wasReady;
        private static GUIStyle label, value;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            shown = 0f;
            readyAt = -10f;
            wasReady = false;
        }

        /// <summary>How full, in words: never "100%" before it can be used.</summary>
        public static string Amount(float charge) =>
            charge >= 1f ? "Ready" : $"{Mathf.Clamp(Mathf.FloorToInt(charge * 100f + 0.001f), 0, 99)}%";

        /// <summary>Where both go on a screen this size: the skill first, then the ultimate. No skill plate if there's no room.</summary>
        public static void Place(float width, float height, out Rect skill, out Rect ultimate)
        {
            float left = Mathf.Max((width - Wide) * 0.5f, LeftRoom);
            float right = Mathf.Min(left + Wide, width - RightRoom);
            float y = height - Height - 6f;
            float room = right - left;
            if (room < 330f)
            {
                float w = Mathf.Max(150f, room);
                skill = Rect.zero;
                ultimate = new Rect(Mathf.Max(8f, right - w), y, w, Height);
                return;
            }
            float s = Mathf.Round(room * 0.34f);
            skill = new Rect(left, y, s, Height);
            ultimate = new Rect(left + s + Gap, y, room - s - Gap, Height);
        }

        public static void Draw(SpeciesAbilities abilities, bool shieldUp)
        {
            if (Event.current.type != EventType.Repaint) return;
            MakeStyles();
            Place(Screen.width, Screen.height, out Rect skill, out Rect ultimate);
            SpeciesInfo s = PlayerSpecies.Current;
            if (skill.width > 0f) Skill(skill, s, abilities, shieldUp);
            Ultimate(ultimate, s, abilities);
        }

        private static void Skill(Rect r, SpeciesInfo s, SpeciesAbilities abilities, bool shieldUp)
        {
            float left = abilities != null ? abilities.SkillCooldownLeft : 0f;
            float span = Mathf.Max(0.01f, s.SkillCooldown * SpeciesAbilities.SkillWait);
            bool ready = left <= 0f;
            string when = shieldUp ? "On" : ready ? "Ready" : $"{Mathf.CeilToInt(left)} s";
            Row(r, $"{{Skill}}  {s.Skill}", when, shieldUp || ready ? UiStyle.MintLight : UiStyle.PlateTextSoft);
            Rect bar = Track(r);
            UiStyle.Bar(bar, 1f - Mathf.Clamp01(left / span), ready ? UiStyle.Mint : UiStyle.MintDark, Color.clear);
        }

        private static void Ultimate(Rect r, SpeciesInfo s, SpeciesAbilities abilities)
        {
            float charge = PlayerSpecies.Charge;
            bool ready = PlayerSpecies.UltimateReady;
            if (ready && !wasReady) readyAt = Time.unscaledTime;
            wasReady = ready;
            // A new game, a load or firing it: the bar goes straight there. Earning some: it catches up.
            shown = charge < shown || GameSettings.ReduceMotion ? charge
                : Mathf.MoveTowards(shown, charge, Time.unscaledDeltaTime * CatchUp);

            bool running = Disguise.AllFresh;
            string name = Facts.Held ? "Fills as you fight, take cells and sneak past" : $"{{Ultimate}}  Ultimate: {s.Ultimate}";
            string how = running ? $"{Mathf.CeilToInt(Disguise.FreshLeft)} s left" : Amount(charge);
            Row(r, name, how, running || ready ? UiStyle.Gold : UiStyle.PlateText);

            Rect bar = Track(r);
            if (running)
            {
                float span = abilities != null ? Mathf.Max(1f, abilities.NewShapeSeconds) : 20f;
                UiStyle.Bar(bar, Mathf.Clamp01(Disguise.FreshLeft / span), UiStyle.Gold, Color.clear);
                return;
            }
            if (charge > shown + 0.002f) UiStyle.Bar(bar, charge, UiStyle.MintLight, Color.clear);
            UiStyle.Bar(bar, shown, ready ? UiStyle.Gold : UiStyle.Mint, Color.clear);
            float flash = GameSettings.ReduceMotion ? 0f : 1f - (Time.unscaledTime - readyAt) / FlashTime;
            if (ready && flash > 0f) UiStyle.Rounded(bar, new Color(1f, 1f, 1f, 0.8f * flash), bar.height * 0.5f);
        }

        private static void Row(Rect r, string left, string right, Color rightColour)
        {
            UiStyle.PlateAt(r);
            UiStyle.Print(new Rect(r.x + 12f, r.y + 3f, r.width - 24f, 18f), left, label);
            value.normal.textColor = rightColour;
            UiStyle.Print(new Rect(r.x + 12f, r.y + 3f, r.width - 24f, 18f), $"<b>{right}</b>", value);
        }

        private static Rect Track(Rect r)
        {
            var bar = new Rect(r.x + 12f, r.yMax - 13f, r.width - 24f, 7f);
            UiStyle.Rounded(bar, UiStyle.PlateTrack, bar.height * 0.5f);
            return bar;
        }

        private static void MakeStyles()
        {
            if (label != null) return;
            label = UiStyle.Label(UiStyle.Small, UiStyle.PlateText, TextAnchor.MiddleLeft);
            value = UiStyle.Label(UiStyle.Small, UiStyle.PlateText, TextAnchor.MiddleRight);
        }
    }
}
