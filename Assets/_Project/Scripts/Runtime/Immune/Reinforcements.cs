using System.Collections.Generic;
using Lysogenic.Infection;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// When a zone gets Alarmed, more immune cells arrive through its entrance. They leave again once
    /// the zone calms all the way down.
    /// </summary>
    [RequireComponent(typeof(Zone))]
    public sealed class Reinforcements : MonoBehaviour
    {
        [Tooltip("An inactive immune cell to copy. It's switched on at the entrance.")]
        [SerializeField] private ImmuneAgent template;
        [SerializeField] private Transform entrance;
        [SerializeField] private int count = 1;

        private readonly List<ImmuneAgent> arrived = new();
        private Zone zone;

        public int Arrived => arrived.Count;

        public void Configure(ImmuneAgent agentTemplate, Transform entryPoint, int howMany)
        {
            template = agentTemplate;
            entrance = entryPoint;
            count = howMany;
        }

        private void Awake() => zone = GetComponent<Zone>();

        private void Update()
        {
            if (template == null || entrance == null) return;
            if (zone.AlertLevel == AlertLevel.Alarmed && arrived.Count == 0)
            {
                for (int i = 0; i < count; i++)
                {
                    ImmuneAgent a = Instantiate(template, entrance.position + Random.insideUnitSphere, entrance.rotation, transform);
                    a.name = template.name.Replace("(template)", "").Trim() + " (reinforcement)";
                    a.gameObject.SetActive(true);
                    arrived.Add(a);
                }
            }
            else if (zone.AlertLevel == AlertLevel.Calm && zone.Alert <= 0.05f && arrived.Count > 0)
            {
                foreach (ImmuneAgent a in arrived) if (a != null) Destroy(a.gameObject);
                arrived.Clear();
            }
        }
    }
}
