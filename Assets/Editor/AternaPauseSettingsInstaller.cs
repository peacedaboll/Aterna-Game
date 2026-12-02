using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

[InitializeOnLoad]
public static class AternaPauseSettingsInstaller
{
    const string Request="Temp/UIIntegration/shared.request";
    const string Prefab="Assets/Prefabs/UI/Aterna/SharedSettingsPanel.prefab";
    static AternaPauseSettingsInstaller() { EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Request))return;
        File.Delete(Request);
        try { Install();File.WriteAllText("Temp/UIIntegration/shared.result","PASS"); }
        catch(Exception e){File.WriteAllText("Temp/UIIntegration/shared.result",e.ToString());Debug.LogException(e);}
    }
    static GameObject Find(string name)=>UnityEngine.Object.FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject;
    static void Set(SettingsMenuController controller,GameObject back,GameObject button,GameObject confirmation)
    {
        var so=new SerializedObject(controller);
        so.FindProperty("mainMenuPanel").objectReferenceValue=back;
        so.FindProperty("settingsButton").objectReferenceValue=button;
        so.FindProperty("settingsMenuPanel").objectReferenceValue=controller.gameObject;
        so.FindProperty("confirmationPanel").objectReferenceValue=confirmation;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
    static void Wire(Button button,UnityEngine.Events.UnityAction action)
    {button.onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(button.onClick,action);}
    [MenuItem("Tools/Aterna/Connect shared pause settings")]
    public static void Install()
    {
        var active=EditorSceneManager.GetActiveScene();
        if(active.isDirty)throw new Exception("Save the current scene first.");
        var previous=active.path;
        var menuScene=EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");
        var settings=Find("SettingsMenu");var controller=settings.GetComponent<SettingsMenuController>();
        var menu=Find("Menu");var menuButton=Find("SettingsButton");var confirmation=Find("ConfirmationPanel");
        Set(controller,null,null,null);
        settings.SetActive(false);
        if(PrefabUtility.IsPartOfPrefabInstance(settings))PrefabUtility.UnpackPrefabInstance(settings,PrefabUnpackMode.Completely,InteractionMode.AutomatedAction);
        PrefabUtility.SaveAsPrefabAssetAndConnect(settings,Prefab,InteractionMode.AutomatedAction);
        Set(controller,menu,menuButton,confirmation);
        Wire(menuButton.GetComponent<Button>(),controller.OpenSettings);
        confirmation.SetActive(false);
        Wire(confirmation.transform.Find("YesButton").GetComponent<Button>(),controller.ConfirmApplyAndExit);
        Wire(confirmation.transform.Find("NoButton").GetComponent<Button>(),controller.DiscardAndExit);
        EditorSceneManager.MarkSceneDirty(menuScene);EditorSceneManager.SaveScene(menuScene);
        var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(Prefab);
        foreach(var name in new[]{"Traning","Arama"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var pause=Find("PauseCanvas");var pauseController=UnityEngine.Object.FindObjectOfType<PauseMenuController>(true);
            var root=pause.transform.Find("PauseMenuPanel").gameObject;
            var existing=pause.transform.Find("SettingsMenu");if(existing)UnityEngine.Object.DestroyImmediate(existing.gameObject);
            var instance=(GameObject)PrefabUtility.InstantiatePrefab(prefab,pause.transform);instance.name="SettingsMenu";
            var control=instance.GetComponent<SettingsMenuController>();Set(control,root,null,null);
            var so=new SerializedObject(pauseController);so.FindProperty("settingsMenu").objectReferenceValue=control;so.ApplyModifiedPropertiesWithoutUndo();
            Wire(root.transform.Find("SettingsButton").GetComponent<Button>(),pauseController.OpenSettings);
            instance.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();
        AternaLocalizationInstaller.Install();
        if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
    }
}
