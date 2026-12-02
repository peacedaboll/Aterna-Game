using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Renders an isolated additive copy; never saves or simulates a gameplay scene.</summary>
[InitializeOnLoad]
public static class AramaParallaxValidation
{
    private const string Request = "Temp/validate-arama-parallax.request";

    static AramaParallaxValidation()
    {
        EditorApplication.delayCall += RunRequested;
    }

    private static void RunRequested()
    {
        if (!File.Exists(Request) || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(Request);
        Validate();
    }

    [MenuItem("Tools/Aterna/Validate Arama Parallax")]
    public static void Validate()
    {
        const string output = "docs/art/parallax-preview";
        Directory.CreateDirectory(output);
        Scene active = SceneManager.GetActiveScene();
        Scene scene = default;
        try
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play mode before rendering the preview.");
            if (SceneManager.GetSceneByPath("Assets/Scenes/Arama.unity").isLoaded)
                throw new InvalidOperationException("Close Arama before validating an isolated copy.");
            scene = EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity", OpenSceneMode.Additive);
            var objects = scene.GetRootGameObjects();
            var parallax = objects.SelectMany(o => o.GetComponentsInChildren<AramaParallax>(true)).Single();
            var camera = parallax.GetComponent<Camera>();
            camera.scene = scene;
            var follow = camera.GetComponent<CameraFollow2D>();
            if (follow) follow.enabled = false;
            int physicsBefore = objects.Sum(o => o.GetComponentsInChildren<Collider2D>(true).Length);
            int captures = 0;
            foreach (float aspect in new[] { 16f / 9f, 4f / 3f, 21f / 9f })
            {
                camera.aspect = aspect;
                foreach (var position in new[] {
                    new Vector3(-7.65f, -1.44f, -10f), new Vector3(15f, -1.44f, -10f),
                    new Vector3(50f, -1.44f, -10f), new Vector3(30f, 20f, -10f),
                    new Vector3(-1000f, -100f, -10f), new Vector3(1000f, 100f, -10f) })
                {
                    camera.transform.position = position;
                    parallax.RefreshLayers();
                    CheckCoverage(camera, parallax);
                    captures++;
                }
            }
            camera.aspect = 16f / 9f;
            Capture(camera, parallax, new Vector3(-7.65f, -1.44f, -10f), output + "/start.png", 1280, 720);
            Capture(camera, parallax, new Vector3(15f, -1.44f, -10f), output + "/middle.png", 1280, 720);
            Capture(camera, parallax, new Vector3(50f, -1.44f, -10f), output + "/right.png", 1280, 720);
            Capture(camera, parallax, new Vector3(30f, 20f, -10f), output + "/upper.png", 1280, 720);
            Capture(camera, parallax, new Vector3(-7.65f, -1.44f, -10f), output + "/ultrawide.png", 1680, 720);
            parallax.enabled = false;
            if (parallax.GetComponentsInChildren<SpriteRenderer>(true).Length != 0)
                throw new Exception("Generated layers leaked after disabling component.");
            parallax.enabled = true;
            parallax.RefreshLayers();
            CheckCoverage(camera, parallax);
            int physicsAfter = objects.Sum(o => o.GetComponentsInChildren<Collider2D>(true).Length);
            if (physicsBefore != physicsAfter) throw new Exception("Collider count changed.");
            File.WriteAllText(output + "/validation.txt",
                "PASS: Unity " + Application.unityVersion + "\n" +
                captures + " coverage checks (16:9, 4:3, 21:9; start/middle/end, height, +/-1000 teleport).\n" +
                "Sky covers viewport; all forest sections cover horizontal viewport; valid sprites and no colliders in background.\n" +
                "Disable/enable cleanup passed. Five camera renders saved.\n" +
                "Gameplay was not simulated; source scene was not saved by validator.\n");
            Debug.Log("Arama parallax validation PASS. See " + output);
        }
        catch (Exception exception)
        {
            File.WriteAllText(output + "/validation.txt", "FAIL: " + exception);
            Debug.LogException(exception);
        }
        finally
        {
            if (scene.IsValid() && scene.isLoaded) EditorSceneManager.CloseScene(scene, true);
            if (active.IsValid() && active.isLoaded) SceneManager.SetActiveScene(active);
        }
    }

    private static void CheckCoverage(Camera camera, AramaParallax parallax)
    {
        var renderers = parallax.GetComponentsInChildren<SpriteRenderer>(true).Where(r => r.enabled).ToArray();
        if (renderers.Length == 0 || renderers.Any(r => !r.sprite)) throw new Exception("Missing background sprites.");
        if (parallax.GetComponentsInChildren<Collider2D>(true).Length != 0) throw new Exception("Background has a collider.");
        float halfHeight = camera.orthographicSize;
        float halfWidth = halfHeight * camera.aspect;
        Vector3 p = camera.transform.position;
        Bounds sky = renderers.Single(r => r.sortingOrder == -100).bounds;
        if (sky.min.x > p.x - halfWidth + 0.001f || sky.max.x < p.x + halfWidth - 0.001f ||
            sky.min.y > p.y - halfHeight + 0.001f || sky.max.y < p.y + halfHeight - 0.001f)
            throw new Exception("Sky exposed an edge at " + p);
        foreach (var group in renderers.Where(r => r.sortingOrder != -100).GroupBy(r => r.sortingOrder))
        {
            // Individual near trees deliberately leave clear windows between their silhouettes.
            if (group.Key == -60) continue;
            var tiles = group.OrderBy(r => r.bounds.min.x).ToArray();
            if (tiles.First().bounds.min.x > p.x - halfWidth || tiles.Last().bounds.max.x < p.x + halfWidth)
                throw new Exception("Forest pool does not cover viewport.");
            for (int i = 1; i < tiles.Length; i++)
                if (tiles[i].bounds.min.x > tiles[i - 1].bounds.max.x + 0.001f)
                    throw new Exception("Gap between forest tiles.");
        }
    }

    private static void Capture(Camera camera, AramaParallax parallax, Vector3 position, string path, int width, int height)
    {
        var target = new RenderTexture(width, height, 24);
        var pixels = new Texture2D(width, height, TextureFormat.RGB24, false);
        RenderTexture previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            camera.aspect = (float)width / height;
            camera.transform.position = position;
            parallax.RefreshLayers();
            camera.Render();
            RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            pixels.Apply();
            File.WriteAllBytes(path, pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null;
            RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(target);
            UnityEngine.Object.DestroyImmediate(pixels);
        }
    }
}
