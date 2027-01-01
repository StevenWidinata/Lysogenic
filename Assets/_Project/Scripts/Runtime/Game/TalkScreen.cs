using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;

namespace Lysogenic.Game
{
    /// <summary>
    /// Talking to somebody and trading with them (Phase 36). Talk is a strip along the bottom: their face, one line, and what
    /// you can say back. The shop is a sheet with your germ on the left, wearing whatever you pick, and everything for sale on
    /// the right. The Esc menu opens the same sheet to change what you wear; buying needs a trader. Time stands still.
    /// </summary>
    public sealed class TalkScreen : MonoBehaviour
    {
        public enum Page { None, Talk, Shop }

        public static TalkScreen Current { get; private set; }

        private InputAction pause;
        private InputActionMap playerMap;
        private int closedFrame = -10;
        private Talker with;
        private string line, selected;
        private bool gifts;
        private Camera portrait;
        private RenderTexture portraitView;
        private Renderer[] you = System.Array.Empty<Renderer>();
        private MutationPreview model;
        private AccessoryRack rack;
        private GUIStyle name, says, soft, price, right;

        public Page Showing { get; private set; }
        public bool IsOpen => Showing != Page.None;
        public bool HoldsPause => IsOpen || closedFrame == Time.frameCount;
        /// <summary>Who you're talking to, or null (the Esc menu's wardrobe).</summary>
        public Talker With => with;
        /// <summary>The picture of them beside their words, or null.</summary>
        public RenderTexture Portrait => portraitView;
        /// <summary>What they're saying.</summary>
        public string Line { get => line; set => line = value; }
        /// <summary>The accessory picked in the shop.</summary>
        public string Selected => selected;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        private void Awake()
        {
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            playerMap = pause.actionMap;
        }

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (IsOpen) Close();
            if (Current == this) Current = null;
        }

        private static bool CanOpen => GameSession.Current != null && GameSession.Current.State == GameSession.Mode.Playing && Time.timeScale > 0f;

