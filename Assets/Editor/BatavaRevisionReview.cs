using System;
using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class BatavaRevisionReview
{
    static BatavaRevisionReview(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Batava.Revision.Run",false)){SessionState.SetBool("Batava.Revision.Run",false);new GameObject("Campaign and painted water verification").AddComponent<BatavaRevisionChecks>();}};}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<BatavaRevisionChecks>())EditorApplication.QueuePlayerLoopUpdate();
        if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/batava-revision.request"))return;
        string command=File.ReadAllText("Temp/batava-revision.request").Trim();File.Delete("Temp/batava-revision.request");
        try{if(command=="install"){BatavaRevisionInstaller.Install();File.WriteAllText("Temp/batava-revision-install.result","PASS");}else{SessionState.SetString("Batava.Revision.Mode",command);SessionState.SetBool("Batava.Revision.Run",true);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();EditorApplication.isPlaying=true;}}
        catch(Exception e){File.WriteAllText("Temp/batava-revision-install.result",e.ToString());Debug.LogException(e);}
    }
}
