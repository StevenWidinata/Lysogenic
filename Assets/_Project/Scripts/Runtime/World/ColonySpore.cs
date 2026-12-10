using System;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>
    /// A blob of biofilm flying from a colony to a spot on the wall in a short arc (a mat's bud, or a Bloom spore).
    /// Where it lands a seedling colony grows. Grey box: a small sphere. It lives in the zone's scene, so a zone
    /// unloading takes it too (and it tells its colony it never landed).
    /// </summary>
    public sealed class ColonySpore : MonoBehaviour
    {
        /// <summary>Seconds in the air.</summary>
        public const float FlightTime = 0.8f;

        private Vector3 from, to;
        private float t;
        private Action<bool> done;

        /// <summary>
        /// Fly from <paramref name="start"/> to <paramref name="point"/>; <paramref name="finished"/> gets true when it
        /// lands, false if it's destroyed first.
        /// </summary>
        public static ColonySpore Launch(Vector3 start, Vector3 point, Vector3 wallNormal, Material look, Action<bool> finished)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "Colony Spore";
            Destroy(go.GetComponent<Collider>());
            go.transform.position = start;
            go.transform.localScale = Vector3.one * 0.3f;
            Infection.Zone z = Infection.Zone.At(point);
            if (z != null && go.scene != z.gameObject.scene) UnityEngine.SceneManagement.SceneManager.MoveGameObjectToScene(go, z.gameObject.scene);
            if (look != null) go.GetComponent<Renderer>().sharedMaterial = look;
            ColonySpore s = go.AddComponent<ColonySpore>();
            s.from = start;
            s.to = point + (wallNormal.sqrMagnitude > 1e-6f ? wallNormal.normalized : Vector3.up) * 0.1f;
            s.done = finished;
            return s;
        }

        private void Update()
        {
            t += Time.deltaTime / FlightTime;
            float k = Mathf.Clamp01(t);
            // A little hop up out of the colony's way.
            float lift = Mathf.Sin(k * Mathf.PI) * Mathf.Min(2.5f, Vector3.Distance(from, to) * 0.3f);
            transform.position = Vector3.Lerp(from, to, k) + Vector3.up * lift;
            if (t < 1f) return;
            Action<bool> d = done;
            done = null;
            d?.Invoke(true);
            Destroy(gameObject);
        }

        private void OnDestroy()
        {
            Action<bool> d = done;
            done = null;
            d?.Invoke(false);
        }
    }
}
