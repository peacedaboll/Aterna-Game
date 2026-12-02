using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class PlayerAnimationReview
{
    static PlayerAnimationReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&Object.FindObjectOfType<PlayerAnimationChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/player-animation-check.request")){File.Delete("Temp/player-animation-check.request");SessionState.SetBool("Player.Animation.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Player.Animation.QA",false)){SessionState.SetBool("Player.Animation.QA",false);var v=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));v.Show();v.Focus();new GameObject("Player animation verification").AddComponent<PlayerAnimationChecks>();}};}
}
