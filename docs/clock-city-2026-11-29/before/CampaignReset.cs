using UnityEngine;
using Aterna.Arama;
using Aterna.Batava;

// Only campaign keys are removed; graphics, language and volume are independent.
public static class CampaignReset
{
    public static void ClearProgress()
    {
        CampaignSaveJournal.Clear();
        PlayerPrefs.DeleteKey(AramaProgress.SaveKey);
        PlayerPrefs.DeleteKey(BatavaProgress.Key);
        PlayerPrefs.DeleteKey(CampaignProgress.TrainingKey);
        PlayerPrefs.DeleteKey(CharacterSelection.Key);
        PlayerPrefs.Save();
        AramaProgress.Reload();
        BatavaProgress.Reload();
    }
}

