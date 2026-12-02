using UnityEngine;
using Aterna.Arama;
namespace Aterna.Batava
{
    public sealed class BatavaReservoirCache:MonoBehaviour
    {
        public const string Item="batava.reservoir-memory";
        void Start(){if(AramaProgress.Has(Item))gameObject.SetActive(false);}
        void OnTriggerEnter2D(Collider2D other)
        {
            var player=other.GetComponentInParent<PlayerController>();if(!player||player.IsControlLocked||player.GetComponent<Health>().IsDead||!BatavaProgress.Current.abbot||AramaProgress.Has(Item))return;
            AramaProgress.Collect(Item);AramaProgress.AwardExperience("batava.secret.reservoir",15);Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Upgrade);var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(BatavaProgress.Text("Память насосной · тайник открыт\n+15 опыта","Pump memory · cache discovered\n+15 experience"));gameObject.SetActive(false);
        }
    }
}
