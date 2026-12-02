using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UI = AternaUIInstaller;

[InitializeOnLoad]
public static class AternaLocalizationInstaller
{
    const string Confirmation="Assets/Prefabs/UI/Aterna/SettingsConfirmation.prefab";
    static AternaLocalizationInstaller(){EditorApplication.update+=Poll;}
    static void Poll()
    {
        const string request="Temp/UIIntegration/localize.request";
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(request))return;
        bool recover=File.ReadAllText(request).Trim()=="recover";File.Delete(request);
        try{if(recover)EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");Install();File.WriteAllText("Temp/UIIntegration/localize.result","PASS");}catch(Exception e){File.WriteAllText("Temp/UIIntegration/localize.result",e.ToString());Debug.LogException(e);}
    }
    static T Get<T>(GameObject go) where T:Component {var c=go.GetComponent<T>();return c?c:go.AddComponent<T>();}
    static GameObject Find(string name)=>UnityEngine.Object.FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject;
    static void Wire(Button button,UnityEngine.Events.UnityAction action){button.onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(button.onClick,action);}
    static void SetConfirm(SettingsMenuController settings,GameObject panel)
    {var so=new SerializedObject(settings);so.FindProperty("confirmationPanel").objectReferenceValue=panel;so.ApplyModifiedPropertiesWithoutUndo();Wire(panel.transform.Find("YesButton").GetComponent<Button>(),settings.ConfirmApplyAndExit);Wire(panel.transform.Find("NoButton").GetComponent<Button>(),settings.DiscardAndExit);Wire(panel.transform.Find("CancelButton").GetComponent<Button>(),settings.CancelConfirmation);panel.SetActive(false);}
    [MenuItem("Tools/Aterna/Install confirmation and localization")]
    public static void Install()
    {
        if(EditorSceneManager.GetActiveScene().isDirty)throw new Exception("Save current scene before UI installation.");
        string previous=EditorSceneManager.GetActiveScene().path;UI.LoadResources();
        var font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");
        font.TryAddCharacters(string.Concat(AternaLocalization.AllStrings)+"0123456789 %×/vETERNA",out string missing);
        EditorUtility.SetDirty(font);
        var menu=EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");var panel=Find("ConfirmationPanel");
        UI.Confirm(panel,"settings.confirm","ConfirmationPrompt");UI.Place(panel,0,0,760,470);UI.Fit(panel,760,470);
        UI.Place(panel.transform.Find("ConfirmationPrompt").gameObject,0,95,620,140);
        UI.Place(panel.transform.Find("YesButton").gameObject,-155,-40,260,74);UI.Place(panel.transform.Find("NoButton").gameObject,155,-40,260,74);
        var cancel=UI.Child(panel.transform,"CancelButton");UI.Button(cancel,"cancel",0,-155,440,68);
        foreach(var button in panel.GetComponentsInChildren<Button>())button.onClick=new Button.ButtonClickedEvent();
        panel.SetActive(false);PrefabUtility.SaveAsPrefabAsset(panel,Confirmation);
        SetConfirm(Find("SettingsMenu").GetComponent<SettingsMenuController>(),panel);
        LocalizeAll(font);EditorSceneManager.MarkSceneDirty(menu);EditorSceneManager.SaveScene(menu);
        foreach(var path in AssetDatabase.FindAssets("t:Scene",new[]{"Assets/Scenes"}).Select(AssetDatabase.GUIDToAssetPath).Where(p=>p!="Assets/Scenes/Menu.unity"))
        {
            var scene=EditorSceneManager.OpenScene(path);
            if(scene.name=="Traning"||scene.name=="Arama")
            {
                var pause=Find("PauseCanvas");var old=pause.transform.Find("ConfirmationPanel");if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
                var confirm=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Confirmation),pause.transform);confirm.name="ConfirmationPanel";
                UI.Backdrop(confirm);SetConfirm(pause.transform.Find("SettingsMenu").GetComponent<SettingsMenuController>(),confirm);
                GameOver();TrainingLayout();Notifications();
            }
            LocalizeAll(font);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        // Source panel also contains no untranslated placeholder labels.
        var source=PrefabUtility.LoadPrefabContents("Assets/Prefabs/UI/Aterna/SharedSettingsPanel.prefab");
        foreach(var t in source.GetComponentsInChildren<TMP_Text>(true))if(t.text=="Option A")t.text="";
        foreach(var t in source.GetComponentsInChildren<Text>(true))if(t.transform.parent.name=="WindowToggle")Get<LocalizedText>(t.gameObject).SetKey("settings.windowed");
        PrefabUtility.SaveAsPrefabAsset(source,"Assets/Prefabs/UI/Aterna/SharedSettingsPanel.prefab");PrefabUtility.UnloadPrefabContents(source);
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
    }
    static void GameOver()
    {
        var root=Find("GameOverPanel");GameObject canvas;
        var existing=UnityEngine.Object.FindObjectsOfType<Canvas>(true).FirstOrDefault(c=>c.name=="GameOverCanvas");
        canvas=existing?existing.gameObject:new GameObject("GameOverCanvas",typeof(RectTransform));canvas.SetActive(true);UI.Canvas(canvas,200);root.transform.SetParent(canvas.transform,false);UI.Stretch(root);
        var background=Get<Image>(root);background.sprite=null;background.color=new Color(.025f,.035f,.065f,.98f);background.raycastTarget=true;
        var frame=UI.Child(root.transform,"Aterna Defeat Frame");UI.Place(frame,0,0,1000,680);UI.Skin(frame,true);UI.Fit(frame,1000,680);
        var title=root.GetComponentsInChildren<TMP_Text>(true).First(t=>t.name=="GameOverTitle").gameObject;title.transform.SetParent(frame.transform,false);UI.Place(title,0,205,800,90);UI.Text(title,"gameover.title",52);
        UI.Label(frame.transform,"Defeat Message","gameover.message",0,70,800,120,28);
        var restart=root.GetComponentsInChildren<Button>(true).First(b=>b.name=="ContinueButton");restart.transform.SetParent(frame.transform,false);UI.Button(restart.gameObject,"gameover.restart",0,-85,620,84);
        var exit=root.GetComponentsInChildren<Button>(true).First(b=>b.name=="SurrenderButton");exit.transform.SetParent(frame.transform,false);UI.Button(exit.gameObject,"gameover.menu",0,-205,620,84);
        var controller=Get<GameOverMenu>(root);var config=new SerializedObject(controller);config.FindProperty("mainMenuSceneName").stringValue="Menu";config.ApplyModifiedPropertiesWithoutUndo();Wire(restart,controller.RestartGame);Wire(exit,controller.GoToMainMenu);
        foreach(var extra in root.GetComponentsInChildren<GameOverMenu>(true))if(extra!=controller)UnityEngine.Object.DestroyImmediate(extra);
        root.SetActive(false);
    }
    static void TrainingLayout()
    {
        var training=UnityEngine.Object.FindObjectOfType<TrainingManager>(true);if(!training)return;
        var so=new SerializedObject(training);if(so.FindProperty("tutorialText")==null)return;var tutorial=(TMP_Text)so.FindProperty("tutorialText").objectReferenceValue;var objective=(TMP_Text)so.FindProperty("objectiveText").objectReferenceValue;
        if(tutorial)
        {
            var canvas=tutorial.GetComponentInParent<Canvas>();UI.Canvas(canvas.gameObject,10);
            tutorial.transform.SetParent(canvas.transform,false);
            // Anchor the tutorial independently from the world and allow both languages to wrap.
            UI.Place(tutorial.gameObject,0,0,760,300);var r=tutorial.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(0,-300);tutorial.fontSize=26;tutorial.enableWordWrapping=true;tutorial.color=new Color(.96f,.91f,.79f);tutorial.alignment=TextAlignmentOptions.TopLeft;
        }
        if(objective)
        {
            var canvas=tutorial.GetComponentInParent<Canvas>();
            var separate=UI.Label(canvas.transform,"Training Objective",null,0,0,760,80,26);
            so.FindProperty("objectiveText").objectReferenceValue=separate;so.ApplyModifiedPropertiesWithoutUndo();
            var r=separate.rectTransform;r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(0,-55);
        }
        var progress=(Slider)so.FindProperty("progressBar").objectReferenceValue;
        if(progress)
        {
            var canvas=tutorial.GetComponentInParent<Canvas>();progress.transform.SetParent(canvas.transform,false);UI.Place(progress.gameObject,0,0,700,16);
            var r=(RectTransform)progress.transform;r.anchorMin=r.anchorMax=new Vector2(.5f,1);r.anchoredPosition=new Vector2(0,-115);progress.interactable=false;
        }
    }
    static void LocalizeAll(TMP_FontAsset font)
    {
        foreach(var t in UnityEngine.Object.FindObjectsOfType<TMP_Text>(true))
        {
            t.font=font;t.fontSharedMaterial=font.material;
            if(t.text=="Option A"){t.text="";continue;}
            var key=Key(t.text,t.name);if(key!=null)Get<LocalizedText>(t.gameObject).SetKey(key);
            var localized=t.GetComponent<LocalizedText>();
            if(localized && localized.Key.StartsWith("map."))
            {
                var parent=t.transform.parent.name=="Region Caption"?t.transform.parent.parent:t.transform.parent;
                var frame=UI.Child(parent,"Region Caption");UI.Place(frame,0,-90,300,65);UI.Skin(frame);
                t.transform.SetParent(frame.transform,false);UI.Stretch(t.gameObject,6);t.gameObject.SetActive(true);
                t.enableAutoSizing=true;t.fontSize=30;t.fontSizeMin=22;t.fontSizeMax=30;t.alignment=TextAlignmentOptions.Center;
            }
            if(t.name=="ChoiceTitle"){t.fontSize=52;t.enableAutoSizing=true;t.fontSizeMin=32;t.fontSizeMax=52;}
        }
        foreach(var t in UnityEngine.Object.FindObjectsOfType<Text>(true))
        {
            var key=Key(t.text,t.name);if(key==null && t.transform.parent && t.transform.parent.name=="WindowToggle")key="settings.windowed";
            if(key!=null){var go=t.gameObject;int size=Mathf.Max(t.fontSize,t.resizeTextForBestFit?t.resizeTextMaxSize:24);var tmp=UI.Text(go,key,size);tmp.enableAutoSizing=true;tmp.fontSizeMin=Mathf.Min(20,size);tmp.fontSizeMax=size;tmp.overflowMode=TextOverflowModes.Ellipsis;}
        }
    }
    static void Notifications()
    {
        var hud=UnityEngine.Object.FindObjectOfType<PlayerHUD>(true);if(!hud)return;
        var existing=UnityEngine.Object.FindObjectsOfType<Canvas>(true).FirstOrDefault(c=>c.name=="NotificationCanvas");
        var canvas=existing?existing.gameObject:UI.Child(null,"NotificationCanvas");UI.Canvas(canvas,30);
        var panel=UI.Child(canvas.transform,"NotificationPanel");UI.Place(panel,0,0,900,130);UI.Skin(panel,true);
        var rect=(RectTransform)panel.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,0);rect.anchoredPosition=new Vector2(0,110);
        var text=UI.Label(panel.transform,"Notification Message",null,0,0,780,90,26);
        var so=new SerializedObject(hud);so.FindProperty("notificationPanel").objectReferenceValue=panel;so.FindProperty("notificationText").objectReferenceValue=text;so.ApplyModifiedPropertiesWithoutUndo();panel.SetActive(false);
    }
    static string Key(string value,string name)
    {
        if(string.IsNullOrWhiteSpace(value))return null;
        switch(value.Trim())
        {
            case "CHOISE YOUR PLAYER":case "CHOOSE YOUR CHARACTER":return "choice.title";
            case "LOADING":return "loading.wait";
            case "CTOWN":return "map.ctown";
            case "BATAVA":return "map.batava";
            case "ARAMA":return "map.arama";
            case "СПОСОБНОСТИ":return "character.abilities";
            case "Имя:":return "character.name";
            case "2 / LMB / SPACE":return "hint.grapple";
            case "КОНЕЦ ИГРЫ":return "gameover.title";
            default:return null;
        }
    }
}
