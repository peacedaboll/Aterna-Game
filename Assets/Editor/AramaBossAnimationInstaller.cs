using System;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;

[InitializeOnLoad]
public static class AramaBossAnimationInstaller
{
    private const string Sheet = "Assets/Art/Arama/Encounters/BossGrab/MorGrath_GrabThrow.png";
    private const string Clips = "Assets/Animations/AramaBoss/";
    private static readonly string[] Names = { "Anticipate", "Reach", "Grip", "Lift", "Release", "Recover" };

    static AramaBossAnimationInstaller()
    {
        EditorApplication.update += () =>
        {
            if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode ||
                !File.Exists("Temp/AramaBossAnimation/install.request")) return;
            File.Delete("Temp/AramaBossAnimation/install.request");
            try { Install(); File.WriteAllText("Temp/AramaBossAnimation/install.result", "PASS"); }
            catch (Exception e) { File.WriteAllText("Temp/AramaBossAnimation/install.result", e.ToString()); Debug.LogException(e); }
        };
    }

    [MenuItem("Tools/Aterna/Install MorGrath Grab Animation")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Stop Play Mode and save scene changes first.");
        AssetDatabase.ImportAsset(Sheet, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(Sheet);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 82f;
        importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false;
        importer.filterMode = FilterMode.Bilinear;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.maxTextureSize = 2048;
        importer.SaveAndReimport();
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer);
        provider.InitSpriteEditorDataProvider();
        var previousRects = provider.GetSpriteRects();
        var sprites = new SpriteRect[6];
        for (int i = 0; i < 6; i++)
            sprites[i] = new SpriteRect
            {
                name = "MorGrath_" + Names[i],
                rect = new Rect(i % 3 * 512, (1 - i / 3) * 512, 512, 512),
                alignment = SpriteAlignment.Custom,
                pivot = new Vector2(0.6f, 0.094f),
                spriteID = previousRects.FirstOrDefault(r => r.name == "MorGrath_" + Names[i])?.spriteID ?? GUID.Generate()
            };
        provider.SetSpriteRects(sprites);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(
            sprites.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply();
        importer.SaveAndReimport();
        var frames = AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().ToArray();
        Func<int, Sprite> frame = i => frames.Single(s => s.name == "MorGrath_" + Names[i]);
        var anticipate = Clip("MorGrath_GrabAnticipation", new[] { 0f, 0.82f, 1.15f }, new[] { frame(0), frame(1), frame(1) });
        var hold = Clip("MorGrath_GrabLift", new[] { 0f, 0.24f, 0.85f }, new[] { frame(2), frame(3), frame(3) });
        var throwing = Clip("MorGrath_ThrowRecovery", new[] { 0f, 0.16f, 0.4f }, new[] { frame(4), frame(5), frame(5) });
        var combat = CombatFrames();
        var idle = Clip("MorGrath_LivingIdle", new[] { 0f, 0.7f, 1.4f }, new[] { combat[0], combat[1], combat[0] });
        var slam = Clip("MorGrath_GroundSlam", new[] { 0f, 0.5f, 1f }, new[] { combat[2], combat[3], combat[3] });
        var cast = Clip("MorGrath_ThornCast", new[] { 0f, 0.5f, 1f }, new[] { combat[4], combat[5], combat[5] });
        var roar = Clip("MorGrath_RageCall", new[] { 0f, 0.5f, 1f }, new[] { combat[6], combat[7], combat[7] });
        var dying = DeathFrames();
        var death = Clip("MorGrath_Death", new[] { 0f, .65f, 1.3f, 1.95f, 2.8f }, new[] { dying[0], dying[1], dying[2], dying[3], dying[3] });
        const string cuffPath = "Assets/Art/Arama/Encounters/BossGrab/MorGrath_RootRestraint.png";
        AssetDatabase.ImportAsset(cuffPath, ImportAssetOptions.ForceSynchronousImport);
        var cuffImporter = (TextureImporter)AssetImporter.GetAtPath(cuffPath);
        cuffImporter.textureType = TextureImporterType.Sprite;
        cuffImporter.spriteImportMode = SpriteImportMode.Single;
        cuffImporter.alphaIsTransparency = true;
        cuffImporter.mipmapEnabled = false;
        cuffImporter.textureCompression = TextureImporterCompression.Uncompressed;
        cuffImporter.SaveAndReimport();
        var controllerPath = Clips + "MorGrath_GrabThrow.controller";
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath);
        if (!controller) controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
        var machine = controller.layers[0].stateMachine;
        string[] phases = { "Anticipation", "Hold", "Throw", "LivingIdle", "Slam", "Cast", "Roar", "Death" };
        AnimationClip[] motions = { anticipate, hold, throwing, idle, slam, cast, roar, death };
        for (int i = 0; i < phases.Length; i++)
        {
            var state = machine.states.Select(s => s.state).FirstOrDefault(s => s.name == phases[i]);
            if (!state) state = machine.AddState(phases[i]);
            state.motion = motions[i];
            if (i == 0) machine.defaultState = state;
        }
        EditorUtility.SetDirty(controller);
        var previous = EditorSceneManager.GetSceneManagerSetup();
        try
        {
            var scene = EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
            var boss = UnityEngine.Object.FindObjectOfType<AramaBoss>();
            var animation = boss.GetComponent<AramaBossGrabAnimation>();
            if (!animation) animation = boss.gameObject.AddComponent<AramaBossGrabAnimation>();
            animation.idleVisual = boss.visual;
            animation.anticipation = anticipate; animation.hold = hold; animation.throwing = throwing;
            animation.controller = controller;
            animation.restraintSprite = AssetDatabase.LoadAssetAtPath<Sprite>(cuffPath);
            animation.livingIdle = idle; animation.slam = slam; animation.cast = cast; animation.roar = roar;
            animation.death = death;
            animation.holdSeconds = hold.length; animation.recoverySeconds = throwing.length;
            boss.thornSprite = ImportSingleSprite("Assets/Art/Arama/Encounters/BossCombat/MorGrath_ThornShard.png");
            boss.GetComponent<Collider2D>().isTrigger = true;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
        }
        finally { EditorSceneManager.RestoreSceneManagerSetup(previous); }
        AssetDatabase.SaveAssets();
    }

    private static Sprite ImportSingleSprite(string path)
    {
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite;
        importer.spriteImportMode = SpriteImportMode.Single;
        importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    private static Sprite[] DeathFrames()
    {
        const string path = "Assets/Art/Arama/Encounters/BossDeath/MorGrath_Death.png";
        string[] names = { "DeathStagger", "DeathCollapse", "DeathShatter", "DeathEmbers" };
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.maxTextureSize = 2048; importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        importer.spritePixelsPerUnit = texture.width / 2f * .94f / 5.3f;
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects(); var rects = new SpriteRect[4];
        for (int i = 0; i < rects.Length; i++)
        {
            int x = Mathf.RoundToInt(i % 2 * texture.width / 2f), xMax = Mathf.RoundToInt((i % 2 + 1) * texture.width / 2f);
            int y = Mathf.RoundToInt((1 - i / 2) * texture.height / 2f), yMax = Mathf.RoundToInt((2 - i / 2) * texture.height / 2f);
            rects[i] = new SpriteRect { name = "MorGrath_" + names[i], rect = new Rect(x, y, xMax - x, yMax - y),
                alignment = SpriteAlignment.Custom, pivot = new Vector2(.6f, .05f),
                spriteID = previous.FirstOrDefault(r => r.name == "MorGrath_" + names[i])?.spriteID ?? GUID.Generate() };
        }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply(); importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        return names.Select(n => sprites.Single(s => s.name == "MorGrath_" + n)).ToArray();
    }

    private static Sprite[] CombatFrames()
    {
        const string path = "Assets/Art/Arama/Encounters/BossCombat/MorGrath_Combat.png";
        string[] names = { "IdleIn", "IdleOut", "SlamWindup", "SlamImpact", "CastWindup", "CastRelease", "RoarWindup", "RoarPeak" };
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.maxTextureSize = 2048; importer.alphaIsTransparency = true;
        importer.mipmapEnabled = false; importer.textureCompression = TextureImporterCompression.Uncompressed;
        importer.SaveAndReimport();
        var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        importer.spritePixelsPerUnit = texture.width / 4f * 0.92f / 5.3f;
        var factory = new SpriteDataProviderFactories(); factory.Init();
        var provider = factory.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var previous = provider.GetSpriteRects();
        var rects = new SpriteRect[8];
        for (int i = 0; i < rects.Length; i++)
        {
            int x = Mathf.RoundToInt(i % 4 * texture.width / 4f);
            int xMax = Mathf.RoundToInt((i % 4 + 1) * texture.width / 4f);
            int y = Mathf.RoundToInt((1 - i / 4) * texture.height / 2f);
            int yMax = Mathf.RoundToInt((2 - i / 4) * texture.height / 2f);
            rects[i] = new SpriteRect { name = "MorGrath_" + names[i], rect = new Rect(x, y, xMax - x, yMax - y),
                alignment = SpriteAlignment.Custom, pivot = new Vector2(0.6f, 0.05f),
                spriteID = previous.FirstOrDefault(r => r.name == "MorGrath_" + names[i])?.spriteID ?? GUID.Generate() };
        }
        provider.SetSpriteRects(rects);
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r => new SpriteNameFileIdPair(r.name, r.spriteID)));
        provider.Apply(); importer.SaveAndReimport();
        var sprites = AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().ToArray();
        return names.Select(n => sprites.Single(s => s.name == "MorGrath_" + n)).ToArray();
    }

    private static AnimationClip Clip(string name, float[] times, Sprite[] frames)
    {
        var path = Clips + name + ".anim";
        var clip = AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
        if (!clip) { clip = new AnimationClip(); AssetDatabase.CreateAsset(clip, path); }
        clip.frameRate = 12;
        var keys = times.Select((t, i) => new ObjectReferenceKeyframe { time = t, value = frames[i] }).ToArray();
        AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys);
        EditorUtility.SetDirty(clip);
        return clip;
    }
}
