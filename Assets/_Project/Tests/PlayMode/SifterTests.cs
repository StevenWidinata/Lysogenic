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
    /// <summary>Phase 29.3: the Sifter, the kidneys\' boss, whose waves each spare one size.</summary>
    public sealed class SifterTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-sifter-test";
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
            yield return IntoTheKidneys();
            Sifter g = Sifter.Current;
            Assert.That(g, Is.Not.Null);
            Vector3 above = KidneyRoute.Current.Chamber(KidneyPart.Glomerulus).transform.position, room = g.ArenaCentre;
            Assert.That(Physics.SphereCast(above, 0.6f, (room - above).normalized, out RaycastHit hit, Vector3.Distance(room, above) - 8f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                $"the neck is blocked by {(hit.collider != null ? hit.collider.name : "nothing")}");
            Assert.That(g.BodyRadius, Is.GreaterThan(3.4f), "too big for the neck");
            foreach (Vector3 edge in new[] { Vector3.down, Vector3.back, Vector3.forward, Vector3.right, Vector3.left })
                Assert.That(Zone.At(room + edge * 17f), Is.EqualTo(Zone.At(above)), "all of it is part of the kidneys");
            int cells = 0;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) cells++;
            Assert.That(cells, Is.EqualTo(5));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator AWaveSparesOneSizeAndCostsTheOtherAPlate([Values(1, 2, 3)] int stage)
        {
            yield return IntoTheKidneys();
            yield return new WaitForSeconds(3f); // you arrive safe for a moment
            Sifter g = Sifter.Current;
            var plates = Player().GetComponent<ShellPlates>();
            if (stage > 1) g.Weaken(stage == 2 ? DustKeeperMath.Health / 3 + 1 : DustKeeperMath.Health * 2 / 3 + 1);
            yield return Until(() => g.Stage == stage, "the stage", 10f, () => Player().Teleport(Open(g)));

            foreach (bool right in new[] { true, false })
            {
                yield return Until(() => g.IsWarning && g.CurrentMove == SifterMath.Move.Sift, "it warns of a sift", 25f, () => InFront(g, stage == 1 ? 2 : stage == 2 ? 1 : 0));
                Assert.That(g.Order.Length, Is.EqualTo(stage));
                Assert.That(g.BeNow, Is.EqualTo(g.Order[0]), "it shows you the first before it starts");
                Assert.That(g.MoveHint(), Is.Not.Null);
                int full = plates.Current;
                // Wrong only for the first wave: a hit leaves you safe for a moment.
                yield return Until(() => g.IsRecovering, "its waves pass and it stalls", 14f, () =>
                {
                    Player().Teleport(Open(g));
                    if (g.BeNow is { } size) BodySize.Set(right || g.Sent > 1 ? size : BodySize.After(size));
                });
                Assert.That(g.Sent, Is.EqualTo(stage));
                Assert.That(plates.Current, right ? Is.GreaterThanOrEqualTo(full) : Is.EqualTo(full - 1));
                if (!right) Assert.That(plates.LastHitBy, Is.EqualTo(Sifter.WaveSource));
                Assert.That(g.WeakSpotOpen, Is.True);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ACellTakenBehindItsBackWeakensItAndBeatingItPaysOnceAndLasts()
        {
            yield return IntoTheKidneys();
            GameSession session = GameSession.Current;
            Sifter g = Sifter.Current;
            HostCell cell = null;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) { cell = c; break; }
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(g.Health, Is.EqualTo(DustKeeperMath.Health - DustKeeperMath.SneakDamage));
            int material = Genome.Material;
            g.Pop();
            yield return null;
            Assert.That(Genome.Material, Is.EqualTo(material + SifterMath.RewardMaterial));
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.SifterPage), Is.True);
            Assert.That(session.IsBossBeaten(Sifter.Id), Is.True);
            session.Travel("Zone_Bloodstream", "from-kidneys");
            yield return UntilZone(session, "Zone_Bloodstream");
            session.Travel("Zone_Kidneys", "from-bloodstream");
            yield return UntilZone(session, "Zone_Kidneys");
            Assert.That(Sifter.Current, Is.Null, "a beaten boss isn't there any more");
        }

        // ---- Playing it ----

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        /// <summary>In its room, off to one side of it.</summary>
        private static Vector3 Open(Sifter g)
        {
            foreach (Vector3 dir in new[] { Vector3.back, Vector3.right, Vector3.left, Vector3.forward })
            {
                Vector3 at = g.ArenaCentre + dir * 12f;
                if ((at - g.transform.position).magnitude > g.BodyRadius + 4f) return at;
            }
            return g.ArenaCentre + Vector3.back * 12f;
        }

        /// <summary>Straight in front of it, where it can see you, with its next attack set.</summary>
        private static void InFront(Sifter g, int next)
        {
            Vector3 front = g.transform.position + g.transform.forward * (g.BodyRadius + 6f) - g.ArenaCentre;
            Player().Teleport(g.ArenaCentre + Vector3.ClampMagnitude(front, g.ArenaRadius * 0.85f));
            if (!g.IsWarning) g.SetNextAttack(next);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Sifter it = Sifter.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            Assert.That(done(), Is.True, () => it == null || you == null ? what : $"{what}: {it.State}, move {it.CurrentMove}, stage {it.Stage}, awareness {it.Awareness:0.00}, sees you {it.SeesPlayer}, "
                + $"you're {(you.transform.position - it.transform.position).magnitude:0.0} m off, visibility {you.Visibility:0.00}, in its room {it.PlayerInArena}");
        }

        private static IEnumerator IntoTheKidneys()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToKidneys();
            yield return UntilZone(session, "Zone_Kidneys");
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
