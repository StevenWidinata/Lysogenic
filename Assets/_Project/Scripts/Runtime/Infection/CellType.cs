using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>A kind of host cell: its receptor, how hard it is to dock with, and its encyclopedia entry.</summary>
    [CreateAssetMenu(fileName = "CellType", menuName = "Lysogenic/Cell Type")]
    public sealed class CellType : ScriptableObject
    {
        public string displayName = "Cell";
        public ReceptorShape receptor = ReceptorShape.Wedge;

        [Header("Docking")]
        [Tooltip("How far the receptor swings back and forth while you dock, degrees.")]
        public float wobbleAmplitude = 18f;
        [Tooltip("How fast it swings, radians per second.")]
        public float wobbleSpeed = 1.2f;
        [Tooltip("Sudden twist on every heartbeat, degrees.")]
        public float beatKick = 10f;
        [Tooltip("How close your spike's angle must be to count as fitting, degrees either way.")]
        public float fitTolerance = 11f;
        [Tooltip("Seconds of fitting needed to get in.")]
        public float lockTime = 1.1f;
        [Tooltip("Seconds before the cell throws you off, if you fit the whole time. Misfitting runs it down faster.")]
        public float suspicionTime = 7f;
        [Tooltip("Virions that must dock at once to get in. Above 1, you need copies from the swarm.")]
        [Min(1)] public int virionsNeeded = 1;
        [Tooltip("A heart cell (25.2): line the spike up, then press Dock on three heartbeats.")]
        public bool dockOnBeat;
        [Tooltip("A stomach cell (26.2): looser the closer the acid is below it, clamped shut once it's covered.")]
        public bool loosenedByAcid;
        [Tooltip("A kidney cell (29.2): the size it wants you first, and halfway through the lock the other one. Usual: it doesn't care.")]
        public World.Size opensTo;
        [Tooltip("A neuron (30.2): the gaps in its firing pattern, 's' quick and 'l' long. Copy it to get in. Empty: not a neuron.")]
        public string firing = "";

        [Header("Encyclopedia")]
        public EncyclopediaEntry entry = new();
    }
}
