#if UNITY_EDITOR
using UnityEngine;
namespace Aterna.Arama
{
    // Kept for existing Editor references; the current check also covers persistence and ending.
    public sealed class AramaLevelRuntimeCheck : MonoBehaviour
    {
        private void Start() { gameObject.AddComponent<AramaProgressChecks>(); Destroy(this); }
    }
}
#endif