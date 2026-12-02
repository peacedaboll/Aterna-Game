using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;

[InitializeOnLoad] public static class CleanCopyRelease
{
    static CleanCopyRelease(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/clean-copy.request"))return;File.Delete("Temp/clean-copy.request");try{Clean();File.WriteAllText("Temp/clean-copy.result","PASS");}catch(Exception e){File.WriteAllText("Temp/clean-copy.result",e.ToString());Debug.LogException(e);}};EditorApplication.update+=()=>{if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/desktop-release.request"))return;File.Delete("Temp/desktop-release.request");try{Build();}catch(Exception e){File.WriteAllText("Temp/desktop-release.result",e.ToString());Debug.LogException(e);}};}
    [MenuItem("Tools/Aterna/Clean Game Copy")]
    public static void Clean()
    {
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Save the active scene first.");
        var setup=EditorSceneManager.GetSceneManagerSetup();var report=new List<string>();
        string backup="Temp/CopyCleanup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss");Directory.CreateDirectory(backup);
        try{foreach(var entry in EditorBuildSettings.scenes.Where(s=>s.enabled)){
            File.Copy(entry.path,Path.Combine(backup,Path.GetFileName(entry.path)));
            var scene=EditorSceneManager.OpenScene(entry.path);
            foreach(var label in UnityEngine.Object.FindObjectsOfType<RootwaysLabel>(true)){
                string first=(label.russian??"").Split('\n')[0].Trim();
                bool explanation=first.StartsWith("Наверх")||first.StartsWith("Три ")||first.StartsWith("2 ·")||first.StartsWith("Погружение")||first.Length>40;
                var text=label.GetComponent<TextMeshPro>();
                if(explanation){if(text)text.enabled=false;report.Add(scene.name+" | hidden | "+label.russian);}
                else{label.russian=first;label.english=(label.english??"").Split('\n')[0].Trim();if(text)text.text=first;report.Add(scene.name+" | short sign | "+first);}
            }
            foreach(var sign in UnityEngine.Object.FindObjectsOfType<AramaRouteSign>(true)){if(sign.hint)sign.hint.SetActive(false);sign.enabled=false;report.Add(scene.name+" | removed route commentary panel");}
            foreach(var text in UnityEngine.Object.FindObjectsOfType<TextMeshPro>(true)){
                if(text.GetComponent<RootwaysLabel>())continue;
                if(text.text.Length>90||text.text.Contains("сохранение Arama")||text.text.Contains("не даёт неуязвимости")){text.enabled=false;report.Add(scene.name+" | removed long world annotation | "+text.name);}
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }}finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        foreach(string path in new[]{"Assets/Resources/Inventory/PlayerInventory.asset","Assets/Art/Batava/BatavaInventory.asset"}){
            var catalog=AssetDatabase.LoadAssetAtPath<InventoryCatalog>(path);if(!catalog)continue;
            foreach(var item in catalog.entries){item.russianDescription=(item.russianDescription??"").Replace("Открывает высокие пути следующей главы.","").Replace("Найдено с помощью второго прыжка.","").Trim();item.englishDescription=(item.englishDescription??"").Replace("Opens high routes in the next chapter.","").Replace("Found using the second jump.","").Trim();}
            EditorUtility.SetDirty(catalog);
        }
        AssetDatabase.SaveAssets();Directory.CreateDirectory("docs/copy-cleanup-2026-11-26");File.WriteAllLines("docs/copy-cleanup-2026-11-26/changes.txt",report);
    }
    [MenuItem("Tools/Aterna/Build Desktop 1 Release")]
    public static void Build()
    {
        string folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop),"1");Directory.CreateDirectory(folder);
        var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName=Path.Combine(folder,"Aterna.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});
        File.WriteAllText("Temp/desktop-release.result",result.summary.result+" errors="+result.summary.totalErrors+"\n"+folder);
    }
}
