using UnityEngine;

[DefaultExecutionOrder(-30)]
public class PlayerEquipment : MonoBehaviour
{
    public enum EquippedItem { Sword, GrappleHook, Gun }

    [Header("State")]
    public bool hasGrappleHook = false;
    public bool hasGun = false;
    public EquippedItem currentItem = EquippedItem.Sword;
    public int Revision { get; private set; }

    public void UnlockGrappleHook()
    {
        Revision++;
        hasGrappleHook = true;
        if(CampaignPlayer.HasProgress(gameObject))Aterna.Arama.AramaProgress.Collect(Aterna.Arama.AramaProgress.Hook);
        currentItem = EquippedItem.GrappleHook;
        SaveSelection();
    }

    public void UnlockGun()
    {
        Revision++;
        hasGun = true;
        if(CampaignPlayer.HasProgress(gameObject))Aterna.Arama.AramaProgress.Collect(Aterna.Arama.AramaProgress.HunterCache);
        currentItem = EquippedItem.Gun;
        SaveSelection();
    }

    public bool TryEquip(EquippedItem item, bool preserveSpear = false)
    {
        return Equip(item, false, preserveSpear);
    }

    public bool TryEquipFromInventory(EquippedItem item, bool preserveSpear = false)
    {
        return InventoryUI.IsOpen && InventoryUI.Owner == gameObject && Equip(item, true, preserveSpear);
    }

    private bool Equip(EquippedItem item, bool inventory, bool preserveSpear)
    {
        if(VesperPlayer.Selected){if(!inventory&&Time.timeScale<=0)return false;var vesper=GetComponent<VesperPlayer>();if(item==EquippedItem.Gun)return false;return vesper&&vesper.SelectChain(item==EquippedItem.GrappleHook);}
        var hp = GetComponent<Health>();
        var controller = GetComponent<PlayerController>();
        if ((!inventory && Time.timeScale <= 0f) || (hp && hp.IsDead) || (controller && controller.IsControlLocked) ||
            (GetComponent<PlayerAbilities>() && GetComponent<PlayerAbilities>().IsBusy)) return false;
        var arms=GetComponent<Aterna.Batava.BatavaArms>();if(!inventory&&!preserveSpear&&item==EquippedItem.Sword&&arms&&arms.SpearHeld&&GetComponent<PlayerCombat>().HasAttackPose)return false;
        if ((item == EquippedItem.GrappleHook && !hasGrappleHook) || (item == EquippedItem.Gun && !hasGun)) return false;
        if (currentItem != item) { Revision++; var grapple=GetComponent<PlayerGrapple>();if(grapple&&grapple.IsGrappling)grapple.StopGrapple(); Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.Equip, transform.position); }
        if(!preserveSpear) GetComponent<Aterna.Batava.BatavaArms>()?.AcceptSwordSelection();
        currentItem = item;
        SaveSelection();
        return true;
    }

    private void SaveSelection()
    {
        if(VesperPlayer.Selected)return;
        if(CampaignPlayer.HasProgress(gameObject)) Aterna.Arama.AramaProgress.SetEquipment(currentItem.ToString());
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1)) TryEquip(EquippedItem.Sword);
        if (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2)) TryEquip(EquippedItem.GrappleHook);
        if (Input.GetKeyDown(KeyCode.Alpha3) || Input.GetKeyDown(KeyCode.Keypad3)) TryEquip(EquippedItem.Gun);
    }
}



