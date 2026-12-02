using System;
using System.Collections.Generic;
using UnityEngine;
using Aterna.Arama;
using Aterna.Batava;

public static class ClockProgress
{
    public const string Key="Aterna.Progress.CTown.v1",FinalKey="Aterna.Progress.ZeroHour.v1";
    [Serializable]public sealed class CityData
    {
        public int version=1,checkpoint,phase;
        public bool marshal,widow,completed;
        public int[] hands=new int[3];
        public List<string> dials=new List<string>(),rooms=new List<string>();
    }
    [Serializable]public sealed class FinalData{public int version=2,checkpoint;public bool revealSeen,bossDefeated,completed,convergence;public List<int> trials=new List<int>(),legacyTrials=new List<int>(),prepared=new List<int>();}
    static CityData city;static FinalData final;
    public static CityData City{get{if(city==null){var raw=CampaignSaveJournal.Read(Key,Valid);city=Valid(raw)?JsonUtility.FromJson<CityData>(raw):new CityData();if(city.dials==null)city.dials=new List<string>();if(city.hands==null)city.hands=new int[3];if(city.rooms==null)city.rooms=new List<string>();if(city.rooms.Count==0){if(city.dials.Count>0)city.rooms.AddRange(new[]{"entry","market"});if(city.marshal)city.rooms.AddRange(new[]{"marshal","square"});if(city.dials.Contains("roof"))city.rooms.Add("roofs");if(city.dials.Contains("crypt"))city.rooms.Add("crypt");if(city.widow)city.rooms.Add("cathedral");if(city.completed)city.rooms.Add("exit");}}return city;}}
    public static FinalData Finale{get{if(final==null){var raw=CampaignSaveJournal.Read(FinalKey,ValidFinal);final=ValidFinal(raw)?JsonUtility.FromJson<FinalData>(raw):new FinalData();if(final.trials==null)final.trials=new List<int>();if(final.prepared==null)final.prepared=new List<int>();if(final.legacyTrials==null)final.legacyTrials=new List<int>();if(final.version==1){final.legacyTrials=new List<int>(final.trials);final.trials.Clear();final.prepared.Clear();final.version=2;final.checkpoint=0;final.bossDefeated=final.completed=final.convergence=false;SaveFinal();}}return final;}}
    public static bool Valid(string json){try{if(string.IsNullOrEmpty(json)||!json.Contains("\"version\""))return false;var d=JsonUtility.FromJson<CityData>(json);if(d==null||d.version!=1||d.phase<0||d.phase>1||d.checkpoint<0||d.checkpoint>2)return false;if(d.hands!=null&&(d.hands.Length!=3||Array.Exists(d.hands,v=>v<0||v>3)))return false;return d.dials==null||d.dials.Count<=3&&new HashSet<string>(d.dials).Count==d.dials.Count&&!d.dials.Exists(v=>v!="market"&&v!="roof"&&v!="crypt");}catch{return false;}}
    public static bool ValidFinal(string json){try{if(string.IsNullOrEmpty(json)||!json.Contains("\"version\""))return false;var d=JsonUtility.FromJson<FinalData>(json);return d!=null&&(d.version==1||d.version==2)&&d.checkpoint>=0&&d.checkpoint<=2&&(!d.completed||d.bossDefeated)&&(d.prepared==null||d.prepared.Count<=3&&new HashSet<int>(d.prepared).Count==d.prepared.Count&&!d.prepared.Exists(v=>v<0||v>2))&&(d.legacyTrials==null||d.legacyTrials.Count<=3&&new HashSet<int>(d.legacyTrials).Count==d.legacyTrials.Count&&!d.legacyTrials.Exists(v=>v<0||v>2))&&(d.trials==null||d.trials.Count<=3&&new HashSet<int>(d.trials).Count==d.trials.Count&&!d.trials.Exists(v=>v<0||v>2));}catch{return false;}}
    public static bool FinaleUnlocked=>AramaProgress.Completed&&BatavaProgress.Current.completed&&City.completed;
    public static bool Calibrated=>City.hands[0]==3&&City.hands[1]==1&&City.hands[2]==2;
    public static bool GateOpen=>City.marshal&&City.dials.Contains("market")&&City.dials.Contains("roof")&&City.dials.Contains("crypt");
    public static void Save(){PlayerPrefs.SetString(Key,JsonUtility.ToJson(City));PlayerPrefs.Save();CampaignSaveJournal.Capture();}
    public static void SaveFinal(){PlayerPrefs.SetString(FinalKey,JsonUtility.ToJson(Finale));PlayerPrefs.Save();CampaignSaveJournal.Capture();}
    public static void Reload(){city=null;final=null;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void Reset(){Reload();}
    public static bool Dial(string id){if(id!="market"&&id!="roof"&&id!="crypt"||id=="crypt"&&!Calibrated||City.dials.Contains(id))return false;City.dials.Add(id);Save();AramaProgress.AwardExperience("city.dial."+id,10);return true;}
    public static void Rotate(int id){if(id<0||id>=3)return;City.hands[id]=(City.hands[id]+1)%4;Save();}
}
