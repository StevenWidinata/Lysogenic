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
    /// Phase 28.3 in the real liver: the Inspector's room can be swum into, only the food it asks for gets you through an
    /// inspection, and beating it pays once and stays beaten.
    /// </summary>
    public sealed class InspectorTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-inspector-test";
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
        public IEnumerator ItsRoomIsOpenWithFiveCellsAndOneOfEachFood()
        {
            yield return IntoTheLiver();
            Inspector g = Inspector.Current;
            Assert.That(g, Is.Not.Null);
            Vector3 lobule = LiverRoute.Current.Chamber(LiverPart.Lobule).transform.position, room = g.ArenaCentre;
            Assert.That(Physics.SphereCast(lobule, 0.6f, (room - lobule).normalized, out RaycastHit hit, Vector3.Distance(room, lobule) - 8f, ~0, QueryTriggerInteraction.Ignore), Is.False,
                $"the neck is blocked by {(hit.collider != null ? hit.collider.name : "nothing")}");
            Assert.That(g.BodyRadius, Is.GreaterThan(3.4f), "too big for the neck");
            foreach (Vector3 edge in new[] { Vector3.up, Vector3.down, Vector3.forward, Vector3.right })
                Assert.That(Zone.At(room + edge * 17f), Is.EqualTo(Zone.At(lobule)), "all of it is part of the liver");
            int cells = 0;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) cells++;
            Assert.That(cells, Is.EqualTo(5));
            foreach (FoodChest.Nutrient n in System.Enum.GetValues(typeof(FoodChest.Nutrient))) Assert.That(Food(g, n), Is.Not.Null, n.ToString());
        }

        [UnityTest, Timeout(90000)]
        public IEnumerator TheRightFoodGetsYouThroughAnInspectionAndNothingElseDoes()
        {
            yield return IntoTheLiver();
            yield return new WaitForSeconds(3f); // you arrive safe for a moment
            Inspector g = Inspector.Current;
            var plates = Player().GetComponent<ShellPlates>();

            foreach (int offset in new[] { -1, 2, 0 }) // as yourself, as the wrong thing, as the right one
            {
                yield return UntilItInspects(g);
                Assert.That(g.MoveHint(), Does.Contain(FoodCoatMath.Name(g.Asks)));
                if (offset >= 0)
                {
                    var wear = (FoodChest.Nutrient)(((int)g.Asks + offset) % 3);
                    Transform food = Food(g, wear);
                    yield return Until(() => FoodCoat.Worn == wear, "it's on", 3f, () => Player().Teleport(food.position));
                }
                int full = plates.Current;
                yield return Until(() => g.IsRecovering, "it looks and stalls", 9f, () => Player().Teleport(Open(g)));
                Assert.That(FoodCoat.Worn, Is.Null, "a hit knocks it off, and it keeps the right one");
                if (offset == 0) Assert.That(plates.Current, Is.GreaterThanOrEqualTo(full), "you pass");
                else
                {
                    Assert.That(plates.Current, Is.EqualTo(full - 1), offset < 0 ? "as yourself" : "as the wrong food");
                    Assert.That(plates.LastHitBy, Is.EqualTo(Inspector.LookSource));
                }
                Assert.That(g.WeakSpotOpen, Is.True);
            }
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator AFriskLooksFirstAndLungesAfter()
        {
            yield return IntoTheLiver();
            Inspector g = Inspector.Current;
            g.Weaken(DustKeeperMath.Health * 2 / 3 + 1);
            yield return Until(() => g.Stage == 3, "stage 3", 10f, () => Player().Teleport(Open(g)));
            yield return Until(() => g.IsWarning && g.CurrentMove == InspectorMath.Move.Frisk, "it warns of a frisk", 25f, () => InFront(g, 0));
            yield return Until(() => g.Looking, "it looks", 8f, () => Player().Teleport(Open(g)));
            Assert.That(g.IsWarning, Is.True, "while it's still warning");
            yield return Until(() => g.IsStriking, "then it lunges", 6f, () => Player().Teleport(Open(g)));
            yield return Until(() => g.IsRecovering, "and stalls", 6f, () => Player().Teleport(Open(g)));
        }

        [UnityTest, Timeout(60000)]
        public IEnumerator ACellTakenBehindItsBackWeakensItAndBeatingItPaysOnceAndLasts()
        {
            yield return IntoTheLiver();
            GameSession session = GameSession.Current;
            Inspector g = Inspector.Current;
            HostCell cell = null;
            foreach (HostCell c in HostCell.Cells) if (g.InArena(c.transform.position)) { cell = c; break; }
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(g.Health, Is.EqualTo(DustKeeperMath.Health - DustKeeperMath.SneakDamage));
            int material = Genome.Material;
            g.Pop();
            yield return null;
            Assert.That(Genome.Material, Is.EqualTo(material + InspectorMath.RewardMaterial));
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.InspectorPage), Is.True);
            Assert.That(session.IsBossBeaten(Inspector.Id), Is.True);
            session.Travel("Zone_Bloodstream", "from-liver");
            yield return UntilZone(session, "Zone_Bloodstream");
            session.Travel("Zone_Liver", "from-bloodstream");
            yield return UntilZone(session, "Zone_Liver");
            Assert.That(Inspector.Current, Is.Null, "a beaten boss isn't there any more");
        }

        // ---- Playing it ----

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();

        private static Transform Food(Inspector g, FoodChest.Nutrient kind)
        {
            foreach (Transform m in FoodCoat.Current.GetComponentsInChildren<Transform>())
                if (m.name.StartsWith($"Loose {FoodCoatMath.Name(kind)}") && g.InArena(m.position)) return m;
            return null;
        }

        /// <summary>In its room, off to one side of it, with no food in reach.</summary>
        private static Vector3 Open(Inspector g)
        {
            foreach (Vector3 dir in new[] { Vector3.back, Vector3.right, Vector3.left, Vector3.up, Vector3.down, Vector3.forward })
            {
                Vector3 at = g.ArenaCentre + dir * 12f;
                if ((at - g.transform.position).magnitude < g.BodyRadius + 4f) continue;
                bool food = false;
                foreach (FoodChest.Nutrient n in System.Enum.GetValues(typeof(FoodChest.Nutrient)))
                {
                    Transform m = Food(g, n);
                    food |= m != null && (m.position - at).magnitude < 4f;
                }
                if (!food) return at;
            }
            return g.ArenaCentre + Vector3.back * 12f;
        }

        /// <summary>Straight in front of it, where it can see you, with its next attack set.</summary>
        private static void InFront(Inspector g, int next)
        {
            Vector3 front = g.transform.position + g.transform.forward * (g.BodyRadius + 6f) - g.ArenaCentre;
            Player().Teleport(g.ArenaCentre + Vector3.ClampMagnitude(front, g.ArenaRadius * 0.85f));
            if (!g.IsWarning) g.SetNextAttack(next);
        }

        private static IEnumerator UntilItInspects(Inspector g)
        {
            yield return Until(() => g.IsWarning && g.CurrentMove == InspectorMath.Move.Inspect, "it warns of an inspection", 25f, () => InFront(g, 2));
        }

        private static IEnumerator Until(System.Func<bool> done, string what, float limit = 10f, System.Action every = null)
        {
            for (float t = 0f; !done() && t < limit; t += Time.deltaTime) { every?.Invoke(); yield return null; }
            Inspector it = Inspector.Current;
            ImmuneTarget you = ImmuneTarget.Current;
            Assert.That(done(), Is.True, () => it == null || you == null ? what : $"{what}: {it.State}, move {it.CurrentMove}, stage {it.Stage}, awareness {it.Awareness:0.00}, sees you {it.SeesPlayer}, "
                + $"you're {(you.transform.position - it.transform.position).magnitude:0.0} m off, visibility {you.Visibility:0.00}, in its room {it.PlayerInArena}");
        }

        private static IEnumerator IntoTheLiver()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            yield return UntilZone(session, "Zone_Lungs");
            session.SkipToLiver();
            yield return UntilZone(session, "Zone_Liver");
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
