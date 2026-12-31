using Lysogenic.Audio;
using Lysogenic.Core;
using Lysogenic.Infection;
using Lysogenic.Progression;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Game
{
    /// <summary>
    /// Placeholder mutation screen (the notebook look comes with the art pass). Opens with G inside an infected cell,
    /// the safe room. Time stands still while it's open. Three branches of four, each needing the one before; buying is
    /// permanent. A small turning model of your virus sits beside the tree, and what you grow pops in on it. Also shows
    /// a small note whenever you earn genetic material.
    /// </summary>
    public sealed class MutationScreen : MonoBehaviour
    {
        private static readonly Color Ink = UiStyle.Ink;
        private static readonly Color Faded = UiStyle.PaperHover;
        private static readonly Color FadedInk = UiStyle.InkSoft;
        private static readonly Color Mint = UiStyle.Mint;
        private static readonly Color Coral = UiStyle.Coral;

        [SerializeField] private DockingController docker;

        private InputAction mutate, pause;
        private InputActionMap playerMap;
        private string selected;
        private int closedFrame = -10;
        private bool preview, lookOnly;
        private string toast;
        private float toastUntil;
        private MutationPreview previewRig;
        private GUIStyle head, body, bodyRight, small, smallInk, smallInkRight, card, cardLocked, column;

        public static MutationScreen Current { get; private set; }
        public bool IsOpen { get; private set; }
        /// <summary>The pause key belongs to this screen right now (it's open, or just closed with that key).</summary>
        public bool HoldsPause => IsOpen || closedFrame == Time.frameCount;
        public string Selected => selected;
        /// <summary>The preview model's look, once the screen has been opened.</summary>
        public MutationLook PreviewLook => previewRig != null ? previewRig.Look : null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(DockingController dock) => docker = dock;

        private void Awake()
        {
            mutate = InputSystem.actions.FindAction("Player/Mutate", true);
            pause = InputSystem.actions.FindAction("Player/Pause", true);
            playerMap = mutate.actionMap;
        }

        private void OnEnable()
        {
            Current = this;
            Genome.Earned += OnEarned;
        }

        private void OnDisable()
        {
            Genome.Earned -= OnEarned;
            if (IsOpen) Close();
            if (Current == this) Current = null;
        }

        private void OnDestroy()
        {
            if (previewRig != null) Destroy(previewRig.gameObject);
        }

        private void OnEarned(int amount, string why)
        {
            toast = $"+{amount} genetic material ({why})";
            toastUntil = Time.unscaledTime + 2.5f;
        }

        /// <summary>Only in the safe room: inside an infected cell (or the bacterium's colony), while playing.</summary>
        public bool CanOpen =>
            InSafeRoom
            && GameSession.Current != null && GameSession.Current.State == GameSession.Mode.Playing && Time.timeScale > 0f;

        private bool InSafeRoom => docker != null && (docker.State == DockingController.Phase.Inside || docker.IsInColonyInside);

        private void Update()
        {
            if (IsOpen)
            {
                // On a pad Mutate is on the d-pad, which moves the ring in here: only B or Start closes it then.
                bool toggled = mutate.WasPressedThisFrame() && !UiNav.Moves(mutate.activeControl);
                if (toggled || pause.WasPressedThisFrame() || UiNav.BackPressed) Close();
                else if (!preview && !InSafeRoom) Close();
                return;
            }
            if (mutate.WasPressedThisFrame() && CanOpen) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            UiNav.Reset();
            Sound.Play(Sfx.UiOpen, 0.5f);
            Time.timeScale = 0f;
            foreach (InputAction a in playerMap.actions)
                if (a != mutate && a != pause) a.Disable();
            PointerGate.Hold();
            // After switching species the last pick may be in another species' branch.
            if (selected == null || MutationTree.BranchFor(selected, PlayerSpecies.CurrentId) == null) selected = FirstWorthShowing();
            // The ring opens on the chosen card.
            Branch[] shown = MutationTree.BranchesFor(PlayerSpecies.CurrentId);
            for (int i = 0; i < shown.Length * 4; i++)
                if (Prompts.UsingGamepad && MutationTree.At(shown[i / 4], i % 4).Id == selected) UiNav.MoveTo(i);
            if (previewRig == null && docker != null)
                previewRig = MutationPreview.Create(docker.GetComponentInChildren<MutationLook>(true), Faded);
            if (previewRig != null) previewRig.Show(true);
        }

        /// <summary>Dev builds only: open it anywhere, to look at it.</summary>
        public void OpenPreview()
        {
            preview = true;
            Open();
        }

        /// <summary>From the Esc menu: read the tree anywhere. Growing still takes the safety of a cell you've infected.</summary>
        public void OpenToLook()
        {
            preview = true;
            lookOnly = !InSafeRoom;
            Open();
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            lookOnly = false;
            Sound.Play(Sfx.UiClose, 0.45f);
            preview = false;
            closedFrame = Time.frameCount;
            Time.timeScale = 1f;
            if (previewRig != null) previewRig.Show(false);
            foreach (InputAction a in playerMap.actions) a.Enable();
            PointerGate.Release();
        }

        /// <summary>Buy the selected mutation. True if it was bought.</summary>
        public bool BuySelected()
        {
            if (selected == null) return false;
            if (lookOnly || !Genome.Buy(selected))
            {
                Sound.Play(Sfx.UiDenied, 0.6f);
                return false;
            }
            Sound.Play(Sfx.Mutation, 0.7f);
            GameSession.Current?.SaveNow();
            return true;
        }

        private static string FirstWorthShowing()
        {
            Branch[] branches = MutationTree.BranchesFor(PlayerSpecies.CurrentId);
            foreach (Branch b in branches)
                for (int t = 0; t < 4; t++)
                    if (Genome.Check(MutationTree.At(b, t).Id) == Genome.Verdict.Ok) return MutationTree.At(b, t).Id;
            return MutationTree.At(branches[0], 0).Id;
        }

        // ---- Drawing ----

        private void OnGUI()
        {
            UiStyle.Begin();
            MakeStyles();
            if (!IsOpen)
            {
                if (toast != null && Time.unscaledTime < toastUntil)
                {
                    // Under the hint card when one's up, not on top of it.
                    var t = new Rect((Screen.width - 340f) * 0.5f, Mathf.Max(16f, TutorialHints.CardBottom + 8f), 340f, 30f);
                    UiStyle.Toast(t, UiStyle.Gold);
                    UiStyle.Print(t, toast, small);
                }
                return;
            }

            GUI.depth = -10;
            UiStyle.DimScreen();
            float w = Mathf.Min(990f, Screen.width - 30f), h = Mathf.Min(420f, Screen.height - 30f);
            // The preview needs room; on a narrow screen the tree gets the whole width.
            bool showModel = previewRig != null && previewRig.Texture != null && w >= 760f;
            const float modelW = 200f;
            float treeW = w - 48f - (showModel ? modelW + 20f : 0f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            UiStyle.Sheet(panel);

            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 18f, w - 56f, 36f), "Mutations", head);
            UiStyle.Print(new Rect(panel.x + 28f, panel.y + 24f, w - 56f, 30f),
                $"<b>{Genome.Material}</b> genetic material.   {(Prompts.UsingGamepad ? "" : "{Mutate} or ")}{{Back}} to close", bodyRight);

            float colW = (treeW - 24f) / 3f;
            float top = panel.y + 64f;
            if (showModel)
            {
                var model = new Rect(panel.xMax - 24f - modelW, top, modelW, modelW);
                UiStyle.Rounded(model, Faded, UiStyle.ControlRadius + 4f);
                GUI.DrawTexture(model, previewRig.Texture, ScaleMode.ScaleToFit, false);
                UiStyle.Outline(model, Ink, 2.5f, UiStyle.ControlRadius + 4f);
                UiStyle.Print(new Rect(model.x, model.yMax + 4f, modelW, 20f), PlayerSpecies.Current.Name, smallInk);
            }
            // Your species' own branch first, then the shared Stealth and Mobility.
            Branch[] branches = MutationTree.BranchesFor(PlayerSpecies.CurrentId);
            for (int col = 0; col < branches.Length; col++)
            {
                Branch b = branches[col];
                float x = panel.x + 24f + col * (colW + 12f);
                UiStyle.Print(new Rect(x, top, colW, 22f), BranchTitle(b), column);
                for (int tier = 0; tier < 4; tier++)
                {
                    Mutation m = MutationTree.At(b, tier);
                    var r = new Rect(x, top + 26f + tier * 52f, colW, 46f);
                    Genome.Verdict v = Genome.Check(m.Id);
                    bool owned = v == Genome.Verdict.Owned, locked = v == Genome.Verdict.NeedsEarlier;
                    GUIStyle style = locked ? cardLocked : card;
                    string state = v switch
                    {
                        Genome.Verdict.Owned => "grown",
                        Genome.Verdict.NeedsEarlier => $"{m.Cost}   needs the one above",
                        Genome.Verdict.TooExpensive => $"<color=#{ColorUtility.ToHtmlStringRGB(Coral)}>{m.Cost}</color>",
                        _ => m.Cost.ToString(),
                    };
                    // A card: paper, mint once grown, faded while the one above is missing; the chosen one has a mint tab.
                    bool hover = r.Contains(Event.current.mousePosition);
                    Color fill = owned ? (hover ? UiStyle.MintLight : Mint) : locked ? new Color(0f, 0f, 0f, 0f) : hover ? UiStyle.PaperHover : UiStyle.Paper;
                    UiStyle.Rounded(r, fill, UiStyle.ControlRadius);
                    UiStyle.Outline(r, locked ? UiStyle.InkLine : Ink, m.Id == selected ? 3f : 2f, UiStyle.ControlRadius);
                    if (m.Id == selected) UiStyle.Rounded(new Rect(r.x - 8f, r.y + 6f, 4f, r.height - 12f), UiStyle.MintDark, 2f);
                    if (GUI.Button(r, $"<b>{m.Name}</b>\n<size=12>{state}</size>", style)) selected = m.Id;
                    int nav = UiNav.Register(r);
                    if (UiNav.IsFocused(nav) && Event.current.type == EventType.Repaint) selected = m.Id;
                    // A (or Enter) grows the card the ring is on; left and right go to the next branch.
                    if (UiNav.Pressed(nav)) BuySelected();
                    int side = UiNav.Side(nav);
                    if (side != 0) UiNav.MoveTo(Mathf.Clamp(col + side, 0, branches.Length - 1) * 4 + tier);
                }
            }

            // The chosen mutation, and the button to grow it.
            Mutation sel = MutationTree.Find(selected);
            float dy = top + 26f + 4 * 52f + 10f;
            var detail = new Rect(panel.x + 24f, dy, w - 48f, panel.yMax - dy - 18f);
            if (sel != null)
            {
                Branch shownIn = MutationTree.BranchFor(sel.Id, PlayerSpecies.CurrentId) ?? sel.Branch;
                string shared = sel.Id == MutationTree.BlockSpike || sel.Id == MutationTree.StarSpike ? ", shared by both viruses" : "";
                UiStyle.Print(new Rect(detail.x, detail.y, detail.width - 190f, 24f), $"<b>{sel.Name}</b>   ({BranchTitle(shownIn)}{shared}, costs {sel.Cost})", body);
                UiStyle.Print(new Rect(detail.x, detail.y + 26f, detail.width - 190f, detail.height - 26f), sel.Effect, body);
                Genome.Verdict v = Genome.Check(sel.Id);
                string label = v switch
                {
                    Genome.Verdict.Ok when lookOnly => "Grow inside a cell",
                    Genome.Verdict.Ok => UiNav.Active ? $"{Prompts.Name("Press")}: grow it ({sel.Cost})" : $"Grow it ({sel.Cost})",
                    Genome.Verdict.Owned => "Already grown",
                    Genome.Verdict.NeedsEarlier => "Needs the one above",
                    Genome.Verdict.OtherSpecies => "Another species' branch",
                    _ => $"Need {sel.Cost - Genome.Material} more",
                };
                if (UiStyle.Button(new Rect(detail.xMax - 176f, detail.y + 4f, 176f, 42f), label, primary: true, size: UiStyle.Body + 1,
                        enabled: v == Genome.Verdict.Ok && !lookOnly, focusable: false)) BuySelected();
                UiStyle.Print(new Rect(detail.xMax - 176f, detail.y + 48f, 176f, 34f), "Permanent: there are no refunds.", smallInkRight);
            }
        }

        private static string BranchTitle(Branch b) => b switch
        {
            Branch.Entry => "Entry: getting in",
            Branch.Stealth => "Stealth: staying unseen",
            Branch.Disguise => "Disguise: changing shape",
            Branch.Biofilm => "Biofilm: your colonies",
            _ => "Mobility: getting around",
        };

        private void MakeStyles()
        {
            if (head != null) return;
            head = UiStyle.Headline(UiStyle.Title, Ink);
            column = UiStyle.Headline(UiStyle.Body + 1, Ink);
            body = UiStyle.Label(UiStyle.Body - 1, Ink, wrap: true);
            bodyRight = UiStyle.Label(UiStyle.Body - 1, Ink, TextAnchor.UpperRight, wrap: true);
            small = UiStyle.Label(UiStyle.Small, UiStyle.PlateText, TextAnchor.MiddleCenter, wrap: true);
            smallInkRight = UiStyle.Label(UiStyle.Small, UiStyle.InkSoft, TextAnchor.UpperRight, wrap: true);
            smallInk = UiStyle.Label(UiStyle.Small, Ink, TextAnchor.MiddleCenter, wrap: true);
            card = Card(Ink);
            cardLocked = Card(FadedInk);
        }

        /// <summary>A card's text; the card itself is drawn under it (rounded, outlined).</summary>
        private static GUIStyle Card(Color text)
        {
            GUIStyle s = UiStyle.Label(UiStyle.Body - 1, text, TextAnchor.MiddleLeft, wrap: true);
            s.padding = new RectOffset(12, 8, 4, 4);
            return s;
        }
    }
}
