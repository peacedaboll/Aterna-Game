using System.IO;
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class TrainingCourseReview
{
    static TrainingCourseReview(){EditorApplication.update+=()=>{
        if(EditorApplication.isCompiling)return;
        if(EditorApplication.isPlaying&&Object.FindObjectOfType<TrainingCourseChecks>())EditorApplication.QueuePlayerLoopUpdate();
        if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/training-course-check.request")){File.Delete("Temp/training-course-check.request");SessionState.SetBool("Training.Course.QA",true);EditorApplication.isPlaying=true;}
    };EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Training.Course.QA",false)){SessionState.SetBool("Training.Course.QA",false);var view=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView"));view.Show();view.Focus();new GameObject("Training course verification").AddComponent<TrainingCourseChecks>();}};}
}
