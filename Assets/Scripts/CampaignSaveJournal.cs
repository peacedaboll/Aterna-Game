using System;
using System.IO;
using UnityEngine;
using Aterna.Arama;
using Aterna.Batava;

// Recovery is independent from the active PlayerPrefs file. Editor test runs use a scratch path.
public static class CampaignSaveJournal
{
    [Serializable]sealed class Snapshot{public int version=1;public string arama,batava,ctown,zeroHour,character;public int training;}
    static string overridePath;
    public static string OverridePath{get=>overridePath;set{if(overridePath==value)return;overridePath=value;LastWritten=null;}}
    static string LastWritten;
    static string PathName=>OverridePath??System.IO.Path.Combine(Application.persistentDataPath,"campaign-recovery.json");
    static bool Enabled=>(!Application.isEditor&&!Array.Exists(Environment.GetCommandLineArgs(),a=>a.IndexOf("QA",StringComparison.OrdinalIgnoreCase)>=0))||OverridePath!=null;
    public static bool ValidArama(string json){if(string.IsNullOrEmpty(json)||!json.Contains("\"version\""))return false;try{var d=JsonUtility.FromJson<AramaProgress.Data>(json);return d!=null&&d.version>=1&&d.version<=4&&d.experience>=0;}catch{return false;}}
    public static bool ValidBatava(string json){if(string.IsNullOrEmpty(json)||!json.Contains("\"version\""))return false;try{var d=JsonUtility.FromJson<BatavaProgress.Data>(json);return d!=null&&d.version==1;}catch{return false;}}
    public static string Read(string key,Func<string,bool> valid)
    {
        if(!PlayerPrefs.HasKey(key))return "";string raw=PlayerPrefs.GetString(key,"");if(valid(raw)||!Enabled)return raw;
        foreach(var file in new[]{PathName,PathName+".previous"})try{if(!File.Exists(file))continue;var snapshot=JsonUtility.FromJson<Snapshot>(File.ReadAllText(file));if(snapshot==null||snapshot.version!=1)continue;var recovered=key==AramaProgress.SaveKey?snapshot.arama:key==BatavaProgress.Key?snapshot.batava:key==ClockProgress.Key?snapshot.ctown:key==ClockProgress.FinalKey?snapshot.zeroHour:null;if(!valid(recovered))continue;File.WriteAllText(PathName+".damaged-"+(key==AramaProgress.SaveKey?"arama":key==BatavaProgress.Key?"batava":key==ClockProgress.Key?"ctown":"zero-hour")+".txt",raw);PlayerPrefs.SetString(key,recovered);PlayerPrefs.Save();Debug.Log("Campaign progress recovered from journal.");return recovered;}catch(Exception e){Debug.LogWarning("Campaign recovery: "+e.Message);}
        try{File.WriteAllText(PathName+".damaged.txt",raw);}catch(IOException){}
        return raw;
    }
    public static void Capture()
    {
        if(!Enabled)return;
        var snapshot=new Snapshot{arama=PlayerPrefs.GetString(AramaProgress.SaveKey,""),batava=PlayerPrefs.GetString(BatavaProgress.Key,""),ctown=PlayerPrefs.GetString(ClockProgress.Key,""),zeroHour=PlayerPrefs.GetString(ClockProgress.FinalKey,""),character=PlayerPrefs.GetString(CharacterSelection.Key,""),training=PlayerPrefs.GetInt(CampaignProgress.TrainingKey,0)};
        if(!string.IsNullOrEmpty(snapshot.arama)&&!ValidArama(snapshot.arama)||!string.IsNullOrEmpty(snapshot.batava)&&!ValidBatava(snapshot.batava)||!string.IsNullOrEmpty(snapshot.ctown)&&!ClockProgress.Valid(snapshot.ctown)||!string.IsNullOrEmpty(snapshot.zeroHour)&&!ClockProgress.ValidFinal(snapshot.zeroHour))return;
        string json=JsonUtility.ToJson(snapshot);if(json==LastWritten&&File.Exists(PathName))return;
        try{Directory.CreateDirectory(System.IO.Path.GetDirectoryName(PathName));File.WriteAllText(PathName+".tmp",json);if(File.Exists(PathName))File.Replace(PathName+".tmp",PathName,PathName+".previous");else File.Move(PathName+".tmp",PathName);LastWritten=json;}catch(Exception e){Debug.LogWarning("Campaign recovery journal: "+e.Message);}
    }
    public static void Clear()
    {
        LastWritten=null;if(!Enabled)return;foreach(var suffix in new[]{"",".previous",".tmp"})try{if(File.Exists(PathName+suffix))File.Delete(PathName+suffix);}catch(IOException e){Debug.LogWarning("Campaign recovery reset: "+e.Message);}
    }
}


