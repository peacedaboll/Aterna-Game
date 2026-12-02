using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaMapStatus : MonoBehaviour
    {
        public GameObject completedBadge;
        private void OnEnable() { AramaProgress.Changed += Refresh; Refresh(); }
        private void OnDisable() { AramaProgress.Changed -= Refresh; }
        private void Refresh() { if (completedBadge) completedBadge.SetActive(AramaProgress.Completed); }
    }
}
