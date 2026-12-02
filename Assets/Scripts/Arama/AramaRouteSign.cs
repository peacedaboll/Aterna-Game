using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaRouteSign : MonoBehaviour
    {
        public GameObject hint;
        void OnTriggerEnter2D(Collider2D other) { if(other.GetComponentInParent<PlayerController>()&&AramaProgress.BossDefeated)hint.SetActive(true); }
        void OnTriggerExit2D(Collider2D other) { if(other.GetComponentInParent<PlayerController>())hint.SetActive(false); }
        void OnDisable() { if(hint)hint.SetActive(false); }
    }
}
