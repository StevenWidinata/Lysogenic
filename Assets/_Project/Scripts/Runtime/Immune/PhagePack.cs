using System;
using System.Collections.Generic;
using Lysogenic.Audio;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// The intestines' phages (Phase 27.2): viruses that only hunt bacteria, so they're no danger to you and never touch
    /// the body's own cells. Swim up to one and it follows you. Bring it near a patch of Locals and it goes in; more of
    /// them get through it faster. As in real life they multiply in there: one more comes out than went in.
    /// It also keeps count of how long the Locals have had you.
    /// </summary>
    public sealed class PhagePack : MonoBehaviour
    {
        public enum Phase { Waiting, Following, Hunting, Eating, Spare }

        private sealed class Phage
        {
            public Transform View;
            public Vector3 Home;
            public Phase State;
            public GutCrowd Prey;
            public float Turn;
        }

        [Tooltip("The phages: the first ones wait at the homes, the rest are spare until some multiply.")]
        [SerializeField] private Transform[] views;
        [SerializeField] private Vector3[] homes;

        private const float FollowSpeed = 13f, HuntSpeed = 11f;
        private readonly List<Phage> phages = new();
        private float among;
        private int stung;

        public static PhagePack Current { get; private set; }
        /// <summary>One joined you.</summary>
        public event Action Joined;

        public int Following => Count(Phase.Following);
        public int Eating => Count(Phase.Eating);
        /// <summary>0 to 1: how near the Locals are to costing you a plate.</summary>
        public float Crowded => Mathf.Clamp01(among / GutCrowdMath.Needed(stung));

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        public void Configure(Transform[] all, Vector3[] waiting)
        {
            views = all;
            homes = waiting;
        }

        private void OnEnable()
        {
            Current = this;
            phages.Clear();
            for (int i = 0; views != null && i < views.Length; i++)
            {
                bool waits = i < homes.Length;
                phages.Add(new Phage { View = views[i], Home = waits ? homes[i] : Vector3.zero, State = waits ? Phase.Waiting : Phase.Spare, Turn = i * 1.7f });
                views[i].gameObject.SetActive(waits);
            }
        }

        /// <summary>At least this many follow you now: spares first, then any still waiting somewhere.</summary>
        public void Call(int atLeast, Vector3 to)
        {
            foreach (Phase from in new[] { Phase.Spare, Phase.Waiting })
                foreach (Phage p in phages)
                {
                    if (Following + Count(Phase.Hunting) + Eating >= atLeast) return;
                    if (p.State != from) continue;
                    p.State = Phase.Following;
                    p.View.position = to;
                    p.View.gameObject.SetActive(true);
                }
        }

        private void OnDisable()
        {
            if (Current == this) Current = null;
        }

        private int Count(Phase state)
        {
            int n = 0;
            foreach (Phage p in phages) if (p.State == state) n++;
            return n;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            ImmuneTarget you = ImmuneTarget.Current;
            bool out_ = you != null && you.isActiveAndEnabled && !you.IsHidden && !you.IsSwallowed;
            Vector3 at = you != null ? you.transform.position : Vector3.zero;

            bool inLocals = out_ && GutCrowd.At(at, GutCrowd.Side.Locals) != null;
            if (GutCrowdMath.Sting(ref among, ref stung, inLocals, dt)) you.Burn(1, GutCrowd.Source);

            GutCrowd prey = out_ ? GutCrowd.NearestLocals(at, GutCrowdMath.HuntRange) : null;
            int pack = Following + Count(Phase.Hunting) + Eating;
            foreach (Phage p in phages)
            {
                p.Turn += dt;
                switch (p.State)
                {
                    case Phase.Waiting:
                        p.View.position = p.Home + new Vector3(Mathf.Sin(p.Turn * 0.7f), Mathf.Sin(p.Turn * 1.1f) * 0.6f, Mathf.Cos(p.Turn * 0.5f)) * 0.7f;
                        Spin(p, dt);
                        if (!out_ || pack >= GutCrowdMath.Pack || (p.View.position - at).sqrMagnitude > GutCrowdMath.JoinRange * GutCrowdMath.JoinRange) break;
                        p.State = Phase.Following;
                        pack++;
                        Sound.Play(Sfx.Gem, 0.8f);
                        Joined?.Invoke();
                        break;

                    case Phase.Following:
                        if (you == null) break;
                        if (prey != null) { p.State = Phase.Hunting; p.Prey = prey; break; }
                        Vector3 spot = at + new Vector3(Mathf.Sin(p.Turn * 1.3f), Mathf.Sin(p.Turn * 0.9f + 1f) * 0.7f, Mathf.Cos(p.Turn * 1.3f)) * 1.8f;
                        // Left behind by a gate or a pop: straight back to you.
                        p.View.position = (p.View.position - at).sqrMagnitude > 900f ? spot
                            : Vector3.MoveTowards(p.View.position, spot, (FollowSpeed + 1.5f * Vector3.Distance(p.View.position, spot)) * dt);
                        Spin(p, dt);
                        break;

                    case Phase.Hunting:
                        if (p.Prey == null || p.Prey.Holds != GutCrowd.Side.Locals || p.Prey.IsBare) { p.State = Phase.Following; break; }
                        Vector3 door = p.Prey.transform.position + p.Prey.transform.up * 0.5f;
                        p.View.position = Vector3.MoveTowards(p.View.position, door, HuntSpeed * dt);
                        if ((p.View.position - door).sqrMagnitude > 0.01f)
                        {
                            p.View.rotation = Quaternion.FromToRotation(Vector3.down, door - p.View.position);
                            break;
                        }
                        p.State = Phase.Eating;
                        p.View.gameObject.SetActive(false);
                        break;

                    case Phase.Eating:
                        if (p.Prey == null) { ComeOut(p); break; }
                        if (p.Prey.Eat(GutCrowdMath.EatPerSecond * dt)) Burst(p.Prey);
                        break;
                }
            }
        }

        private static void Spin(Phage p, float dt) => p.View.Rotate(0f, 70f * dt, 0f, Space.Self);

        /// <summary>The patch is eaten out: everyone in it comes back, and one more.</summary>
        private void Burst(GutCrowd crowd)
        {
            foreach (Phage p in phages) if (p.State == Phase.Eating && p.Prey == crowd) ComeOut(p);
            Sound.PlayNear(Sfx.Burst, crowd.transform.position, 0.7f, 40f);
            if (Following + Count(Phase.Hunting) + Eating >= GutCrowdMath.Pack) return;
            foreach (Phage p in phages)
            {
                if (p.State != Phase.Spare) continue;
                p.Prey = crowd;
                ComeOut(p);
                break;
            }
        }

        private static void ComeOut(Phage p)
        {
            if (p.Prey != null) p.View.position = p.Prey.transform.position + p.Prey.transform.up * 0.6f;
            p.View.gameObject.SetActive(true);
            p.State = Phase.Following;
            p.Prey = null;
        }
    }
}
