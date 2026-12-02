using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;
public static class CampaignItemHints
{
    public static string For(InventoryCatalog.Entry entry,GameObject player)
    {
        string scene=SceneManager.GetActiveScene().name;
        if(scene=="Batava")
        {
            if(entry.id=="hook")return RootwaysText.Pick("Крюк лежит у резервуара, восточнее механика.","A hook lies by the reservoir, east of the mechanic.");
            if(entry.id=="restore")return RootwaysText.Pick("Поговори с механиком у насосной: E.","Speak to the mechanic at the pump hub: E.");
            if(entry.id=="cleave")return RootwaysText.Pick("Одолей Перевозчика на переправе.","Defeat the Ferryman at the crossing.");
        }
        return entry.Hint;
    }
}
