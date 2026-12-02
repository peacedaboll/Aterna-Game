using System;
using UnityEngine;
using Aterna.Arama;

[CreateAssetMenu(menuName = "Aterna/Inventory catalog")]
public sealed class InventoryCatalog : ScriptableObject
{
    public enum Category { Equipment, Abilities, Relics }
    [Serializable]
    public sealed class Entry
    {
        public string id, rune, russianName, englishName;
        [TextArea] public string russianDescription, englishDescription, russianHint, englishHint;
        public Category category;
        public Sprite icon;
        public string Name => RootwaysText.Pick(russianName, englishName);
        public string Description => RootwaysText.Pick(russianDescription, englishDescription);
        public string Hint => RootwaysText.Pick(russianHint, englishHint);
    }
    public Entry[] entries;
    public static bool Unlocked(Entry entry, GameObject owner)
    {
        if(entry.id.StartsWith("vesper.secret."))return owner.GetComponent<VesperPlayer>()&&AramaProgress.Has(entry.id);if(entry.id.StartsWith("showcase."))return AramaProgress.Has(entry.id);
        if(owner.GetComponent<VesperPlayer>()){if(entry.id=="vesper-root-memory")return AramaProgress.Has("zero.root-memory");if(entry.id=="vesper-copper-memory")return AramaProgress.Has("zero.copper-memory");if(entry.id=="vesper-dial-memory")return AramaProgress.Has("zero.dial-memory");if(entry.id=="vesper-regulator")return AramaProgress.Has("city.counterweight-cache");if(entry.id=="vesper-hourglass")return AramaProgress.Has("city.hourglass");if(entry.id=="vesper-silver-thread")return AramaProgress.Has("city.silver-thread");if(entry.id=="vesper-retrograde")return AramaProgress.Has("city.retrograde");return entry.id=="sword"||entry.id.StartsWith("vesper-");}
        var equipment = owner.GetComponent<PlayerEquipment>();
        bool arama = CampaignPlayer.HasProgress(owner);
        switch (entry.id)
        {
            case "sword": return true;
            case "vesper-eclipse": return owner.GetComponent<VesperPlayer>();
            case "hook": return equipment && equipment.hasGrappleHook;
            case "cleave": return owner.GetComponent<PlayerAbilities>() && owner.GetComponent<PlayerAbilities>().HeavyUnlocked;
            case "thornshoot": return equipment && equipment.hasGun;
            case "restore": return owner.GetComponent<PlayerAbilities>() && owner.GetComponent<PlayerAbilities>().HealUnlocked;
            case "rootstep": return arama && AramaProgress.RootStepUnlocked;
            case "rootdash": return arama && AramaProgress.DashUnlocked;
            case "livingmoss": return arama && AramaProgress.MasteryLevel>=3;
            case "sprout": return arama && AramaProgress.DoubleJumpUnlocked;
            case "tidememory": return arama && Aterna.Batava.BatavaProgress.Current.memory;
            case "copperspear": return arama && Aterna.Batava.BatavaProgress.Current.spear;
            case "tideanchor": return arama && Aterna.Batava.BatavaProgress.Current.ferryman;
            case "dive": return arama && Aterna.Batava.BatavaProgress.Current.abbot;
            default: return arama && AramaProgress.Has(entry.id);
        }
    }
}

