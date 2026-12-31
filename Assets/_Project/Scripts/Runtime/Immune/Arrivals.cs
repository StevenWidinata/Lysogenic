using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>Copies an immune cell a zone already has and puts the copy in, for ambushes and for playtests.</summary>
    public static class Arrivals
    {
        /// <summary>
        /// A fresh copy of <paramref name="like"/> on the way from <paramref name="from"/> by <paramref name="off"/>, short
        /// of any wall in between, looking back at <paramref name="from"/>.
        /// </summary>
        public static T Copy<T>(T like, Vector3 from, Vector3 off, string name) where T : ImmuneAgent
        {
            float far = off.magnitude;
            Vector3 way = far > 1e-3f ? off / far : Vector3.forward;
            far = Room(from, way, far, like.BodyRadius);
            T one = Object.Instantiate(like, from + way * far, Quaternion.LookRotation(-way, Vector3.up), like.transform.parent);
            one.name = name;
            one.enabled = true;
            one.gameObject.SetActive(true);
            // Copied from one that was popped, dizzy or an elite: this one is fresh and ordinary.
            one.StartFresh();
            return one;
        }

        /// <summary>How far along <paramref name="way"/> a body this wide gets before a wall, at most <paramref name="far"/>.</summary>
        public static float Room(Vector3 from, Vector3 way, float far, float bodyRadius)
        {
            const float start = 1.2f;
            if (far <= start) return far;
            foreach (RaycastHit hit in Physics.SphereCastAll(from + way * start, bodyRadius, way, far - start, ~0, QueryTriggerInteraction.Ignore))
                if (hit.distance > 0f && hit.collider.GetComponentInParent<ImmuneAgent>() == null)
                    far = Mathf.Min(far, start + hit.distance - 0.1f);
            return far;
        }
    }
}
