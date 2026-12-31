using Lysogenic.Body;
using Lysogenic.Game;
using Lysogenic.Infection;
using Lysogenic.Movement;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only readout, control hints and teleports. F1 hides it, F2 jumps to the vessel, F3 to the crawl course,
    /// F4 to the breathing room, F6 to the infection room. F5 opens the body rhythm panel.
    /// Replaced by the real HUD in Phase 22.
    /// </summary>
    public sealed class DevOverlay : MonoBehaviour
    {
        [SerializeField] private SwimController swimmer;
        [SerializeField] private CrawlController crawler;
        [SerializeField] private Transform vesselSpawn;
        [SerializeField] private Transform courseSpawn;
        [SerializeField] private Transform breathingSpawn;
        [SerializeField] private Transform infectionSpawn;
        [SerializeField] private DockingController docker;
        [Tooltip("Off in the real game, where the tutorial hints teach the controls; F1 still shows it.")]
        [SerializeField] private bool startVisible = true;
        private bool visible = true;
        private bool immuneOff;
        private GUIStyle style;

        public void SetStartVisible(bool on) => startVisible = on;
        /// <summary>The readout is showing (it covers the top left).</summary>
        public bool Visible => visible;

        private void Awake() => visible = startVisible;

        public void Configure(SwimController swim, CrawlController crawl, Transform vessel, Transform course, Transform breathing,
            Transform infection, DockingController dock)
        {
            breathingSpawn = breathing;
            infectionSpawn = infection;
            docker = dock;
            swimmer = swim;
            crawler = crawl;
            vesselSpawn = vessel;
            courseSpawn = course;
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            bool shiftHeld = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            // Shift+F1: a macrophage and two neutrophils to fight (33.3).
            if (k.f1Key.wasPressedThisFrame && shiftHeld)
            {
                if (swimmer != null) FightCall.Call(swimmer.transform.position, Camera.main != null ? Camera.main.transform.forward : swimmer.transform.forward);
            }
            else if (k.f1Key.wasPressedThisFrame) visible = !visible;
            // F9: next body stage. Shift+F9: every colony of yours here grows a minute's worth (a size, or a mat buds).
            if (k.f9Key.wasPressedThisFrame && shiftHeld)
            {
                foreach (Lysogenic.World.Colony c in new System.Collections.Generic.List<Lysogenic.World.Colony>(Lysogenic.World.Colony.All))
                    c.Advance(c.NextIn + 0.01f);
            }
            else if (k.f9Key.wasPressedThisFrame && Lysogenic.Immune.BodyClock.Current != null) Lysogenic.Immune.BodyClock.Current.SkipToNextStage();
            // Shift+F2: straight to the brain (30.1).
            if (k.f2Key.wasPressedThisFrame && shiftHeld) Lysogenic.Game.GameSession.Current?.SkipToBrain();
            // Shift+F3: straight to the kidneys (29.1).
            if (k.f3Key.wasPressedThisFrame && shiftHeld) Lysogenic.Game.GameSession.Current?.SkipToKidneys();
            // Shift+F4: straight to the liver (28.1).
            if (k.f4Key.wasPressedThisFrame && shiftHeld) Lysogenic.Game.GameSession.Current?.SkipToLiver();
            // Shift+F6: straight to the intestines (27.1).
            if (k.f6Key.wasPressedThisFrame && shiftHeld) Lysogenic.Game.GameSession.Current?.SkipToIntestines();
            // Shift+F7: straight to the stomach (26.1), the same way.
            if (k.f7Key.wasPressedThisFrame && shiftHeld) Lysogenic.Game.GameSession.Current?.SkipToStomach();
            // Shift+F8: straight to the heart (25.1), with what its gate asks for.
            if (k.f8Key.wasPressedThisFrame && shiftHeld) Lysogenic.Game.GameSession.Current?.SkipToHeart();
            else if (k.f8Key.wasPressedThisFrame)
            {
                immuneOff = !immuneOff;
                foreach (Lysogenic.Immune.ImmuneAgent a in Object.FindObjectsByType<Lysogenic.Immune.ImmuneAgent>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                    a.enabled = !immuneOff;
            }
            // Stands in for reaching the lungs' control threshold until Phase 12 builds it.
            Lysogenic.Game.GameSession session = Lysogenic.Game.GameSession.Current;
            // F11: +10 genetic material. Shift+F11: +25 exp.
            bool shift = k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            if (k.f11Key.wasPressedThisFrame && session != null)
            {
                if (shift) Experience.Gain(25, "dev");
                else Genome.Earn(10, "dev");
            }
            // Shift+F12: straight to the last search (31.4).
            if (k.f12Key.wasPressedThisFrame && shift && session != null) session.SkipToHiding();
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            if (k.f12Key.wasPressedThisFrame && !shift && MutationScreen.Current != null && !MutationScreen.Current.IsOpen) MutationScreen.Current.OpenPreview();
#endif
            if (k.f10Key.wasPressedThisFrame && session != null)
            {
                // In the lungs, before the cough: start it. Anywhere else: flip the lungs between taken and not.
                // Shift+F10: straight to the sneeze (31.3).
                LungsCough cough = LungsCough.Current;
                if (shift) session.SkipToSneeze();
                else if (cough != null && cough.State == LungsCough.Phase.Spreading) cough.StartNow();
                else session.SetOrganFinished("Lungs", !session.IsOrganFinished("Lungs"));
            }
            if (k.f2Key.wasPressedThisFrame && !shiftHeld && vesselSpawn != null) swimmer.Teleport(vesselSpawn.position);
            if (k.f3Key.wasPressedThisFrame && courseSpawn != null) swimmer.Teleport(courseSpawn.position);
            if (k.f4Key.wasPressedThisFrame && breathingSpawn != null) swimmer.Teleport(breathingSpawn.position);
            if (k.f6Key.wasPressedThisFrame && infectionSpawn != null) swimmer.Teleport(infectionSpawn.position);
        }

        private void OnGUI()
        {
            // The player is switched off on the title screen and between zones: nothing to report then.
            if (!visible || swimmer == null || !swimmer.isActiveAndEnabled) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };

            bool crawling = crawler != null && crawler.IsCrawling;
            string mode = docker != null && docker.State == DockingController.Phase.Docking ? "Docking"
                : docker != null && docker.State != DockingController.Phase.None ? "Inside a cell"
                : swimmer.Riding != null ? "Riding" : crawling ? "Crawling" : "Swimming";
            float rel = (swimmer.Velocity - swimmer.Flow).magnitude;
            string controls = crawling
                ? "<b>WASD</b> crawl   <b>Space</b> spring off   <b>Ctrl</b> let go"
                : "<b>WASD</b> swim   <b>Space</b>/<b>Ctrl</b> up/down   steer into a wall to grab on";
            string ride = swimmer.Riding != null ? "<b>E</b> to let go of the cell."
                : swimmer.NearbyRide != null ? NerveSignal.Of(swimmer.NearbyRide) != null ? "<b>E</b> to ride the signal." : "<b>E</b> to grab the red blood cell."
                : "";
            Lysogenic.Game.GameSession session = Lysogenic.Game.GameSession.Current;
            LungsCough c = LungsCough.Current;
            string lungs = session == null ? ""
                : c != null && c.State == LungsCough.Phase.Spreading ? "<b>F10</b> start the cough  "
                : $"<b>F10</b> lungs {(session.IsOrganFinished("Lungs") ? "taken" : "not taken")}  ";
            string esc = session != null ? "<b>Esc</b> pause" : "<b>Esc</b> frees the mouse";
            string mouse = Cursor.lockState == CursorLockMode.Locked ? esc : "Click to steer with the mouse";
            BodyRhythm body = BodyRhythm.Current;
            string rhythm = body == null ? ""
                : body.Still ? "   Body still"
                : $"   Heart {body.HeartRate:0}   {(body.IsInhaling ? "Breathing in" : "Breathing out")}";
            string markers = TouchMarker.Total > 0 ? $"   Markers {TouchMarker.Touched}/{TouchMarker.Total}" : "";
            Zone zone = Zone.At(swimmer.transform.position);
            if (zone != null && zone.CellCount > 0)
                markers += $"   {zone.DisplayName} {zone.InfectedShare * 100f:0}% infected   Spike: {(docker != null ? docker.Spike.ToString() : "?")}";

            string text =
                $"<b>{mode}</b>   {swimmer.Velocity.magnitude:0.0} m/s   (yours {rel:0.0}, current {swimmer.Flow.magnitude:0.0}){markers}{rhythm}\n" +
                $"{controls}\n" +
                $"{mouse}   {(vesselSpawn != null ? "<b>F2</b> vessel  <b>F3</b> crawl course  <b>F4</b> breathing  <b>F6</b> infection room  " : "")}<b>F5</b> rhythm  <b>F7</b> last infected cell  <b>F8</b> immune cells {(immuneOff ? "off" : "on")}  <b>F9</b> next body stage (<b>Shift</b>: grow colonies)  {lungs}<b>F1</b> hide  <b>Shift+F1</b> call a fight\n{ride}";
            var box = new Rect(16, 16, Mathf.Min(980, Screen.width - 32), 96);
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 10, box.y + 6, box.width - 20, box.height - 12), text, style);
        }
    }
}
