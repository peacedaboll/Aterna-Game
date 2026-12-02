using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaDawnMemory:MonoBehaviour
    {
        public const string Item="arama.dawn-memory";
        void Start(){if(AramaProgress.Has(Item))gameObject.SetActive(false);}
        void OnTriggerEnter2D(Collider2D other){var player=other.GetComponentInParent<PlayerController>();if(!player||player.IsControlLocked||player.GetComponent<Health>().IsDead||!AramaProgress.DoubleJumpUnlocked||AramaProgress.Has(Item))return;AramaProgress.DiscoverSecret(Item);AramaProgress.Collect(Item);AramaProgress.AwardExperience("secret.dawn",15);Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Upgrade);var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick("Воспоминание рассвета · 15 опыта.\nРосток открыл путь к воспоминанию.","Dawn memory · 15 XP.\nSprout revealed the path to this memory."));gameObject.SetActive(false);}
    }
}

