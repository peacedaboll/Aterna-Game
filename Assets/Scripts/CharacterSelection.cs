using UnityEngine;

public static class CharacterSelection
{
    public const string Key = "Aterna.Character.Selected.v1";
    public const string SecondCycleKey = "Aterna.Vesper.SecondCycle.v1";
    public static bool VesperUnlocked=>Aterna.Batava.BatavaProgress.Current.vesperSpared;
    public static bool VesperSecondCycleUnlocked=>PlayerPrefs.GetInt(SecondCycleKey,0)==1;
    public static bool IsVesper=>VesperUnlocked&&PlayerPrefs.GetString(Key,"")=="Vesper";
    public static bool SelectVesper(){if(!VesperUnlocked)return false;PlayerPrefs.SetString(Key,"Vesper");PlayerPrefs.Save();return true;}
    public static bool HasSelection
    {
        get
        {
            // Older builds did not save character choice; existing campaign progress proves it.
            if (!PlayerPrefs.HasKey(Key) && PlayerPrefs.HasKey(Aterna.Arama.AramaProgress.SaveKey) &&
                (Aterna.Arama.AramaProgress.ItemCount > 0 || Aterna.Arama.AramaProgress.Experience > 0)) SelectWanderer();
            return PlayerPrefs.GetString(Key, "") == "Wanderer"||IsVesper;
        }
    }
    public static string PlayDestination => HasSelection ? "Map" : "ChoiseCharacter";
    public static void SelectWanderer() { PlayerPrefs.SetString(Key, "Wanderer"); PlayerPrefs.Save(); }
}
