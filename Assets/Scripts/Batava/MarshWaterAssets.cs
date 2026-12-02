using UnityEngine;
namespace Aterna.Batava
{
    public sealed class MarshWaterAssets:ScriptableObject
    {
        public Sprite[] surface,splash,surge;
        public Texture2D depth;
        public Material bodyMaterial;
        public Material warningMaterial;
        public Material surfaceMaterial;
        static MarshWaterAssets cache;
        public static MarshWaterAssets Current=>cache?cache:cache=Resources.Load<MarshWaterAssets>("Batava/MarshWaterAssets");
    }
}
