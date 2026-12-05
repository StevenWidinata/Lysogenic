using System.Collections;
using System.Collections.Generic;
using Lysogenic.Infection;
using Lysogenic.Movement;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Runs the real player and cell components for a few seconds. No input is pressed: the cell types are tuned
    /// so the spike always fits (to test getting in) or never fits (to test being thrown off).
    /// </summary>
    public sealed class DockingFlowTests
    {
        private readonly List<Object> spawned = new();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

        [UnityTest]
        public IEnumerator HidingBeforeTheAlarmKeepsItQuiet()
        {
            CellType type = Type(fitTolerance: 180f, lockTime: 0.3f, suspicionTime: 30f);
            HostCell cell = Cell(type, Vector3.zero);
            HostCell neighbour = Cell(type, new Vector3(6f, 0f, 0f));
            (SwimController swim, DockingController dock, _) = Player(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            int infectedBefore = HostCell.InfectedCount;
            yield return null;

            Assert.That(dock.Candidate, Is.SameAs(cell), "cell in reach");
            Assert.That(dock.HandleDockPress(), Is.True, "dock press starts docking");
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Docking));
            Assert.That(swim.IsHeld, Is.True);

            yield return new WaitForSeconds(1.2f); // lock 0.3 s + slip in 0.45 s
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Inside));
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Occupied));
            Assert.That(HostCell.InfectedCount, Is.EqualTo(infectedBefore + 1));
            Assert.That(dock.RespawnCell, Is.SameAs(cell));
            Assert.That(cell.WarningTimeLeft, Is.GreaterThan(0f), "the alarm clock is running");

            Assert.That(dock.HandleDockPress(), Is.True, "dock press hides and leaves");
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None));
            Assert.That(swim.IsHeld, Is.False);
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Sleeping));
            Assert.That(Vector3.Distance(swim.transform.position, cell.ExitPoint), Is.LessThan(0.5f));

            yield return new WaitForSeconds(4f); // past the 3.5 s alarm delay
            Assert.That(neighbour.State, Is.EqualTo(HostCell.CellState.Healthy), "hid in time: no alarm");
        }

        [UnityTest]
        public IEnumerator BurstingReleasesCopiesAndRaisesALouderAlarm()
        {
            CellType type = Type(fitTolerance: 180f, lockTime: 0.3f, suspicionTime: 30f);
            HostCell cell = Cell(type, Vector3.zero);
            HostCell neighbour = Cell(type, new Vector3(14f, 0f, 0f)); // beyond the normal 12 m, inside a burst's 15.6 m
            (_, DockingController dock, SwarmController swarm) = Player(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            yield return null;

            Assert.That(dock.HandleDockPress(), Is.True);
            yield return new WaitForSeconds(1f);
            Assert.That(dock.BurstAndLeave(), Is.True);
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Burst));
            Assert.That(swarm.Count, Is.EqualTo(cell.CopiesOnBurst));
            Assert.That(dock.RespawnCell, Is.Null, "a burst cell is no respawn point");

            yield return new WaitForSeconds(3f); // burst alarm after 2.5 s
            Assert.That(neighbour.State, Is.EqualTo(HostCell.CellState.Shielded));
        }

        [UnityTest]
        public IEnumerator CopiesSentTogetherOverwhelmACellThatNeedsThree()
        {
            CellType tough = Type(fitTolerance: 180f, lockTime: 0.3f, suspicionTime: 30f, virions: 3);
            HostCell cell = Cell(tough, Vector3.zero);
            (_, DockingController dock, SwarmController swarm) = Player(cell.Receptor.position + cell.Receptor.forward * 2f);
            yield return null;
            Assert.That(dock.HandleDockPress(), Is.False, "alone you're one virion short of three");

            swarm.Spawn(swarm.transform.position, 2);
            yield return new WaitForSeconds(0.5f);
            Assert.That(swarm.SendTo(cell, 1), Is.EqualTo(1));
            yield return new WaitForSeconds(3f);
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Healthy), "one copy waits for help");

            Assert.That(swarm.SendTo(cell, 1), Is.EqualTo(1));
            yield return new WaitForSeconds(3f);
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Healthy), "two still aren't three");
            Assert.That(swarm.BusyCount, Is.EqualTo(2), "both copies are docked and waiting");

            swarm.Spawn(swarm.transform.position, 1);
            yield return new WaitForSeconds(0.3f);
            swarm.SendTo(cell, 1);
            yield return new WaitForSeconds(3.5f);
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Sleeping),
                $"three got in, quietly (swarm {swarm.Count}: following {swarm.FollowingCount}, busy {swarm.BusyCount}, waiting {swarm.WaitingCount})");
            Assert.That(swarm.Count, Is.EqualTo(0), "they went in");
        }

        [UnityTest]
        public IEnumerator MisfitGetsYouThrownOffAndTheAlarmShieldsNeighbours()
        {
            CellType type = Type(fitTolerance: -1f, lockTime: 1f, suspicionTime: 0.5f);
            HostCell target = Cell(type, Vector3.zero);
            HostCell neighbour = Cell(type, new Vector3(6f, 0f, 0f));
            HostCell farAway = Cell(type, new Vector3(60f, 0f, 0f));
            (SwimController swim, DockingController dock, _) = Player(target.Receptor.position + target.Receptor.forward * 1.5f);
            yield return null;

            Assert.That(dock.HandleDockPress(), Is.True);
            yield return new WaitForSeconds(0.8f); // thrown off after 0.2 s, alarm 0.2 s later
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None));
            Assert.That(swim.IsHeld, Is.False);
            Assert.That(target.State, Is.EqualTo(HostCell.CellState.Shielded));
            Assert.That(neighbour.State, Is.EqualTo(HostCell.CellState.Shielded), "neighbour warned");
            Assert.That(farAway.State, Is.EqualTo(HostCell.CellState.Healthy), "too far to hear it");
            Assert.That(dock.HandleDockPress(), Is.False, "a shielded cell can't be docked");
        }

        private CellType Type(float fitTolerance, float lockTime, float suspicionTime, int virions = 1)
        {
            var t = ScriptableObject.CreateInstance<CellType>();
            t.displayName = "Test cell";
            t.receptor = ReceptorShape.Wedge;
            t.fitTolerance = fitTolerance;
            t.lockTime = lockTime;
            t.suspicionTime = suspicionTime;
            t.virionsNeeded = virions;
            t.entry = new EncyclopediaEntry { id = "test-cell", title = "Test cell" };
            Encyclopedia.Learn(t.entry);
            spawned.Add(t);
            return t;
        }

        private HostCell Cell(CellType type, Vector3 position)
        {
            var go = new GameObject("Test Cell");
            go.transform.position = position;
            go.AddComponent<Rigidbody>().isKinematic = true;
            var receptor = new GameObject("Receptor").transform;
            receptor.SetParent(go.transform, false);
            receptor.localPosition = new Vector3(0f, 0f, 1.2f);
            var dockPoint = new GameObject("Dock Point").transform;
            dockPoint.SetParent(receptor, false);
            dockPoint.localPosition = new Vector3(1f, 0f, 0.85f);
            var cell = go.AddComponent<HostCell>();
            cell.Configure(type, receptor, null, null, dockPoint, null, null, null, null, null, null, 0f, 0f);
            spawned.Add(go);
            return cell;
        }

        private (SwimController, DockingController, SwarmController) Player(Vector3 position)
        {
            var go = new GameObject("Test Player");
            go.transform.position = position;
            go.AddComponent<Rigidbody>();
            go.AddComponent<SphereCollider>().radius = 0.45f;
            var swimSettings = ScriptableObject.CreateInstance<SwimSettings>();
            var crawlSettings = ScriptableObject.CreateInstance<CrawlSettings>();
            spawned.Add(swimSettings);
            spawned.Add(crawlSettings);
            go.SetActive(false); // configure before Awake runs
            var swim = go.AddComponent<SwimController>();
            swim.Configure(swimSettings, null);
            go.AddComponent<CrawlController>().Configure(crawlSettings, null);
            var swarm = go.AddComponent<SwarmController>();
            var dock = go.AddComponent<DockingController>();
            go.SetActive(true);
            spawned.Add(go);
            return (swim, dock, swarm);
        }
    }
}
