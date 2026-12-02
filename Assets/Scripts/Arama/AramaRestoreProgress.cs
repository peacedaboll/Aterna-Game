using System.Linq;
using UnityEngine;

namespace Aterna.Arama
{
    [DefaultExecutionOrder(100)]
    public sealed class AramaRestoreProgress : MonoBehaviour
    {
        private void Start()
        {
            var equipment = GetComponent<PlayerEquipment>();
            equipment.hasGrappleHook = AramaProgress.Has(AramaProgress.Hook);
            equipment.hasGun = AramaProgress.Has(AramaProgress.HunterCache);
            equipment.currentItem = PlayerEquipment.EquippedItem.Sword;
            if (System.Enum.TryParse(AramaProgress.SavedEquipment, out PlayerEquipment.EquippedItem saved) &&
                (saved == PlayerEquipment.EquippedItem.Sword || saved == PlayerEquipment.EquippedItem.GrappleHook && equipment.hasGrappleHook || saved == PlayerEquipment.EquippedItem.Gun && equipment.hasGun))
                equipment.currentItem = saved;
            var points = FindObjectsOfType<AramaCheckpoint>();
            var checkpoint = points.FirstOrDefault(c => c.PersistentId == AramaProgress.CheckpointKey);
            if (!checkpoint) checkpoint = points.FirstOrDefault(c => c.checkpointId == 0);
            if (!checkpoint) return;
            var traversal = GetComponent<AramaTraversal>();
            traversal.SetCheckpoint(checkpoint.spawnPoint.position);
            traversal.ReturnToCheckpoint();
        }
    }
}
