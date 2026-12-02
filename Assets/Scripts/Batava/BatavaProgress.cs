using System;
using System.Collections.Generic;
using UnityEngine;
using Aterna.Arama;

namespace Aterna.Batava
{
    public static class BatavaProgress
    {
        public const string Key="Aterna.Progress.Batava.v1";
        [Serializable] public sealed class Data { public int version=1,checkpoint; public bool ferryman,abbot,spear,completed,valve,spearEquipped,memory,vesperDoor,vesperDefeated,vesperSpared,vesperKilled,sluiceSolved,wardenDefeated; public List<Vector2> trail=new List<Vector2>(); public List<int> rooms=new List<int>(); public List<int> bells=new List<int>(); }
        static Data data;
        public static Data Current { get { if(data==null){try{data=JsonUtility.FromJson<Data>(CampaignSaveJournal.Read(Key,CampaignSaveJournal.ValidBatava));}catch{data=null;}if(data==null)data=new Data();if(data.trail==null)data.trail=new List<Vector2>();if(data.rooms==null)data.rooms=new List<int>();if(data.bells==null)data.bells=new List<int>();}return data;} }
        public static void Reload(){data=null;}
        public static void Save(){PlayerPrefs.SetString(Key,JsonUtility.ToJson(Current));PlayerPrefs.Save();CampaignSaveJournal.Capture();}
        public static bool Unlocked=>true;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]static void ResetCache(){data=null;}
        public static bool Bell(int id)=>Current.bells.Contains(id);
        public static bool Ring(int id){if(id<0||id>2||Bell(id)||id>0&&!Current.ferryman)return false;Current.bells.Add(id);Save();return true;}
        public static bool CanFightAbbot=>Current.bells.Count==3;
        public static string Goal=>Current.abbot?Text("Погружение получено · восточный тоннель ведёт к выходу","Dive acquired · eastern tunnel leads to the exit"):CanFightAbbot?Text("Шахта осушена · одолей Аббата ржавого колокола","Mine drained · defeat the Abbot of the Rusted Bell"):!Bell(0)?Text("Запусти первый насосный колокол на востоке","Start the first pump bell to the east"):!Current.ferryman?Text("Перевозчик охраняет переправу · найди Якорь прилива","Ferryman guards the crossing · obtain the Tide Anchor"):Text("Якорь: крюк (2) к тяжёлым кольцам · колокола ","Anchor: hook (2) to heavy rings · bells ")+Current.bells.Count+" / 3";
        public static string Text(string ru,string en)=>RootwaysText.Pick(ru,en);
    }
}


