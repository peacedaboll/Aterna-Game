using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;

// Asset authoring only. This tool does not open or save the game's Menu/Traning/Arama scenes.
public static class AternaUIAssetsBuilder
{
    private const string Art = "Assets/Art/UI/AternaUI/";
    private const string Output = "Assets/Prefabs/UI/Aterna/";
    private static Sprite button, panel;
    private static Font font;
    private static readonly Color Cream = new Color(0.96f, 0.91f, 0.79f);
    private static readonly Color Cyan = new Color(0.4f, 0.9f, 0.88f);
    private static readonly string[] Keys = { "back", "resume", "main_menu", "quit", "yes", "no" };
    private static readonly string[] RU = { "НАЗАД", "ПРОДОЛЖИТЬ", "ГЛАВНОЕ МЕНЮ", "ВЫЙТИ ИЗ ИГРЫ", "ДА", "НЕТ" };
    private static readonly string[] EN = { "BACK", "RESUME", "MAIN MENU", "QUIT GAME", "YES", "NO" };
    private static readonly string[] Names = { "BackButton", "ResumeButton", "MainMenuButton", "QuitButton", "YesButton", "NoButton" };

    public static void Build()
    {
        Directory.CreateDirectory(Output);
        Directory.CreateDirectory("docs/art/ui-preview");
        Import("Aterna_Button.png", false); Import("Aterna_Panel.png", true);
        button = AssetDatabase.LoadAllAssetsAtPath(Art + "Aterna_Button.png").OfType<Sprite>().Single();
        panel = AssetDatabase.LoadAllAssetsAtPath(Art + "Aterna_Panel.png").OfType<Sprite>().Single();
        font = AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/LiberationSans.ttf");
        foreach (string word in RU.Concat(EN).Concat(new[] { "НАСТРОЙКИ", "Громкость", "Разрешение", "Язык", "Полный экран", "ПАУЗА" }))
            foreach (char c in word) if (!char.IsWhiteSpace(c) && !font.HasCharacter(c)) throw new Exception("Font missing " + c);
        for (int locale = 0; locale < 2; locale++)
        {
            string lang = locale == 0 ? "RU" : "EN";
            Directory.CreateDirectory(Output + lang);
            var words = locale == 0 ? RU : EN;
            for (int i = 0; i < Keys.Length; i++) Save(Button(Names[i], words[i], null, Vector2.zero, new Vector2(440, 68)).gameObject, lang + "/" + Names[i]);
            Save(Settings(locale == 0), lang + "/SettingsMenu");
            Save(Pause(locale == 0), lang + "/PauseMenu");
            Save(Confirm(locale == 0, false), lang + "/SaveConfirmation");
            Save(Confirm(locale == 0, true), lang + "/ExitConfirmation");
        }
        foreach (string kind in new[] { "SettingsMenu", "PauseMenu", "SaveConfirmation", "ExitConfirmation" }) Preview(kind);
        StatePreview();
        File.WriteAllText("docs/art/ui-preview/validation.txt", "PASS: two shared transparent sliced sprites; 20 native UI prefabs; RU/EN glyphs present; label bounds checked.\nNo localization engine or callbacks connected. No original scene opened or saved. Pause SettingsButton excluded.\n");
        AssetDatabase.SaveAssets();
        EditorApplication.Exit(0);
    }

