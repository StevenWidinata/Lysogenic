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
        private static readonly Color Paper = new(0.96f, 0.94f, 0.88f);
        private static readonly Color Ink = new(0.16f, 0.13f, 0.18f);
        private static readonly Color Faded = new(0.86f, 0.83f, 0.77f);
        private static readonly Color FadedInk = new(0.16f, 0.13f, 0.18f, 0.6f);
        private static readonly Color Mint = new(0.55f, 0.95f, 0.78f);
        private static readonly Color Coral = new(0.93f, 0.38f, 0.34f);

        [SerializeField] private DockingController docker;

        private InputAction mutate, pause;
        private InputActionMap playerMap;
        private string selected;
        private int closedFrame = -10;
        private bool preview;
        private string toast;
        private float toastUntil;
        private MutationPreview previewRig;
        private GUIStyle head, body, bodyRight, small, smallInk, smallInkRight, card, cardOwned, cardLocked, buy;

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
                if (mutate.WasPressedThisFrame() || pause.WasPressedThisFrame()) Close();
                else if (!preview && !InSafeRoom) Close();
                return;
            }
            if (mutate.WasPressedThisFrame() && CanOpen) Open();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            Time.timeScale = 0f;
            foreach (InputAction a in playerMap.actions)
                if (a != mutate && a != pause) a.Disable();
            PointerGate.Hold();
            // After switching species the last pick may be in another species' branch.
            if (selected == null || MutationTree.BranchFor(selected, PlayerSpecies.CurrentId) == null) selected = FirstWorthShowing();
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

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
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
            if (selected == null || !Genome.Buy(selected)) return false;
            PlaceholderSfx.Play(Sfx.Fit, 0.6f);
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
            MakeStyles();
            if (!IsOpen)
            {
                if (toast != null && Time.unscaledTime < toastUntil)
                    GUI.Label(new Rect((Screen.width - 320f) * 0.5f, 18f, 320f, 22f), toast, small);
                return;
            }

            GUI.depth = -10;
            Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f));
            float w = Mathf.Min(990f, Screen.width - 30f), h = Mathf.Min(420f, Screen.height - 30f);
            // The preview needs room; on a narrow screen the tree gets the whole width.
            bool showModel = previewRig != null && previewRig.Texture != null && w >= 760f;
            const float modelW = 200f;
            float treeW = w - 48f - (showModel ? modelW + 20f : 0f);
            var panel = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);
            Fill(panel, Paper);

            GUI.Label(new Rect(panel.x + 24f, panel.y + 16f, w - 48f, 32f), "Mutations", head);
            GUI.Label(new Rect(panel.x + 24f, panel.y + 18f, w - 48f, 30f),
                $"<b>{Genome.Material}</b> genetic material.   <b>G</b> or <b>Esc</b> to close", bodyRight);

            float colW = (treeW - 24f) / 3f;
            float top = panel.y + 64f;
            if (showModel)
            {
                var model = new Rect(panel.xMax - 24f - modelW, top, modelW, modelW);
                GUI.DrawTexture(model, previewRig.Texture, ScaleMode.ScaleToFit, false);
                GUI.Label(new Rect(model.x, model.yMax + 4f, modelW, 20f), PlayerSpecies.Current.Name, smallInk);
            }
            // Your species' own branch first, then the shared Stealth and Mobility.
            Branch[] branches = MutationTree.BranchesFor(PlayerSpecies.CurrentId);
            for (int col = 0; col < branches.Length; col++)
            {
                Branch b = branches[col];
                float x = panel.x + 24f + col * (colW + 12f);
                GUI.Label(new Rect(x, top, colW, 22f), BranchTitle(b), body);
                for (int tier = 0; tier < 4; tier++)
                {
                    Mutation m = MutationTree.At(b, tier);
                    var r = new Rect(x, top + 26f + tier * 52f, colW, 46f);
                    Genome.Verdict v = Genome.Check(m.Id);
                    GUIStyle style = v == Genome.Verdict.Owned ? cardOwned : v == Genome.Verdict.NeedsEarlier ? cardLocked : card;
                    string state = v switch
                    {
                        Genome.Verdict.Owned => "grown",
                        Genome.Verdict.NeedsEarlier => $"{m.Cost}   needs the one above",
                        Genome.Verdict.TooExpensive => $"<color=#{ColorUtility.ToHtmlStringRGB(Coral)}>{m.Cost}</color>",
                        _ => m.Cost.ToString(),
                    };
                    if (m.Id == selected) Fill(new Rect(r.x - 6f, r.y, 4f, r.height), Coral);
                    if (GUI.Button(r, $"<b>{m.Name}</b>\n<size=12>{state}</size>", style)) selected = m.Id;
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
                GUI.Label(new Rect(detail.x, detail.y, detail.width - 190f, 24f), $"<b>{sel.Name}</b>   ({BranchTitle(shownIn)}{shared}, costs {sel.Cost})", body);
                GUI.Label(new Rect(detail.x, detail.y + 26f, detail.width - 190f, detail.height - 26f), sel.Effect, body);
                Genome.Verdict v = Genome.Check(sel.Id);
                string label = v switch
                {
                    Genome.Verdict.Ok => $"Grow it ({sel.Cost})",
                    Genome.Verdict.Owned => "Already grown",
                    Genome.Verdict.NeedsEarlier => "Grow the one above first",
                    Genome.Verdict.OtherSpecies => "Another species' branch",
                    _ => $"Need {sel.Cost - Genome.Material} more",
                };
                GUI.enabled = v == Genome.Verdict.Ok;
                if (GUI.Button(new Rect(detail.xMax - 176f, detail.y + 4f, 176f, 40f), label, buy)) BuySelected();
                GUI.enabled = true;
                GUI.Label(new Rect(detail.xMax - 176f, detail.y + 48f, 176f, 34f), "Permanent: there are no refunds.", smallInkRight);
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
            head = new GUIStyle(GUI.skin.label) { fontSize = 24, fontStyle = FontStyle.Bold, richText = true };
            head.normal.textColor = Ink;
            body = new GUIStyle(GUI.skin.label) { fontSize = 14, richText = true, wordWrap = true };
            body.normal.textColor = Ink;
            bodyRight = new GUIStyle(body) { alignment = TextAnchor.UpperRight };
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, alignment = TextAnchor.MiddleCenter, richText = true, wordWrap = true };
            small.normal.textColor = Paper;
            smallInkRight = new GUIStyle(small) { alignment = TextAnchor.UpperRight };
            smallInkRight.normal.textColor = Ink;
            smallInk = new GUIStyle(small);
            smallInk.normal.textColor = Ink;
            card = Card(Ink, Paper);
            cardOwned = Card(Mint, Ink);
            cardLocked = Card(Faded, FadedInk);
            buy = Card(Ink, Paper);
            buy.alignment = TextAnchor.MiddleCenter;
            buy.fontSize = 15;
        }

        private static GUIStyle Card(Color fill, Color text)
        {
            var s = new GUIStyle(GUI.skin.button)
            {
                fontSize = 14, alignment = TextAnchor.MiddleLeft, richText = true, wordWrap = true,
                padding = new RectOffset(10, 8, 4, 4), border = new RectOffset(0, 0, 0, 0),
            };
            s.normal.background = Solid(fill);
            s.hover.background = Solid(Color.Lerp(fill, Mint, 0.25f));
            s.active.background = Solid(Mint);
            s.focused.background = s.normal.background;
            s.normal.textColor = s.hover.textColor = s.focused.textColor = text;
            s.active.textColor = Ink;
            return s;
        }

        private static void Fill(Rect r, Color c)
        {
            Color was = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = was;
        }

        private static Texture2D Solid(Color c)
        {
            var t = new Texture2D(1, 1) { hideFlags = HideFlags.DontSave };
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }
    }
}
