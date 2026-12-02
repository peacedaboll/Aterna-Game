using UnityEngine;
namespace Aterna.Batava
{
    // Spear shares the melee slot, but has separate reach, recovery and native drawings.
    [DefaultExecutionOrder(150)] public sealed class BatavaArms:MonoBehaviour
    {
        public bool SpearHeld{get;private set;}
        public bool Swimming{get;set;}
        void Start(){if(BatavaProgress.Current.spearEquipped&&GetComponent<PlayerEquipment>().currentItem==PlayerEquipment.EquippedItem.Sword)EquipSpear();}
        public bool EquipSpear(bool inventory=false){if(VesperPlayer.Selected)return false;if(!BatavaProgress.Current.spear||!inventory&&GetComponent<PlayerCombat>().HasAttackPose)return false;if(inventory){if(!InventoryUI.IsOpen||InventoryUI.Owner!=gameObject)return false;GetComponent<PlayerCombat>().CancelForEquipmentChange();}var equipment=GetComponent<PlayerEquipment>();bool ok=inventory?equipment.TryEquipFromInventory(PlayerEquipment.EquippedItem.Sword, true):equipment.TryEquip(PlayerEquipment.EquippedItem.Sword, true);if(ok){SpearHeld=true;BatavaProgress.Current.spearEquipped=true;BatavaProgress.Save();}return ok;}
        public void AcceptSwordSelection(){if(!SpearHeld)return;SpearHeld=false;BatavaProgress.Current.spearEquipped=false;BatavaProgress.Save();}
        public void Sword(bool inventory=false)
        {
            var ability=GetComponent<PlayerAbilities>();if(ability&&ability.IsBusy)return;
            if(!inventory&&GetComponent<PlayerCombat>().HasAttackPose)return;
            if(inventory)GetComponent<PlayerCombat>().CancelForEquipmentChange();
            var equipment=GetComponent<PlayerEquipment>();if(inventory)equipment.TryEquipFromInventory(PlayerEquipment.EquippedItem.Sword);else equipment.TryEquip(PlayerEquipment.EquippedItem.Sword);
        }        void Update(){if(Time.timeScale<=0)return;if(Input.GetKeyDown(KeyCode.Alpha4)||Input.GetKeyDown(KeyCode.Keypad4))EquipSpear();if(Input.GetKeyDown(KeyCode.Alpha1)||Input.GetKeyDown(KeyCode.Keypad1))Sword();if(GetComponent<PlayerEquipment>().currentItem!=PlayerEquipment.EquippedItem.Sword&&SpearHeld)AcceptSwordSelection();}
    }
}


