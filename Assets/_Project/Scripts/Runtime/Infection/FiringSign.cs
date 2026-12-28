using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// Phase 30.2: a row of beads above a neuron's receptor, one for each spike of its pattern, close together for a quick gap
    /// and far apart for a long one. They flash white as the cell fires and turn green as you copy them. A neuron nobody is
    /// docked with fires to itself, so you can watch before you try.
    /// </summary>
    public sealed class FiringSign : MonoBehaviour
    {
        private static readonly int BaseColor = Shader.PropertyToID("_BaseColor");
        private static readonly Color Idle = new(0.42f, 0.4f, 0.62f), Flash = new(1f, 1f, 1f), Yours = new(0.55f, 0.95f, 0.55f), Wrong = new(1f, 0.5f, 0.2f);
        private const float Bead = 0.3f, Fade = 0.3f, WrongFor = 0.45f, Pause = 1.4f;

        [SerializeField] private HostCell cell;
        [SerializeField] private Renderer[] beads;

        private MaterialPropertyBlock block;
        private float clock, wrongAt = -10f;
        private int misses;
        private float[] flashed;

        public void Configure(HostCell owner, Renderer[] row)
        {
            cell = owner;
            beads = row;
            string gaps = cell.Type.firing;
            float width = 0f;
            foreach (char g in gaps) width += Step(g);
            float x = -width * 0.5f;
            for (int i = 0; i < beads.Length; i++)
            {
                beads[i].transform.localPosition = new Vector3(x, 0f, 0f);
                beads[i].transform.localScale = Vector3.one * Bead;
                if (i < gaps.Length) x += Step(gaps[i]);
            }
        }

        private static float Step(char gap) => gap == 'l' ? 1.05f : 0.42f;

        private void Awake()
        {
            block = new MaterialPropertyBlock();
            flashed = new float[beads.Length];
            for (int i = 0; i < flashed.Length; i++) flashed[i] = -10f;
            // Neighbours don't fire together.
            clock = Random.value * 3f;
        }

        private void LateUpdate()
        {
            bool shows = cell.ShowsRings;
            foreach (Renderer b in beads) if (b.enabled != shows) b.enabled = shows;
            if (!shows) return;
            FiringLock mine = cell.Firing;
            int copied = 0;
            if (mine == null)
            {
                misses = 0;
                float before = clock, whole = FiringLock.SpikeAt(cell.Type.firing, beads.Length - 1) + Pause;
                clock += Time.deltaTime;
                for (int i = 0; i < beads.Length; i++)
                {
                    float at = FiringLock.SpikeAt(cell.Type.firing, i);
                    if (before < at && clock >= at) flashed[i] = Time.time;
                }
                if (clock > whole) clock = 0f;
            }
            else
            {
                clock = 0f;
                copied = mine.Copied;
                if (mine.Misses != misses) { misses = mine.Misses; wrongAt = Time.time; }
                if (mine.Fired > 0 && flashed[mine.Fired - 1] < cell.FiredAt) flashed[mine.Fired - 1] = cell.FiredAt;
            }
            for (int i = 0; i < beads.Length; i++)
            {
                float lit = Mathf.Clamp01(1f - (Time.time - flashed[i]) / Fade);
                bool wrong = Time.time - wrongAt < WrongFor;
                Color c = wrong ? Wrong : i < copied ? Yours : Color.Lerp(Idle, Flash, lit);
                block.SetColor(BaseColor, c);
                beads[i].SetPropertyBlock(block);
                beads[i].transform.localScale = Vector3.one * (Bead * (1f + 0.7f * lit + (i < copied ? 0.25f : 0f)));
            }
        }
    }
}
