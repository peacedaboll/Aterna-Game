using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aterna.Arama
{
    public static class AramaProgress
    {
        public const string SaveKey = "Aterna.Progress.Arama.v1";
        public const string Hook = "arama.grapple";
        public const string HunterCache = "arama.hunter-cache";
        public const string Seal = "arama.regent-seal";
        public const string CleaveRune = "arama.cleave-rune";
        [Serializable] public sealed class Data
        {
            public int version = 4;
            public bool bossDefeated, completed, shortcutOpen, rootStepSeen;
            public bool finalBossDefeated;
            public int experience;
            public List<string> experienceSources = new List<string>();
            public List<string> cleansedNodes = new List<string>();
            public int checkpoint = -1;
            public string checkpointKey = "";
            public string equippedItem = "Sword";
            public List<string> items = new List<string>();
            public List<string> foundSecrets;
            public List<string> rooms = new List<string>();
        }
        private static Data data;
        public static event Action Changed;
        private static Data Current
        {
            get
            {
                if (data != null) return data;
                try { data = JsonUtility.FromJson<Data>(CampaignSaveJournal.Read(SaveKey, CampaignSaveJournal.ValidArama)); }
                catch (Exception) { data = null; }
                if (data == null || data.version < 1 || data.version > 4) data = new Data();
                if (string.IsNullOrEmpty(data.checkpointKey) && data.checkpoint >= 0)
                    data.checkpointKey = LegacyCheckpointKey(data.checkpoint);
                if (data.items == null) data.items = new List<string>();
                // Existing players keep their learned cleave. New saves find its rune.
                if(data.version<3&&data.items.Contains(Hook)&&!data.items.Contains(CleaveRune))data.items.Add(CleaveRune);
                if(data.version<4){data.bossDefeated|=data.completed;data.completed=false;data.finalBossDefeated=false;if(data.bossDefeated){data.experience=25;data.experienceSources=new List<string>{"boss.regent"};}}
                data.version = 4;
                if(data.experienceSources==null)data.experienceSources=new List<string>();
                if(data.cleansedNodes==null)data.cleansedNodes=new List<string>();
                if (data.rooms == null) data.rooms = new List<string>();
                if(data.foundSecrets==null){data.foundSecrets=new List<string>();foreach(var id in new[]{HunterCache,Seal,RootReward.SeedCore,AramaDawnMemory.Item})if(data.items.Contains(id))data.foundSecrets.Add(id);if(data.items.Contains(RootReward.MossHeart)&&!CampaignProgress.TrainingCompleted)data.foundSecrets.Add(RootReward.MossHeart);}
                return data;
            }
        }
        public static bool Completed => Current.completed;
        public static bool BossDefeated => Current.bossDefeated;
        public static bool FinalBossDefeated => Current.finalBossDefeated;
        public static int Experience => Current.experience;
        public static int MasteryLevel => Experience>=50?3:Experience>=20?2:1;
        public static bool DashUnlocked => Experience>=20;
        public static bool DoubleJumpUnlocked => FinalBossDefeated;
        public static int CleansedNodes => Current.cleansedNodes.Count;
        public static bool HasNode(string id)=>Current.cleansedNodes.Contains(id);
        public static bool CleanseNode(string id){if(!BossDefeated||(id!="west"&&id!="crown"&&id!="heart")||HasNode(id))return false;Current.cleansedNodes.Add(id);Save();return true;}
        public static bool AwardExperience(string source,int amount){if(string.IsNullOrEmpty(source)||amount<=0||Current.experienceSources.Contains(source))return false;Current.experienceSources.Add(source);Current.experience+=amount;Save();return true;}
        public static bool DefeatFinalBoss(){if(!BossDefeated||CleansedNodes<3)return false;if(!FinalBossDefeated){Current.finalBossDefeated=true;AwardExperience("boss.mother",75);}return true;}
        public static bool ShortcutOpen => Current.shortcutOpen;
        public static int Checkpoint => Current.checkpoint;
        public static string CheckpointKey => Current.checkpointKey;
        public static string SavedEquipment => Current.equippedItem ?? "Sword";
        public static void SetEquipment(string id) { if(Current.equippedItem!=id){Current.equippedItem=id;Save();} }
        public static bool RootStepUnlocked => BossDefeated;
        public static bool RootStepSeen => Current.rootStepSeen;
        public static void MarkRootStepSeen(){if(!Current.rootStepSeen){Current.rootStepSeen=true;Save();}}
        public static string LegacyCheckpointKey(int id)
        {
            string[] keys = { "entrance", "relic", "pendulum", "bridge", "bellwood", "regent", "aftermath" };
            return id >= 0 && id < keys.Length ? keys[id] : "checkpoint-" + id;
        }
        public static bool SecretFound(string id)=>Current.foundSecrets.Contains(id);
        public static void DiscoverSecret(string id){if(!SecretFound(id)){Current.foundSecrets.Add(id);Save();}}
        public static int ItemCount => Current.items.Count;
        public static bool Has(string id) => Current.items.Contains(id);
        public static bool Visited(string id) => Current.rooms.Contains(id);
        public static void Discover(string id) { if(!Visited(id)){ Current.rooms.Add(id); Save(); } }
        public static void Collect(string id) { if (!Has(id)) { Current.items.Add(id); Save(); } }
        public static void SetCheckpoint(int id) { SetCheckpoint(id, LegacyCheckpointKey(id)); }
        public static void SetCheckpoint(int id, string key) { if (Current.checkpointKey != key || Current.checkpoint != id) { Current.checkpoint = id; Current.checkpointKey = key; Save(); } }
        public static void OpenShortcut() { if (!Current.shortcutOpen) { Current.shortcutOpen = true; Save(); } }
        public static void DefeatBoss() { if (!Current.bossDefeated) { Current.bossDefeated = true; AwardExperience("boss.regent",25); } }
        public static bool Complete()
        {
            if (!FinalBossDefeated) return false;
            if (!Completed) { Current.completed = true; Save(); }
            return true;
        }
        private static void Save() { PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(Current)); PlayerPrefs.Save(); CampaignSaveJournal.Capture(); Changed?.Invoke(); }
        public static void Reload() { data = null; Changed?.Invoke(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetCache() { data = null; }
    }
}


