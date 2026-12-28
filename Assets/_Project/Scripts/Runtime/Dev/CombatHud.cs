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

        private void OnEnable() => ImmuneAgent.AnyPopped += OnPopped;
        private void OnDisable() => ImmuneAgent.AnyPopped -= OnPopped;

        private void OnPopped(ImmuneAgent a)
        {
            // A beaten boss stays beaten, and the boss bar says so.
            if (a is Boss) return;
            toast = $"{a.ScanName} popped! Another one swims in after about a minute.";
            toastAt = Time.unscaledTime;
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
            float aw = centred.CalcSize(new GUIContent(attack)).x + 20f, dw = centred.CalcSize(new GUIContent(dodge)).x + 20f;
            Ready(new Rect(16f, y, aw, 22f), attack, ram != null ? ReadyShare(ram.ReadyAt, ram.Cooldown + 0.25f) : 1f);
            Ready(new Rect(22f + aw, y, dw, 22f), dodge, dash != null ? ReadyShare(dash.ReadyAt, dash.Cooldown + 0.18f) : 1f);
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

        private static float ReadyShare(float readyAt, float span) =>
            span <= 0f ? 1f : Mathf.Clamp01(1f - (readyAt - Time.time) / span);

        private void Ready(Rect r, string label, float share)
        {
            UiStyle.PlateAt(r);
            Fill(new Rect(r.x, r.yMax - 3f, r.width * share, 3f), share >= 1f ? Mint : Spent);
            UiStyle.Print(r, label, centred);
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
