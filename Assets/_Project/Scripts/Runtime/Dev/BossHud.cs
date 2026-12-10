using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only boss UI (Phase 17.2): while you're in the dust keeper's air sac, its name, its stage and a bar
    /// split into its three stages across the top of the screen, and "nucleus open" while it can be hurt. A short note
    /// when it reaches a new stage, heals after you leave, or is beaten. When the lungs are taken far enough but it's
    /// still there, a line says the cough is waiting for it. From 17.3, a line under the bar while its slam or big
    /// breath is coming says what to do. From 17.4, notes when sneaking weakens it, when copies or a bloom make it
    /// stall, and when New shape makes it lose you. The real UI comes in Phase 22.
    /// </summary>
    public sealed class BossHud : MonoBehaviour
    {
        private static readonly Color Bar = new(0.93f, 0.55f, 0.3f);
        private static readonly Color Gold = new(1f, 0.86f, 0.42f);
        private const float ToastTime = 3.5f;

        private GUIStyle title, small;
        private string toast;
        private float toastAt = -100f;
        private float shownAt = -100f;

        /// <summary>What the bar is showing (tests): null when it's hidden.</summary>
        public string Showing { get; private set; }

        private void OnEnable()
        {
            DustKeeper.StageReached += OnStage;
            DustKeeper.Healed += OnHealed;
            DustKeeper.Sneaked += OnSneaked;
            DustKeeper.Opened += OnOpened;
            DustKeeper.LostYou += OnLostYou;
            ImmuneAgent.AnyPopped += OnPopped;
        }

        private void OnDisable()
        {
            DustKeeper.StageReached -= OnStage;
            DustKeeper.Healed -= OnHealed;
            DustKeeper.Sneaked -= OnSneaked;
            DustKeeper.Opened -= OnOpened;
            DustKeeper.LostYou -= OnLostYou;
            ImmuneAgent.AnyPopped -= OnPopped;
        }

        private void OnStage(DustKeeper k, int stage) => Toast(stage == DustKeeperMath.Stages
            ? "The dust keeper's last stage!"
            : $"The dust keeper is angry: stage {stage} of {DustKeeperMath.Stages}.");

        private void OnHealed(DustKeeper k) =>
            Toast($"The dust keeper healed back to the top of stage {k.Stage}. A stage you've beaten stays beaten.");

        private void OnSneaked(DustKeeper k, int sneaks) => Toast(sneaks >= DustKeeperMath.SneakCap
            ? "Taken behind its back: the dust keeper weakens. That's all the weakening sneaking can do."
            : $"Taken behind its back: the dust keeper weakens ({sneaks} of {DustKeeperMath.SneakCap}).");

        private void OnOpened(DustKeeper k, string why) => Toast(why == DustKeeper.ByBloom
            ? "Your bloom bursts spores at it: its nucleus is open!"
            : "Your copies swarm it and it stops to eat them: its nucleus is open!");

        private void OnLostYou(DustKeeper k) => Toast("New shape: the dust keeper lost track of you. Ram it and it finds you again.");

        private void OnPopped(ImmuneAgent a)
        {
            if (a is DustKeeper) Toast($"The dust keeper is beaten! +{DustKeeperMath.RewardMaterial} genetic material. The cough can come now.");
        }

        private void Toast(string text)
        {
            toast = text;
            toastAt = Time.unscaledTime;
        }

        private void Update()
        {
            DustKeeper k = DustKeeper.Current;
            bool show = k != null && !k.IsBeaten && k.isActiveAndEnabled && k.PlayerInArena;
            if (show) shownAt = Time.unscaledTime;
            Showing = show ? $"The dust keeper: stage {k.Stage} of {DustKeeperMath.Stages}, {k.Health}/{k.MaxHealth}" : null;
        }

        private void OnGUI()
        {
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            MakeStyles();
            DustKeeper k = DustKeeper.Current;
            float w = Mathf.Min(560f, Screen.width - 40f), x = (Screen.width - w) * 0.5f, y = 14f;

            if (Showing != null && k != null)
            {
                Fill(new Rect(x - 10f, y - 6f, w + 20f, 62f), new Color(0f, 0f, 0f, 0.5f));
                string open = k.WeakSpotOpen ? "   <color=#ffe36b><b>nucleus open!</b></color>" : "";
                GUI.Label(new Rect(x, y, w, 22f), $"<b>The dust keeper</b>   stage {k.Stage} of {DustKeeperMath.Stages}{open}", title);
                var bar = new Rect(x, y + 28f, w, 16f);
                Fill(bar, new Color(0.15f, 0.1f, 0.1f, 0.9f));
                Fill(new Rect(bar.x, bar.y, bar.width * k.Health / Mathf.Max(1f, k.MaxHealth), bar.height), k.WeakSpotOpen ? Gold : Bar);
                // The three stages, marked.
                for (int s = 1; s < DustKeeperMath.Stages; s++)
                    Fill(new Rect(bar.x + bar.width * s / DustKeeperMath.Stages - 1.5f, bar.y - 3f, 3f, bar.height + 6f), Color.white);
                y += 70f;
                // What its stage 2 and 3 moves want from you (17.3).
                string tell = MoveHint(k);
                if (tell != null)
                {
                    Fill(new Rect(x - 10f, y - 4f, w + 20f, 28f), new Color(0.35f, 0.2f, 0f, 0.6f));
                    GUI.Label(new Rect(x, y, w, 22f), tell, small);
                    y += 34f;
                }
            }
            else if (k != null && !k.IsBeaten && LungsCough.Current != null && LungsCough.Current.WaitingForBoss)
            {
                Fill(new Rect(x - 10f, y - 6f, w + 20f, 30f), new Color(0f, 0f, 0f, 0.5f));
                GUI.Label(new Rect(x, y, w, 22f), "Enough of the lungs is yours, but the cough waits: beat the dust keeper (through the neck past the right air sacs).", small);
                y += 36f;
            }

            if (toast != null && Time.unscaledTime - toastAt < ToastTime)
            {
                Fill(new Rect(x - 10f, y - 4f, w + 20f, 28f), new Color(0f, 0f, 0f, 0.5f));
                GUI.Label(new Rect(x, y, w, 22f), toast, small);
            }
        }

        /// <summary>A short line while a slam or the big breath is coming or happening, else null.</summary>
        public static string MoveHint(DustKeeper k)
        {
            if (k == null || k.IsBeaten) return null;
            if (k.CurrentMove == DustKeeperMath.Move.Slam && (k.IsWarning || k.IsSlamming))
                return k.IsWarning ? "<b>It's rearing back to slam the wall: get off the wall!</b>" : "<b>Shock ring! Stay off the wall.</b>";
            if (k.CurrentMove == DustKeeperMath.Move.Breath && (k.IsWarning || k.IsBreathing))
                return k.IsWarning ? "<b>It's drawing a big breath: get ready to swim away, or grip a wall.</b>" : "<b>Big breath! Swim away from it, or hold on to a wall.</b>";
            return null;
        }

        private void MakeStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small.normal.textColor = Color.white;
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
