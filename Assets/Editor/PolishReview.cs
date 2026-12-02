using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class PolishReview
{
    static PolishReview(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Polish.Run",false)){SessionState.SetBool("Polish.Run",false);new GameObject("Polish verification").AddComponent<PolishChecks>();}};}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<PolishChecks>())EditorApplication.QueuePlayerLoopUpdate();
        if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/polish.request"))return;
        string cmd=File.ReadAllText("Temp/polish.request").Trim();File.Delete("Temp/polish.request");
        try{if(cmd=="install"){CampaignPolishInstaller.Install();File.WriteAllText("Temp/polish-install.result","PASS");}else if(cmd=="build"){Directory.CreateDirectory("Temp/PolishPlayer");var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),locationPathName="Temp/PolishPlayer/Aterna.exe",target=BuildTarget.StandaloneWindows64,options=BuildOptions.None});File.WriteAllText("Temp/polish-build.result",report.summary.result+" errors="+report.summary.totalErrors);}else{SessionState.SetString("Polish.Mode",cmd);SessionState.SetBool("Polish.Run",true);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();EditorApplication.isPlaying=true;}}
        catch(Exception e){File.WriteAllText("Temp/polish-install.result",e.ToString());Debug.LogException(e);}
    }
}
