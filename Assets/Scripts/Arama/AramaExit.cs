using UnityEngine;

namespace Aterna.Arama
{
    public sealed class AramaExit : MonoBehaviour
    {
        public AramaEndUI ui;
        public GameObject hint;
        private bool near;
        private bool EndingReady=>AramaProgress.FinalBossDefeated&&(!ui.finalBoss||ui.finalBoss.DeathFinished);
        private void OnTriggerEnter2D(Collider2D other) { if (other.GetComponentInParent<PlayerController>()) near = true; }
        private void OnTriggerExit2D(Collider2D other) { if (other.GetComponentInParent<PlayerController>()) near = false; }
        private void Update()
        {
            if (hint) hint.SetActive(near && EndingReady && !ui.IsOpen && Time.timeScale > 0);
            if (near && !ui.IsOpen && Time.timeScale > 0 && Input.GetKeyDown(KeyCode.E)) Complete();
        }
        public void Complete()
        {
            if (!near || !EndingReady || Time.timeScale <= 0 || ui.IsOpen) return;
            var player = GameObject.FindGameObjectWithTag("Player");
            var health = player ? player.GetComponent<Health>() : null;
            if (!health || health.IsDead) return;
            if (AramaProgress.Complete())
            {
                if (hint) hint.SetActive(false);
                ui.ShowCompletion();
            }
        }
    }
}
