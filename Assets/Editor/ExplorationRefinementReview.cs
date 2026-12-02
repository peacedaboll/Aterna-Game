using System.IO;
using UnityEditor;
using UnityEngine;
using Aterna.Arama;
[InitializeOnLoad]
public static class ExplorationRefinementReview
{
 static ExplorationRefinementReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&Object.FindObjectOfType<ExplorationRefinementChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/refinement-check.request")){File.Delete("Temp/refinement-check.request");SessionState.SetBool("Refinement.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Refinement.QA",false)){SessionState.SetBool("Refinement.QA",false);var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();new GameObject("Exploration refinement verification").AddComponent<ExplorationRefinementChecks>();}};}
}
