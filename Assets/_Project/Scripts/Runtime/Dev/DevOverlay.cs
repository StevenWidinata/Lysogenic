using Lysogenic.Movement;
using Lysogenic.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Lysogenic.Dev
{
    /// <summary>
    /// Prototype-only readout, control hints and teleports. F1 hides it, F2 jumps to the vessel, F3 to the crawl course.
    /// Replaced by the real HUD in Phase 17.
    /// </summary>
    public sealed class DevOverlay : MonoBehaviour
    {
        [SerializeField] private SwimController swimmer;
        [SerializeField] private CrawlController crawler;
        [SerializeField] private Transform vesselSpawn;
        [SerializeField] private Transform courseSpawn;
        private bool visible = true;
        private GUIStyle style;

        public void Configure(SwimController swim, CrawlController crawl, Transform vessel, Transform course)
        {
            swimmer = swim;
            crawler = crawl;
            vesselSpawn = vessel;
            courseSpawn = course;
        }

        private void Update()
        {
            Keyboard k = Keyboard.current;
            if (k == null) return;
            if (k.f1Key.wasPressedThisFrame) visible = !visible;
            if (k.f2Key.wasPressedThisFrame && vesselSpawn != null) swimmer.Teleport(vesselSpawn.position);
            if (k.f3Key.wasPressedThisFrame && courseSpawn != null) swimmer.Teleport(courseSpawn.position);
        }

        private void OnGUI()
        {
            if (!visible || swimmer == null) return;
            style ??= new GUIStyle(GUI.skin.label) { fontSize = 15, richText = true };

            bool crawling = crawler != null && crawler.IsCrawling;
            string mode = swimmer.Riding != null ? "Riding" : crawling ? "Crawling" : "Swimming";
            float rel = (swimmer.Velocity - swimmer.Flow).magnitude;
            string controls = crawling
                ? "<b>WASD</b> crawl   <b>Space</b> spring off   <b>Ctrl</b> let go"
                : "<b>WASD</b> swim   <b>Space</b>/<b>Ctrl</b> up/down   steer into a wall to grab on";
            string ride = swimmer.Riding != null ? "<b>E</b> or click to let go of the cell."
                : swimmer.NearbyRide != null ? "<b>E</b> or click to grab the red blood cell."
                : "";
            string mouse = Cursor.lockState == CursorLockMode.Locked ? "<b>Esc</b> frees the mouse" : "Click to steer with the mouse";
            string markers = TouchMarker.Total > 0 ? $"   Markers {TouchMarker.Touched}/{TouchMarker.Total}" : "";

            string text =
                $"<b>{mode}</b>   {swimmer.Velocity.magnitude:0.0} m/s   (yours {rel:0.0}, current {swimmer.Flow.magnitude:0.0}){markers}\n" +
                $"{controls}\n" +
                $"{mouse}   <b>F2</b> vessel   <b>F3</b> crawl course   <b>F1</b> hide\n{ride}";
            var box = new Rect(16, 16, 640, 96);
            GUI.color = new Color(0, 0, 0, 0.55f);
            GUI.DrawTexture(box, Texture2D.whiteTexture);
            GUI.color = Color.white;
            GUI.Label(new Rect(box.x + 10, box.y + 6, box.width - 20, box.height - 12), text, style);
        }
    }
}
