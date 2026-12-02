using UnityEngine;
using Aterna.Arama;
public sealed class CleaveRunePickup:MonoBehaviour
{
    void Start(){if(AramaProgress.Has(AramaProgress.CleaveRune))gameObject.SetActive(false);}
    void OnTriggerEnter2D(Collider2D hit){var p=hit.GetComponentInParent<PlayerController>();if(!p||p.IsControlLocked)return;AramaProgress.Collect(AramaProgress.CleaveRune);var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick("Терновый размах найден · R\nРазрушает сухие заросли. Цена: 1 сосредоточение.","Thorn cleave discovered · R\nBreaks dry brambles. Cost: 1 focus."));Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Upgrade);gameObject.SetActive(false);}
}
