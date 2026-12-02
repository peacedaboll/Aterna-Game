using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad] public static class BatavaReview
{
    static BatavaReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&Object.FindObjectOfType<BatavaChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/batava-check.request")){File.Delete("Temp/batava-check.request");SessionState.SetBool("Batava.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Batava.QA",false)){SessionState.SetBool("Batava.QA",false);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();new GameObject("Batava verification").AddComponent<BatavaChecks>();}};}
}
