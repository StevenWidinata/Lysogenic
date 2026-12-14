using UnityEngine;

namespace Lysogenic.Infection
{
    /// <summary>
    /// Shows the spike you're wearing as a shape on its tip: wedge, block or star. With colours set, each shape also has
    /// its own colour (coral wedge, violet block, gold star), so the shape and the colour both say which key it is.
    /// </summary>
    public sealed class SpikeLook : MonoBehaviour
    {
        [SerializeField] private DockingController docker;
        [SerializeField] private MeshFilter tip;
        [SerializeField] private Mesh wedge, block, star;
        [SerializeField] private Material wedgeColour, blockColour, starColour;

        public void Configure(DockingController owner, MeshFilter tipFilter, Mesh wedgeMesh, Mesh blockMesh, Mesh starMesh)
        {
            docker = owner;
            tip = tipFilter;
            wedge = wedgeMesh;
            block = blockMesh;
            star = starMesh;
        }

        /// <summary>A colour per shape. Leave out to keep the tip's own material.</summary>
        public void Colour(Material wedgeMaterial, Material blockMaterial, Material starMaterial)
        {
            wedgeColour = wedgeMaterial;
            blockColour = blockMaterial;
            starColour = starMaterial;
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
            Material colour = shape switch
            {
                ReceptorShape.Block => blockColour,
                ReceptorShape.Star => starColour,
                _ => wedgeColour,
            };
            if (colour != null && tip.TryGetComponent(out MeshRenderer r)) r.sharedMaterial = colour;
        }
    }
}
