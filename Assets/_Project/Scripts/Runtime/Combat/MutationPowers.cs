using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Combat
{
    /// <summary>
    /// The germs' own powers that need watching over time or happen after a hit (Phase 36.3): copies that follow a finisher
    /// in, a plate that builds itself back, a stolen face, iron from a popped immune cell, poison working, and whether a
    /// colony is near enough to count. The rest are numbers in <see cref="Genome"/>, read where they matter. The player
    /// gets one from <see cref="Species.SpeciesAbilities"/>.
    /// </summary>
    public sealed class MutationPowers : MonoBehaviour
    {
        private sealed class Dose
        {
            public ImmuneAgent Agent;
            public int Left;
            public float NextAt;
        }

        private readonly List<Dose> doses = new();
        private ShellPlates plates;
        private SpikeRam ram;
        private float builtAt, ironAt = -100f, lookAt;

        /// <summary>Immune cells the toxin is working on.</summary>
        public int Poisoned => doses.Count;

        private void Awake()
        {
            plates = GetComponent<ShellPlates>();
            ram = GetComponent<SpikeRam>();
        }

        private void OnEnable()
        {
            ImmuneAgent.AnyPopped += OnPopped;
            if (ram == null) return;
            ram.Hurt += OnHurt;
            ram.Landed += OnLanded;
        }

        private void OnDisable()
        {
            Genome.NearColony = false;
            doses.Clear();
            ImmuneAgent.AnyPopped -= OnPopped;
            if (ram == null) return;
            ram.Hurt -= OnHurt;
            ram.Landed -= OnLanded;
        }

        private void OnLanded(ImmuneAgent first, RamStats stats, int hits)
        {
            if (Genome.PackSize > 0 && ComboMath.EndsChain(ram.Move) && SwarmController.Current != null) SwarmController.Current.Hunt(first, Genome.PackSize);
        }

        private void OnHurt(ImmuneAgent a)
        {
            if (Genome.ToxinTicks <= 0 || !SpikeRam.TailLash) return;
            foreach (Dose d in doses)
                if (d.Agent == a) { d.Left = Genome.ToxinTicks; return; }
            doses.Add(new Dose { Agent = a, Left = Genome.ToxinTicks, NextAt = Time.time + 1f });
        }

        private void OnPopped(ImmuneAgent a)
        {
            if (Genome.StolenFaceSeconds > 0f) Disguise.WearFace(Genome.StolenFaceSeconds);
            if (Genome.IronSeconds <= 0f || Time.time - ironAt < Genome.IronSeconds || plates == null || !plates.Mend()) return;
            ironAt = Time.time;
            Sound.Play(Sfx.Fit, 0.4f);
        }

        private void Update()
        {
            float now = Time.time;
            if (now >= lookAt)
            {
                lookAt = now + 0.25f;
                Genome.NearColony = Genome.Works(MutationTree.Quorum) && Colony.Nearest(transform.position, Genome.QuorumRange, out _) != null;
            }
            for (int i = doses.Count - 1; i >= 0; i--)
            {
                Dose d = doses[i];
                if (d.Agent == null || !d.Agent.CanBeHit || d.Left <= 0) { doses.RemoveAt(i); continue; }
                if (now < d.NextAt) continue;
                d.NextAt = now + 1f;
                d.Left--;
                d.Agent.Poison(1);
            }
            BuildBack(now);
        }

        /// <summary>Self-assembly: the wait starts again with every hit, and with every plate it puts back.</summary>
        private void BuildBack(float now)
        {
            if (Genome.AssemblySeconds <= 0f || plates == null || plates.Current >= plates.Max) { builtAt = now; return; }
            if (now - Mathf.Max(builtAt, plates.LastHitAt) < Genome.AssemblySeconds) return;
            builtAt = now;
            if (plates.Mend()) Sound.Play(Sfx.Fit, 0.4f);
        }
    }
}
