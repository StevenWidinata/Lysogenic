using System.Collections.Generic;
using Lysogenic.Immune;
using UnityEngine;

namespace Lysogenic.Dev
{
    /// <summary>
    /// For playtests (Shift+F1, Phase 33.3): a macrophage and two neutrophils swim in ahead of you, copied from the ones
    /// this organ already has (the lungs have no ordinary macrophage, only the boss). Calling again sends the last group away first. Never used by the game itself.
    /// </summary>
    public static class FightCall
    {
        private static readonly List<ImmuneAgent> called = new();

        /// <summary>The group called last (some may be popped or gone).</summary>
        public static IReadOnlyList<ImmuneAgent> Called => called;

        /// <summary>Returns how many came: 0 if this place has none to copy.</summary>
        public static int Call(Vector3 you, Vector3 ahead)
        {
            foreach (ImmuneAgent a in called) if (a != null) Object.Destroy(a.gameObject);
            called.Clear();
            ahead = ahead.sqrMagnitude > 1e-4f ? ahead.normalized : Vector3.forward;
            Vector3 side = Vector3.Cross(Vector3.up, ahead);
            side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
            Bring<Macrophage>(you, ahead * 8f);
            Bring<Neutrophil>(you, ahead * 7f + side * 3.5f);
            Bring<Neutrophil>(you, ahead * 7f - side * 3.5f);
            return called.Count;
        }

        private static void Bring<T>(Vector3 you, Vector3 off) where T : ImmuneAgent
        {
            T like = null;
            foreach (T a in Object.FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (!called.Contains(a)) { like = a; break; }
            if (like == null) return;
            // Short of any wall in the way.
            float far = off.magnitude;
            Vector3 way = off / far;
            foreach (RaycastHit hit in Physics.SphereCastAll(you + way * 1.2f, like.BodyRadius, way, far - 1.2f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.distance > 0f && hit.collider.GetComponentInParent<ImmuneAgent>() == null)
                    far = Mathf.Min(far, 1.2f + hit.distance - 0.1f);
            T one = Object.Instantiate(like, you + way * far, Quaternion.LookRotation(-way, Vector3.up), like.transform.parent);
            one.name = $"{typeof(T).Name} (called)";
            one.enabled = true;
            one.gameObject.SetActive(true);
            called.Add(one);
        }
    }
}
