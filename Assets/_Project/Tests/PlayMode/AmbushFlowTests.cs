using System.Collections;
using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 33.4 in the real heart: who's an elite when you arrive, and an ambush from its warning to its bonus.</summary>
    public sealed class AmbushFlowTests
    {
        private string slotWas;
        private ImmuneDifficulty was;

        [SetUp]
        public void SetUp()
        {
            was = GameSettings.Difficulty;
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-ambush-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            GameSettings.PlayAt(was);
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator ElitesRoamFromTheSecondOrganAndAnAmbushComesPartWay()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            Assert.That(Elites(), Is.EqualTo(0), "none in the first organ");
            session.SkipToHeart();
            yield return UntilZone(session, "Zone_Heart");
            Assert.That(Elites(), Is.EqualTo(1), "one neutrophil in the second");

            Ambushes ambush = Ambushes.Current;
            Assert.That(ambush, Is.Not.Null);
            ImmuneTarget you = ImmuneTarget.Current;
            you.SafeFor(600f);
            // Nobody else about, so nothing is after you when it's due.
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None)) a.gameObject.SetActive(false);
            Take(7);
            yield return new WaitForSeconds(1.5f);
            Assert.That(ambush.IsComing, Is.False, "7 of 24 isn't enough");
            Take(1);
            yield return Until(() => ambush.IsComing, "the warning", 3f);
            Assert.That(ambush.Party.Count, Is.EqualTo(0), "they aren't here yet");
            yield return Until(() => ambush.Party.Count > 0, "they swim in", 15f);
            Assert.That(ambush.Party.Count, Is.EqualTo(2));
            int elites = 0;
            foreach (ImmuneAgent a in ambush.Party)
            {
                Assert.That(Vector3.Distance(a.transform.position, you.transform.position), Is.GreaterThan(8f), "not on top of you");
                if (a.IsElite) elites++;
            }
            Assert.That(elites, Is.EqualTo(1), "an elite leads them");
            var party = new List<ImmuneAgent>(ambush.Party);
            yield return Until(() => party.Exists(a => a.IsHunting), "they find you", 25f);

            int paid = 0;
            void OnBeaten(int exp) => paid = exp;
            Ambushes.Beaten += OnBeaten;
            try
            {
                party[0].Pop();
                yield return null;
                Assert.That(paid, Is.EqualTo(0), "one to go");
                Assert.That(ambush.Left, Is.EqualTo(1));
                party[1].Pop();
                yield return null;
                Assert.That(paid, Is.EqualTo(AmbushMath.Bonus(AmbushMath.For(1, ImmuneDifficulty.Normal))));
            }
            finally { Ambushes.Beaten -= OnBeaten; }
            yield return new WaitForSeconds(3.5f);
            Assert.That(party.TrueForAll(a => a == null), Is.True, "and nobody takes their place");
            Take(3);
            yield return new WaitForSeconds(1.5f);
            Assert.That(ambush.IsComing, Is.False, "one ambush here");
        }

        [UnityTest, Timeout(180000)]
        public IEnumerator NoneComesOnceTheFinaleIsNear()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToHeart();
            yield return UntilZone(session, "Zone_Heart");
            ImmuneTarget.Current.SafeFor(600f);
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None)) if (a is not Boss) a.gameObject.SetActive(false);
            Take(15);
            yield return null;
            yield return null;
            Assert.That(HeartRun.Current.State, Is.Not.EqualTo(HeartRun.Phase.Spreading));
            yield return new WaitForSeconds(2f);
            Assert.That(Ambushes.Current.IsComing, Is.False);
            Assert.That(Ambushes.Current.Party.Count, Is.EqualTo(0));
        }

        /// <summary>By then the organ's only macrophage is an elite, and the one that comes is copied from it.</summary>
        [UnityTest, Timeout(180000)]
        public IEnumerator AMacrophageComesWithThemOnceYouHaveFourOrgans()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToLiver();
            yield return UntilZone(session, "Zone_Liver");
            Assert.That(Elites(), Is.EqualTo(2), "a neutrophil and a macrophage");
            ImmuneTarget you = ImmuneTarget.Current;
            you.SafeFor(600f);
            // They swim in along a patrol, so wait for them near one.
            Vector3 near = Object.FindFirstObjectByType<Neutrophil>().Route[0];
            foreach (ImmuneAgent a in Object.FindObjectsByType<ImmuneAgent>(FindObjectsSortMode.None)) a.gameObject.SetActive(false);
            you.GetComponent<SwimController>().Teleport(near);
            Ambushes.Current.Warn();
            yield return Until(() => Ambushes.Current.Party.Count > 0, "they swim in", 20f);
            var party = new List<ImmuneAgent>(Ambushes.Current.Party);
            Assert.That(party.Count, Is.EqualTo(3));
            Assert.That(party.FindAll(a => a is Macrophage).Count, Is.EqualTo(1));
            Assert.That(party.Find(a => a is Macrophage).IsElite, Is.True, "it leads them");
        }

        private static int Elites()
        {
            int n = 0;
            foreach (ImmuneAgent a in ImmuneAgent.All) if (a.IsElite) n++;
            return n;
        }

        private static void Take(int cells)
        {
            foreach (HostCell c in HostCell.Cells)
            {
                if (cells == 0) return;
                if (c.Type.dockOnBeat && c.InfectBySwarm()) cells--;
            }
            Assert.That(cells, Is.EqualTo(0));
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) yield return null;
            Assert.That(done(), Is.True, what);
        }

        private static IEnumerator UntilZone(GameSession session, string zone)
        {
            for (float t = 0f; t < 40f && !(session.State == GameSession.Mode.Playing && session.ZoneName == zone); t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            yield return null;
        }
    }
}
