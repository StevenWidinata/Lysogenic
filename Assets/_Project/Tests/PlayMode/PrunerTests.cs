using System.Collections;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>Phase 30.3: the Pruner, the brain's boss, which spares whoever fires back.</summary>
    public sealed class PrunerTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-pruner-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ItsRoomIsOpenWithFiveCells()
        {
            yield return IntoTheBrain();
            Pruner g = Pruner.Current;
            Assert.That(g, Is.Not.Null);
            Vector3 above = BrainRoute.Current.Chamber(BrainPart.Cortex).transform.position, room = g.ArenaCentre;
            Assert.That(Physics.SphereCast(above, 0.6f, (room - above).normalized, out RaycastHit hit, Vector3.Distance(room, above) - 8f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                $"the neck is blocked by {(hit.collider != null ? hit.collider.name : "nothing")}");
            Assert.That(g.BodyRadius, Is.GreaterThan(3.4f), "too big for the neck");
            foreach (Vector3 edge in new[] { Vector3.down, Vector3.back, Vector3.forward, Vector3.right, Vector3.left })
                Assert.That(Zone.At(room + edge * 17f), Is.EqualTo(Zone.At(above)), "all of it is part of the brain");
            int cells = 0;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) cells++;
            Assert.That(cells, Is.EqualTo(5));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator FiringBackMakesItStallAndStayingQuietCostsAPlate([Values(1, 2, 3)] int stage)
        {
            yield return IntoTheBrain();
            yield return new WaitForSeconds(3f); // you arrive safe for a moment
            Pruner g = Pruner.Current;
            var plates = Player().GetComponent<ShellPlates>();
            if (stage > 1) g.Weaken(stage == 2 ? DustKeeperMath.Health / 3 + 1 : DustKeeperMath.Health * 2 / 3 + 1);
            yield return Until(() => g.Stage == stage, "the stage", 10f, () => Player().Teleport(Open(g)));

            foreach (bool answer in new[] { true, false })
            {
                yield return UntilItFires(g);
                Assert.That(g.Pattern.Spikes, Is.EqualTo(stage + 2));
                Assert.That(g.MoveHint(), Is.Not.Null);
                int full = plates.Current;
                if (answer) yield return Answer(g, g.Gaps);
                yield return Until(() => g.IsRecovering, "it stalls", 14f, () => Player().Teleport(Open(g)));
                Assert.That(plates.Current, answer ? Is.GreaterThanOrEqualTo(full) : Is.EqualTo(full - 1));
                if (!answer) Assert.That(plates.LastHitBy, Is.EqualTo(Pruner.WaveSource));
                Assert.That(g.WeakSpotOpen, Is.True);
            }
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator OneMissGetsASecondTryAndABacteriumCanAnswerToo()
        {
            yield return IntoTheBrain();
            Assert.That(PlayerSpecies.Switch(SpeciesCatalog.Bacterium), Is.True);
            yield return new WaitForSeconds(3f);
            Pruner g = Pruner.Current;
            var plates = Player().GetComponent<ShellPlates>();
            yield return UntilItFires(g);
            int full = plates.Current;
            string wrong = g.Gaps[0] == 'l' ? "s" : "l";
            yield return Answer(g, wrong);
            Assert.That(g.Pattern, Is.Not.Null, "it hasn't pruned yet");
            Assert.That(g.Pattern.Misses, Is.EqualTo(1));
            yield return Answer(g, g.Gaps);
            Assert.That(g.IsRecovering, Is.True);
            Assert.That(plates.Current, Is.GreaterThanOrEqualTo(full));

            yield return UntilItFires(g);
            full = plates.Current;
            wrong = g.Gaps[0] == 'l' ? "s" : "l";
            yield return Answer(g, wrong);
            yield return Answer(g, wrong);
            yield return Until(() => g.IsRecovering, "it prunes and stalls", 8f, () => Player().Teleport(Open(g)));
            Assert.That(plates.Current, Is.EqualTo(full - 1), "twice wrong");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ACellTakenBehindItsBackWeakensItAndBeatingItPaysOnceAndLasts()
        {
            yield return IntoTheBrain();
            GameSession session = GameSession.Current;
            Pruner g = Pruner.Current;
            HostCell cell = null;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) { cell = c; break; }
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(g.Health, Is.EqualTo(DustKeeperMath.Health - DustKeeperMath.SneakDamage));
            int material = Genome.Material;
            g.Pop();
            yield return null;
            Assert.That(Genome.Material, Is.EqualTo(material + PrunerMath.RewardMaterial));
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.PrunerPage), Is.True);
            Assert.That(session.IsBossBeaten(Pruner.Id), Is.True);
            session.Travel("Zone_Bloodstream", "from-brain");
            yield return UntilZone(session, "Zone_Bloodstream");
            session.Travel("Zone_Brain", "from-bloodstream");
            yield return UntilZone(session, "Zone_Brain");
            Assert.That(Pruner.Current, Is.Null, "a beaten boss isn't there any more");
        }

        // ---- Playing it ----

        private static IEnumerator UntilItFires(Pruner g)
        {
            yield return Until(() => g.Pattern != null, "it fires a pattern", 25f, () => InFront(g, g.Stage == 1 ? 2 : g.Stage == 2 ? 1 : 0));
        }

        /// <summary>Wait until it listens, then tap these gaps on Dock.</summary>
        private static IEnumerator Answer(Pruner g, string gaps)
        {
            var dock = Player().GetComponent<DockingController>();
            yield return Until(() => g.Pattern != null && g.Pattern.Listening, "it listens", 8f, () => Player().Teleport(Open(g)));
            Assert.That(dock.HandleDockPress(), Is.True);
            foreach (char gap in gaps)
            {
                for (float t = 0f; t < (gap == 'l' ? 1.05f : 0.25f); t += Time.deltaTime) { Player().Teleport(Open(g)); yield return null; }
                Assert.That(dock.HandleDockPress(), Is.True);
            }
        }

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        /// <summary>In its room, off to one side of it.</summary>
        private static Vector3 Open(Pruner g)
        {
            foreach (Vector3 dir in new[] { Vector3.back, Vector3.right, Vector3.left, Vector3.forward })
            {
                Vector3 at = g.ArenaCentre + dir * 12f;
                if ((at - g.transform.position).magnitude > g.BodyRadius + 4f) return at;
            }
            return g.ArenaCentre + Vector3.back * 12f;
        }

        /// <summary>Straight in front of it, where it can see you, with its next attack set.</summary>
        private static void InFront(Pruner g, int next)
        {
            Vector3 front = g.transform.position + g.transform.forward * (g.BodyRadius + 6f) - g.ArenaCentre;
            Player().Teleport(g.ArenaCentre + Vector3.ClampMagnitude(front, g.ArenaRadius * 0.85f));
            if (!g.IsWarning) g.SetNextAttack(next);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Pruner it = Pruner.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            Assert.That(done(), Is.True, () => it == null || you == null ? what : $"{what}: {it.State}, move {it.CurrentMove}, stage {it.Stage}, awareness {it.Awareness:0.00}, sees you {it.SeesPlayer}, "
                + $"you're {(you.transform.position - it.transform.position).magnitude:0.0} m off, visibility {you.Visibility:0.00}, in its room {it.PlayerInArena}");
        }

        private static IEnumerator IntoTheBrain()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToBrain();
            yield return UntilZone(session, "Zone_Brain");
        }

        private static IEnumerator UntilZone(GameSession session, string zone)
        {
            yield return null;
            for (float t = 0f; (session.ZoneName != zone || session.State != GameSession.Mode.Playing) && t < 20f; t += Time.unscaledDeltaTime) yield return null;
            Assert.That(session.ZoneName, Is.EqualTo(zone));
            yield return null;
            yield return null;
        }
    }
}
