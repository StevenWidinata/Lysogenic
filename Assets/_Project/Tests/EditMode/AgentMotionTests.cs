using System;
using System.Linq;
using Lysogenic.Immune;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Lysogenic.Tests
{
    /// <summary>Phase 20.4: the immune cells' body language, and every one in the game having a face that moves.</summary>
    public sealed class AgentMotionTests
    {
        private static AgentPose At(AgentKind kind, ImmuneAgent.Mode mode, float warn = 0f, float since = 0f,
            DustKeeperMath.Move move = DustKeeperMath.Move.Lunge, float push = 0f, float time = 3f, bool stunned = false) =>
            AgentMotion.For(kind, new AgentMoment { Mode = mode, Warn = warn, Since = since, Move = move, Push = push, Time = time, Stunned = stunned });

        [Test]
        public void EveryAttackDrawsBackGoesAndSagsWithSwirlsForEyes()
        {
            foreach (AgentKind k in new[] { AgentKind.Neutrophil, AgentKind.TCell, AgentKind.DustKeeper })
            {
                AgentPose back = At(k, ImmuneAgent.Mode.Windup, warn: 1f), go = At(k, ImmuneAgent.Mode.Lunge), sag = At(k, ImmuneAgent.Mode.Stall);
                Assert.That(back.Body.Offset.z, Is.LessThan(-0.1f), $"{k} draws back");
                Assert.That(go.Body.Scale.z, Is.GreaterThan(1.2f), $"{k} goes long");
                Assert.That(go.Mouth, Is.GreaterThan(1.2f), $"{k} with its mouth open");
                Assert.That(sag.Dizzy, Is.True, $"{k} is dizzy after");
                Assert.That(sag.Body.Scale.y, Is.LessThan(0.95f), $"{k} sags");
            }
        }

        [Test]
        public void AnythingYouRamGoesDizzy()
        {
            foreach (AgentKind k in Enum.GetValues(typeof(AgentKind)))
            {
                Assert.That(At(k, ImmuneAgent.Mode.Chase, stunned: true).Dizzy, Is.True);
                Assert.That(At(k, ImmuneAgent.Mode.Patrol).Dizzy, Is.False);
            }
        }

        [Test]
        public void TheMacrophageReachesForItsPreyAndHugsWhatItSwallows()
        {
            AgentPose chase = At(AgentKind.Macrophage, ImmuneAgent.Mode.Chase), hold = At(AgentKind.Macrophage, ImmuneAgent.Mode.Hold);
            Assert.That(chase.Reach, Is.GreaterThan(0.15f));
            Assert.That(chase.ReachAlong, Is.EqualTo(Vector3.zero), "at whatever it's after");
            Assert.That(chase.Mouth, Is.GreaterThan(1.1f));
            Assert.That(hold.Reach, Is.LessThan(0f));
            Assert.That(hold.Mouth, Is.LessThan(0.5f), "jaw shut");
        }

        [Test]
        public void ASwallowedYouBulgesItHarderTheCloserYouAreToGettingOutButNeverThroughItsFace()
        {
            float calm = 0f, fierce = 0f;
            for (float t = 0f; t < 20f; t += 0.05f)
            {
                calm = Mathf.Max(calm, AgentMotion.Bulge(t, 0f));
                fierce = Mathf.Max(fierce, AgentMotion.Bulge(t, 1f));
                Vector3 at = AgentMotion.BulgeAt(t);
                Assert.That(at.magnitude, Is.EqualTo(1f).Within(1e-3f));
                Assert.That(at.z, Is.LessThan(0.75f), "off its face");
            }
            Assert.That(calm, Is.GreaterThan(0.05f));
            Assert.That(fierce, Is.GreaterThan(calm * 2f));
        }

        [Test]
        public void TheDustKeeperRearsUpThenComesDownFlat()
        {
            AgentPose up = At(AgentKind.DustKeeper, ImmuneAgent.Mode.Windup, warn: 1f, move: DustKeeperMath.Move.Slam);
            AgentPose down = At(AgentKind.DustKeeper, ImmuneAgent.Mode.Lunge, since: 0.2f, move: DustKeeperMath.Move.Slam);
            AgentPose after = At(AgentKind.DustKeeper, ImmuneAgent.Mode.Lunge, since: 1.9f, move: DustKeeperMath.Move.Slam);
            Assert.That(up.Body.Turn.x, Is.LessThan(-30f), "reared right back");
            Assert.That(up.ReachAlong.y, Is.GreaterThan(0.5f), "arms up");
            Assert.That(down.Body.Turn.x, Is.GreaterThan(15f), "down on the wall");
            Assert.That(down.Body.Scale.z, Is.LessThan(0.75f), "flattened");
            Assert.That(after.Body.Scale.z, Is.EqualTo(1f).Within(0.02f), "up again before the ring has run");
            AgentPose breath = At(AgentKind.DustKeeper, ImmuneAgent.Mode.Lunge, move: DustKeeperMath.Move.Breath);
            Assert.That(breath.Mouth, Is.GreaterThan(1.5f), "the big breath gapes");
        }

        [Test]
        public void TheTCellsReceptorsBristleWhileItChecksACell()
        {
            Assert.That(At(AgentKind.TCell, ImmuneAgent.Mode.Inspect).Bristle, Is.GreaterThan(1.1f));
            Assert.That(At(AgentKind.TCell, ImmuneAgent.Mode.Windup, warn: 0.6f).Bristle, Is.LessThan(0.95f), "laid flat as it aims");
            Assert.That(At(AgentKind.TCell, ImmuneAgent.Mode.Windup, warn: 1f).Bristle, Is.GreaterThan(1.2f), "on end just before it goes");
        }

        [Test]
        public void TheNeutrophilTwitchesAtUnevenMoments()
        {
            float most = 0f, least = 0f;
            for (float t = 0f; t < 10f; t += 0.02f)
            {
                float j = AgentMotion.Twitch(t, 2f);
                Assert.That(j, Is.InRange(-1f, 1f));
                most = Mathf.Max(most, j);
                least = Mathf.Min(least, j);
            }
            Assert.That(most, Is.GreaterThan(0.4f));
            Assert.That(least, Is.LessThan(-0.4f), "both ways");
        }

        [TestCase("Assets/_Project/Scenes/Zone_Lungs.unity")]
        [TestCase("Assets/_Project/Scenes/Sandbox.unity")]
        public void EveryImmuneCellHasLidsAndSwirlsWaiting(string path)
        {
            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
            try
            {
                AgentLook[] looks = scene.GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<AgentLook>(true)).ToArray();
                Assert.That(looks.Length, Is.GreaterThanOrEqualTo(4));
                foreach (AgentLook l in looks)
                {
                    Assert.IsTrue(l.Face.HasEyes, $"{l.name} has no moving eyes");
                    Transform[] parts = l.GetComponentsInChildren<Transform>(true);
                    Assert.That(parts.Count(t => t.name is "Lid L" or "Lid R"), Is.EqualTo(2), l.name);
                    Assert.That(parts.Count(t => t.name == "Swirl"), Is.EqualTo(2), l.name);
                    Assert.IsTrue(parts.Where(t => t.name is "Lid L" or "Lid R" or "Swirl").All(t => !t.gameObject.activeSelf), $"{l.name}'s start hidden");
                }
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
