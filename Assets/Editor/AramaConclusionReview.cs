using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class AramaConclusionReview
{
    static AramaConclusionReview()
    {
        EditorApplication.update += () =>
        {
            if (EditorApplication.isCompiling) return;
            if (EditorApplication.isPlaying && Object.FindObjectOfType<AramaConclusionChecks>()) EditorApplication.QueuePlayerLoopUpdate();
            if (!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists("Temp/arama-conclusion-check.request"))
            {
                File.Delete("Temp/arama-conclusion-check.request");
                SessionState.SetBool("Arama.Conclusion.QA", true);
                EditorApplication.isPlaying = true;
            }
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Arama.Conclusion.QA", false)) return;
            SessionState.SetBool("Arama.Conclusion.QA", false);
            EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();
            new GameObject("Arama conclusion verification").AddComponent<AramaConclusionChecks>();
        };
    }
}
