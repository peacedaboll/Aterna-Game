using UnityEngine;

namespace Aterna.Arama
{
    public sealed class AramaPersistentPickup : MonoBehaviour
    {
        public enum Kind { Hook, Gun, Seal }
        public Kind kind;
        public string itemId;
        private void Awake() { if (AramaProgress.Has(itemId)) gameObject.SetActive(false); }
        private void OnTriggerEnter2D(Collider2D other)
        {
            var equipment = other.GetComponentInParent<PlayerEquipment>();
            if (!equipment || !equipment.CompareTag("Player") || AramaProgress.Has(itemId)) return;
            var health = equipment.GetComponent<Health>();
            if (health && health.IsDead) return;
            if(kind!=Kind.Hook)AramaProgress.DiscoverSecret(itemId);
            AramaProgress.Collect(itemId); Aterna.Audio.AternaAudio.Play(kind == Kind.Seal ? Aterna.Audio.SoundCue.Upgrade : Aterna.Audio.SoundCue.Pickup);
            if (kind == Kind.Hook) equipment.UnlockGrappleHook();
            else if (kind == Kind.Gun) equipment.UnlockGun();
            var hud = FindObjectOfType<PlayerHUD>();
            if (hud) hud.ShowLocalizedNotification(kind == Kind.Hook ? "notification.hook" : kind == Kind.Gun ? "notification.gun" : "arama.seal");
            gameObject.SetActive(false);
        }
    }
}

