using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
[InitializeOnLoad]
public static class AternaTextAudit
{
    static AternaTextAudit(){EditorApplication.update+=Poll;}
    public static string PathOf(Transform t)=>t.parent?PathOf(t.parent)+"/"+t.name:t.name;
    static void Poll()
    {
        const string request="Temp/UIIntegration/text-audit.request";
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(request))return;
        File.Delete(request);try{Run();}catch(Exception e){File.WriteAllText("Temp/UIIntegration/text-audit.error",e.ToString());}
    }
    public static void Run()
    {
        string previous=EditorSceneManager.GetActiveScene().path;var lines=new List<string>();
        foreach(string path in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/Scenes"}).Select(AssetDatabase.GUIDToAssetPath))
        {
            var scene=EditorSceneManager.OpenScene(path);lines.Add("SCENE "+path);
            foreach(var text in UnityEngine.Object.FindObjectsOfType<TMP_Text>(true))lines.Add("TMP | "+PathOf(text.transform)+" | "+text.text.Replace("\n","\\n"));
            foreach(var text in UnityEngine.Object.FindObjectsOfType<Text>(true))lines.Add("TEXT | "+PathOf(text.transform)+" | "+text.text.Replace("\n","\\n"));
            foreach(var go in UnityEngine.Object.FindObjectsOfType<GameOverMenu>(true))lines.Add("GAMEOVER | "+PathOf(go.transform));
            foreach(var b in UnityEngine.Object.FindObjectsOfType<Button>(true))
            { if(!PathOf(b.transform).ToLowerInvariant().Contains("gameover"))continue;lines.Add("BUTTON | "+PathOf(b.transform)+" | "+string.Join(",",Enumerable.Range(0,b.onClick.GetPersistentEventCount()).Select(i=>b.onClick.GetPersistentMethodName(i)))); }
        }
        File.WriteAllLines("Temp/UIIntegration/text-audit.txt",lines);
        if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
    }
}