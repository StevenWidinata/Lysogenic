using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Game;
using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only fight UI: corner brackets on the soft-locked immune cell (with its health pips, and "dizzy"
    /// while stunned, "weak spot!" while it's open), a short note when one pops or you pull off a perfect dodge, and
    /// when the ram and the dash are ready. The real UI comes later.
    /// </summary>
    public sealed class CombatHud : MonoBehaviour
    {
        private static readonly Color Mint = UiStyle.Mint;
        private static readonly Color Picked = UiStyle.Gold;
        private static readonly Color Spent = new(0.25f, 0.22f, 0.25f, 0.85f);
        private const float ToastTime = 2.5f;
        private const float FinisherShown = 0.9f;

        [SerializeField] private Camera viewCamera;
        [SerializeField] private SoftLock softLock;
        [SerializeField] private SpikeRam ram;
        [SerializeField] private Dash dash;

        private GUIStyle small, centred;
        private string toast;
        private float toastAt = -100f;

        public void Configure(Camera cam, SoftLock lockOn, SpikeRam spikeRam, Dash quickDash)
        {
            viewCamera = cam;
            softLock = lockOn;
            ram = spikeRam;
            dash = quickDash;
        }

        private void OnEnable()
        {
            ImmuneAgent.AnyPopped += OnPopped;
            Ambushes.Coming += OnAmbush;
            Ambushes.Beaten += OnAmbushBeaten;
        }

        private void OnDisable()
        {
            ImmuneAgent.AnyPopped -= OnPopped;
            Ambushes.Coming -= OnAmbush;
            Ambushes.Beaten -= OnAmbushBeaten;
        }

        private void OnAmbush() => Say("<b>Ambush!</b> They're coming for you.");
        private void OnAmbushBeaten(int exp) => Say($"<b>Ambush beaten.</b> +{exp} exp");

        private void Say(string text)
        {
            toast = text;
            toastAt = Time.unscaledTime;
        }

        private void OnPopped(ImmuneAgent a)
        {
            // A beaten boss stays beaten, and the boss bar says so.
            if (a is Boss) return;
            // The last of an ambush: that it's beaten is the news.
            Ambushes ambush = Ambushes.Current;
            if (ambush != null && ambush.Brought(a))
            {
                if (ambush.Left > 0) Say($"{a.ScanName} popped! {ambush.Left} to go.");
                return;
            }
            // One that came for a favour: the goal line counts them.
            if (FavourRunner.Current != null && FavourRunner.Current.Brought(a)) { Say($"{a.ScanName} popped!"); return; }
            Say($"{a.ScanName} popped! Another one swims in after about a minute.");
        }

        private void OnGUI()
        {
            UiStyle.Begin();
            if (softLock == null || !softLock.isActiveAndEnabled) return;
            if (viewCamera == null) viewCamera = Camera.main;
            if (viewCamera == null) return;
            MakeStyles();

            ImmuneAgent t = softLock.Target;
            if (t != null && t.CanBeHit) Brackets(t);

            if (ram != null && Event.current.type == EventType.Repaint) Counter();

            if (dash != null && Time.time - dash.LastPerfectAt < 0.6f && Time.unscaledTime - toastAt > 0.5f)
            {
                toast = "<b>Perfect dodge!</b> Time slows: hit back while it's open.";
                toastAt = Time.unscaledTime;
            }
            if (toast != null && Time.unscaledTime - toastAt < ToastTime)
            {
                float w = Mathf.Min(520f, Screen.width - 40f);
                var r = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.34f, w, 30f);
                UiStyle.PlateAt(r);
                UiStyle.Rounded(new Rect(r.x + 6f, r.y + 6f, 4f, r.height - 12f), Picked, 2f);
                UiStyle.Print(r, toast, centred);
            }

            // Ready lights, bottom left.
            float y = Screen.height - 34f;
            // Each plate as wide as its words (the key's name changes with the device and any remap).
            string attack = Prompts.Fill($"{Lysogenic.Progression.PlayerSpecies.Current.AttackName} ({{Ram}})");
            string dodge = Prompts.Fill("Dodge ({Dash})");
            float aw = centred.CalcSize(new GUIContent(attack)).x + 40f, dw = centred.CalcSize(new GUIContent(dodge)).x + 40f;
            ReadyRight = 22f + aw + dw;
            Ready(new Rect(16f, y, aw, 22f), "attack", UiStyle.AttackRed, attack, ram != null ? ReadyShare(ram.ReadyAt, ram.Cooldown + 0.25f) : 1f);
            Ready(new Rect(22f + aw, y, dw, 22f), "t-moving", TraitLook.Colour(Lysogenic.Progression.Trait.Moving), dodge, dash != null ? ReadyShare(dash.ReadyAt, dash.Cooldown + 0.18f) : 1f);
        }

        /// <summary>
        /// Your run of hits, right of the middle where it doesn't cover the fight: the number, how long is left to carry it
        /// on, and the name of the finisher that just landed. Gold once the run adds damage. Nothing shows for a single hit.
        /// </summary>
        private void Counter()
        {
            int hits = ram.Hits;
            // Clear of the name of whatever is in the crosshair, on a small screen too.
            float x = Mathf.Min(Screen.width - 150f, Mathf.Max(Screen.width * 0.66f, Screen.width * 0.5f + 330f)), y = Screen.height * 0.4f;
            bool named = Time.time - ram.LastFinisherAt < FinisherShown;
            if (hits >= 2)
            {
                Matrix4x4 was = GUI.matrix;
                float pop = GameSettings.ReduceMotion ? 0f : Mathf.Clamp01(1f - (Time.time - ram.LastHitAt) / 0.14f);
                if (pop > 0f) GUIUtility.ScaleAroundPivot(Vector2.one * (1f + 0.3f * pop), new Vector2(x + 45f, y + 24f));
                UiStyle.InkedHeadline(new Rect(x, y, 90f, 48f), hits.ToString(), 44, ComboMath.BonusDamage(hits) > 0 ? UiStyle.Gold : UiStyle.Paper);
                GUI.matrix = was;
                UiStyle.Bar(new Rect(x + 13f, y + 54f, 64f, 5f), ram.RunLeft, ComboMath.BonusDamage(hits) > 0 ? UiStyle.Gold : UiStyle.Paper, Spent);
            }
            if (ram.BurstReady != null)
                UiStyle.Print(new Rect(x - 65f, y + 98f, 220f, 22f), Prompts.Fill("{Burst}  burst the infected cell"), centred);
            if (!named) return;
            string move = ComboMath.Name(ram.LastFinisher);
            if (move != null) UiStyle.InkedHeadline(new Rect(x - 65f, y + 64f, 220f, 30f), move, 22, UiStyle.Paper);
        }

        private void Brackets(ImmuneAgent a)
        {
            Vector3 c = viewCamera.WorldToScreenPoint(a.transform.position);
            if (c.z <= 0f) return;
            Vector3 edge = viewCamera.WorldToScreenPoint(a.transform.position + viewCamera.transform.right * a.BodyRadius * 1.25f);
            float half = Mathf.Clamp(Mathf.Abs(edge.x - c.x), 14f, 160f);
            float x = c.x, y = Screen.height - c.y;
            Color col = a.WeakSpotOpen ? new Color(1f, 0.94f, 0.55f) : softLock.IsPicked ? Picked : Mint;
            bool hit = Time.time - a.LastHitAt < 0.15f;
            if (hit) col = Color.white;
            float len = Mathf.Max(6f, half * 0.4f), th = 2f;
            for (int sx = -1; sx <= 1; sx += 2)
            for (int sy = -1; sy <= 1; sy += 2)
            {
                float cx = x + sx * half, cy = y + sy * half;
                Fill(new Rect(sx < 0 ? cx : cx - len, cy - th * 0.5f, len, th), col);
                Fill(new Rect(cx - th * 0.5f, sy < 0 ? cy : cy - len, th, len), col);
            }

            // Health pips under it, and the daze.
            const float pip = 8f, gap = 3f;
            int max = a.MaxHealth;
            float w = max * pip + (max - 1) * gap;
            float px = x - w * 0.5f, py = y + half + 6f;
            for (int i = 0; i < max; i++) Fill(new Rect(px + i * (pip + gap), py, pip, pip), i < a.Health ? col : Spent);
            if (a.WeakSpotOpen) UiStyle.Print(new Rect(x - 80f, y - half - 24f, 160f, 20f), "<b><color=#FFF08C>weak spot! x2</color></b>", centred);
            else if (a.IsStunned) UiStyle.Print(new Rect(x - 60f, y - half - 24f, 120f, 20f), "<b>dizzy</b>", centred);
            if (Time.time - a.LastHitAt < 0.6f && a.LastHitWeakSpot)
                UiStyle.Print(new Rect(x - 80f, y - half - 44f, 160f, 20f), "<b>critical!</b>", centred);
        }

        /// <summary>Where the attack and dodge plates end, so the skill bar can start after them.</summary>
        public static float ReadyRight { get; private set; }

        private static float ReadyShare(float readyAt, float span) =>
            span <= 0f ? 1f : Mathf.Clamp01(1f - (readyAt - Time.time) / span);

        private void Ready(Rect r, string icon, Color colour, string label, float share)
        {
            UiStyle.PlateAt(r);
            Fill(new Rect(r.x, r.yMax - 3f, r.width * share, 3f), share >= 1f ? colour : Spent);
            UiStyle.Picture(icon, new Vector2(r.x + 13f, r.center.y - 1f), 1);
            UiStyle.Print(new Rect(r.x + 22f, r.y, r.width - 26f, r.height), label, centred);
        }

        private void MakeStyles()
        {
            if (small != null) return;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, alignment = TextAnchor.MiddleLeft };
            small.normal.textColor = Color.white;
            centred = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
        }

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);
    }
}
