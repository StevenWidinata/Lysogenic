using System.Collections;
using System.Collections.Generic;
using Lysogenic.Core;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>The body clock, antibodies, T cells and spike swapping, with the real components. No input is pressed.</summary>
    public sealed class BodyFlowTests
    {
        private readonly List<Object> spawned = new();
        private Zone zone;
        private BodyClock clock;

        [SetUp]
        public void SetUp()
        {
            var z = new GameObject("Test Zone");
            spawned.Add(z);
            zone = z.AddComponent<Zone>();
            zone.Configure("Test room", new Vector3(80f, 40f, 80f), null);
            var c = new GameObject("Test Clock");
            spawned.Add(c);
            clock = c.AddComponent<BodyClock>();
            clock.Configure(600f, daysForAStep: 1f); // fever on day 3, antibodies 5, T cells 7
        }

        [TearDown]
        public void TearDown()
        {
            Genome.Restore(0, null);
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator StagesArriveOnScheduleAndTheTCellComesOnItsDay()
        {
            clock.Configure(1f, daysForAStep: 0.5f);
            var seen = new List<BodyStage>();
            clock.StageChanged += seen.Add;
            TCell template = TCellAgent(new Vector3(0f, 5f, 0f));
            template.gameObject.SetActive(false);
            var entrance = new GameObject("Entrance").transform;
            spawned.Add(entrance.gameObject);
            var arrivals = zone.gameObject.AddComponent<StageArrivals>();
            arrivals.Configure(template, entrance, BodyStage.TCells, 1);

            yield return new WaitForSeconds(1.5f);
            Assert.That(arrivals.Arrived, Is.EqualTo(0));
            yield return new WaitForSeconds(2.2f);
            Assert.That(seen, Is.EqualTo(new[] { BodyStage.Fever, BodyStage.Antibodies, BodyStage.TCells }));
            Assert.That(arrivals.Arrived, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator TakingOrgansBringsTheStagesAMomentLater()
        {
            clock.Configure(600f);
            var seen = new List<BodyStage>();
            clock.StageChanged += seen.Add;
            clock.SetOrgansTaken(1);
            clock.SetOrgansTaken(2);
            Assert.That(clock.OrgansToNext, Is.EqualTo(0), "on its way");
            yield return new WaitForSeconds(BodyClock.ReactionSeconds - 2f);
            Assert.That(seen, Is.Empty, "the finale has the screen first");
            yield return new WaitForSeconds(3f);
            Assert.That(seen, Is.EqualTo(new[] { BodyStage.Fever }));
            Assert.That(clock.OrgansToNext, Is.EqualTo(2));
            // A save or a restarted organ puts it back without a word.
            clock.RestoreDay(2f, organs: 4);
            Assert.That(clock.Stage, Is.EqualTo(BodyStage.Antibodies));
            clock.RestoreDay(2f, organs: 1);
            yield return null;
            Assert.That(clock.Stage, Is.EqualTo(BodyStage.Innate));
            Assert.That(seen.Count, Is.EqualTo(1));
        }

        /// <summary>32.2: the difficulty moves the stages, even in the middle of a game.</summary>
        [Test]
        public void AFierceBodyAnswersYourFirstOrganAndAGentleOneYourThird()
        {
            clock.Configure(600f);
            foreach ((ImmuneDifficulty d, int organs) in new[] { (ImmuneDifficulty.Fierce, 1), (ImmuneDifficulty.Normal, 2), (ImmuneDifficulty.Gentle, 3) })
            {
                GameSettings.PlayAt(d);
                clock.RestoreDay(1f, organs - 1);
                Assert.That(clock.Stage, Is.EqualTo(BodyStage.Innate), $"{d}, {organs - 1} organs");
                Assert.That(clock.OrgansToNext, Is.EqualTo(1));
                clock.RestoreDay(1f, organs);
                Assert.That(clock.Stage, Is.EqualTo(BodyStage.Fever), $"{d}, {organs} organs");
            }
        }

        /// <summary>32.2: trying the difficulties in the pause menu says nothing, and a stage taken back isn't announced.</summary>
        [UnityTest]
        public IEnumerator ChangingTheDifficultyOnlyAnnouncesAStageThatIsNew()
        {
            clock.Configure(600f);
            clock.RestoreDay(1f, organs: 1);
            var seen = new List<BodyStage>();
            clock.StageChanged += seen.Add;
            Time.timeScale = 0f;
            try
            {
                foreach (ImmuneDifficulty d in new[] { ImmuneDifficulty.Fierce, ImmuneDifficulty.Gentle, ImmuneDifficulty.Fierce, ImmuneDifficulty.Normal })
                {
                    GameSettings.PlayAt(d);
                    yield return null;
                    yield return null;
                }
            }
            finally { Time.timeScale = 1f; }
            yield return null;
            yield return null;
            Assert.That(seen, Is.Empty, "back where it started");
            GameSettings.PlayAt(ImmuneDifficulty.Fierce);
            yield return null;
            yield return null;
            Assert.That(seen, Is.EqualTo(new[] { BodyStage.Fever }));
            GameSettings.PlayAt(ImmuneDifficulty.Normal);
            yield return null;
            yield return null;
            Assert.That(clock.Stage, Is.EqualTo(BodyStage.Innate), "taken back");
            Assert.That(seen.Count, Is.EqualTo(1), "without a word");
        }

        [UnityTest]
        public IEnumerator ATCellClearsOnlyCellsOpenedByALearnedSpike()
        {
            CellType type = Type();
            HostCell wedgeCell = Cell(type, new Vector3(-4f, 0f, 6f));
            HostCell blockCell = Cell(type, new Vector3(4f, 0f, 6f));
            wedgeCell.InfectBySwarm(ReceptorShape.Wedge);
            blockCell.InfectBySwarm(ReceptorShape.Block);
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            TCell t = TCellAgent(new Vector3(0f, 0f, -2f));

            float waited = 0f;
            while (wedgeCell.State != HostCell.CellState.Cleared && waited < 12f) { waited += Time.deltaTime; yield return null; }
            Assert.That(wedgeCell.State, Is.EqualTo(HostCell.CellState.Cleared), "the learned Wedge cell was destroyed");
            yield return new WaitForSeconds(5f);
            Assert.That(blockCell.State, Is.EqualTo(HostCell.CellState.Sleeping), "the Block cell is safe");
            Assert.That(t.Target, Is.Null);
        }

        [UnityTest]
        public IEnumerator AntibodiesStickToALearnedSpikeAndFallOffWhenYouSwap()
        {
            clock.SetDay(5f);
            clock.Memory.Expose(ReceptorShape.Wedge, 0.6f);
            CellType type = Type();
            HostCell cell = Cell(type, new Vector3(0f, 0f, 0f));
            (ImmuneTarget player, DockingController dock, SwimController swim) = Player(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            var cloud = zone.gameObject.AddComponent<AntibodyCloud>();
            cloud.Configure(8, player.transform.position + new Vector3(0f, 0f, 3f), new Vector3(3f, 3f, 3f), null);

            yield return new WaitForSeconds(5f); // past the arrival grace, then they home in
            Assert.That(player.Stuck, Is.GreaterThan(0), "antibodies stuck to the Wedge");
            Assert.That(swim.SpeedMultiplier, Is.LessThan(1f), "and slow you down");
            Assert.That(player.Visibility, Is.GreaterThan(1f), "and make you stand out");

            Assert.That(dock.HandleDockPress(), Is.True);
            yield return new WaitForSeconds(1f);
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Inside));
            Assert.That(dock.SwapSpike(), Is.False, "no other spike grown yet");
            Genome.Grant(MutationTree.BlockSpike);
            Assert.That(dock.SwapSpike(), Is.True);
            Assert.That(dock.Spike, Is.EqualTo(ReceptorShape.Block));
            Assert.That(player.Stuck, Is.EqualTo(0), "they don't fit a Block");
            Assert.That(cell.InfectedWith, Is.EqualTo(ReceptorShape.Wedge));

            dock.HandleDockPress(); // hide and slip out with the new spike
            yield return new WaitForSeconds(3f);
            Assert.That(player.Stuck, Is.EqualTo(0), "the body hasn't learned the Block yet");
        }

        private TCell TCellAgent(Vector3 position)
        {
            var go = new GameObject("T Cell");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            go.AddComponent<SphereCollider>().radius = 0.75f;
            TCell t = go.AddComponent<TCell>();
            t.ConfigureBase("Killer T cell", null, 0.75f);
            t.Place(position, Vector3.forward);
            go.SetActive(true);
            spawned.Add(go);
            return t;
        }

        private CellType Type()
        {
            var t = ScriptableObject.CreateInstance<CellType>();
            t.displayName = "Test cell";
            t.receptor = ReceptorShape.Wedge;
            t.fitTolerance = 180f;
            t.lockTime = 0.3f;
            t.suspicionTime = 30f;
            t.entry = new EncyclopediaEntry { id = "test-cell", title = "Test cell" };
            Encyclopedia.Learn(t.entry);
            spawned.Add(t);
            return t;
        }

        /// <summary>A cell inside the test zone (its zone is found from its parent).</summary>
        private HostCell Cell(CellType type, Vector3 position)
        {
            var go = new GameObject("Test Cell");
            go.transform.SetParent(zone.transform, false);
            go.transform.position = position;
            go.AddComponent<Rigidbody>().isKinematic = true;
            var receptor = new GameObject("Receptor").transform;
            receptor.SetParent(go.transform, false);
            receptor.localPosition = new Vector3(0f, 0f, -1.2f);
            receptor.localRotation = Quaternion.Euler(0f, 180f, 0f); // facing -Z, toward the test agents
            var dockPoint = new GameObject("Dock Point").transform;
            dockPoint.SetParent(receptor, false);
            dockPoint.localPosition = new Vector3(1f, 0f, 0.85f);
            var cell = go.AddComponent<HostCell>();
            cell.Configure(type, receptor, null, null, dockPoint, null, null, null, null, null, null, 0f, 0f);
            spawned.Add(go);
            return cell;
        }

        private (ImmuneTarget, DockingController, SwimController) Player(Vector3 position)
        {
            var go = new GameObject("Test Player");
            go.transform.position = position;
            go.AddComponent<Rigidbody>();
            go.AddComponent<SphereCollider>().radius = 0.45f;
            var swimSettings = ScriptableObject.CreateInstance<SwimSettings>();
            var crawlSettings = ScriptableObject.CreateInstance<CrawlSettings>();
            spawned.Add(swimSettings);
            spawned.Add(crawlSettings);
            go.SetActive(false);
            var swim = go.AddComponent<SwimController>();
            swim.Configure(swimSettings, null);
            go.AddComponent<CrawlController>().Configure(crawlSettings, null);
            go.AddComponent<SwarmController>();
            var dock = go.AddComponent<DockingController>();
            var target = go.AddComponent<ImmuneTarget>();
            go.SetActive(true);
            spawned.Add(go);
            return (target, dock, swim);
        }
    }
}
