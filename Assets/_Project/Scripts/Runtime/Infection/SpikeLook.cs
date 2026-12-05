using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>Shows the spike you're wearing as a small flat shape on its tip: wedge, block or star.</summary>
    public sealed class SpikeLook : MonoBehaviour
    {
        [SerializeField] private DockingController docker;
        [SerializeField] private MeshFilter tip;
        [SerializeField] private Mesh wedge, block, star;

        public void Configure(DockingController owner, MeshFilter tipFilter, Mesh wedgeMesh, Mesh blockMesh, Mesh starMesh)
        {
            docker = owner;
            tip = tipFilter;
            wedge = wedgeMesh;
            block = blockMesh;
            star = starMesh;
        }

        private void OnEnable()
        {
            if (docker == null) return;
            docker.SpikeChanged += Show;
            Show(docker.Spike);
        }

        private void OnDisable()
        {
            if (docker != null) docker.SpikeChanged -= Show;
        }

        private void Show(ReceptorShape shape)
        {
            if (tip == null) return;
            tip.sharedMesh = shape switch
            {
                ReceptorShape.Block => block,
                ReceptorShape.Star => star,
                _ => wedge,
            };
        }
    }
}
