using UnityEngine;

public class GrappleItemPickup : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            // 1. Включаем крюк в инвентаре игрока
            PlayerEquipment equipment = other.GetComponent<PlayerEquipment>();
            if (equipment != null)
                equipment.UnlockGrappleHook();

            // 2. Показываем уведомление (через PlayerHUD, который мы делали ранее)
            PlayerHUD hud = FindObjectOfType<PlayerHUD>();
            if (hud != null)
                hud.ShowLocalizedNotification("notification.hook");

            // 3. Удаляем предмет со сцены
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.Pickup); Destroy(gameObject);
        }
    }
}