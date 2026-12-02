#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;

[InitializeOnLoad]public static class BatavaExpansionReview
{
    public const string Dir="docs/batava-expansion-2026-11-29/";
    static BatavaExpansionReview(){File.WriteAllText("Temp/batava-expansion.version","1129-20");EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("BatavaExpansion.Run",false)){SessionState.SetBool("BatavaExpansion.Run",false);new GameObject("Batava expansion verification").AddComponent<BatavaExpansionChecks>();}};}
    static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<BatavaExpansionChecks>())EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/batava-expansion.request"))return;string mode=File.ReadAllText("Temp/batava-expansion.request").Trim();File.Delete("Temp/batava-expansion.request");try{if(mode=="art"){var art=AssetDatabase.LoadAssetAtPath<VesperArt>("Assets/Resources/Vesper/Art.asset");art.paintBounds=art.frames.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(art);AssetDatabase.SaveAssets();}else if(mode=="inspect")Inspect();else if(mode=="install")BatavaExpansionInstaller.Install();else{SessionState.SetString("BatavaExpansion.Mode",mode);SessionState.SetBool("BatavaExpansion.Run",true);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();EditorApplication.isPlaying=true;return;}File.WriteAllText(Dir+mode+"-result.txt","PASS");}catch(Exception e){File.WriteAllText(Dir+mode+"-result.txt","FAIL "+e);Debug.LogException(e);}}
    static void Inspect(){string previous=SceneManager.GetActiveScene().path;if(SceneManager.GetActiveScene().isDirty)throw new Exception("Unsaved active scene");var lines=new List<string>();foreach(string name in new[]{"Arama","Batava","ChoiseCharacter"}){EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");lines.Add("SCENE "+name);foreach(var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(r=>r.GetComponentInParent<LanternKeeper>()||r.name.IndexOf("Keeper",StringComparison.OrdinalIgnoreCase)>=0||r.name.IndexOf("villager",StringComparison.OrdinalIgnoreCase)>=0||r.name.Contains("Heavy valve")||r.name.Contains("seal"))){lines.Add(r.name+" pos="+r.transform.position+" bounds="+r.bounds+" sprite="+(r.sprite?r.sprite.name:"null"));}if(name=="Arama")foreach(var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(r=>r.sprite&&r.sortingOrder>=-2)){var b=AramaLevelBuilder.OpaqueBounds(r.sprite);var bottom=r.transform.TransformPoint(new Vector3(b.center.x,b.min.y));lines.Add("DECOR "+r.name+" sprite="+r.sprite.name+" bottom="+bottom+" parent="+(r.transform.parent?r.transform.parent.name:"root"));}foreach(var c in UnityEngine.Object.FindObjectsOfType<Collider2D>().Where(c=>c.gameObject.layer==3))lines.Add("GROUND "+c.name+" "+c.bounds);foreach(var t in UnityEngine.Object.FindObjectsOfType<Transform>().Where(t=>name=="ChoiseCharacter"||t.name.Contains("Keeper")||t.name.Contains("NPC")))lines.Add("OBJECT "+t.name+" "+t.position+" components="+string.Join(",",t.GetComponents<Component>().Select(c=>c?c.GetType().Name:"MISSING")));}if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);File.WriteAllLines(Dir+"scene-inspection.txt",lines);}
}
#endif



















