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
    /// <summary>
    /// Phase 27.4 in the real gut: the Gardener's crypt can be swum into, its spray hits whoever isn't among the
    /// Squatters, a patch only shelters you once, a phage wins it back, and beating it pays once and stays beaten.
    /// </summary>
    public sealed class GardenerTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-gardener-test";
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
        public IEnumerator ItsCryptIsOpenWithSixCellsAndFivePatches()
        {
            yield return IntoTheGut();
            Gardener g = Gardener.Current;
            Assert.That(g, Is.Not.Null);
            Vector3 ileum = GutRoute.Current.transform.parent.Find("Ileum").position, room = g.ArenaCentre;
            Vector3 dir = (room - ileum).normalized;
            Assert.That(Physics.SphereCast(ileum, 0.6f, dir, out RaycastHit hit, Vector3.Distance(room, ileum) - 8f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                $"the neck is blocked by {(hit.collider != null ? hit.collider.name : "nothing")}");
            Assert.That(g.BodyRadius, Is.GreaterThan(3.4f), "too big for the neck");
            foreach (Vector3 edge in new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.right })
                Assert.That(Zone.At(room + edge * 17f), Is.EqualTo(Zone.At(ileum)), "all of it is part of the gut");
            int cells = 0, friends = 0, locals = 0;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) cells++;
            foreach (GutCrowd c in GutCrowd.All)
                if ((c.transform.position - room).magnitude < g.ArenaRadius + 0.5f)
                {
                    if (c.Holds == GutCrowd.Side.Squatters) friends++; else locals++;
                    foreach (HostCell h in HostCell.Cells) Assert.That(Vector3.Distance(h.transform.position, c.transform.position), Is.GreaterThan(3f), $"{h.name} under {c.name}");
                }
            Assert.That((cells, friends, locals), Is.EqualTo((6, 3, 2)));
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheSprayHitsYouInTheOpenAndTheSquattersTakeItForYouOnce()
        {
            yield return IntoTheGut();
            yield return new WaitForSeconds(3f); // you arrive safe for a moment
            Gardener g = Gardener.Current;
            var plates = Player().GetComponent<ShellPlates>();
            GutCrowd shelter = null;
            foreach (GutCrowd c in GutCrowd.All)
                if (c.Holds == GutCrowd.Side.Squatters && (c.transform.position - g.ArenaCentre).magnitude < g.ArenaRadius + 0.5f) { shelter = c; break; }
            Vector3 hidden = shelter.transform.position + shelter.transform.up * 2f;

            yield return UntilItSprays(g);
            Assert.That(g.MoveHint(), Does.Contain("Squatters"));
            // In the open, off to the side of it.
            int full = plates.Current;
            yield return Until(() => g.IsRecovering, "it sprays and stalls", 9f, () => Player().Teleport(Open(g)));
            Assert.That(plates.Current, Is.EqualTo(full - 1));
            Assert.That(plates.LastHitBy, Is.EqualTo(Gardener.SpraySource));
            Assert.That(g.WeakSpotOpen, Is.True);

            yield return UntilItSprays(g);
            full = plates.Current;
            yield return Until(() => g.IsRecovering, "it sprays and stalls", 9f, () => Player().Teleport(hidden));
            Assert.That(plates.Current, Is.GreaterThanOrEqualTo(full), "they took it");
            yield return Until(() => shelter.Holds == GutCrowd.Side.Locals && shelter.Strength >= 1f, "and the Locals moved in", 9f, () => Player().Teleport(Open(g)));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AMowSpraysFirstAndLungesAfter()
        {
            yield return IntoTheGut();
            Gardener g = Gardener.Current;
            g.Weaken(DustKeeperMath.Health * 2 / 3 + 1);
            yield return Until(() => g.Stage == 3, "stage 3", 10f, () => Player().Teleport(Open(g)));
            yield return Until(() => g.IsWarning && g.CurrentMove == GardenerMath.Move.Mow, "it warns of a mow", 25f, () => InFront(g, 0));
            yield return Until(() => g.Spraying, "it sprays", 6f, () => Player().Teleport(Open(g)));
            Assert.That(g.IsWarning, Is.True, "while it's still warning");
            yield return Until(() => g.IsStriking, "then it lunges", 6f, () => Player().Teleport(Open(g)));
            yield return Until(() => g.IsRecovering, "and stalls", 6f, () => Player().Teleport(Open(g)));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ACellTakenBehindItsBackWeakensItAndBeatingItPaysOnceAndLasts()
        {
            yield return IntoTheGut();
            GameSession session = GameSession.Current;
            Gardener g = Gardener.Current;
            HostCell cell = null;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) { cell = c; break; }
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(g.Health, Is.EqualTo(DustKeeperMath.Health - DustKeeperMath.SneakDamage));
            int material = Genome.Material;
            g.Pop();
            yield return null;
            Assert.That(Genome.Material, Is.EqualTo(material + GardenerMath.RewardMaterial));
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.GardenerPage), Is.True);
            Assert.That(session.IsBossBeaten(Gardener.Id), Is.True);
            session.Travel("Zone_Bloodstream", "from-intestines");
            yield return UntilZone(session, "Zone_Bloodstream");
            session.Travel("Zone_Intestines", "from-bloodstream");
            yield return UntilZone(session, "Zone_Intestines");
            Assert.That(Gardener.Current, Is.Null, "a beaten boss isn't there any more");
        }

        // ---- Playing it ----

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        /// <summary>In its room, off to one side of it, in nobody's patch.</summary>
        private static Vector3 Open(Gardener g)
        {
            foreach (Vector3 dir in new[] { Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward })
            {
                Vector3 at = g.ArenaCentre + dir * 10f;
                if ((at - g.transform.position).magnitude > g.BodyRadius + 4f && GutCrowd.At(at, GutCrowd.Side.Squatters) == null) return at;
            }
            return g.ArenaCentre + Vector3.back * 12f;
        }

        /// <summary>Straight in front of it, where it can see you, with its next attack set.</summary>
        private static void InFront(Gardener g, int next)
        {
            Vector3 front = g.transform.position + g.transform.forward * (g.BodyRadius + 6f) - g.ArenaCentre;
            Player().Teleport(g.ArenaCentre + Vector3.ClampMagnitude(front, g.ArenaRadius * 0.85f));
            if (!g.IsWarning) g.SetNextAttack(next);
        }

        private static IEnumerator UntilItSprays(Gardener g)
        {
            yield return Until(() => g.IsWarning && g.CurrentMove == GardenerMath.Move.Weed, "it warns of a spray", 25f, () => InFront(g, 2));
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Gardener it = Gardener.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            Assert.That(done(), Is.True, () => it == null || you == null ? what : $"{what}: {it.State}, move {it.CurrentMove}, stage {it.Stage}, awareness {it.Awareness:0.00}, sees you {it.SeesPlayer}, "
                + $"you're {(you.transform.position - it.transform.position).magnitude:0.0} m off, visibility {you.Visibility:0.00}, in its room {it.PlayerInArena}");
        }

        private static IEnumerator IntoTheGut()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToIntestines();
            yield return UntilZone(session, "Zone_Intestines");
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
