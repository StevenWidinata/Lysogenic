using Lysogenic.Core;
using Lysogenic.Progression;
using Lysogenic.World;
using UnityEngine;

namespace Lysogenic.Game
{
    /// <summary>
    /// The statue at a resting cell (Phase 37): your germ carved in stone on a plinth, so a checkpoint can be seen from
    /// across the chamber. Resting there wakes it: it turns mint with a beam of light over it, and the map can take you to
    /// it. Made when a zone loads, so old saves and scenes have them too. It's only a look: nothing collides with it.
    /// </summary>
    public sealed class Statue : MonoBehaviour
    {
        private const float Scale = 1.15f;

        private RestingCell cell;
        private Renderer[] body;
        private Material stone, awake;
        private GameObject beam;
        private bool shown;

        public RestingCell Cell => cell;
        public bool IsAwake => shown;

        /// <summary>Puts one at <paramref name="at"/>, unless it has one. <paramref name="model"/> is the player's own visual.</summary>
        public static Statue Create(RestingCell at, MutationLook model, Material stone, Material awake, Material light)
        {
            if (at == null || at.Door == null || at.GetComponentInChildren<Statue>() != null) return null;
            var go = new GameObject("Statue");
            // Asleep until it's finished, so none of the germ's own scripts ever starts on it.
            go.SetActive(false);
            go.transform.SetParent(at.transform, false);
            Place(at, out Vector3 foot, out Quaternion turn);
            go.transform.SetPositionAndRotation(foot, turn);
            var s = go.AddComponent<Statue>();
            s.cell = at;
            s.stone = stone;
            s.awake = awake;

            Block("Plinth", go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.18f, 0f), new Vector3(1.5f, 0.18f, 1.5f));
            Block("Plinth Top", go.transform, PrimitiveType.Cylinder, new Vector3(0f, 0.46f, 0f), new Vector3(1.1f, 0.1f, 1.1f));
            if (model != null)
            {
                // Only the shapes: no scripts, so no face that follows you about, and nothing takes it for a copy of you.
                GameObject clone = Instantiate(model.gameObject, go.transform);
                clone.name = "Figure";
                MonoBehaviour[] scripts = clone.GetComponentsInChildren<MonoBehaviour>(true);
                for (int i = scripts.Length - 1; i >= 0; i--) DestroyImmediate(scripts[i]);
                foreach (Collider c in clone.GetComponentsInChildren<Collider>(true)) Destroy(c);
                // Carved from the germ, not from what it's wearing today.
                Transform hat = clone.transform.Find(Species.AccessoryLook.PartName);
                if (hat != null) DestroyImmediate(hat.gameObject);
                foreach (Renderer r in clone.GetComponentsInChildren<Renderer>(true)) r.enabled = true;
                clone.transform.SetLocalPositionAndRotation(new Vector3(0f, 0.56f + 0.62f * Scale, 0f), Quaternion.identity);
                clone.transform.localScale = Vector3.one * Scale;
            }
            s.beam = Block("Light", go.transform, PrimitiveType.Cylinder, new Vector3(0f, 2.6f, 0f), new Vector3(0.9f, 2.4f, 0.9f));
            s.beam.GetComponent<Renderer>().sharedMaterial = light;
            s.body = System.Array.FindAll(go.GetComponentsInChildren<Renderer>(true), r => r.gameObject != s.beam);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            s.Show(at.IsLit);
            go.SetActive(true);
            return s;
        }

        /// <summary>
        /// Where it stands: beside a resting cell in a floor, on a ledge over the door of one in a wall. Upright, and looking
        /// into the chamber.
        /// </summary>
        public static void Place(RestingCell at, out Vector3 foot, out Quaternion turn)
        {
            Vector3 door = at.Door.position, facing = at.Door.forward;
            Vector3 flat = Vector3.ProjectOnPlane(facing, Vector3.up);
            Vector3 look = flat.sqrMagnitude > 0.02f ? flat.normalized : Vector3.ProjectOnPlane(at.transform.up, Vector3.up).normalized;
            turn = Quaternion.LookRotation(look, Vector3.up);
            if (facing.y > 0.6f)
            {
                // The side the floor is flattest on: try all round and take the lowest ground.
                foot = door + turn * Vector3.right * 2.4f;
                float best = float.MaxValue;
                for (int i = 0; i < 8; i++)
                {
                    Vector3 out2 = Quaternion.AngleAxis(i * 45f, Vector3.up) * look * 2.4f;
                    if (!Physics.Raycast(door + Vector3.up * 2.5f + out2, Vector3.down, out RaycastHit hit, 8f, ~0, QueryTriggerInteraction.Ignore)) continue;
                    if (hit.collider.GetComponentInParent<CrawlSurface>() == null || hit.point.y >= best) continue;
                    best = hit.point.y;
                    foot = hit.point;
                }
                foot += Vector3.down * 0.1f;
                return;
            }
            foot = at.transform.position + Vector3.up * 1.3f + look * 1.2f;
        }

        private static GameObject Block(string name, Transform parent, PrimitiveType type, Vector3 at, Vector3 size)
        {
            GameObject g = GameObject.CreatePrimitive(type);
            g.name = name;
            Destroy(g.GetComponent<Collider>());
            g.transform.SetParent(parent, false);
            g.transform.localPosition = at;
            g.transform.localScale = size;
            return g;
        }

        private void Update()
        {
            if (cell != null && cell.IsLit != shown) Show(cell.IsLit);
        }

        private void Show(bool lit)
        {
            shown = lit;
            Material m = lit ? awake : stone;
            foreach (Renderer r in body)
            {
                if (r == null) continue;
                var all = new Material[r.sharedMaterials.Length];
                for (int i = 0; i < all.Length; i++) all[i] = m;
                r.sharedMaterials = all;
            }
            if (beam != null) beam.SetActive(lit);
        }
    }
}
