using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only boss UI (Phase 17.2): while you're in a boss's arena, its name, its stage and a bar
    /// split into its three stages across the top of the screen, and "nucleus open" while it can be hurt. A short note
    /// when it reaches a new stage, heals after you leave, or is beaten. When the lungs are taken far enough but it's
    /// still there, a line says the cough is waiting for it. From 17.3, a line under the bar while its slam or big
    /// breath is coming says what to do. From 17.4, notes when sneaking weakens it, when copies or a bloom make it
    /// stall, and when New shape makes it lose you. The real UI comes in Phase 22.
    /// </summary>
    public sealed class BossHud : MonoBehaviour
    {
        private static readonly Color Bar = UiStyle.Amber;
        private static readonly Color Gold = UiStyle.Gold;
        private const float ToastTime = 3.5f;

        private GUIStyle title, small;
        private string toast;
        private float toastAt = -100f;
        private float shownAt = -100f;

        /// <summary>What the bar is showing (tests): null when it's hidden.</summary>
        public string Showing { get; private set; }

        /// <summary>The boss's bar is across the top of the screen, so the top-centre hint sits under it.</summary>
        public static bool BarUp { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetBar() => BarUp = false;

        private void OnEnable()
        {
            Boss.StageReached += OnStage;
            Boss.Healed += OnHealed;
            Boss.Sneaked += OnSneaked;
            Boss.Opened += OnOpened;
            Boss.LostYou += OnLostYou;
            ImmuneAgent.AnyPopped += OnPopped;
        }

        private void OnDisable()
        {
            BarUp = false;
            Boss.StageReached -= OnStage;
            Boss.Healed -= OnHealed;
            Boss.Sneaked -= OnSneaked;
            Boss.Opened -= OnOpened;
            Boss.LostYou -= OnLostYou;
            ImmuneAgent.AnyPopped -= OnPopped;
        }

        private void OnStage(Boss k, int stage) => Toast(stage == DustKeeperMath.Stages
            ? $"{k.Title}'s last stage!"
            : $"{k.Title} is angry: stage {stage} of {DustKeeperMath.Stages}.");

        private void OnHealed(Boss k) =>
            Toast($"{k.Title} healed back to the top of stage {k.Stage}. A stage you've beaten stays beaten.");

        private void OnSneaked(Boss k, int sneaks) => Toast(sneaks >= DustKeeperMath.SneakCap
            ? $"Taken behind its back: {k.Name} weakens. That's all the weakening sneaking can do."
            : $"Taken behind its back: {k.Name} weakens ({sneaks} of {DustKeeperMath.SneakCap}).");

        private void OnOpened(Boss k, string why) => Toast(why == Boss.ByBloom
            ? "Your bloom bursts spores at it: its nucleus is open!"
            : "Your copies swarm it and it stops to eat them: its nucleus is open!");

        private void OnLostYou(Boss k) => Toast($"New shape: {k.Name} lost track of you. Ram it and it finds you again.");

        private void OnPopped(ImmuneAgent a)
        {
            if (a is Boss k) Toast($"{k.Title} is beaten! +{k.RewardMaterial} genetic material. {k.AfterBeaten}");
        }

        private void Toast(string text)
        {
            toast = text;
            toastAt = Time.unscaledTime;
        }

        /// <summary>Where the bar and what it's telling you end, px, so other notes can sit under it (30.3).</summary>
        public static float Bottom { get; private set; } = 84f;

        private void Update()
        {
            Boss k = Boss.Current;
            bool show = k != null && !k.IsBeaten && k.isActiveAndEnabled && k.PlayerInArena;
            if (show) shownAt = Time.unscaledTime;
            Showing = show ? $"{k.Title}: stage {k.Stage} of {DustKeeperMath.Stages}, {k.Health}/{k.MaxHealth}" : null;
            BarUp = Showing != null;
            Bottom = 84f + (show && k.MoveHint() != null ? 34f : 0f) + (show && k is Pruner { Pattern: not null } ? 36f : 0f);
        }

        private void OnGUI()
        {
            UiStyle.Begin();
            GameSession session = GameSession.Current;
            if (session != null && session.State != GameSession.Mode.Playing) return;
            MakeStyles();
            Boss k = Boss.Current;
            float w = Mathf.Min(560f, Screen.width - 40f), x = (Screen.width - w) * 0.5f, y = 14f;

            if (Showing != null && k != null)
            {
                UiStyle.PlateAt(new Rect(x - 10f, y - 6f, w + 20f, 62f));
                string open = k.WeakSpotOpen ? "   <color=#ffe36b><b>nucleus open!</b></color>" : "";
                UiStyle.Print(new Rect(x, y, w, 22f), $"<b>{k.Title}</b>   stage {k.Stage} of {DustKeeperMath.Stages}{open}", title);
                var bar = new Rect(x, y + 28f, w, 16f);
                Fill(bar, new Color(0.15f, 0.1f, 0.1f, 0.9f));
                UiStyle.Bar(bar, k.Health / Mathf.Max(1f, k.MaxHealth), k.WeakSpotOpen ? Gold : Bar, Color.clear);
                // The three stages, marked.
                for (int s = 1; s < DustKeeperMath.Stages; s++)
                    Fill(new Rect(bar.x + bar.width * s / DustKeeperMath.Stages - 1.5f, bar.y - 3f, 3f, bar.height + 6f), Color.white);
                y += 70f;
                // What its stage 2 and 3 moves want from you (17.3).
                string tell = k.MoveHint();
                if (tell != null)
                {
                    Fill(new Rect(x - 10f, y - 4f, w + 20f, 28f), new Color(0.35f, 0.2f, 0f, 0.6f));
                    UiStyle.Print(new Rect(x, y, w, 22f), tell, small);
                    y += 34f;
                }
                if (k is Pruner { Pattern: not null } pruner) y = FiringRow(pruner, x, y, w);
            }
            else if (k != null && !k.IsBeaten && LungsCough.Current != null && LungsCough.Current.WaitingForBoss)
            {
                UiStyle.PlateAt(new Rect(x - 10f, y - 6f, w + 20f, 30f));
                UiStyle.Print(new Rect(x, y, w, 22f), "Enough of the lungs is yours, but the cough waits: beat the dust keeper (through the neck past the right air sacs).", small);
                y += 36f;
            }

            if (toast != null && Time.unscaledTime - toastAt < ToastTime)
            {
                UiStyle.PlateAt(new Rect(x - 10f, y - 4f, w + 20f, 28f));
                UiStyle.Print(new Rect(x, y, w, 22f), toast, small);
            }
        }

        /// <summary>What the Pruner fires (30.3), as over its head: close together for a quick gap, far apart for a long one.</summary>
        private static float FiringRow(Pruner pruner, float x, float y, float w)
        {
            const float dot = 16f, quick = 28f, slow = 72f;
            string gaps = pruner.Gaps;
            float width = dot;
            foreach (char g in gaps) width += g == 'l' ? slow : quick;
            float at = x + (w - width) * 0.5f;
            UiStyle.PlateAt(new Rect(at - 16f, y - 4f, width + 32f, dot + 16f));
            for (int i = 0; i <= gaps.Length; i++)
            {
                Fill(new Rect(at, y + 4f, dot, dot), pruner.ColourOf(i));
                if (i < gaps.Length) at += gaps[i] == 'l' ? slow : quick;
            }
            return y + dot + 20f;
        }

        private void MakeStyles()
        {
            if (title != null) return;
            title = new GUIStyle(GUI.skin.label) { fontSize = 16, richText = true, alignment = TextAnchor.MiddleCenter };
            title.normal.textColor = Color.white;
            small = new GUIStyle(GUI.skin.label) { fontSize = 13, richText = true, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            small.normal.textColor = Color.white;
        }

        private static void Fill(Rect r, Color c) => UiStyle.Fill(r, c);
    }
}
