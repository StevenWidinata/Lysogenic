using System.Linq;
using Lysogenic.Audio;
using NUnit.Framework;
using UnityEngine;

namespace Lysogenic.Tests
{
    /// <summary>Phase 21.5: the host's lines are spoken as babble that follows them, and their room has its sounds.</summary>
    public sealed class HostSoundTests
    {
        [Test]
        public void BracketsAreSoundsNotSpeech()
        {
            Assert.That(HostSpeech.Strip("(wheezing) Hang on..."), Is.EqualTo("Hang on..."));
            Assert.That(HostSpeech.Strip("[a phone buzzing]"), Is.Empty);
            Assert.That(HostSpeech.Plan("[a phone buzzing]", 2f), Is.Empty);
            Assert.That(HostSpeech.Plan("(coughing hard)", 5f), Is.Empty);
        }

        [Test]
        public void ALineIsSpokenAsItsSyllablesInTheTimeItShows()
        {
            var plan = HostSpeech.Plan("Ugh. My chest feels tight.", 3.5f);
            // ugh / my / chest / feels / tight: five syllables.
            Assert.That(plan.Count, Is.EqualTo(5));
            float total = plan.Sum(s => s.After);
            Assert.That(total, Is.LessThan(3.5f * 0.9f + 0.01f), "done before the subtitle goes");
            Assert.That(plan[0].After, Is.EqualTo(0f));
            Assert.That(plan[1].After, Is.GreaterThan(plan[2].After), "a pause after the first sentence");
            Assert.That(plan[0].Vowel, Is.EqualTo(4), "'ugh' is a u");
        }

        [Test]
        public void AQuestionRisesAndASentenceFalls()
        {
            var q = HostSpeech.Plan("Is it warm in here?", 3f);
            Assert.That(q[q.Count - 1].Pitch, Is.GreaterThan(q[0].Pitch + 0.1f));
            var s = HostSpeech.Plan("I feel a little better today.", 3f);
            Assert.That(s[s.Count - 1].Pitch, Is.LessThan(s[0].Pitch));
        }

        [Test]
        public void ALongLineIsSpedUpToFit()
        {
            var plan = HostSpeech.Plan("Ugh. That's better. I hope I'm not coming down with something.", 2f);
            Assert.That(plan.Sum(p => p.After), Is.LessThanOrEqualTo(2f * 0.9f + 0.01f));
        }

        [Test]
        public void TheHostsSoundsAreThere()
        {
            Assert.That(Resources.LoadAll<AudioClip>("Audio/Host").Count(c => c.name.StartsWith("host_syl")), Is.EqualTo(8));
            foreach (string n in new[] { "phone_buzz", "coffee_machine", "sip", "footsteps", "door", "tv", "yawn" })
                Assert.That(Resources.Load<AudioClip>("Audio/Host/" + n), Is.Not.Null, n);
            Assert.That(HostSpeech.Order.Distinct().Count(), Is.EqualTo(System.Enum.GetValues(typeof(HostSounds.Happening)).Length), "every happening comes round");
        }
    }
}
