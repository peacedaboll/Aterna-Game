using UnityEngine;
using Aterna.Arama;

// Existing Arama item/XP storage is the shared profile; chapter flags stay independent.
public static class CampaignProgress
{
    public const string TrainingKey="Aterna.Progress.Training.v1";
    public static bool TrainingCompleted=>PlayerPrefs.GetInt(TrainingKey,0)==1;
    public static void StoreOwnedEquipment(GameObject player)
    {
        if(!player||!CampaignPlayer.HasProgress(player))return;
        var gear=player.GetComponent<PlayerEquipment>();if(!gear)return;
        if(!VesperPlayer.Selected&&gear.hasGrappleHook)AramaProgress.Collect(AramaProgress.Hook);
        if(gear.hasGun)AramaProgress.Collect(AramaProgress.HunterCache);
        PlayerPrefs.Save();
    }
    public static void CompleteTraining(GameObject player)
    {
        var gear=player.GetComponent<PlayerEquipment>();
        if(!VesperPlayer.Selected&&gear&&gear.hasGrappleHook){AramaProgress.Collect(AramaProgress.Hook);AramaProgress.Collect(AramaProgress.CleaveRune);}
        if(gear&&gear.hasGun)AramaProgress.Collect(AramaProgress.HunterCache);
        var student=player.GetComponent<TrainingStudent>();if(student&&student.healingUnlocked)AramaProgress.Collect(LanternKeeper.Helped);
        var course=Object.FindObjectOfType<TrainingManager>();if(course&&course.OptionalKills>=2)AramaProgress.Collect(RootReward.MossHeart);
        AramaProgress.AwardExperience("training.complete",10);
        if(!CharacterSelection.HasSelection)CharacterSelection.SelectWanderer();PlayerPrefs.SetInt(TrainingKey,1);PlayerPrefs.Save();CampaignSaveJournal.Capture();
    }
}

