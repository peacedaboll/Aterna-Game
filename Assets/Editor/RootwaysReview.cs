#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Aterna.Arama;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class RootwaysReview {
 static RootwaysReview(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(File.Exists("Temp/rootways-flush.request")){File.Delete("Temp/rootways-flush.request");PlayerPrefs.Save();File.WriteAllText("Temp/rootways-flush.result","PASS");}if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<RootwaysChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/rootways-check.request")){File.Delete("Temp/rootways-check.request");SessionState.SetBool("Rootways.QA",true);EditorApplication.isPlaying=true;}};EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Rootways.QA",false)){SessionState.SetBool("Rootways.QA",false);new GameObject("Rootways integration verification").AddComponent<RootwaysChecks>();}};}
}
#endif