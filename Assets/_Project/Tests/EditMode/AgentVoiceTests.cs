using Lysogenic.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.4: every immune cell has its own voice, carrying further than the fog lets you see.</summary>
    public sealed class AgentVoiceTests
    {
        [Test]
        public void EveryKindHasItsLoopAndItsOwnHm()
        {
            foreach (string n in new[] { "macrophage_loop", "neutrophil_loop", "tcell_loop", "dustkeeper_loop", "pacekeeper_loop" })
            {
                AudioClip c = Resources.Load<AudioClip>("Audio/Immune/" + n);
                Assert.That(c, Is.Not.Null, n);
                Assert.That(c.length, Is.GreaterThan(3f), n);
            }
            foreach (Sfx s in new[] { Sfx.MacrophageNotice, Sfx.NeutrophilNotice, Sfx.TCellNotice })
                Assert.That(Sound.Variants(s), Is.GreaterThan(0), s.ToString());
        }

        [Test]
        public void TheyCarryPastWhereTheFogHidesThem()
        {
            // The lungs' fog (density 0.03) has eaten half of what's there by about 23 m.
            float halfSeen = Mathf.Log(2f) / 0.03f;
            foreach (AgentVoices.Kind k in System.Enum.GetValues(typeof(AgentVoices.Kind)))
            {
                Assert.That(AgentVoiceMath.Range(k), Is.GreaterThan(halfSeen * 1.5f), k.ToString());
                Assert.That(AgentVoiceMath.Base(k) * SoundMath.Falloff(halfSeen * 1.3f, AgentVoiceMath.Range(k)), Is.GreaterThan(0.05f), $"{k} is still heard past the fog");
            }
            Assert.That(AgentVoiceMath.Range(AgentVoices.Kind.DustKeeper), Is.GreaterThan(AgentVoiceMath.Range(AgentVoices.Kind.Neutrophil)), "the boss carries furthest");
        }
    

        [Test]
        public void EveryKindHasALoop()
        {
            Assert.That(AgentVoices.Clips.Length, Is.EqualTo(System.Enum.GetValues(typeof(AgentVoices.Kind)).Length));
            foreach (string clip in AgentVoices.Clips) Assert.That(Resources.Load<AudioClip>("Audio/Immune/" + clip), Is.Not.Null, clip);
        }

        [Test]
        public void InAThinFogTheyCarryFurther()
        {
            float lungs = 0.042f, blood = 0.022f;
            foreach (AgentVoices.Kind k in System.Enum.GetValues(typeof(AgentVoices.Kind)))
            {
                Assert.That(AgentVoiceMath.Range(k, lungs), Is.EqualTo(AgentVoiceMath.Range(k)), "the lungs' fog is thick enough already");
                float hidden = Mathf.Log(1f / 0.4f) / blood;
                Assert.That(AgentVoiceMath.Range(k, blood), Is.GreaterThan(hidden * 1.5f), $"{k} in the bloodstream");
                Assert.That(AgentVoiceMath.Range(k, 0.001f), Is.LessThanOrEqualTo(90f));
                Assert.That(AgentVoiceMath.Range(k, 0f), Is.EqualTo(AgentVoiceMath.Range(k)));
            }
        }
    }
}
