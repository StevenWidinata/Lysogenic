using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.World
{
    /// <summary>Anything that moves fluid: the tube's main current, a side jet, later a cough or a heartbeat.</summary>
    public interface IFlowSource
    {
        /// <summary>Fluid velocity at a world position, in m/s. Return false when the point is outside this source.</summary>
        bool TrySample(Vector3 position, out Vector3 flow);
    }

    /// <summary>A flow source whose strength can be turned up, down or reversed at runtime (by the heartbeat, a breath, a cough).</summary>
    public interface IScalableFlow
    {
        /// <summary>1 = normal, 0 = still, negative = reversed.</summary>
        float FlowMultiplier { get; set; }
    }

    /// <summary>Sums every active flow source. Swimmers ask it what the fluid around them is doing.</summary>
    public static class FlowField
    {
        private static readonly List<IFlowSource> Sources = new();

        // Domain reload is off in play mode, so static state has to be cleared by hand.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => Sources.Clear();

        public static void Register(IFlowSource source)
        {
            if (!Sources.Contains(source)) Sources.Add(source);
        }

        public static void Unregister(IFlowSource source) => Sources.Remove(source);

        public static Vector3 Sample(Vector3 position)
        {
            Vector3 sum = Vector3.zero;
            for (int i = 0; i < Sources.Count; i++)
                if (Sources[i].TrySample(position, out Vector3 f)) sum += f;
            return sum;
        }
    }
}
