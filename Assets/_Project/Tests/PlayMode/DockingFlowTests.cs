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
        public IEnumerator FittingCellLetsYouInAndOutAndBecomesYourRespawn()
        {
            CellType type = Type(fitTolerance: 180f, lockTime: 0.3f, suspicionTime: 30f);
            HostCell cell = Cell(type, Vector3.zero);
            (SwimController swim, DockingController dock) = Player(cell.Receptor.position + cell.Receptor.forward * 1.5f);
            int infectedBefore = HostCell.InfectedCount;
            yield return null;

            Assert.That(dock.Candidate, Is.SameAs(cell), "cell in reach");
            Assert.That(dock.HandleDockPress(), Is.True, "dock press starts docking");
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Docking));
            Assert.That(swim.IsHeld, Is.True);

            yield return new WaitForSeconds(1.2f); // lock 0.3 s + slip in 0.45 s
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.Inside));
            Assert.That(cell.State, Is.EqualTo(HostCell.CellState.Infected));
            Assert.That(HostCell.InfectedCount, Is.EqualTo(infectedBefore + 1));
            Assert.That(dock.LastInfected, Is.SameAs(cell));

            Assert.That(dock.HandleDockPress(), Is.True, "dock press leaves");
            Assert.That(dock.State, Is.EqualTo(DockingController.Phase.None));
            Assert.That(swim.IsHeld, Is.False);
            Assert.That(Vector3.Distance(swim.transform.position, cell.ExitPoint), Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator MisfitGetsYouThrownOffAndTheAlarmShieldsNeighbours()
        {
            CellType type = Type(fitTolerance: -1f, lockTime: 1f, suspicionTime: 0.5f);
            HostCell target = Cell(type, Vector3.zero);
            HostCell neighbour = Cell(type, new Vector3(6f, 0f, 0f));
            HostCell farAway = Cell(type, new Vector3(60f, 0f, 0f));
            (SwimController swim, DockingController dock) = Player(target.Receptor.position + target.Receptor.forward * 1.5f);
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

        private CellType Type(float fitTolerance, float lockTime, float suspicionTime)
        {
            var t = ScriptableObject.CreateInstance<CellType>();
            t.displayName = "Test cell";
            t.receptor = ReceptorShape.Wedge;
            t.fitTolerance = fitTolerance;
            t.lockTime = lockTime;
            t.suspicionTime = suspicionTime;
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
            cell.Configure(type, receptor, null, null, dockPoint, null, null, null, null, null, 0f, 0f);
            spawned.Add(go);
            return cell;
        }

        private (SwimController, DockingController) Player(Vector3 position)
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
            var dock = go.AddComponent<DockingController>();
            go.SetActive(true);
            spawned.Add(go);
            return (swim, dock);
        }
    }
}
