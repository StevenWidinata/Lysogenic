using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Movement;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// The real bronchi: mucus grabs you, makes you easier to spot, carries you up and lets you wriggle free; cilia
    /// sweep a swimmer near the wall back towards the throat.
    /// </summary>
    public sealed class BronchiTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-bronchi-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator MucusHoldsYouCarriesYouUpAndLetsYouWriggleFree()
        {
            yield return NewGame();
            MucusPatch patch = GameObject.Find("Mucus: Right 1").GetComponent<MucusPatch>();
            SwimController swim = Player();
            ImmuneTarget target = swim.GetComponent<ImmuneTarget>();
            float seenBefore = target.Visibility;

            swim.Teleport(patch.transform.position);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(MucusPatch.Holding, Is.EqualTo(patch), "it grabbed you");
            Assert.That(swim.IsHeld, Is.True);
            Assert.That(target.Visibility, Is.GreaterThan(seenBefore), "easier to spot while stuck");

            float d0 = patch.Distance;
            Vector3 at0 = swim.transform.position;
            yield return new WaitForSeconds(1.5f);
            Assert.That(patch.Distance, Is.LessThan(d0), "it creeps towards the throat");
            Assert.That(Vector3.Distance(swim.transform.position, at0), Is.GreaterThan(0.2f), "and takes you with it");

            for (int i = 0; i < 7; i++) patch.Struggle();
            yield return null;
            Assert.That(MucusPatch.Holding, Is.Null);
            Assert.That(swim.IsHeld, Is.False);
            Assert.That(MucusPatch.Escapes, Is.EqualTo(1));
            Assert.That(target.InMucus, Is.False);

            // A moment of grace: it can't grab you straight back.
            yield return new WaitForSeconds(0.3f);
            Assert.That(MucusPatch.Holding, Is.Null);
        }

        [UnityTest]
        public IEnumerator CiliaSweepASwimmerNearTheWallBackTowardsTheThroat()
        {
            yield return NewGame();
            ProceduralTube bronchus = GameObject.Find("Right Bronchus").GetComponent<ProceduralTube>();
            // On the "Cilia: Right 1" stripe (30 degrees), close to the wall, halfway down.
            float startAt = bronchus.Path.Length * 0.6f;
            TubePath.Sample s = bronchus.Path.Evaluate(startAt);
            float a = 30f * Mathf.Deg2Rad;
            Vector3 side = s.Normal * Mathf.Cos(a) + s.Binormal * Mathf.Sin(a);
            Vector3 spot = s.Position + side * (s.Radius * 0.75f);
            Assert.That(CiliaStrip.SweepAt(spot).sqrMagnitude, Is.GreaterThan(0.1f), "the spot is on the stripe");

            SwimController swim = Player();
            swim.Teleport(spot);
            yield return new WaitForSeconds(4f); // more than one breath, so the breath's push in and out roughly cancels
            float now = bronchus.Path.Nearest(swim.transform.position).Distance;
            Assert.That(now, Is.LessThan(startAt - 1f), "swept back up the bronchus");
        }

        private static IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            float t = 0f;
            while (session.State != GameSession.Mode.Playing && t < 15f) { t += Time.unscaledDeltaTime; yield return null; }
            Assert.That(session.ZoneName, Is.EqualTo("Zone_Lungs"));
            yield return null;
        }

        private static SwimController Player() => GameObject.FindWithTag("Player").GetComponent<SwimController>();
    }
}
