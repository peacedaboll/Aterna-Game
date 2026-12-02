using System.IO;
using Aterna.Arama;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class AramaRouteReview
{
    static AramaRouteReview()
    {
        EditorApplication.update += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if (EditorApplication.isPlaying && Object.FindObjectOfType<AramaRouteChecks>()) EditorApplication.QueuePlayerLoopUpdate();
            if (EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/AramaRoute/check.request")) return;
            File.Delete("Temp/AramaRoute/check.request"); SessionState.SetBool("Arama.Route.QA", true);
            EditorApplication.isPlaying = true;
        };
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Arama.Route.QA", false)) return;
            SessionState.SetBool("Arama.Route.QA", false);
            var view = EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")); view.Show(); view.Focus();
            new GameObject("Arama route verification").AddComponent<AramaRouteChecks>();
        };
    }
}
