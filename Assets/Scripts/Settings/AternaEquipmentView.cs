using TMPro;
using UnityEngine;

public sealed class AternaEquipmentView : MonoBehaviour
{
    public TMP_Text sword, hook, gun;
    private PlayerEquipment equipment;
    private void OnEnable() { equipment=FindObjectOfType<PlayerEquipment>(); Refresh(); }
    private void Update() { Refresh(); }
    private void Refresh()
    {
        if(sword) sword.text=AternaLocalization.Get("equipment.sword")+"\n"+AternaLocalization.Get("equipment.available");
        if(hook) hook.text=AternaLocalization.Get("equipment.hook")+"\n"+AternaLocalization.Get(equipment && equipment.hasGrappleHook?"equipment.available":"equipment.locked");
        if(gun) gun.text=AternaLocalization.Get("equipment.gun")+"\n"+AternaLocalization.Get(equipment && equipment.hasGun?"equipment.available":"equipment.locked");
    }
}