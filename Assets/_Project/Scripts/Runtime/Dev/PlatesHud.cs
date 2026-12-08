using Lysogenic.Combat;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only health UI: a row of hexagon shell plates in the top left. A plate that's knocked off flashes
    /// and stays cracked; the one growing back fills up from the bottom. Also a short note when a resting cell
    /// lights up. The real UI comes in Phase 17.
    /// </summary>
    public sealed class PlatesHud : MonoBehaviour
    {
        private static readonly Color Mint = new(0.55f, 0.95f, 0.78f);
        private static readonly Color Lost = new(0.22f, 0.16f, 0.2f, 0.85f);
        private static readonly Color Coral = new(0.93f, 0.38f, 0.34f);
        private const float Size = 30f, Gap = 6f, FlashTime = 0.7f, ToastTime = 3f;

        [SerializeField] private ShellPlates plates;

        private Texture2D hex;
        private GUIStyle small, centred;
        private DevOverlay dev;
        private string toast;
        private float toastAt = -100f;

        public void Configure(ShellPlates shellPlates) => plates = shellPlates;

        private void OnEnable() => RestingCell.Lit += OnLit;
        private void OnDisable() => RestingCell.Lit -= OnLit;

        private void OnLit(RestingCell c)
        {
            toast = $"{c.DisplayName} lit. If you're popped, you come back here.";
            toastAt = Time.unscaledTime;
        }

        private void OnGUI()
        {
            if (plates == null || !plates.isActiveAndEnabled) return;
            MakeStyles();
            if (dev == null) dev = GetComponent<DevOverlay>();
            float x = 16f, y = dev != null && dev.Visible ? 124f : 16f;

            var panel = new Rect(x, y, plates.Max * (Size + Gap) + 96f, Size + 16f);
            Fill(panel, new Color(0f, 0f, 0f, 0.45f));
            float sinceHit = Time.time - plates.LastHitAt;
            bool flashing = sinceHit < FlashTime && Mathf.Repeat(sinceHit * 10f, 2f) < 1f;
            for (int i = 0; i < plates.Max; i++)
            {
                var r = new Rect(x + 8f + i * (Size + Gap), y + 8f, Size, Size);
                if (i < plates.Current) Hex(r, Mint);
                else
                {
                    bool justLost = sinceHit < FlashTime && i < plates.Current + plates.LastHitPlates;
                    Hex(r, justLost && flashing ? Coral : Lost);
                    if (i == plates.Current && plates.IsRegrowing) HexFill(r, plates.RegrowProgress, new Color(Mint.r, Mint.g, Mint.b, 0.7f));
                    else Crack(r);
                }
            }
            string label = plates.IsRegrowing ? "regrowing" : $"{plates.Current}/{plates.Max}";
            GUI.Label(new Rect(x + 8f + plates.Max * (Size + Gap), y + 8f, 90f, Size), label, small);

            if (toast != null && Time.unscaledTime - toastAt < ToastTime)
            {
                float w = Mathf.Min(520f, Screen.width - 40f);
                var t = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.22f, w, 32f);
                Fill(t, new Color(0f, 0f, 0f, 0.6f));
                Fill(new Rect(t.x, t.y, 4f, t.height), Mint);
                GUI.Label(t, toast, centred);
            }
        }

        private void Hex(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, HexTexture());
            GUI.color = was;
        }

        /// <summary>The bottom <paramref name="amount"/> of a hexagon.</summary>
        private void HexFill(Rect r, float amount, Color c)
        {
            amount = Mathf.Clamp01(amount);
            if (amount <= 0f) return;
            Color was = GUI.color;
            GUI.color = c;
            var part = new Rect(r.x, r.yMax - r.height * amount, r.width, r.height * amount);
            GUI.DrawTextureWithTexCoords(part, HexTexture(), new Rect(0f, 0f, 1f, amount));
            GUI.color = was;
        }

        /// <summary>A dark crack across a lost plate.</summary>
        private static void Crack(Rect r)
        {
            Matrix4x4 was = GUI.matrix;
            GUIUtility.RotateAroundPivot(-55f, r.center);
            Fill(new Rect(r.center.x - r.width * 0.42f, r.center.y - 1f, r.width * 0.84f, 2f), new Color(0f, 0f, 0f, 0.75f));
            GUI.matrix = was;
        }

        /// <summary>A white pointy-topped hexagon with soft edges, made once.</summary>
        private Texture2D HexTexture()
        {
            if (hex != null) return hex;
            const int n = 64;
            hex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
            float radius = n * 0.5f - 1f, sqrt3 = Mathf.Sqrt(3f);
            for (int py = 0; py < n; py++)
            for (int px = 0; px < n; px++)
            {
                float dx = Mathf.Abs(px + 0.5f - n * 0.5f), dy = Mathf.Abs(py + 0.5f - n * 0.5f);
                // Inside when within both the flat sides and the slanted ones (distance to the nearest edge, px).
                float edge = Mathf.Min(radius * sqrt3 * 0.5f - dx, (radius - dy - dx / sqrt3) * sqrt3 * 0.5f);
                hex.SetPixel(px, py, new Color(1f, 1f, 1f, Mathf.Clamp01(edge + 0.5f)));
            }
            hex.Apply();
            return hex;
        }

        private void OnDestroy()
        {
            if (hex != null) Destroy(hex);
        }

        private void MakeStyles()
        {
            if (small != null) return;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, alignment = TextAnchor.MiddleLeft };
            small.normal.textColor = Color.white;
            centred = new GUIStyle(small) { alignment = TextAnchor.MiddleCenter };
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }
    }
}
