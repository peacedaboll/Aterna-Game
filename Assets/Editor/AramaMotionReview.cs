using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]public static class AramaMotionReview
{
    static AramaMotionReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&Object.FindObjectOfType<AramaMotionChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/arama-motion-check.request")){File.Delete("Temp/arama-motion-check.request");SessionState.SetBool("Arama.Motion.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Arama.Motion.QA",false)){SessionState.SetBool("Arama.Motion.QA",false);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();new GameObject("Arama motion verification").AddComponent<AramaMotionChecks>();}};}
}
