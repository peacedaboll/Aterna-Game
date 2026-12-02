using UnityEngine;

namespace Aterna.Arama
{
    public sealed class AramaCheckpoint : MonoBehaviour
    {
        public int checkpointId;
        public string stableId;
        public string PersistentId => string.IsNullOrEmpty(stableId) ? AramaProgress.LegacyCheckpointKey(checkpointId) : stableId;
        public Transform spawnPoint;
        public SpriteRenderer lantern;
        private void OnTriggerEnter2D(Collider2D other)
        {
            var traversal = other.GetComponentInParent<AramaTraversal>();
            if (!traversal || !traversal.CompareTag("Player")) return;
            if(!CampaignDifficulty.CheckpointAvailable(transform.position))return;
            var health = traversal.GetComponent<Health>();
            if (health && health.IsDead) return;
            if (AramaProgress.Checkpoint != checkpointId) Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Checkpoint); traversal.SetCheckpoint(spawnPoint.position);
            AramaProgress.SetCheckpoint(checkpointId, PersistentId);
            var abilities = traversal.GetComponent<PlayerAbilities>();
            if (abilities) abilities.RestAtLantern(PersistentId);
            if (lantern) lantern.color = new Color(0.55f, 1f, 0.95f);
        }
    }
}
