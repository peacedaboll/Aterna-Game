using UnityEngine;

public class GunPickup : MonoBehaviour
{
    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Player"))
        {
            PlayerEquipment eq = other.GetComponent<PlayerEquipment>();
            if (eq != null) eq.UnlockGun();

            PlayerHUD hud = FindObjectOfType<PlayerHUD>();
            if (hud != null) hud.ShowNotification("¬ы получили Ёфирный Ѕластер!");

            Destroy(gameObject);
        }
    }
}