using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaBossGate : MonoBehaviour
    {
        private void OnEnable() { AramaProgress.Changed += Refresh; Refresh(); }
        private void OnDisable() { AramaProgress.Changed -= Refresh; }
        private void Refresh()
        {
            bool closed = !AramaProgress.BossDefeated;
            foreach (var shape in GetComponentsInChildren<Collider2D>()) shape.enabled = closed;
            foreach (var art in GetComponentsInChildren<SpriteRenderer>()) art.enabled = closed;
        }
    }
}
