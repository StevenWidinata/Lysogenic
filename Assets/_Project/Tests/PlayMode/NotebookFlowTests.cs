using System.Collections;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Progression;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// In the real lungs: your own page is there from the start; the airways, air sacs, mucus and cilia can be scanned
    /// and pay nothing; the interferon alarm and the cough fill in their pages; the notebook screen stops time, opens
    /// on the newest page, and the pages are saved.
    /// </summary>
    public sealed class NotebookFlowTests
    {
        private string slotWas;

        [SetUp]
        public void SetUp()
        {
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-notebook-test";
            SaveStore.Delete();
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            NotebookScreen.Current?.Close();
            Facts.Press(false);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            Time.timeScale = 1f;
            Genome.Restore(0, null);
            Encyclopedia.Restore(null);
            yield return SceneReset.ToEmpty();
        }

        [UnityTest]
        public IEnumerator StructuresCanBeScannedAndPayNothing()
        {
            yield return NewGame();
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.You), Is.True, "your own page from the start");
            Assert.That(NotebookScreen.FoundCount, Is.EqualTo(1));

            Assert.That(Find<NotebookScanTarget>("Trachea").EntryId, Is.EqualTo(NotebookCatalog.Trachea));
            Assert.That(Find<NotebookScanTarget>("Right Bronchus").EntryId, Is.EqualTo(NotebookCatalog.Bronchi));
            Assert.That(Find<NotebookScanTarget>("Left Air Sacs").EntryId, Is.EqualTo(NotebookCatalog.AirSacs));

            // A cell inside the air sacs still scans as itself, not as the air sacs.
            HostCell anyCell = Object.FindAnyObjectByType<HostCell>();
            Assert.That(anyCell.GetComponentInChildren<Collider>().GetComponentInParent<IScannable>(), Is.SameAs(anyCell));

            // Aiming at a cilia stripe on the bronchus wall scans the cilia; elsewhere on the wall, the bronchus.
            CiliaStrip cilia = Object.FindAnyObjectByType<CiliaStrip>();
            NotebookScanTarget bronchus = Find<NotebookScanTarget>("Right Bronchus");
            Assert.That(NotebookScanTarget.Resolve(bronchus, cilia.WallPoint(0.5f)), Is.SameAs(cilia));
            Assert.That(NotebookScanTarget.Resolve(bronchus, bronchus.transform.position + Vector3.up * 500f), Is.SameAs(bronchus));

            MucusPatch mucus = Object.FindAnyObjectByType<MucusPatch>();
            Assert.That(((IScannable)mucus).Entry.id, Is.EqualTo(NotebookCatalog.Mucus));

            Assert.That(Encyclopedia.Learn(Find<NotebookScanTarget>("Trachea").Entry), Is.True);
            Assert.That(Encyclopedia.Learn(((IScannable)mucus).Entry), Is.True);
            Assert.That(Encyclopedia.Learn(cilia.Entry), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(0), "structures fill the notebook but pay nothing");
            Assert.That(Encyclopedia.Learn(anyCell.Entry), Is.True);
            Assert.That(Genome.Material, Is.EqualTo(Genome.ForScan), "a cell still pays");
            Assert.That(NotebookScreen.FoundCount, Is.EqualTo(5));
        }

        [UnityTest]
        public IEnumerator TheAlarmAndTheCoughFillInTheirPages()
        {
            yield return NewGame();
            HostCell cell = GameObject.Find("Lining Cell 1").GetComponent<HostCell>();
            Assert.That(cell.InfectBySwarm(), Is.True);
            Assert.That(cell.Burst(), Is.True);
            float t = 0f;
            while (!Encyclopedia.IsKnown(NotebookCatalog.Interferon) && t < 5f) { t += Time.deltaTime; yield return null; }
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.Interferon), Is.True, "the burst's alarm went out");

            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.Cough), Is.False);
            LungsCough.Current.StartNow();
            t = 0f;
            while (!Encyclopedia.IsKnown(NotebookCatalog.Cough) && t < 15f) { t += Time.deltaTime; yield return null; }
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.Cough), Is.True);
        }

        [UnityTest]
        public IEnumerator TheScreenStopsTimeOpensOnTheNewestPageAndPagesAreSaved()
        {
            yield return NewGame();
            NotebookScreen screen = NotebookScreen.Current;
            Assert.That(screen, Is.Not.Null);
            Assert.That(screen.CanOpen, Is.True);
            screen.Open();
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(screen.Selected, Is.EqualTo(NotebookCatalog.You), "the only page so far");
            screen.Close();
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            Encyclopedia.Learn(Find<NotebookScanTarget>("Trachea").Entry);
            screen.Open();
            Assert.That(screen.Selected, Is.EqualTo(NotebookCatalog.Trachea), "opens on what you just found");
            screen.Select(NotebookCatalog.Fever);
            Assert.That(screen.Selected, Is.EqualTo(NotebookCatalog.Fever), "a blank page can be looked at");
            screen.Close();

            GameSession.Current.SaveNow();
            GameState saved = GameState.FromJson(SaveStore.Read());
            Assert.That(saved.notebook, Does.Contain(NotebookCatalog.Trachea));
            Encyclopedia.Restore(saved.notebook);
            Assert.That(Encyclopedia.IsKnown(NotebookCatalog.Trachea), Is.True);
            Assert.That(Encyclopedia.Lookup(NotebookCatalog.Trachea).title, Is.EqualTo("Trachea"));
        }

        [UnityTest]
        public IEnumerator APageShowsOnlyWhileTabIsHeld()
        {
            yield return NewGame();
            var hud = Object.FindAnyObjectByType<Lysogenic.Dev.InfectionHud>();
            Assert.That(hud, Is.Not.Null);
            EncyclopediaEntry trachea = Find<NotebookScanTarget>("Trachea").Entry;
            Encyclopedia.Learn(trachea);
            yield return null;
            Assert.That(hud.Reading, Is.Null, "nothing pops up by itself");
            Assert.That(NotebookScreen.Current.IsOpen, Is.False);

            Facts.Press(true);
            yield return null;
            yield return null;
            Assert.That(hud.Reading, Is.SameAs(trachea), "what you just found");
            Assert.That(NotebookScreen.Current.IsOpen, Is.False, "Tab no longer opens the notebook");
            yield return new WaitForSecondsRealtime(Facts.ReadFor + 0.3f);
            Assert.That(Facts.EverRead, Is.True);

            Facts.Press(false);
            yield return null;
            yield return null;
            Assert.That(hud.Reading, Is.Null, "gone again when you let go");
        }

        [UnityTest]
        public IEnumerator TheEscMenuShowsYourGermAndTheTreeIsLookOnlyOutsideACell()
        {
            yield return NewGame();
            var menus = Object.FindAnyObjectByType<GameMenus>();
            menus.SetPaused(true);
            yield return null;
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            Assert.That(GameObject.Find("Mutation Preview"), Is.Not.Null, "your germ, turning");
            EscMenu.Go(EscMenu.Page.Combos);
            Assert.That(EscMenu.Back(), Is.True, "Esc on a page goes back to the grid");
            Assert.That(EscMenu.Showing, Is.EqualTo(EscMenu.Page.Menu));
            Assert.That(EscMenu.Back(), Is.False, "and on the grid it leaves the menu");
            menus.SetPaused(false);
            yield return null;
            Assert.That(GameObject.Find("Mutation Preview"), Is.Null, "gone with the menu");
            Assert.That(Time.timeScale, Is.EqualTo(1f));

            // The tree can be read anywhere, but nothing grows outside a cell.
            Genome.Restore(20, null);
            MutationScreen tree = MutationScreen.Current;
            tree.OpenToLook();
            yield return null;
            Assert.That(tree.IsOpen, Is.True, "it stays open outside a cell");
            tree.BuySelected();
            Assert.That(Genome.Material, Is.EqualTo(20), "nothing was spent");
            tree.Close();
        }

        [UnityTest]
        public IEnumerator ClosingWhatYouOpenedFromTheEscMenuBringsTheMenuBack()
        {
            yield return NewGame();
            var menus = Object.FindAnyObjectByType<GameMenus>();
            menus.SetPaused(true);
            yield return null;
            NotebookScreen book = NotebookScreen.Current;
            menus.GoTo(book.Open, () => book.IsOpen);
            yield return null;
            Assert.That(book.IsOpen, Is.True);
            Assert.That(menus.Paused, Is.False, "the notebook has the screen to itself");
            book.Close();
            yield return null;
            yield return null;
            Assert.That(menus.Paused, Is.True, "and Back leads to the menu");
            Assert.That(Time.timeScale, Is.EqualTo(0f));
            menus.SetPaused(false);
            yield return null;
            yield return null;
            Assert.That(menus.Paused, Is.False, "once only");
            book.Open();
            yield return null;
            book.Close();
            yield return null;
            yield return null;
            Assert.That(menus.Paused, Is.False, "opened while playing, it goes back to playing");
        }

        private static T Find<T>(string name) where T : Component
        {
            GameObject go = GameObject.Find(name);
            Assert.That(go, Is.Not.Null, name);
            T c = go.GetComponent<T>();
            Assert.That(c, Is.Not.Null, $"{name} has no {typeof(T).Name}");
            return c;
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
    }
}