    private static void Import(string file, bool isPanel)
    {
        string path = Art + file;
        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
        var texture = new Texture2D(2, 2); texture.LoadImage(File.ReadAllBytes(path));
        var pixels = texture.GetPixels32();
        int minX = texture.width, minY = texture.height, maxX = 0, maxY = 0, zero = 0;
        for (int y = 0; y < texture.height; y++) for (int x = 0; x < texture.width; x++)
        {
            int a = pixels[y * texture.width + x].a; if (a == 0) zero++;
            if (a < 24) continue;
            minX = Math.Min(minX, x); maxX = Math.Max(maxX, x); minY = Math.Min(minY, y); maxY = Math.Max(maxY, y);
        }
        if (zero == 0) throw new Exception("No transparency in " + file);
        var importer = (TextureImporter)AssetImporter.GetAtPath(path);
        importer.textureType = TextureImporterType.Sprite; importer.spriteImportMode = SpriteImportMode.Multiple;
        importer.spritePixelsPerUnit = 100; importer.alphaIsTransparency = true; importer.mipmapEnabled = false;
        importer.textureCompression = TextureImporterCompression.Uncompressed; importer.maxTextureSize = 4096;
        importer.filterMode = FilterMode.Bilinear;
        minX = Math.Max(0, minX - 3); minY = Math.Max(0, minY - 3);
        maxX = Math.Min(texture.width - 1, maxX + 3); maxY = Math.Min(texture.height - 1, maxY + 3);
        float width = maxX - minX + 1, height = maxY - minY + 1;
        float bx = width * (isPanel ? 0.16f : 0.13f);
        float by = height * (isPanel ? 0.16f : 0.3f);
        importer.SaveAndReimport();
        var factories = new SpriteDataProviderFactories(); factories.Init();
        var provider = factories.GetSpriteEditorDataProviderFromObject(importer); provider.InitSpriteEditorDataProvider();
        var frame = new SpriteRect { name = Path.GetFileNameWithoutExtension(file),
            rect = new Rect(minX, minY, width, height), pivot = Vector2.one * 0.5f, alignment = SpriteAlignment.Center,
            border = new Vector4(bx, by, bx, by), spriteID = GUID.Generate() };
        provider.SetSpriteRects(new[] { frame });
        provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(new[] { new SpriteNameFileIdPair(frame.name, frame.spriteID) });
        provider.Apply();
        importer.SaveAndReimport();
        UnityEngine.Object.DestroyImmediate(texture);
    }
    private static GameObject Rect(string name, Transform parent, Vector2 position, Vector2 size)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rect = (RectTransform)go.transform; rect.anchorMin = rect.anchorMax = Vector2.one * 0.5f;
        rect.anchoredPosition = position; rect.sizeDelta = size; return go;
    }
    private static Image Image(GameObject go, Sprite sprite, float multiplier = 5f)
    {
        var image = go.AddComponent<Image>(); image.sprite = sprite; image.type = UnityEngine.UI.Image.Type.Sliced;
        image.pixelsPerUnitMultiplier = multiplier; return image;
    }
    private static Text Text(string value, Transform parent, Vector2 position, Vector2 size, int fontSize, TextAnchor anchor = TextAnchor.MiddleCenter)
    {
        var go = Rect("Label", parent, position, size); var text = go.AddComponent<Text>();
        text.font = font; text.text = value; text.fontSize = fontSize; text.color = Cream;
        text.alignment = anchor; text.raycastTarget = false; text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Truncate;
        var shadow = go.AddComponent<Shadow>(); shadow.effectColor = new Color(0, 0, 0, 0.85f); shadow.effectDistance = new Vector2(0, -1);
        return text;
    }
    private static void Style(Selectable selectable, Graphic target)
    {
        selectable.targetGraphic = target;
        selectable.transition = Selectable.Transition.ColorTint;
        var colors = selectable.colors;
        colors.normalColor = new Color(0.8f, 0.82f, 0.9f);
        colors.highlightedColor = Color.white;
        colors.selectedColor = new Color(0.85f, 1f, 1f);
        colors.pressedColor = new Color(0.5f, 0.69f, 0.76f);
        colors.disabledColor = new Color(0.36f, 0.38f, 0.44f, 0.6f);
        colors.fadeDuration = 0.08f; selectable.colors = colors;
    }
    private static Button Button(string name, string label, Transform parent, Vector2 position, Vector2 size)
    {
        var go = Rect(name, parent, position, size); var image = Image(go, button);
        var ui = go.AddComponent<Button>(); Style(ui, image);
        Text(label, go.transform, Vector2.zero, new Vector2(size.x - 90, size.y - 14), 24);
        return ui;
    }
    private static GameObject Panel(string name, Vector2 size)
    { var root = Rect(name, null, Vector2.zero, size); Image(root, panel, 2.2f); return root; }
    private static GameObject Settings(bool ru)
    {
        var root = Panel("SettingsMenu", new Vector2(660, 740)); var p = root.transform;
        Text(ru ? "НАСТРОЙКИ" : "SETTINGS", p, new Vector2(0, 278), new Vector2(520, 65), 34);
        string[] captions = ru ? new[] { "Громкость", "Разрешение", "Язык", "Полный экран" } : new[] { "Volume", "Resolution", "Language", "Fullscreen" };
        for (int i = 0; i < captions.Length; i++) Text(captions[i], p, new Vector2(-165, 165 - i * 95), new Vector2(235, 58), 23, TextAnchor.MiddleLeft);
        Slider(p);
        Dropdown(p, "ResolutionDropdown", new Vector2(138, 70), new[] { "1920 x 1080", "1600 x 900", "1280 x 720" }, 0);
        Dropdown(p, "LaguageDropdown", new Vector2(138, -25), new[] { "Русский", "English" }, ru ? 0 : 1);
        Toggle(p, ru);
        Button("ExitSettings", ru ? RU[0] : EN[0], p, new Vector2(0, -260), new Vector2(400, 70));
        return root;
    }
    private static void Slider(Transform parent)
    {
        var go = Rect("AudioSlider", parent, new Vector2(120, 165), new Vector2(230, 32));
        var track = Rect("Background", go.transform, Vector2.zero, new Vector2(230, 16)); Image(track, button, 7f);
        var fillArea = Rect("Fill Area", go.transform, Vector2.zero, new Vector2(214, 5));
        var fill = Rect("Fill", fillArea.transform, Vector2.zero, new Vector2(214, 5)); fill.AddComponent<Image>().color = Cyan;
        var fillRect = (RectTransform)fill.transform;
        fillRect.anchorMin = Vector2.zero; fillRect.anchorMax = Vector2.one; fillRect.sizeDelta = Vector2.zero;
        var handleArea = Rect("Handle Slide Area", go.transform, Vector2.zero, new Vector2(212, 32));
        var handle = Rect("Handle", handleArea.transform, Vector2.zero, new Vector2(26, 30)); var image = Image(handle, button, 12f);
        ((RectTransform)handle.transform).sizeDelta = new Vector2(26, 0);
        var slider = go.AddComponent<Slider>(); slider.fillRect = (RectTransform)fill.transform;
        slider.handleRect = (RectTransform)handle.transform; slider.minValue = 0; slider.maxValue = 1; slider.value = 0.75f; Style(slider, image);
        Text("75%", parent, new Vector2(270, 165), new Vector2(58, 35), 19);
    }
    private static void Dropdown(Transform parent, string name, Vector2 position, string[] options, int value)
    {
        var go = Rect(name, parent, position, new Vector2(280, 56)); var image = Image(go, button, 4f);
        var caption = Text(options[value], go.transform, new Vector2(-10, 0), new Vector2(205, 40), 21);
        Text("v", go.transform, new Vector2(112, 0), new Vector2(22, 32), 23);
        var dropdown = go.AddComponent<Dropdown>(); Style(dropdown, image); dropdown.captionText = caption;
        dropdown.options = options.Select(o => new Dropdown.OptionData(o)).ToList(); dropdown.value = value;
        var template = Rect("Template", go.transform, new Vector2(0, -32), new Vector2(280, 145));
        ((RectTransform)template.transform).pivot = new Vector2(0.5f, 1f); Image(template, button, 3f);
        var viewport = Rect("Viewport", template.transform, Vector2.zero, new Vector2(260, 130)); viewport.AddComponent<RectMask2D>();
        var content = Rect("Content", viewport.transform, Vector2.zero, new Vector2(260, 130));
        var item = Rect("Item", content.transform, new Vector2(0, 40), new Vector2(250, 42));
        var itemImage = item.AddComponent<Image>(); itemImage.color = new Color(0.16f, 0.27f, 0.32f, 0.7f);
        var toggle = item.AddComponent<Toggle>(); toggle.targetGraphic = itemImage;
        var check = Rect("Checkmark", item.transform, new Vector2(-107, 0), new Vector2(7, 7)); var mark = check.AddComponent<Image>(); mark.color = Cyan; toggle.graphic = mark;
        var itemText = Text("Option", item.transform, new Vector2(10, 0), new Vector2(205, 38), 21);
        dropdown.template = (RectTransform)template.transform; dropdown.itemText = itemText;
        template.SetActive(false);
    }
    private static void Toggle(Transform parent, bool ru)
    {
        var go = Rect("WindowToggle", parent, new Vector2(125, -120), new Vector2(250, 50));
        var box = Rect("Background", go.transform, new Vector2(-72, 0), new Vector2(36, 36)); var image = Image(box, button, 12f);
        var mark = Rect("Checkmark", box.transform, Vector2.zero, new Vector2(11, 11));
        mark.transform.localRotation = Quaternion.Euler(0, 0, 45);
        var graphic = mark.AddComponent<Image>(); graphic.color = Cyan;
        var toggle = go.AddComponent<Toggle>(); toggle.graphic = graphic; toggle.isOn = true; Style(toggle, image);
        Text(ru ? "Вкл." : "On", go.transform, new Vector2(10, 0), new Vector2(90, 45), 23);
    }
    private static GameObject Pause(bool ru)
    {
        var root = Panel("PauseMenuPanel", new Vector2(620, 500)); var p = root.transform;
        Text(ru ? "ПАУЗА" : "PAUSED", p, new Vector2(0, 166), new Vector2(470, 60), 34);
        string[] words = ru ? RU : EN;
        Button("ResumeButton", words[1], p, new Vector2(0, 68), new Vector2(440, 70));
        Button("MainMenuButton", words[2], p, new Vector2(0, -22), new Vector2(440, 70));
        Button("QuitButton", words[3], p, new Vector2(0, -112), new Vector2(440, 70));
        // SettingsButton is intentionally absent, as requested for both gameplay scenes.
        return root;
    }
    private static GameObject Confirm(bool ru, bool exit)
    {
        var root = Panel(exit ? "ConfirmExitPanel" : "ConfirmationPanel", new Vector2(680, 310));
        string question = exit ? (ru ? "ВЫЙТИ В ГЛАВНОЕ МЕНЮ?" : "RETURN TO THE MAIN MENU?") : (ru ? "СОХРАНИТЬ НАСТРОЙКИ?" : "SAVE SETTINGS?");
        Text(question, root.transform, new Vector2(0, 65), new Vector2(570, 90), 27);
        Button("YesButton", ru ? RU[4] : EN[4], root.transform, new Vector2(-145, -65), new Vector2(245, 65));
        Button("NoButton", ru ? RU[5] : EN[5], root.transform, new Vector2(145, -65), new Vector2(245, 65));
        return root;
    }
    private static void Save(GameObject root, string path)
    {
        Validate(root);
        PrefabUtility.SaveAsPrefabAsset(root, Output + path + ".prefab"); UnityEngine.Object.DestroyImmediate(root);
    }
    private static void Validate(GameObject root)
    {
        if (root.GetComponentsInChildren<Button>(true).Any(b => b.name == "SettingsButton")) throw new Exception("Excluded button present");
        foreach (var text in root.GetComponentsInChildren<Text>(true))
        {
            if (text.text == "Option") continue;
            var settings = text.GetGenerationSettings(text.rectTransform.rect.size);
            float preferred = text.cachedTextGeneratorForLayout.GetPreferredWidth(text.text, settings) / text.pixelsPerUnit;
            if (preferred > text.rectTransform.rect.width + 2) throw new Exception("Text overflows: " + text.text + " " + preferred);
        }
    }
    private static void Preview(string kind)
    {
        var canvas = CanvasRoot(out Camera camera);
        var title = Text("ATERNA  /  " + kind, canvas.transform, new Vector2(0, 445), new Vector2(1300, 60), 24);
        title.color = Cyan;
        for (int i = 0; i < 2; i++)
        {
            string locale = i == 0 ? "RU" : "EN";
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Output + locale + "/" + kind + ".prefab");
            var root = UnityEngine.Object.Instantiate(prefab, canvas.transform, false);
            ((RectTransform)root.transform).anchoredPosition = new Vector2(i == 0 ? -365 : 365, -12);
            Text(locale, canvas.transform, new Vector2(i == 0 ? -365 : 365, 398), new Vector2(100, 40), 20).color = Cyan;
        }
        Capture(camera, canvas, kind + "-RU-EN.png");
    }
    private static void StatePreview()
    {
        var canvas = CanvasRoot(out Camera camera);
        Text("ATERNA  /  BUTTON STATES", canvas.transform, new Vector2(0, 420), new Vector2(1300, 60), 26).color = Cyan;
        string[] names = { "NORMAL", "HOVER / FOCUS", "PRESSED", "DISABLED" };
        for (int i = 0; i < 4; i++)
        {
            Text(names[i], canvas.transform, new Vector2(-470, 225 - 150 * i), new Vector2(360, 45), 22);
            var b = Button("State", "ПРОДОЛЖИТЬ  /  RESUME", canvas.transform, new Vector2(170, 225 - 150 * i), new Vector2(560, 76));
            b.transition = Selectable.Transition.None;
            b.image.color = i == 0 ? b.colors.normalColor : i == 1 ? b.colors.highlightedColor : i == 2 ? b.colors.pressedColor : b.colors.disabledColor;
        }
        Capture(camera, canvas, "Button-States.png");
    }
    private static GameObject CanvasRoot(out Camera camera)
    {
        var cam = new GameObject("Temporary UI render camera"); camera = cam.AddComponent<Camera>();
        camera.clearFlags = CameraClearFlags.SolidColor; camera.backgroundColor = new Color(0.025f, 0.035f, 0.065f);
        cam.transform.position = new Vector3(0, 0, -10); camera.orthographic = true;
        var root = new GameObject("Temporary UI preview", typeof(RectTransform), typeof(Canvas), typeof(GraphicRaycaster));
        var canvas = root.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceCamera; canvas.worldCamera = camera; canvas.planeDistance = 10;
        return root;
    }
    private static void Capture(Camera camera, GameObject canvas, string file)
    {
        var target = new RenderTexture(1600, 1000, 24); var pixels = new Texture2D(1600, 1000, TextureFormat.RGB24, false);
        var previous = RenderTexture.active;
        try
        {
            camera.targetTexture = target;
            foreach (var text in canvas.GetComponentsInChildren<Text>(true)) font.RequestCharactersInTexture(text.text, text.fontSize, text.fontStyle);
            Canvas.ForceUpdateCanvases();
            camera.Render(); RenderTexture.active = target;
            pixels.ReadPixels(new Rect(0, 0, 1600, 1000), 0, 0); pixels.Apply();
            File.WriteAllBytes("docs/art/ui-preview/" + file, pixels.EncodeToPNG());
        }
        finally
        {
            camera.targetTexture = null; RenderTexture.active = previous;
            UnityEngine.Object.DestroyImmediate(target); UnityEngine.Object.DestroyImmediate(pixels);
            UnityEngine.Object.DestroyImmediate(canvas); UnityEngine.Object.DestroyImmediate(camera.gameObject);
        }
    }
}
