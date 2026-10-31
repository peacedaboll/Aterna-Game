using UnityEngine;

public class PlayerEquipment : MonoBehaviour
{
    public enum EquippedItem { Sword, GrappleHook, Gun }

    [Header("State")]
    public bool hasGrappleHook = false;
    public bool hasGun = false; // Появилась ли пушка
    public EquippedItem currentItem = EquippedItem.Sword;

    public void UnlockGrappleHook()
    {
        hasGrappleHook = true;
        currentItem = EquippedItem.GrappleHook;
    }

    public void UnlockGun()
    {
        hasGun = true;
        currentItem = EquippedItem.Gun;
    }

    private void Update()
    {
        // Переключение на Меч
        if (Input.GetKeyDown(KeyCode.Alpha1))
            currentItem = EquippedItem.Sword;

        // Переключение на Крюк (если он есть)
        if (Input.GetKeyDown(KeyCode.Alpha2) && hasGrappleHook)
            currentItem = EquippedItem.GrappleHook;

        // Переключение на Пушку (если она есть)
        if (Input.GetKeyDown(KeyCode.Alpha3) && hasGun)
            currentItem = EquippedItem.Gun;
    }
}