using UnityEngine;

namespace Aterna.Arama
{
    public sealed class AramaShortcut : MonoBehaviour
    {
        public Collider2D gate;
        public SpriteRenderer gateVisual;
        public SpriteRenderer leverVisual;
        private bool nearby;
        public bool IsOpen { get; private set; }
        private void Start() { if (AramaProgress.ShortcutOpen) Open(); }

        private void OnTriggerEnter2D(Collider2D other) { if (other.CompareTag("Player")) nearby = true; }
        private void OnTriggerExit2D(Collider2D other) { if (other.CompareTag("Player")) nearby = false; }
        private void Update()
        {
            if (!nearby || Time.timeScale <= 0f || !Input.GetKeyDown(KeyCode.E)) return;
            var player = GameObject.FindGameObjectWithTag("Player");
            var health = player ? player.GetComponent<Health>() : null;
            if (health && !health.IsDead) Open();
        }
        public void Open()
        {
            if (IsOpen) return;
            if (!AramaProgress.ShortcutOpen) Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Gate, transform.position); IsOpen = true;
            AramaProgress.OpenShortcut();
            if (gate) gate.enabled = false;
            if (gateVisual) gateVisual.color = new Color(0.55f, 0.75f, 0.85f, 0.2f);
            if (leverVisual) leverVisual.color = new Color(0.35f, 1f, 0.85f);
        }
    }
}
