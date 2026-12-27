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
    /// Phase 26.3 in the real stomach: the Grumbler's room can be swum into, the acid answers to it while you're there and
    /// goes back to its clock after, a flare burns whoever stays low, and beating it pays once and stays beaten.
    /// </summary>
    public sealed class GrumblerTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-grumbler-test";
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
        public IEnumerator ItsRoomIsOpenWithSixCellsAndSomewhereToHide()
        {
            yield return IntoTheStomach();
            Grumbler g = Grumbler.Current;
            Assert.That(g, Is.Not.Null);
            Vector3 body = StomachRoute.Current.Chamber(StomachPart.Body).transform.position, room = g.ArenaCentre;
            Vector3 dir = (room - body).normalized;
            Assert.That(Physics.SphereCast(body + dir * 6f, 0.6f, dir, out RaycastHit hit, Vector3.Distance(room, body) - 14f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                $"the neck is blocked by {(hit.collider != null ? hit.collider.name : "nothing")}");
            Assert.That(g.BodyRadius, Is.GreaterThan(3.4f), "too big for the neck");
            foreach (Vector3 edge in new[] { Vector3.up, Vector3.down, Vector3.back, Vector3.right })
                Assert.That(Zone.At(room + edge * 17f), Is.EqualTo(Zone.At(body)), "all of it is part of the stomach");
            int low = 0, high = 0, coats = 0;
            foreach (HostCell c in HostCell.Cells)
                if (g.InArena(c.transform.position))
                {
                    if (c.Receptor.position.y < g.AcidHeight(true)) low++; else high++;
                    Assert.That(c.Receptor.position.y, Is.GreaterThan(g.AcidHeight(false) + 0.5f), $"{c.name} can be reached while the acid is down");
                }
            Assert.That((low, high), Is.EqualTo((3, 3)));
            foreach (MucusCoat m in MucusCoat.All) if (g.InArena(m.transform.position)) { coats++; Assert.That(m.transform.position.y, Is.LessThan(g.AcidHeight(true))); }
            Assert.That(coats, Is.EqualTo(2));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AFlareBringsTheAcidUpAndItDrainsWhileTheNucleusGlows()
        {
            yield return IntoTheStomach();
            Grumbler g = Grumbler.Current;
            AcidTide acid = AcidTide.Current;
            acid.SkipTo(AcidMath.Stage.High);
            yield return Enter(g, 0.75f);
            yield return Until(() => Mathf.Abs(acid.Level - g.AcidHeight(false)) < 0.2f, "its own puddle, whatever the clock said");
            Assert.That(acid.Flooding, Is.False);
            g.Weaken(DustKeeperMath.Health / 3 + 1);
            yield return Until(() => g.Stage == 2, "stage 2");
            // Straight in front of it until it warns: from high up you can be out of its sight, and then it may never attack.
            yield return Until(() => g.IsWarning && g.CurrentMove == GrumblerMath.Move.Flare, "it warns of a flare", 25f, () =>
            {
                Vector3 front = g.transform.position + g.transform.forward * (g.BodyRadius + 6f) - g.ArenaCentre;
                Player().Teleport(g.ArenaCentre + Vector3.ClampMagnitude(front, g.ArenaRadius * 0.85f));
                if (!g.IsWarning) g.SetNextAttack(1);
            });
            Keep(g, 0.75f);
            Assert.That(g.AcidUp, Is.False, "not before the warning's over");
            Assert.That(g.MoveHint(), Does.Contain("top of the room"));
            yield return Until(() => g.IsStriking, "it flares", 5f, () => Keep(g, 0.75f));
            yield return Until(() => Mathf.Abs(acid.Level - g.AcidHeight(true)) < 0.2f, "up it comes", 5f, () => Keep(g, 0.75f));
            var plates = Player().GetComponent<ShellPlates>();
            Assert.That(acid.Burning, Is.False, "dry at the top");
            int full = plates.Current;
            Keep(g, -0.3f, side: 0.55f);
            for (float t = 0f; t < 2.2f; t += Time.deltaTime) { Keep(g, -0.3f, side: 0.55f); yield return null; }
            Assert.That(plates.Current, Is.LessThan(full), "low down it burns");
            yield return Until(() => g.IsRecovering, "it stalls", 8f, () => Keep(g, 0.75f));
            yield return Until(() => g.transform.position.y - g.BodyRadius * 0.5f > acid.Level, "the acid drains off it", 3f, () => Keep(g, 0.75f));
            Assert.That(g.WeakSpotOpen, Is.True, "with time left to hit it");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator TheClockTakesTheAcidBackWhenYouLeave()
        {
            yield return IntoTheStomach();
            Grumbler g = Grumbler.Current;
            AcidTide acid = AcidTide.Current;
            yield return Enter(g, 0.75f);
            yield return Until(() => acid.IsDriven, "it's the Grumbler's");
            GameObject entrance = GameObject.Find("Entrance: from the Bloodstream");
            Player().Teleport(entrance.transform.position);
            yield return Until(() => !acid.IsDriven, "let go");
            yield return Until(() => acid.Level < acid.Low + 0.5f, "and down to the antrum", 6f);
            Assert.That(acid.Stage, Is.EqualTo(AcidMath.Stage.Low), "with a whole low spell to come");
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ACellTakenBehindItsBackWeakensItAndBeatingItPaysOnceAndLasts()
        {
            yield return IntoTheStomach();
            GameSession session = GameSession.Current;
            Grumbler g = Grumbler.Current;
            HostCell cell = null;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) { cell = c; break; }
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(g.Health, Is.EqualTo(DustKeeperMath.Health - DustKeeperMath.SneakDamage));
            int material = Genome.Material;
            g.Pop();
            yield return null;
            Assert.That(Genome.Material, Is.EqualTo(material + GrumblerMath.RewardMaterial));
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.GrumblerPage), Is.True);
            Assert.That(session.IsBossBeaten(Grumbler.Id), Is.True);
            session.Travel("Zone_Bloodstream", "from-stomach");
            yield return UntilZone(session, "Zone_Bloodstream");
            session.Travel("Zone_Stomach", "from-bloodstream");
            yield return UntilZone(session, "Zone_Stomach");
            Assert.That(Grumbler.Current, Is.Null, "a beaten boss isn't there any more");
        }

        // ---- Playing it ----

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        /// <summary>Hold the player at a height in its room (a share of the radius from the middle), off to one side.</summary>
        private static void Keep(Grumbler g, float height, float side = 0.4f) =>
            Player().Teleport(g.ArenaCentre + new Vector3(side, height, 0f) * g.ArenaRadius);

        private static IEnumerator Enter(Grumbler g, float height)
        {
            Keep(g, height);
            yield return null;
            Assert.That(g.PlayerInArena, Is.True);
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Grumbler it = Grumbler.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            Assert.That(done(), Is.True, () => it == null || you == null ? what : $"{what}: {it.State}, move {it.CurrentMove}, stage {it.Stage}, awareness {it.Awareness:0.00}, sees you {it.SeesPlayer}, "
                + $"you're {(you.transform.position - it.transform.position).magnitude:0.0} m off, visibility {you.Visibility:0.00}, in its room {it.PlayerInArena}");
        }

        private static IEnumerator IntoTheStomach()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToStomach();
            yield return UntilZone(session, "Zone_Stomach");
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
