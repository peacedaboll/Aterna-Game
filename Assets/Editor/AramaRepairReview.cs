using System.IO;
using UnityEngine;
using UnityEditor;
[InitializeOnLoad]public static class AramaRepairReview
{
    static AramaRepairReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&Object.FindObjectOfType<AramaRepairChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/arama-repair-check.request")){File.Delete("Temp/arama-repair-check.request");SessionState.SetBool("Arama.Repair.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Arama.Repair.QA",false)){SessionState.SetBool("Arama.Repair.QA",false);var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();new GameObject("Arama repair QA").AddComponent<AramaRepairChecks>();}};}
}
