using Lysogenic.Combat;
using Lysogenic.Immune;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using Lysogenic.Game;
using Lysogenic.Core;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only health UI: a row of hexagon shell plates in the top left. A plate that's knocked off flashes
    /// and stays cracked; the one growing back fills up from the bottom. Under them, your level and a bar towards the
    /// next, with the exp you just picked up, and your skill and ultimate along the bottom (<see cref="UltimateBar"/>). Also a short note when a resting cell lights up, when you level up, and
    /// when a popped cell has no exp left to give, when you slip past one unseen, and what a food chest gave you. The real UI comes in Phase 22.
    /// </summary>
    public sealed class PlatesHud : MonoBehaviour
    {
        private static readonly Color Mint = UiStyle.Mint;
        private static readonly Color Lost = new(0.22f, 0.16f, 0.2f, 0.85f);
        private static readonly Color Coral = UiStyle.Coral;
        private static readonly Color Gold = UiStyle.Gold;
        private const float Size = 30f, Gap = 6f, FlashTime = 0.7f, ToastTime = 3f;

        [SerializeField] private ShellPlates plates;

        private Texture2D hex;
        private GUIStyle small, centred;
        private DevOverlay dev;
        private string toast;
        private float toastAt = -100f;
        private Color toastColor = Mint;
        private int gained;
        private float gainedAt = -100f;
        private SpeciesAbilities abilities;
        private bool wasReady, wasFresh;

        public void Configure(ShellPlates shellPlates) => plates = shellPlates;

        private void OnEnable()
        {
            RestingCell.Lit += OnLit;
            Experience.Gained += OnGained;
            Wallet.Earned += OnEarned;
            Lysogenic.World.SugarCrystal.Taken += OnSugar;
            Experience.LevelledUp += OnLevelledUp;
            ExpDrops.Rewarded += OnRewarded;
            SneakExp.SlippedPast += OnSlippedPast;
            FoodChest.Absorbed += OnAbsorbed;
            SpeciesAbilities.Switched += OnSwitched;
            SpeciesAbilities.Used += OnUsed;
            Colony.Planted += OnPlanted;
            Colony.Lost += OnColonyLost;
            SpeciesAbilities.Refused += OnRefused;
            SpeciesAbilities.Bloomed += OnBloomed;
            if (plates != null && plates.TryGetComponent(out ImmuneTarget t)) { target = t; target.Blocked += OnBlocked; }
        }

        private void OnDisable()
        {
            RestingCell.Lit -= OnLit;
            Experience.Gained -= OnGained;
            Wallet.Earned -= OnEarned;
            Lysogenic.World.SugarCrystal.Taken -= OnSugar;
            Experience.LevelledUp -= OnLevelledUp;
            ExpDrops.Rewarded -= OnRewarded;
            SneakExp.SlippedPast -= OnSlippedPast;
            FoodChest.Absorbed -= OnAbsorbed;
            SpeciesAbilities.Switched -= OnSwitched;
            SpeciesAbilities.Used -= OnUsed;
            Colony.Planted -= OnPlanted;
            Colony.Lost -= OnColonyLost;
            SpeciesAbilities.Refused -= OnRefused;
            SpeciesAbilities.Bloomed -= OnBloomed;
            if (target != null) target.Blocked -= OnBlocked;
            target = null;
        }

        private ImmuneTarget target;

        private void OnPlanted(Colony c) =>
            Toast("Colony planted. {Dock} beside it to slip in: hide, regrow plates and mutate. You come back at the last one you rested in.", Mint);

        private void OnColonyLost(Colony c, string by) =>
            Toast(by != null && by.ToLowerInvariant().Contains("macrophage") ? $"A {Lower(by)} ate one of your seedling colonies."
                : $"A {Lower(by ?? "immune cell")} scraped away one of your colonies.", Coral);

        private void OnRefused(string why) => Toast(why, Coral);

        private void OnBloomed(int grew, int spores) =>
            Toast(spores > 0 ? $"Bloom! {grew} {(grew == 1 ? "colony" : "colonies")} grew and {spores} {(spores == 1 ? "spore" : "spores")} flew off to start new ones. That was loud."
                : $"Bloom! {grew} {(grew == 1 ? "colony" : "colonies")} grew. No room for new ones nearby. That was loud.", Gold);

        private void OnBlocked(string by) => Toast($"The slime shield stopped the {Lower(by)}.", Mint);

        /// <summary>The shape-shifter's tricks say what they did; the virus's speak for themselves.</summary>
        private void OnUsed(string ability)
        {
            SpeciesInfo shifter = SpeciesCatalog.Find(SpeciesCatalog.ShapeShifter);
            if (abilities == null && plates != null) abilities = plates.GetComponent<SpeciesAbilities>();
            if (ability == shifter.Skill)
            {
                var to = abilities != null ? abilities.LastShiftedTo : null;
                Toast(to.HasValue ? $"Shifted to the {to.Value}. The antibodies lost you for a moment."
                    : "Shifted. The antibodies lost you for a moment. Grow the Block or the Star to change spikes too.", Mint);
            }
            else if (ability == shifter.Ultimate)
            {
                float secs = abilities != null ? abilities.NewShapeSeconds : 20f;
                Toast($"New shape: for {secs:0} s antibodies and T cells don't know you or your cells.", Gold);
            }
        }

        private void OnLit(RestingCell c) => Toast($"Statue awake: {Explored.NameOf(c.gameObject.scene.name, c.name)}. Travel here from the map ({{Map}}).", Mint);

        private int earned;
        private float earnedAt = -100f;

        private void OnEarned(int coins, string why)
        {
            earned = Time.unscaledTime - earnedAt < 1.5f ? earned + coins : coins;
            earnedAt = Time.unscaledTime;
        }

        private void OnSugar(Lysogenic.World.SugarCrystal c)
        {
            (int found, int all) = GameSession.Current != null ? GameSession.Current.SugarHere : (0, 0);
            Toast(all > 0 ? $"<b>Sugar crystal.</b> {found} of {all} found here." : "<b>Sugar crystal.</b>", Mint);
        }

        private void OnGained(int amount, string why)
        {
            // Bits picked up in quick succession add up into one number.
            gained = Time.unscaledTime - gainedAt < 1.5f ? gained + amount : amount;
            gainedAt = Time.unscaledTime;
        }

        private void OnLevelledUp(int level)
        {
            bool plate = System.Array.IndexOf(LevelMath.PlateLevels, level) >= 0;
            string text = plate ? $"<b>Level {level}!</b> A little faster and stronger, and a new shell plate."
                : $"<b>Level {level}!</b> A little faster and stronger.";
            if (level == LevelMath.HeartGateLevel) text += " Strong enough for the heart gate.";
            Toast(text, Gold);
        }

        private void OnRewarded(ImmuneAgent cell, int exp)
        {
            if (exp <= 0) Toast($"No exp left in this {Lower(cell.ScanName)} until you come back to this zone.", Coral);
        }

        private void OnSlippedPast(ImmuneAgent cell, int exp) =>
            Toast($"Slipped past a {Lower(cell.ScanName)} unseen.", Mint);

        private void OnSwitched(SpeciesInfo s) =>
            Toast($"You're {Lower(s.Name)} now: {s.Feel}, {s.Plates} plates. {{Skill}} {s.Skill}, {{Ultimate}} {s.Ultimate}.", Mint);

        private void OnAbsorbed(FoodChest c)
        {
            string what = c.Kind switch
            {
                FoodChest.Nutrient.Sugar => $"Sugar: +{FoodChest.SugarExp * FoodChest.Worth} exp.",
                FoodChest.Nutrient.Iron => "Iron: every cracked shell plate mended.",
                _ => $"Fat: +{FoodChest.FatMaterial * FoodChest.Worth} genetic material.",
            };
            Toast(what, Gold);
        }

        /// <summary>"Killer T cell" to "killer T cell": lower-case the first letter only.</summary>
        private static string Lower(string name) =>
            string.IsNullOrEmpty(name) ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);

        private void Toast(string text, Color c)
        {
            toast = text;
            toastColor = c;
            toastAt = Time.unscaledTime;
        }

        /// <summary>The corner your plates and level take, as last drawn.</summary>
        public static Rect Corner { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ForgetCorner() => Corner = default;

        /// <summary>
        /// Where a card along the top goes (the goal, a hint, a step of the guided start) so it never sits on your plates:
        /// in the middle, narrower if it must be, then a little to the right, and on a small screen under them.
        /// </summary>
        public static void TopCard(float screen, Rect corner, float want, ref float top, out float x, out float width)
        {
            const float gap = 12f, least = 420f;
            width = Mathf.Min(want, screen - 40f);
            x = (screen - width) * 0.5f;
            if (corner.width <= 0f || x >= corner.xMax + gap || top >= corner.yMax) return;
            float middle = screen - 2f * (corner.xMax + gap);
            if (middle >= least) { width = Mathf.Min(want, middle); x = (screen - width) * 0.5f; return; }
            if (screen - corner.xMax - gap - 16f >= least) { width = least; x = corner.xMax + gap; return; }
            top = corner.yMax + 8f;
        }

        private void OnGUI()
        {
            UiStyle.Begin();
            if (plates == null || !plates.isActiveAndEnabled) return;
            if (TalkScreen.Current != null && TalkScreen.Current.IsOpen) return;
            MakeStyles();
            if (dev == null) dev = GetComponent<DevOverlay>();
            float x = 16f, y = dev != null && dev.Visible ? 124f : 16f;

            var panel = new Rect(x, y, plates.Max * (Size + Gap) + 96f, Size + 16f);
            Corner = new Rect(panel.x, panel.y, panel.width, panel.height + 22f);
            UiStyle.PlateAt(panel);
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
            UiStyle.Print(new Rect(x + 8f + plates.Max * (Size + Gap), y + 8f, 90f, Size), label, small);

            // Level and exp, just under the plates.
            var row = new Rect(x, panel.yMax, panel.width, 22f);
            UiStyle.PlateAt(row);
            UiStyle.Print(new Rect(row.x + 8f, row.y, 52f, row.height), $"<b>Lv {Experience.Level}</b>", small);
            var bar = new Rect(row.x + 58f, row.y + 8f, row.width - 120f, 6f);
            UiStyle.Rounded(bar, UiStyle.PlateTrack, bar.height * 0.5f);
            UiStyle.Bar(bar, Experience.Progress, Gold, Color.clear);
            if (Time.unscaledTime - gainedAt < 2f)
                UiStyle.Print(new Rect(bar.xMax + 6f, row.y, 56f, row.height), $"<color=#FFDB6B>+{gained}</color>", small);

            // Coins, only while they come in.
            if (Time.unscaledTime - earnedAt < 2.5f)
            {
                var purse = new Rect(x, row.yMax, 132f, 26f);
                UiStyle.PlateAt(purse);
                TalkScreen.Token(new Vector2(purse.x + 17f, purse.center.y), sugar: false);
                UiStyle.Print(new Rect(purse.x + 32f, purse.y, 98f, purse.height), $"<b>{Wallet.Coins}</b>  <color=#FFDB6B>+{earned}</color>", small);
            }

            // Skill and ultimate, along the bottom.
            if (abilities == null) abilities = plates.GetComponent<SpeciesAbilities>();
            SpeciesInfo s = PlayerSpecies.Current;
            UltimateBar.Draw(abilities, target != null && target.ShieldUp);
            if (wasFresh && !Disguise.AllFresh) Toast("New shape wore off. The body knows your spikes again.", Coral);
            wasFresh = Disguise.AllFresh;
            if (PlayerSpecies.UltimateReady && !wasReady) Toast($"{s.Ultimate} is ready: {{Ultimate}}.", Gold);
            wasReady = PlayerSpecies.UltimateReady;

            if (toast != null && Time.unscaledTime - toastAt < ToastTime)
            {
                float w = Mathf.Min(520f, Screen.width - 40f);
                var t = new Rect((Screen.width - w) * 0.5f, Screen.height * 0.22f, w, 32f);
                UiStyle.PlateAt(t);
                UiStyle.Rounded(new Rect(t.x + 6f, t.y + 6f, 4f, t.height - 12f), toastColor, 2f);
                UiStyle.Print(t, toast, centred);
            }
        }

        private void Hex(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = UiStyle.Gpu(c);
            GUI.DrawTexture(r, HexTexture());
            GUI.color = was;
        }

        /// <summary>The bottom <paramref name="amount"/> of a hexagon.</summary>
        private void HexFill(Rect r, float amount, Color c)
        {
            amount = Mathf.Clamp01(amount);
            if (amount <= 0f) return;
            Color was = GUI.color;
            GUI.color = UiStyle.Gpu(c);
            var part = new Rect(r.x, r.yMax - r.height * amount, r.width, r.height * amount);
            GUI.DrawTextureWithTexCoords(part, HexTexture(), new Rect(0f, 0f, 1f, amount));
            GUI.color = was;
        }

        /// <summary>A dark crack across a lost plate.</summary>
        private static void Crack(Rect r)
        {
            Matrix4x4 was = GUI.matrix;
            GUIUtility.RotateAroundPivot(-55f, r.center);
            UiStyle.Fill(new Rect(r.center.x - r.width * 0.42f, r.center.y - 1f, r.width * 0.84f, 2f), new Color(0f, 0f, 0f, 0.75f));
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

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);
    }
}
