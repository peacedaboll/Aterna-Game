using UnityEngine;
namespace Aterna.Arama
{
    // Inherited by child renderers; independent of the height of a ledge or decoration.
    public sealed class AramaRenderRegion : MonoBehaviour
    {
        public enum Area { Surface, Depths, DepthsRoof, Hidden, Shared }
        public Area area;
    }
}
