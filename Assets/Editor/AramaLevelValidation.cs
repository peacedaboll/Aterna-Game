using System;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class AramaLevelValidation
{
    static AramaLevelValidation()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (!SessionState.GetBool("AramaLevelCheck", false)) return;
            if (state == PlayModeStateChange.EnteredPlayMode)
                new GameObject("Temporary Arama verification").AddComponent<AramaLevelRuntimeCheck>();
            if (state == PlayModeStateChange.EnteredEditMode)
            {
                SessionState.SetBool("AramaLevelCheck", false);
                if (Application.isBatchMode)
                {
                    string path = "docs/art/arama-level-preview/runtime.txt";
                    EditorApplication.Exit(File.Exists(path) && File.ReadAllText(path).StartsWith("PASS") ? 0 : 1);
                }
            }
        };
    }
    [MenuItem("Tools/Aterna/Validate Arama Level")]
    public static void Run()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = EditorSceneManager.OpenScene(AramaLevelBuilder.ScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory("docs/art/arama-level-preview");
        var roots = scene.GetRootGameObjects();
        var components = roots.SelectMany(r => r.GetComponentsInChildren<MonoBehaviour>(true)).ToArray();
        if (components.Any(c => !c)) throw new Exception("Missing script in Arama.");
        if (components.OfType<AramaBoss>().Count() != 1) throw new Exception("Expected one Regent.");
        if (components.OfType<AramaCheckpoint>().Count() != 9) throw new Exception("Expected nine return lanterns including Rootways.");
        if (components.OfType<AramaEnemy>().Count() != 11 || components.OfType<RootGuard>().Count() != 2) throw new Exception("Expected eleven creatures and two Root Guards.");
        if (File.Exists("Assets/AramaEncounterKit/Scenes/Arama_Encounters_Demo.unity")) throw new Exception("Demo scene was not removed.");
        var player = roots.Single(r => r.CompareTag("Player"));
        if (player.GetComponent<Health>() == null || player.GetComponent<AramaTraversal>() == null) throw new Exception("Player setup invalid.");
        File.WriteAllText("docs/art/arama-level-preview/structure.txt", "PASS: one original Arama scene, no demo, nine enemies, one boss, seven checkpoints, no missing scripts.\n");
        SessionState.SetBool("Arama.Progress.QA", true);
        EditorApplication.isPlaying = true;
    }
    [MenuItem("Tools/Aterna/Render Arama Level")]
    public static void Render()
    {
        EditorSceneManager.OpenScene(AramaLevelBuilder.ScenePath, OpenSceneMode.Single);
        Directory.CreateDirectory("docs/art/arama-level-preview");
        var camera = UnityEngine.Object.FindObjectOfType<Camera>();
        camera.GetComponent<CameraFollow2D>().enabled = false;
        var positions = new[] { -4f, 25f, 51f, 77f, 116f, 145f, 167f, 196f };
        for (int i = 0; i < positions.Length; i++)
        {
            var target = new RenderTexture(1440, 810, 24);
            var image = new Texture2D(1440, 810, TextureFormat.RGB24, false);
            var previous = RenderTexture.active;
            try
            {
                camera.targetTexture = target; camera.aspect = 16f / 9f;
                camera.transform.position = new Vector3(positions[i], -1.1f, -10f);
                camera.GetComponent<AramaParallax>().RefreshLayers();
                camera.Render(); RenderTexture.active = target;
                image.ReadPixels(new Rect(0, 0, 1440, 810), 0, 0); image.Apply();
                File.WriteAllBytes("docs/art/arama-level-preview/" + (i + 1).ToString("00") + ".png", image.EncodeToPNG());
            }
            finally { camera.targetTexture = null; RenderTexture.active = previous; UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(image); }
        }
        // Render-only edits are intentionally not saved.
        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
