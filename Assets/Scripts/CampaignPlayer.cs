using UnityEngine;
using Aterna.Arama;

// Marks a campaign player outside Arama without restoring Arama's scene checkpoint.
public sealed class CampaignPlayer : MonoBehaviour
{
    public static bool HasProgress(GameObject owner) => owner.GetComponent<AramaRestoreProgress>() || owner.GetComponent<CampaignPlayer>();
    void Start()
    {
        var equipment = GetComponent<PlayerEquipment>();
        equipment.hasGrappleHook = AramaProgress.Has(AramaProgress.Hook);
        equipment.hasGun = AramaProgress.Has(AramaProgress.HunterCache);
        if (System.Enum.TryParse(AramaProgress.SavedEquipment, out PlayerEquipment.EquippedItem item)) equipment.TryEquip(item, item==PlayerEquipment.EquippedItem.Sword&&Aterna.Batava.BatavaProgress.Current.spearEquipped);
    }
}

