using System.Collections.Generic;
using Lysogenic.Game;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.Audio
{
    /// <summary>
    /// Every immune cell near you can be heard (Phase 21.4): the macrophage's gurgling belly, the neutrophil's nervous
    /// ticking, the T cell's watchful hum, the dust keeper's rumble and wheeze, the
    /// Pacekeeper's growl with live wiring in it. The nearest few each get a looping voice,
    /// louder as they come and panned to their side, out to further than you can see in the fog, so you hear danger
    /// before it's on screen. A cell hunting you sounds higher and louder; one that's dazed, slower.
    /// Made at startup and kept across scenes; needs nothing in any scene.
    /// </summary>
    public sealed class AgentVoices : MonoBehaviour
    {
        public enum Kind { Macrophage, Neutrophil, TCell, DustKeeper, Pacekeeper, Grumbler, Gardener, Inspector, Sifter, Pruner }

        private const int Voices = 5;

        private sealed class Voice
        {
            public AudioSource Source;
            public ImmuneAgent Agent;
        }

        private readonly Voice[] voices = new Voice[Voices];
        /// <summary>Each kind's loop, in the order of <see cref="Kind"/>. The Pruner borrows the dust keeper's until 30.6.</summary>
        public static readonly string[] Clips = { "macrophage_loop", "neutrophil_loop", "tcell_loop", "dustkeeper_loop", "pacekeeper_loop", "grumbler_loop", "gardener_loop", "inspector_loop", "sifter_loop", "dustkeeper_loop" };
        private readonly AudioClip[] loops = new AudioClip[Clips.Length];
        private readonly List<ImmuneAgent> near = new();

        public static AgentVoices Current { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Current = null;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Make()
        {
            var go = new GameObject("Agent Voices") { hideFlags = HideFlags.HideAndDontSave };
            DontDestroyOnLoad(go);
            go.AddComponent<AgentVoices>();
        }

        private void Awake()
        {
            Current = this;
            for (int i = 0; i < Clips.Length; i++)
            {
                loops[i] = Resources.Load<AudioClip>("Audio/Immune/" + Clips[i]);
                if (loops[i] != null && loops[i].loadState == AudioDataLoadState.Unloaded) loops[i].LoadAudioData();
            }
            for (int i = 0; i < Voices; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.loop = true;
                s.spatialBlend = 0f;
                s.volume = 0f;
                voices[i] = new Voice { Source = s };
            }
        }

        private void OnDestroy()
        {
            if (Current == this) Current = null;
        }

        public static Kind KindOf(ImmuneAgent a) => a switch
        {
            Pacekeeper => Kind.Pacekeeper,
            Grumbler => Kind.Grumbler,
            Gardener => Kind.Gardener,
            Inspector => Kind.Inspector,
            Sifter => Kind.Sifter,
            Pruner => Kind.Pruner,
            Boss => Kind.DustKeeper,
            Macrophage => Kind.Macrophage,
            Neutrophil => Kind.Neutrophil,
            _ => Kind.TCell,
        };

        /// <summary>How loud an agent's voice is now (before the effects volume), and its pitch. Tests read this too.</summary>
        public static (float volume, float pitch) Loudness(ImmuneAgent a, float distance)
        {
            Kind k = KindOf(a);
            float range = AgentVoiceMath.Range(k, AgentVoiceMath.Fog);
            float state = a.IsHunting || a.IsHolding ? 1f : a.State == ImmuneAgent.Mode.Suspicious || a.State == ImmuneAgent.Mode.Investigate ? 0.75f : 0.5f;
            float pitch = a.IsHunting ? 1.12f : a.IsStunned ? 0.8f : a.State == ImmuneAgent.Mode.Digest ? 0.9f : 1f;
            return (AgentVoiceMath.Base(k) * state * SoundMath.Falloff(distance, range), pitch);
        }

        /// <summary>The voice playing <paramref name="agent"/> right now, if it has one.</summary>
        public AudioSource VoiceOf(ImmuneAgent agent)
        {
            foreach (Voice v in voices) if (v.Agent == agent) return v.Source;
            return null;
        }

        private void Update()
        {
            Camera cam = Camera.main;
            GameSession session = GameSession.Current;
            bool playing = cam != null && (session == null || session.State == GameSession.Mode.Playing);
            float dt = Time.unscaledDeltaTime;

            // The nearest few, within hearing.
            near.Clear();
            if (playing)
            {
                Vector3 ear = cam.transform.position;
                foreach (ImmuneAgent a in ImmuneAgent.All)
                {
                    if (a == null || !a.isActiveAndEnabled || a.IsPopped) continue;
                    float d = (a.transform.position - ear).magnitude;
                    if (d < AgentVoiceMath.Range(KindOf(a), AgentVoiceMath.Fog)) near.Add(a);
                }
                near.Sort((x, y) => (x.transform.position - ear).sqrMagnitude.CompareTo((y.transform.position - ear).sqrMagnitude));
                if (near.Count > Voices) near.RemoveRange(Voices, near.Count - Voices);
            }

            // Voices keep their agent while it stays near; a free (or faded) voice takes a newcomer.
            foreach (Voice v in voices)
                if (v.Agent != null && !near.Contains(v.Agent) && v.Source.volume <= 0.001f) v.Agent = null;
            foreach (ImmuneAgent a in near)
            {
                if (VoiceOf(a) != null) continue;
                foreach (Voice v in voices)
                {
                    if (v.Agent != null) continue;
                    v.Agent = a;
                    v.Source.clip = loops[(int)KindOf(a)];
                    v.Source.volume = 0f;
                    if (v.Source.clip != null)
                    {
                        v.Source.Play();
                        v.Source.time = Random.value * v.Source.clip.length * 0.9f;
                    }
                    break;
                }
            }

            float fx = AudioMix.Effects * (Time.timeScale <= 0.01f ? 0.3f : 1f);
            foreach (Voice v in voices)
            {
                float target = 0f, pitch = 1f, pan = v.Source.panStereo;
                if (v.Agent != null && near.Contains(v.Agent) && cam != null)
                {
                    Vector3 to = v.Agent.transform.position - cam.transform.position;
                    float d = to.magnitude;
                    (target, pitch) = Loudness(v.Agent, d);
                    target *= fx;
                    pan = d > 0.5f ? Vector3.Dot(cam.transform.right, to / d) * 0.8f : 0f;
                }
                v.Source.volume = Mathf.MoveTowards(v.Source.volume, Mathf.Clamp01(target), dt * 1.5f);
                v.Source.pitch = Mathf.MoveTowards(v.Source.pitch, pitch, dt * 0.8f);
                v.Source.panStereo = Mathf.MoveTowards(v.Source.panStereo, pan, dt * 3f);
                if (v.Agent == null && v.Source.isPlaying && v.Source.volume <= 0.001f) v.Source.Stop();
            }
        }
    }

    /// <summary>How far and how loud each kind of immune cell carries (Phase 21.4).</summary>
    public static class AgentVoiceMath
    {
        /// <summary>Metres at which its voice has faded to nothing: past the lungs' fog, so you hear it first.</summary>
        public static float Range(AgentVoices.Kind k) => k switch
        {
            AgentVoices.Kind.DustKeeper or AgentVoices.Kind.Pacekeeper or AgentVoices.Kind.Grumbler or AgentVoices.Kind.Gardener or AgentVoices.Kind.Inspector or AgentVoices.Kind.Sifter or AgentVoices.Kind.Pruner => 70f,
            AgentVoices.Kind.Macrophage => 45f,
            AgentVoices.Kind.Neutrophil => 40f,
            _ => 40f,
        };

        /// <summary>The fog density where you are now (0 with no fog).</summary>
        public static float Fog => RenderSettings.fog ? RenderSettings.fogDensity : 0f;

        /// <summary>
        /// Its range in a zone whose fog has <paramref name="density"/>: never less than <see cref="Range(AgentVoices.Kind)"/>,
        /// and in a thin fog (the bloodstream's) stretched to 1.8 times where the fog hides most of it, up to 90 m.
        /// </summary>
        public static float Range(AgentVoices.Kind k, float density)
        {
            float own = Range(k);
            if (density <= 0.0005f) return own;
            float hidden = Mathf.Log(1f / 0.4f) / density;
            return Mathf.Clamp(1.8f * hidden, own, 90f);
        }

        public static float Base(AgentVoices.Kind k) => k switch
        {
            AgentVoices.Kind.DustKeeper or AgentVoices.Kind.Pacekeeper or AgentVoices.Kind.Grumbler or AgentVoices.Kind.Gardener or AgentVoices.Kind.Inspector or AgentVoices.Kind.Sifter or AgentVoices.Kind.Pruner => 0.8f,
            AgentVoices.Kind.Macrophage => 0.6f,
            AgentVoices.Kind.Neutrophil => 0.5f,
            _ => 0.45f,
        };
    }
}
