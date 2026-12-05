using System.Collections.Generic;
using UnityEngine;

namespace Lysogenic.Immune
{
    /// <summary>
    /// Immune cells that arrive in a zone once the body reaches a stage (T cells on their day), and stay.
    /// </summary>
    public sealed class StageArrivals : MonoBehaviour
    {
        [Tooltip("An inactive immune cell to copy.")]
        [SerializeField] private ImmuneAgent template;
        [SerializeField] private Transform entrance;
        [SerializeField] private BodyStage stage = BodyStage.TCells;
        [SerializeField] private int count = 1;

        private readonly List<ImmuneAgent> arrived = new();

        public int Arrived => arrived.Count;

        public void Configure(ImmuneAgent agentTemplate, Transform entryPoint, BodyStage atStage, int howMany)
        {
            template = agentTemplate;
            entrance = entryPoint;
            stage = atStage;
            count = howMany;
        }

        private void Update()
        {
            if (arrived.Count > 0 || template == null || entrance == null) return;
            BodyClock clock = BodyClock.Current;
            if (clock == null || clock.Stage < stage) return;
            for (int i = 0; i < count; i++)
            {
                ImmuneAgent a = Instantiate(template, entrance.position + Random.insideUnitSphere, entrance.rotation, transform);
                a.name = template.name.Replace("(template)", "").Trim() + $" {i + 1}";
                a.gameObject.SetActive(true);
                arrived.Add(a);
            }
        }
    }
}
