using System;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// Something loud happened. Immune agents within <see cref="Radius"/> go to look; the zone it happened in
    /// gets <see cref="Alert"/> added to its alert meter.
    /// </summary>
    public readonly struct Noise
    {
        public readonly Vector3 Position;
        public readonly float Radius;
        public readonly float Alert;

        public Noise(Vector3 position, float radius, float alert)
        {
            Position = position;
            Radius = radius;
            Alert = alert;
        }
    }

    public static class NoiseEvents
    {
        public static event Action<Noise> Heard;

        // Tuned together: a burst carries across most of a room and spikes the alert; a cell's alarm is a quieter ping.
        public static readonly (float radius, float alert) Burst = (28f, 0.3f);
        public static readonly (float radius, float alert) CellAlarm = (14f, 0.06f);
        public static readonly (float radius, float alert) Rejected = (16f, 0.12f);
        // A fight is noisy: a ram that lands is heard nearby, a popped immune cell further off.
        public static readonly (float radius, float alert) Rammed = (10f, 0.04f);
        public static readonly (float radius, float alert) Popped = (16f, 0.08f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Heard = null;

        public static void Emit(Vector3 position, (float radius, float alert) kind) => Emit(new Noise(position, kind.radius, kind.alert));

        public static void Emit(Noise noise) => Heard?.Invoke(noise);
    }
}