        /// <summary>Start talking. False if it isn't the moment.</summary>
        public bool Talk(Talker to)
        {
            if (to == null || IsOpen || !CanOpen) return false;
            with = to;
            line = to.Greet();
            Begin(Page.Talk);
            // A picture of it from the front, with the organ behind it.
            portraitView = new RenderTexture(320, 320, 24) { name = "Portrait", antiAliasing = 4 };
            portrait = new GameObject("Portrait Camera").AddComponent<Camera>();
            if (Camera.main != null) portrait.CopyFrom(Camera.main);
            portrait.targetTexture = portraitView;
            portrait.fieldOfView = 36f;
            // You float about where this camera is, so you're left out of the picture, and so is anything else right up against it.
            portrait.nearClipPlane = 1.2f;
            you = Immune.ImmuneTarget.Current != null ? Immune.ImmuneTarget.Current.GetComponentsInChildren<Renderer>() : System.Array.Empty<Renderer>();
            RenderPipelineManager.beginCameraRendering += HideYou;
            RenderPipelineManager.endCameraRendering += ShowYou;
            Vector3 eye = to.Head + to.Facing * 2.7f + Vector3.up * 0.25f;
            portrait.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(to.Head + Vector3.up * 0.08f - eye));
            return true;
        }

        private void HideYou(ScriptableRenderContext context, Camera now)
        {
            if (now == portrait) foreach (Renderer r in you) if (r != null) r.forceRenderingOff = true;
        }

        private void ShowYou(ScriptableRenderContext context, Camera now)
        {
            if (now == portrait) foreach (Renderer r in you) if (r != null) r.forceRenderingOff = false;
        }

        /// <summary>From the Esc menu: change what you wear.</summary>
        public bool OpenWardrobe()
        {
            if (IsOpen || !CanOpen) return false;
            with = null;
            Begin(Page.Shop);
            OpenShop();
            return true;
        }

        private void Begin(Page page)
        {
            Showing = page;
            UiNav.Reset();
            Sound.Play(Sfx.UiOpen, 0.5f);
            Time.timeScale = 0f;
            foreach (InputAction a in playerMap.actions) if (a != pause) a.Disable();
            PointerGate.Hold();
        }

        public void OpenShop()
        {
            if (with != null) Sound.Play(Sfx.UiOpen, 0.45f);
            Showing = Page.Shop;
            UiNav.Reset();
            DockingController you = ImmuneTarget.Current != null ? ImmuneTarget.Current.Docker : null;
            model = you != null ? MutationPreview.Create(you.GetComponentInChildren<MutationLook>(true), new Color(0f, 0f, 0f, 0f)) : null;
            if (model != null)
            {
                model.StepBack(1.5f);
                model.Show(true);
            }
            ShowGifts(Wardrobe.IsGift(Wardrobe.Worn));
            if (Wardrobe.Worn != null) Pick(Wardrobe.Worn);
        }

        /// <summary>The other tab: what traders sell, or what people gave you for a favour.</summary>
        public void ShowGifts(bool on)
        {
            gifts = on;
            if (rack != null) Destroy(rack.gameObject);
            rack = AccessoryRack.Create(Shelf);
            Pick(Shelf[0].Id);
        }

        /// <summary>What's on the tab you're looking at.</summary>
        private IReadOnlyList<Accessory> Shelf => gifts ? Wardrobe.Gifts : Wardrobe.All;

        private void CloseShop()
        {
            if (model != null) Destroy(model.gameObject);
            if (rack != null) Destroy(rack.gameObject);
            model = null;
            rack = null;
        }

        /// <summary>Esc or B: from the shop back to the talk it came from, else away.</summary>
        public void Back()
        {
            if (Showing == Page.Shop && with != null)
            {
                CloseShop();
                Showing = Page.Talk;
                line = "Anything else?";
                UiNav.Reset();
                Sound.Play(Sfx.UiClose, 0.45f);
            }
            else Close();
        }

        public void Close()
        {
            if (!IsOpen) return;
            CloseShop();
            RenderPipelineManager.beginCameraRendering -= HideYou;
            RenderPipelineManager.endCameraRendering -= ShowYou;
            if (portrait != null) Destroy(portrait.gameObject);
            if (portraitView != null) { portraitView.Release(); Destroy(portraitView); }
            portrait = null;
            portraitView = null;
            with = null;
            Showing = Page.None;
            closedFrame = Time.frameCount;
            Sound.Play(Sfx.UiClose, 0.45f);
            Time.timeScale = 1f;
            foreach (InputAction a in playerMap.actions) a.Enable();
            PointerGate.Release();
        }

        private void Update()
        {
            if (IsOpen && (pause.WasPressedThisFrame() || UiNav.BackPressed)) Back();
        }

        // ---- What you can do ----

        /// <summary>Say one of their <see cref="Talker.Options"/>.</summary>
        public void Say(int option)
        {
            if (Showing != Page.Talk || with == null || option < 0 || option >= with.Options.Count) return;
            UiNav.Reset();
            with.Answer(option, this);
        }

        /// <summary>Look at one: your germ tries it on.</summary>
        public void Pick(string id)
        {
            selected = id;
            AccessoryLook look = model != null ? model.GetComponentInChildren<AccessoryLook>(true) : null;
            if (look != null) look.TryOn(id);
        }

        /// <summary>Buy the picked one, or put on or take off one you own. False if you can't.</summary>
        public bool Act()
        {
            Accessory a = Wardrobe.Find(selected);
            if (a == null) return false;
            bool done = Wardrobe.Has(a.Id) ? Wardrobe.Wear(Wardrobe.Worn == a.Id ? null : a.Id) : with is Trader && Wardrobe.Buy(a.Id);
            if (done) Sound.Play(Wardrobe.Worn == a.Id ? Sfx.Chest : Sfx.UiClose, 0.5f);
            return done;
        }

        // ---- Drawing ----

        private void OnGUI()
        {
            if (!IsOpen) return;
            UiStyle.Begin();
            MakeStyles();
            GUI.depth = -10;
            if (Showing == Page.Talk) DrawTalk();
            else DrawShop();
        }

        private float saidAt;
        private string saying;

        private void DrawTalk()
        {
            float w = Mathf.Min(1000f, Screen.width - 32f);
            bool narrow = w < 720f;
            const float h = 208f;
            var r = new Rect(Mathf.Round((Screen.width - w) * 0.5f), Screen.height - h - 24f, w, h);
            UiStyle.Board(r);
            float x = r.x + 22f;
            if (!narrow)
            {
                var pic = new Rect(x, r.y + 20f, h - 40f, h - 40f);
                UiStyle.Well(pic, UiStyle.NightDark, UiStyle.Ink);
                if (portraitView != null) GUI.DrawTexture(new Rect(pic.x + UiStyle.U, pic.y + UiStyle.U, pic.width - UiStyle.U * 2, pic.height - UiStyle.U * 2), portraitView, ScaleMode.ScaleAndCrop, false);
                x = pic.xMax + 20f;
            }
            const float optionW = 270f;
            float textW = r.xMax - x - optionW - 42f;
            // The name on a tab over the frame, the way it's always been done.
            var tab = new Rect(x - 6f, r.y - 18f, 40f + 15f * with.Name.Length, 36f);
            UiStyle.Box(tab, with.Colour);
            UiStyle.WriteInked(new Rect(tab.x, tab.y, tab.width, tab.height - UiStyle.U), with.Name, UiStyle.Large, UiStyle.White, TextAnchor.MiddleCenter, 1);
            // It says it a letter at a time.
            if (saying != line) { saying = line; saidAt = Time.unscaledTime; }
            int shown = GameSettings.ReduceMotion ? line.Length : Mathf.Min(line.Length, Mathf.FloorToInt((Time.unscaledTime - saidAt) * 70f));
            UiStyle.Print(new Rect(x, r.y + 32f, textW, h - 48f), line.Substring(0, shown), says);

            IReadOnlyList<(string Say, string Icon)> options = with.Options;
            const float optionH = 40f, gap = 4f;
            float y = r.y + 18f + (4 - options.Count) * (optionH + gap) * 0.5f;
            for (int i = 0; i < options.Count; i++)
            {
                if (UiStyle.Button(new Rect(r.xMax - optionW - 20f, y, optionW, optionH), options[i].Say, primary: i == 0, icon: options[i].Icon)) { Say(i); return; }
                y += optionH + gap;
            }
        }

        private void DrawShop()
        {
            UiStyle.DimScreen();
            float w = Mathf.Min(Mathf.Clamp(Screen.width * 0.7f, 1000f, 1300f), Screen.width - 24f);
            float h = Mathf.Min(Mathf.Clamp(Screen.height * 0.7f, 590f, 760f), Screen.height - 24f);
            var panel = new Rect(Mathf.Round((Screen.width - w) * 0.5f), Mathf.Round((Screen.height - h) * 0.5f), w, h);
            Rect r = UiStyle.Window(panel, Section.Accessories, with != null ? $"{with.Name}'s shop" : "Accessories");
            if (UiStyle.Button(UiStyle.TitleRight, "Back")) { Back(); return; }
            Purse(new Vector2(UiStyle.TitleRight.x - 24f, UiStyle.TitleRight.center.y));

            // Your germ, trying on what's picked.
            float top = r.y, side = Mathf.Round(Mathf.Clamp(r.width * 0.3f, 230f, 360f));
            var left = new Rect(r.x, top, side, r.yMax - top);
            float picH = Mathf.Min(side, left.height - 128f);
            var pic = new Rect(left.x, left.y, side, picH);
            EscMenu.Stage(pic, model != null ? model.Texture : null, PlayerSpecies.CurrentId);

            Accessory a = Wardrobe.Find(selected);
            if (a != null)
            {
                bool mine = Wardrobe.Has(a.Id), worn = Wardrobe.Worn == a.Id, gift = Wardrobe.IsGift(a.Id), can = mine || (!gift && with != null && Wallet.CanPay(a.Coins, a.Sugar));
                UiStyle.Print(new Rect(left.x, pic.yMax + 8f, side, 30f), a.Name, name);
                string note = mine ? (worn ? "You're wearing it." : "Yours.") : gift ? $"From {a.From}, for a favour." : with == null ? "Sold by the trader in every organ."
                    : can ? "Only for looks." : a.Sugar > 0 ? $"You need {a.Sugar - Wallet.Sugar} more sugar." : $"You need {a.Coins - Wallet.Coins} more coins.";
                UiStyle.Print(new Rect(left.x, pic.yMax + 40f, side, 22f), note, soft);
                string act = worn ? "Take it off" : mine ? "Wear it" : gift ? "Not yours yet" : a.Sugar > 0 ? $"Buy for {a.Sugar} sugar" : $"Buy for {a.Coins} coins";
                if (UiStyle.Button(new Rect(left.x, r.yMax - 48f, side, 48f), act, primary: true, enabled: can, icon: mine || gift ? "accessories" : a.Sugar > 0 ? "sugar" : "coin")) Act();
            }

            // Two tabs: for sale, and given to you.
            float gx = left.xMax + 24f, gw = r.xMax - gx;
            const float tabH = 40f;
            float tabW = Mathf.Min(220f, (gw - 12f) * 0.5f);
            if (UiStyle.Button(new Rect(gx, top, tabW, tabH), "For sale", tint: gifts ? null : Section.Accessories.Light, icon: "coin") && gifts) { ShowGifts(false); return; }
            if (UiStyle.Button(new Rect(gx + tabW + 12f, top, tabW, tabH), "Gifts", tint: gifts ? Section.Accessories.Light : null, icon: "accessories") && !gifts) { ShowGifts(true); return; }
            top += tabH + 14f;

            // Everything there is, in rows of four.
            IReadOnlyList<Accessory> shelf = Shelf;
            const float gap = 12f;
            int cols = gw >= 480f ? 4 : 2, rows = Mathf.CeilToInt(shelf.Count / (float)cols);
            float tw = (gw - gap * (cols - 1)) / cols, th = Mathf.Min((r.yMax - top - gap * (rows - 1)) / rows, 260f);
            for (int i = 0; i < shelf.Count; i++)
            {
                Accessory it = shelf[i];
                var at = new Rect(gx + i % cols * (tw + gap), top + i / cols * (th + gap), tw, th);
                bool picked = it.Id == selected;
                bool worn1 = Wardrobe.Worn == it.Id;
                bool clicked = UiStyle.Button(at, "", tint: picked ? Section.Accessories.Light : Wardrobe.Has(it.Id) ? UiStyle.Hex(0xDDF8EE) : UiStyle.White);
                int nav = UiNav.LastIndex, to = UiNav.Side(nav);
                if (to != 0 && i + to >= 0 && i + to < shelf.Count) UiNav.MoveTo(nav + to);
                if (UiNav.IsFocused(nav) && UiNav.Active && !picked && Event.current.type == EventType.Repaint) Pick(it.Id);
                if (clicked && UiNav.Active && picked) Act();
                else if (clicked) Pick(it.Id);

                float art = Mathf.Min(at.width - 20f, at.height - 72f);
                if (rack != null && rack.View != null && Event.current.type == EventType.Repaint)
                    GUI.DrawTextureWithTexCoords(new Rect(at.center.x - art * 0.5f, at.y + 8f, art, art), rack.View, rack.Cell(i), true);
                UiStyle.Write(new Rect(at.x + 4f, at.yMax - 62f, at.width - 8f, 26f), it.Name, UiStyle.Large, UiStyle.Ink, TextAnchor.MiddleCenter);
                var foot = new Rect(at.x, at.yMax - 34f, at.width, 22f);
                if (worn1) UiStyle.Tag(new Vector2(foot.center.x - UiStyle.TagWidth("Wearing") * 0.5f, foot.y - 4f), "check", "Wearing", UiStyle.Go);
                else if (Wardrobe.Has(it.Id)) UiStyle.Tag(new Vector2(foot.center.x - UiStyle.TagWidth("Yours") * 0.5f, foot.y - 4f), "check", "Yours", UiStyle.White);
                else if (gifts) UiStyle.Write(new Rect(foot.x + 4f, foot.y, foot.width - 8f, foot.height), $"from {it.From}", UiStyle.Body, UiStyle.InkSoft, TextAnchor.MiddleCenter);
                else Price(foot, it);
            }
        }

        private void Price(Rect r, Accessory a)
        {
            bool sugar = a.Sugar > 0, can = Wallet.CanPay(a.Coins, a.Sugar);
            string n = (sugar ? a.Sugar : a.Coins).ToString();
            float tw = price.CalcSize(new GUIContent(n)).x, x = r.center.x - (tw + 22f) * 0.5f;
            Token(new Vector2(x + 8f, r.center.y), sugar);
            Color was = price.normal.textColor;
            price.normal.textColor = can ? UiStyle.Ink : UiStyle.InkSoft;
            UiStyle.Print(new Rect(x + 22f, r.y, tw + 4f, r.height), n, price);
            price.normal.textColor = was;
        }

        /// <summary>What you have, right-aligned at <paramref name="end"/>.</summary>
        private void Purse(Vector2 end)
        {
            float x = end.x;
            foreach (bool sugar in new[] { true, false })
            {
                string n = (sugar ? Wallet.Sugar : Wallet.Coins).ToString();
                float tw = right.CalcSize(new GUIContent(n)).x;
                UiStyle.WriteInked(new Rect(x - tw, end.y - 15f, tw + 4f, 28f), n, UiStyle.Large, UiStyle.White, edge: 1);
                UiStyle.Picture(sugar ? "sugar" : "coin", new Vector2(x - tw - 20f, end.y), 2);
                x -= tw + 56f;
            }
        }

        /// <summary>A small coin (round) or sugar crystal (a cut diamond): they never look alike, even without colour.</summary>
        public static void Token(Vector2 at, bool sugar)
        {
            UiStyle.Picture(sugar ? "sugar" : "coin", at, 1);
        }

        private void MakeStyles()
        {
            if (name != null) return;
            name = UiStyle.Pixel(UiStyle.Heading, UiStyle.Ink, TextAnchor.MiddleLeft);
            says = UiStyle.Label(UiStyle.Large + 1, UiStyle.White, wrap: true);
            soft = UiStyle.Label(UiStyle.Body, UiStyle.InkSoft, TextAnchor.MiddleLeft);
            price = UiStyle.Pixel(UiStyle.Large, UiStyle.Ink, TextAnchor.MiddleCenter);
            right = UiStyle.Pixel(UiStyle.Large, UiStyle.Ink, TextAnchor.MiddleLeft);
        }
    }

    /// <summary>Everything for sale laid out far away, with one camera on it: the pictures on the shop's tiles.</summary>
    public sealed class AccessoryRack : MonoBehaviour
    {
        private const int Across = 4;
        private const float Step = 2f;
        private static readonly Vector3 Parking = new(0f, -6000f, 0f);

        private int down;

        public RenderTexture View { get; private set; }

        public static AccessoryRack Create(IReadOnlyList<Accessory> all)
        {
            var root = new GameObject("Accessory Rack");
            root.transform.position = Parking;
            var rack = root.AddComponent<AccessoryRack>();
            rack.down = Mathf.CeilToInt(all.Count / (float)Across);
            for (int i = 0; i < all.Count; i++)
            {
                var spot = new GameObject(all[i].Name).transform;
                spot.SetParent(root.transform, false);
                // Turned a little and seen from slightly above; the camera looks along -Z, so columns run right to left.
                spot.localPosition = new Vector3(-(i % Across + 0.5f) * Step, -(i / Across + 0.5f) * Step, 0f);
                Transform thing = AccessoryShapes.Build(all[i].Id, spot);
                spot.localRotation = Quaternion.Euler(all[i].Id == Wardrobe.Flower ? 70f : 14f, all[i].Id == Wardrobe.BowTie ? 0f : -24f, 0f);
                // Same size in every picture, and in the middle of it.
                Bounds b = new(spot.position, Vector3.zero);
                bool any = false;
                foreach (Renderer r in thing.GetComponentsInChildren<Renderer>())
                {
                    if (!any) b = r.bounds; else b.Encapsulate(r.bounds);
                    any = true;
                }
                float k = 1.55f / Mathf.Max(b.size.x, b.size.y);
                Vector3 off = b.center - spot.position;
                spot.localScale = Vector3.one * k;
                spot.position -= off * k;
            }
            rack.View = new RenderTexture(Across * 192, rack.down * 192, 24) { name = "Accessory Rack", antiAliasing = 4 };
            var cam = new GameObject("Rack Camera").AddComponent<Camera>();
            cam.transform.SetParent(root.transform, false);
            cam.transform.localPosition = new Vector3(-Across * Step * 0.5f, -rack.down * Step * 0.5f, 6f);
            cam.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            cam.orthographic = true;
            cam.orthographicSize = rack.down * Step * 0.5f;
            cam.aspect = Across / (float)rack.down;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0f, 0f, 0f, 0f);
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 12f;
            cam.targetTexture = rack.View;
            return rack;
        }

        /// <summary>Where picture <paramref name="i"/> is on <see cref="View"/>.</summary>
        public Rect Cell(int i) => new(i % Across / (float)Across, 1f - (i / Across + 1f) / down, 1f / Across, 1f / down);

        private void OnDestroy()
        {
            if (View == null) return;
            View.Release();
            Destroy(View);
        }
    }
}
