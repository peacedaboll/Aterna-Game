using System.IO;
using UnityEngine;
using UnityEditor;
[InitializeOnLoad]
public static class AramaChapterReview
{
    static AramaChapterReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&Object.FindObjectOfType<AramaChapterChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/arama-chapter-check.request")){File.Delete("Temp/arama-chapter-check.request");SessionState.SetBool("Arama.Chapter.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=state=>{if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Arama.Chapter.QA",false)){SessionState.SetBool("Arama.Chapter.QA",false);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();new GameObject("Arama full chapter verification").AddComponent<AramaChapterChecks>();}};}
}
