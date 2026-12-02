using System.IO;
using UnityEditor;
using UnityEngine;
[InitializeOnLoad]
public static class AternaQuitReview
{
    static AternaQuitReview()
    {
        EditorApplication.update+=()=>
        {
            if(EditorApplication.isCompiling)return;
            if(EditorApplication.isPlaying&&Object.FindObjectOfType<AternaQuitChecks>())EditorApplication.QueuePlayerLoopUpdate();
            if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/Briar/quit-check.request"))return;
            SessionState.SetString("Aterna.Quit.Scene",File.ReadAllText("Temp/Briar/quit-check.request").Trim());File.Delete("Temp/Briar/quit-check.request");EditorApplication.isPlaying=true;
        };
        EditorApplication.playModeStateChanged+=state=>
        {
            var scene=SessionState.GetString("Aterna.Quit.Scene","");if(string.IsNullOrEmpty(scene))return;
            if(state==PlayModeStateChange.EnteredPlayMode)new GameObject("Quit button check").AddComponent<AternaQuitChecks>().sceneName=scene;
            if(state==PlayModeStateChange.EnteredEditMode)
            {
                string path="docs/art/full-review/quit-editor-"+scene+".txt";
                if(File.Exists(path)&&File.ReadAllText(path).StartsWith("CALLING"))File.WriteAllText(path,"PASS actual "+scene+" quit button stops Play Mode");
                SessionState.EraseString("Aterna.Quit.Scene");
            }
        };
    }
}
