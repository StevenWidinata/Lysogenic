using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Lysogenic.Cameras;
using Lysogenic.Combat;
using Lysogenic.Core;
using Lysogenic.Game;
using Lysogenic.Immune;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.Species;
using Lysogenic.World;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Lysogenic.Tests
{
    /// <summary>
    /// Not a check but a camera (Phase 20.3a): plays the real game, drives each move and writes a few frames of it side
    /// by side to docs/art/frames/motion-*.png, so the motion can be judged without playing. Run it by name:
    /// <c>-testFilter Lysogenic.Tests.MotionStrips</c> (it needs a graphics device, so no -nographics).
    /// </summary>
    [Explicit("Writes pictures; run by name.")]
    public sealed class MotionStrips
    {
        private const int Size = 360, Frames = 6;
        private const string Dir = "docs/art/frames";
        private static readonly string[] AllSpecies = { SpeciesCatalog.Virus, SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium };

        private string slotWas;
        private Gamepad pad;
        private InputSettings.BackgroundBehavior focusWas;
        private GameObject player;
        private SwimController swim;
        private CrawlController crawl;
        private DockingController docker;
        private ImmuneTarget target;
        private SpikeRam ram;
        private PlayerVisual visual;
        private Camera side;
        private Vector3 sideOffset, sideAim, sideUp = Vector3.up;
        private readonly List<Texture2D> row = new();
        private readonly List<List<Texture2D>> rows = new();

        [SetUp]
        public void SetUp()
        {
            Experience.Restore(0);
            Genome.Restore(0, new string[0]);
            PlayerSpecies.Restore(null, 0f);
            slotWas = SaveStore.Slot;
            SaveStore.Slot = "playmode-motion-strips";
            SaveStore.Delete();
            Time.captureDeltaTime = 1f / 60f;
            // A pad, not a keyboard: the editor ignores keyboards while its game view isn't focused.
            pad = InputSystem.AddDevice<Gamepad>();
            focusWas = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            Time.captureDeltaTime = 0f;
            Time.timeScale = 1f;
            InputSystem.RemoveDevice(pad);
            InputSystem.settings.backgroundBehavior = focusWas;
            Experience.Restore(0);
            PlayerSpecies.Restore(null, 0f);
            SaveStore.Delete();
            SaveStore.Slot = slotWas;
            yield return SceneReset.ToEmpty();
        }

        [UnityTest, Timeout(600000)]
        public IEnumerator ShootTheMoves()
        {
            yield return NewGame();
            // Back from whatever the camera faces, so there's room to swim.
            Vector3 open = player.transform.position, back = -Camera.main.transform.forward;
            float room = Physics.Raycast(open, back, out RaycastHit behind, 14f, ~0, QueryTriggerInteraction.Ignore) ? behind.distance : 14f;
            open += back * (room * 0.5f);

            // ---- Getting about, a row per species ----
            foreach (string species in AllSpecies)
            {
                yield return At(open, species);
                Steer(1f);
                yield return Wait(0.7f);
                Frame();
                yield return Film(6);
            }
            Write("motion-swim");

            foreach (string species in AllSpecies)
            {
                yield return At(open, species);
                yield return OnTheWall();
                Steer(1f);
                yield return Wait(0.5f);
                Frame();
                yield return Film(3);
            }
            Write("motion-crawl");

            // ---- Fighting ----
            foreach (ReceptorShape spike in new[] { ReceptorShape.Wedge, ReceptorShape.Block, ReceptorShape.Star })
            {
                yield return At(open, SpeciesCatalog.Virus);
                docker.SetSpike(spike);
                Frame(Vector3.Cross(Vector3.up, Camera.main.transform.forward), Vector3.zero); // where the ram will go
                ram.TryRam();
                yield return Film(3, 2);
            }
            docker.SetSpike(ReceptorShape.Wedge);
            foreach (string species in new[] { SpeciesCatalog.ShapeShifter, SpeciesCatalog.Bacterium })
            {
                yield return At(open, species);
                Frame(Vector3.Cross(Vector3.up, Camera.main.transform.forward), Vector3.zero); // where the ram will go
                ram.TryRam();
                yield return Film(species == SpeciesCatalog.Bacterium ? 4 : 2, 1);
            }
            Write("motion-attack");

            Dash dash = player.GetComponent<Dash>();
            foreach (bool perfect in new[] { false, true })
            {
                yield return At(open, SpeciesCatalog.Virus);
                Frame();
                dash.TryDash(visual.transform.forward);
                if (perfect) SetPrivately(dash, nameof(Dash.LastPerfectAt), Time.time);
                yield return Film(3, 2);
            }
            yield return At(open, SpeciesCatalog.Virus);
            yield return Wait(2.6f);
            Frame();
            target.Strike(1, "Test", player.transform.position + visual.transform.forward, 7f);
            yield return Film(5, 2);
            yield return At(open, SpeciesCatalog.Virus);
            Frame();
            target.InMucus = true;
            yield return Wait(0.4f);
            yield return Film(10);
            target.InMucus = false;

            // Between two walls nobody can see, 1.3 m apart.
            yield return At(open, SpeciesCatalog.Virus);
            Vector3 ahead = Camera.main.transform.forward, across = Vector3.Cross(Vector3.up, ahead).normalized;
            var walls = new GameObject("Gap");
            foreach (float s in new[] { -1f, 1f })
            {
                var w = new GameObject("Side").AddComponent<BoxCollider>();
                w.transform.SetParent(walls.transform, false);
                w.transform.SetPositionAndRotation(open + ahead * 2.6f + across * (s * 1.15f), Quaternion.LookRotation(ahead));
                w.size = new Vector3(1f, 8f, 2.2f);
            }
            Physics.SyncTransforms();
            swim.Teleport(open);
            Frame();
            Steer(1f);
            while (visual.Tightness <= 0f && Vector3.Dot(player.transform.position - open, ahead) < 4f) yield return null;
            Assert.That(visual.Tightness, Is.GreaterThan(0f), "it swam into the gap");
            yield return Film(7);
            Object.Destroy(walls);
            Write("motion-react");

            // ---- Quiet things ----
            yield return At(open, SpeciesCatalog.Virus);
            Frame();
            Neutrophil near = Passer(player.transform.position + visual.transform.forward * 6f, visual.transform.forward);
            yield return Wait(0.2f);
            yield return Film(12);
            Object.Destroy(near.gameObject);

            // The cell whose receptor faces most nearly sideways, so the lean shows.
            HostCell cell = null;
            foreach (HostCell c in HostCell.Cells)
                if (c.State == HostCell.CellState.Healthy && c.VirionsNeeded <= 1 && c.Type.receptor == ReceptorShape.Wedge && !c.IsJackpot
                    && (cell == null || Mathf.Abs(c.Receptor.forward.y) < Mathf.Abs(cell.Receptor.forward.y))) cell = c;
            Encyclopedia.Learn(cell.Entry);
            swim.Teleport(cell.Receptor.position + cell.Receptor.forward * 1.2f);
            yield return Wait(0.2f);
            Assert.That(docker.HandleDockPress(), Is.True, docker.Prompt);
            yield return Wait(0.5f);
            Frame(Vector3.Cross(Vector3.up, -cell.Receptor.forward), -cell.Receptor.forward * 0.3f, -0.9f);
            while (docker.State == DockingController.Phase.Docking && docker.Lock < 0.35f) { docker.LineUpSpike(); yield return null; }
            yield return Film(5, 0, docker.LineUpSpike);
            while (docker.State == DockingController.Phase.Docking) { docker.LineUpSpike(); yield return null; }
            yield return Film(4, 1);
            yield return Wait(0.5f);
            docker.HandleDockPress();

            FoodChest chest = null;
            foreach (FoodChest c in FoodChest.All) if (!c.IsEmpty) { chest = c; break; }
            swim.Teleport(chest.LatchPoint);
            yield return Wait(0.2f);
            docker.KeepAbsorbing = true;
            docker.HandleDockPress();
            Assert.That(docker.IsAbsorbing, Is.True, docker.Prompt);
            yield return Wait(0.4f);
            Frame(Vector3.Cross(Vector3.up, -chest.Mouth.forward), -chest.Mouth.forward * 0.4f);
            yield return Film(6);
            docker.KeepAbsorbing = false;
            yield return Wait(0.2f);

            yield return At(open, SpeciesCatalog.Bacterium);
            yield return OnTheWall();
            yield return Wait(0.3f);
            Vector3 wall = crawl.SurfaceNormal;
            docker.KeepPlanting = true;
            docker.StartPlanting(player.transform.position - wall * 0.45f, wall);
            yield return Wait(0.4f);
            Frame(Vector3.Cross(wall, Mathf.Abs(wall.y) > 0.8f ? Vector3.forward : Vector3.up), Vector3.zero);
            yield return Film(10);
            docker.KeepPlanting = false;
            Write("motion-quiet");
        }

        /// <summary>Phase 20.3b: every face on every species, from the front: motion-faces.png, a column per mood.</summary>
        [UnityTest, Timeout(600000)]
        public IEnumerator ShootTheFaces()
        {
            yield return NewGame();
            Vector3 open = player.transform.position - Camera.main.transform.forward * 4f;
            var face = visual.GetComponent<FaceLook>();
            foreach (string species in AllSpecies)
            {
                yield return At(open, species);
                foreach (Mood m in new[] { Mood.Calm, Mood.Grin, Mood.Determined, Mood.Focused, Mood.Scared, Mood.Hurt })
                {
                    face.Hold(m);
                    yield return Wait(0.5f);
                    sideUp = Vector3.up;
                    sideAim = Vector3.up * 0.08f;
                    sideOffset = visual.transform.forward * 1.75f + visual.transform.right * 0.45f + Vector3.up * 0.2f;
                    Shoot();
                }
                face.Hold(null);
                rows.Add(new List<Texture2D>(row));
                row.Clear();
            }
            Write("motion-faces");
        }

        // ---- Driving the game ----

        private IEnumerator NewGame()
        {
            SceneManager.LoadScene("Game", LoadSceneMode.Single);
            yield return null;
            yield return null;
            GameSession session = GameSession.Current;
            session.NewGame();
            for (float t = 0f; session.State != GameSession.Mode.Playing && t < 60f; t += 1f / 60f) yield return null;
            Assert.That(session.State, Is.EqualTo(GameSession.Mode.Playing));
            yield return Wait(0.5f);
            Experience.Restore(LevelMath.TotalFor(5)); // every species unlocked
            // Nobody to interrupt the shoot.
            foreach (ImmuneAgent a in new List<ImmuneAgent>(ImmuneAgent.All)) a.gameObject.SetActive(false);

            player = GameObject.FindWithTag("Player");
            swim = player.GetComponent<SwimController>();
            crawl = player.GetComponent<CrawlController>();
            docker = player.GetComponent<DockingController>();
            target = player.GetComponent<ImmuneTarget>();
            ram = player.GetComponent<SpikeRam>();
            visual = player.GetComponentInChildren<PlayerVisual>();

            // The game's own camera (with its post-processing), moved to the side.
            GameObject go = Object.Instantiate(Camera.main.gameObject);
            go.name = "Strip Camera";
            go.tag = "Untagged";
            Object.Destroy(go.GetComponent<ThirdPersonCamera>());
            Object.Destroy(go.GetComponent<AudioListener>());
            side = go.GetComponent<Camera>();
            side.enabled = false;
            side.fieldOfView = 42f;
        }

        private IEnumerator At(Vector3 where, string species)
        {
            Steer(0f);
            PlayerSpecies.Restore(species, 0f);
            swim.Teleport(where);
            yield return null;
            // A push ahead, so every row starts facing the same way.
            Steer(1f);
            yield return Wait(0.5f);
            Steer(0f);
            swim.Teleport(where);
            yield return Wait(1f);
        }

        private IEnumerator OnTheWall()
        {
            float best = float.MaxValue;
            RaycastHit to = default;
            foreach (Vector3 d in new[] { Vector3.down, Vector3.left, Vector3.right, Vector3.up, Vector3.forward, Vector3.back })
                foreach (RaycastHit h in Physics.RaycastAll(player.transform.position, d, 30f, ~0, QueryTriggerInteraction.Ignore))
                    if (CrawlSurface.IsCrawlable(h.collider) && h.distance < best) { best = h.distance; to = h; }
            Assert.That(best, Is.LessThan(30f), "a wall to crawl on");
            swim.Teleport(to.point + to.normal * 0.5f);
            crawl.Grip(to.normal);
            yield return Wait(0.6f);
        }

        private void Steer(float ahead) => InputSystem.QueueStateEvent(pad, new GamepadState { leftStick = new Vector2(0f, ahead) });

        private static IEnumerator Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += 1f / 60f) yield return null;
        }

        private static void SetPrivately(object on, string property, object value) =>
            on.GetType().GetProperty(property, BindingFlags.Public | BindingFlags.Instance).GetSetMethod(true).Invoke(on, new[] { value });

        private static Neutrophil Passer(Vector3 at, Vector3 facing)
        {
            var go = new GameObject("Passer-by");
            go.SetActive(false);
            go.AddComponent<Rigidbody>().isKinematic = true;
            var n = go.AddComponent<Neutrophil>();
            n.ConfigureBase("Passer-by", null, 0.7f);
            n.Place(at, facing);
            go.SetActive(true);
            return n;
        }

        // ---- Taking pictures ----

        /// <summary>Look at the body from its side, a little above and ahead, and keep that angle for the row.</summary>
        private void Frame() => Frame(Vector3.Cross(crawl.IsCrawling ? crawl.SurfaceNormal : Vector3.up, visual.transform.forward), Vector3.zero);

        private void Frame(Vector3 from, Vector3 aim, float lead = 0.35f)
        {
            sideUp = crawl.IsCrawling ? crawl.SurfaceNormal : Vector3.up;
            if (from.sqrMagnitude < 0.01f) from = Vector3.right;
            from.Normalize();
            Vector3 ahead = Vector3.Cross(from, sideUp).normalized;
            sideOffset = (from + sideUp * 0.28f + ahead * lead).normalized * 2.7f;
            sideAim = aim;
        }

        private IEnumerator Film(int every, int first = 0, System.Action eachFrame = null)
        {
            for (int i = 0; i < first; i++) { eachFrame?.Invoke(); yield return null; }
            for (int f = 0; f < Frames; f++)
            {
                Shoot();
                for (int i = 0; i < every; i++) { eachFrame?.Invoke(); yield return null; }
            }
            rows.Add(new List<Texture2D>(row));
            row.Clear();
        }

        private void Shoot()
        {
            Vector3 at = player.transform.position + sideAim;
            side.transform.SetPositionAndRotation(at + sideOffset, Quaternion.LookRotation(-sideOffset, sideUp));
            var rt = RenderTexture.GetTemporary(Size, Size, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB, 4);
            side.targetTexture = rt;
            side.Render();
            RenderTexture.active = rt;
            var t = new Texture2D(Size, Size, TextureFormat.RGB24, false);
            t.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            t.Apply();
            RenderTexture.active = null;
            side.targetTexture = null;
            RenderTexture.ReleaseTemporary(rt);
            row.Add(t);
        }

        private void Write(string name)
        {
            var sheet = new Texture2D(Size * Frames, Size * rows.Count, TextureFormat.RGB24, false);
            for (int r = 0; r < rows.Count; r++)
            for (int f = 0; f < rows[r].Count; f++)
            {
                sheet.SetPixels32(f * Size, (rows.Count - 1 - r) * Size, Size, Size, rows[r][f].GetPixels32());
                Object.Destroy(rows[r][f]);
            }
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes($"{Dir}/{name}.png", sheet.EncodeToPNG());
            Object.Destroy(sheet);
            rows.Clear();
        }
    }
}
