using Lysogenic.Audio;
using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// Phase 28.1: the liver breaks down whatever stays put. Drops of enzyme gather round you when you stop between its
    /// cells and close in; move on and they scatter. The big veins and the gallbladder are safe, and so are the inside of
    /// a cell, the Inspector's room and anyone dressed as food (<see cref="FoodCoat"/>).
    /// </summary>
    public sealed class Detox : MonoBehaviour
    {
        /// <summary>What a plate lost to it is put down to.</summary>
        public const string Source = "The liver";

        [SerializeField] private Transform[] drops;

        /// <summary>How many times faster than usual it goes (the finale, 28.4). Any more than usual and food is no disguise.</summary>
        public static float Rush { get; set; } = 1f;

        private Vector3 stoodAt;
        private float still, turn;
        private bool told;

        public static Detox Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            Current = null;
            Rush = 1f;
        }

        /// <summary>How far along they are with you: 0 not at it, 1 a plate goes.</summary>
        public float Hold => DetoxMath.Hold(still);

        public void Configure(Transform[] views) => drops = views;

        private void OnEnable() => Current = this;

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private void Update()
        {
            ImmuneTarget you = ImmuneTarget.Current;
            LiverRoute route = LiverRoute.Current;
            if (you == null || route == null) return;
            Vector3 at = you.transform.position;
            bool among = you.isActiveAndEnabled && you.CanBeCaught && (FoodCoat.Worn == null || Rush > 1f) && route.BreaksDownAt(at)
                && !(Boss.Current != null && Boss.Current.InArena(at));
            if (DetoxMath.Tick(ref stoodAt, ref still, at, among, Time.deltaTime * Rush)) you.Burn(1, Source);

            float hold = Hold;
            if (hold > 0f && !told)
            {
                told = true;
                Sound.Play(Sfx.Warn, 0.4f);
                Captions.Show("detox", "[fizzing: the liver is breaking you down]", 2.5f);
            }
            else if (hold <= 0f) told = false;

            turn += Time.deltaTime * (1.2f + 2f * hold);
            for (int i = 0; i < drops.Length; i++)
            {
                bool show = hold > 0f;
                if (drops[i].gameObject.activeSelf != show) drops[i].gameObject.SetActive(show);
                if (!show) continue;
                // Evenly round a ball, turning, closing in.
                float up = 1f - 2f * (i + 0.5f) / drops.Length, around = i * 2.39996f + turn, flat = Mathf.Sqrt(1f - up * up);
                drops[i].position = at + new Vector3(Mathf.Cos(around) * flat, up, Mathf.Sin(around) * flat) * Mathf.Lerp(2.6f, 0.95f, hold);
                drops[i].localScale = Vector3.one * Mathf.Lerp(0.1f, 0.26f, hold);
            }
        }
    }
}
