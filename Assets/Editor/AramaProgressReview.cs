using System.IO;
using Aterna.Arama;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class AramaProgressReview
{
    static AramaProgressReview()
    {
        EditorApplication.update+=()=>
        {
            if(EditorApplication.isCompiling)return;
            if(EditorApplication.isPlaying&&Object.FindObjectOfType<AramaBossJusticeChecks>())EditorApplication.QueuePlayerLoopUpdate();
            if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/AramaJustice/check.request"))
            {
                File.Delete("Temp/AramaJustice/check.request");SessionState.SetBool("Arama.Justice.QA",true);EditorApplication.isPlaying=true;
                return;
            }
            if(EditorApplication.isPlaying&&Object.FindObjectOfType<AramaProgressChecks>())EditorApplication.QueuePlayerLoopUpdate();
            if(!File.Exists("Temp/AramaProgress/check.request"))return;
            File.Delete("Temp/AramaProgress/check.request");SessionState.SetBool("Arama.Progress.QA",true);EditorApplication.isPlaying=true;
        };
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Arama.Justice.QA",false))
            {
                SessionState.SetBool("Arama.Justice.QA",false);
                var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
                new GameObject("MorGrath intrusion and death verification").AddComponent<AramaBossJusticeChecks>();
                return;
            }
            if(state==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Arama.Progress.QA",false))
            {
                SessionState.SetBool("Arama.Progress.QA",false);
                var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();
                new GameObject("Arama progression integration check").AddComponent<AramaProgressChecks>();
            }
        };
    }
}
