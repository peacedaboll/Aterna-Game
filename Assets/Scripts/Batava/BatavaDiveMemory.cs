using UnityEngine;
using Aterna.Arama;
namespace Aterna.Batava
{
    public sealed class BatavaDiveMemory:MonoBehaviour
    {
        void Start(){if(BatavaProgress.Current.memory)gameObject.SetActive(false);}
        void OnTriggerEnter2D(Collider2D other){var player=other.GetComponentInParent<PlayerController>();if(!player||player.GetComponent<Health>().IsDead||Time.timeScale<=0||!BatavaProgress.Current.abbot||BatavaProgress.Current.memory)return;BatavaProgress.Current.memory=true;BatavaProgress.Save();AramaProgress.AwardExperience("batava.return.tide-memory",15);var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(BatavaProgress.Text("Воспоминание прилива · +15 опыта","Tide memory · +15 experience"));gameObject.SetActive(false);}
    }
}
