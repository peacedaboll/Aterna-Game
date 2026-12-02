using UnityEngine;
namespace Aterna.Arama
{
    public sealed class RootReward : MonoBehaviour
    {
        public const string MossHeart="arama.moss-heart", SeedCore="arama.seed-core";
        public string itemId;
        void Start(){if(AramaProgress.SecretFound(itemId))gameObject.SetActive(false);}
        void OnTriggerEnter2D(Collider2D other){var player=other.GetComponentInParent<PlayerController>();if(!player||player.IsControlLocked||AramaProgress.SecretFound(itemId))return;bool owned=AramaProgress.Has(itemId);AramaProgress.DiscoverSecret(itemId);AramaProgress.Collect(itemId);Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Upgrade);var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(owned?RootwaysText.Pick("Тайник исследован","Secret discovered"):itemId==MossHeart?RootwaysText.Pick("Сердце мха: здоровье +2","Moss Heart: maximum health +2"):RootwaysText.Pick("Сердцевина: четвёртый заряд Побега. Рост зарядов медленнее.","Seed Core: a fourth Thornshoot charge. Charges regrow more slowly."));gameObject.SetActive(false);}
    }
}

