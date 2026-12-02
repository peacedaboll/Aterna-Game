using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[InitializeOnLoad]
public static class AternaResponsiveInstaller
{
    const string Dir = "Temp/ResponsiveReview/";
    static AternaResponsiveInstaller() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists(Dir+"request")) return;
        string command = File.ReadAllText(Dir+"request").Trim(); File.Delete(Dir+"request");
        try { if(command=="dump") Dump(); else Install(); File.WriteAllText(Dir+"result", "PASS "+command); }
        catch(Exception e) { File.WriteAllText(Dir+"result",e.ToString()); Debug.LogException(e); }
    }
    static string PathOf(Transform t) => t.parent ? PathOf(t.parent)+"/"+t.name : t.name;
    static void Dump()
    {
        if (SceneManager.GetActiveScene().isDirty) throw new Exception("Save scene changes first.");
        string original = SceneManager.GetActiveScene().path;
        var lines = new List<string>();
        foreach(var entry in EditorBuildSettings.scenes.Where(s=>s.enabled))
        {
            var scene = EditorSceneManager.OpenScene(entry.path); lines.Add("SCENE "+scene.name);
            Canvas.ForceUpdateCanvases();
            foreach(var canvas in UnityEngine.Object.FindObjectsOfType<Canvas>(true))
            {
                var scaler = canvas.GetComponent<CanvasScaler>();
                lines.Add($"CANVAS {PathOf(canvas.transform)} active={canvas.gameObject.activeSelf} mode={canvas.renderMode} order={canvas.sortingOrder} scale={scaler?.uiScaleMode} ref={scaler?.referenceResolution} match={scaler?.screenMatchMode}");
                foreach(var rect in canvas.GetComponentsInChildren<RectTransform>(true).Where(r=>r.GetComponent<Graphic>() || r.parent==canvas.transform))
                {
                    var image=rect.GetComponent<Image>(); var text=rect.GetComponent<TMP_Text>();
                    string sprite = image && image.sprite ? image.sprite.name : "";
                    lines.Add($"  {PathOf(rect)} active={rect.gameObject.activeSelf} anchors={rect.anchorMin}/{rect.anchorMax} pivot={rect.pivot} pos={rect.anchoredPosition} size={rect.sizeDelta} scale={rect.localScale} image={sprite} text={text?.text?.Replace('\n',' ')}");
                }
            }
        }
        File.WriteAllLines(Dir+"before.txt",lines); EditorSceneManager.OpenScene(original);
    }
    [MenuItem("Tools/Aterna/Fix responsive UI")]
    public static void Install()
    {
        if (SceneManager.GetActiveScene().isDirty) throw new Exception("Save scene changes first.");
        string original = SceneManager.GetActiveScene().path;
        Directory.CreateDirectory(Dir+"backups");
        foreach(string name in new[]{"Traning","Arama"})
        {
            string path = "Assets/Scenes/"+name+".unity";
            if(!File.Exists(Dir+"backups/"+name+".unity")) File.Copy(path,Dir+"backups/"+name+".unity");
            var scene = EditorSceneManager.OpenScene(path);
            var canvas = UnityEngine.Object.FindObjectsOfType<Canvas>(true).Single(c=>c.name=="HealthCanvas");
            var scaler=canvas.GetComponent<CanvasScaler>();
            scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution=new Vector2(1600,900); scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            canvas.renderMode=RenderMode.ScreenSpaceOverlay; canvas.worldCamera=null; canvas.sortingOrder=20;
            var root = canvas.transform.Find("Player Status") as RectTransform;
            if(!root) root = new GameObject("Player Status",typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(canvas.transform,false);
            TopLeft(root,24,-24,160,246);
            var group=root.GetComponent<CanvasGroup>(); if(!group)group=root.gameObject.AddComponent<CanvasGroup>();
            group.blocksRaycasts=false; group.interactable=false;
            var portrait=canvas.GetComponentsInChildren<Image>(true).Single(i=>i.name=="Image");
            var health=canvas.GetComponentsInChildren<Slider>(true).Single();
            var label=canvas.GetComponentsInChildren<TMP_Text>(true).Single(t=>t.name=="HealthText");
            portrait.transform.SetParent(root,false); TopLeft(portrait.rectTransform,0,0,160,160); portrait.preserveAspect=true;
            health.transform.SetParent(root,false); TopLeft(health.transform as RectTransform,0,-178,160,20);
            health.interactable=false; health.transition=Selectable.Transition.None;
            var nav=health.navigation;nav.mode=Navigation.Mode.None;health.navigation=nav;
            label.transform.SetParent(root,false); TopLeft(label.rectTransform,0,-210,160,34);
            label.fontSize=26;label.enableAutoSizing=false;label.alignment=TextAlignmentOptions.Center;
            label.overflowMode=TextOverflowModes.Overflow;label.margin=Vector4.zero;
            foreach(var graphic in root.GetComponentsInChildren<Graphic>(true))graphic.raycastTarget=false;
            if(name=="Arama")
            {
                var value=UnityEngine.Object.FindObjectOfType<Aterna.Arama.AramaEndUI>(true).healthValue;
                value.rectTransform.sizeDelta=new Vector2(700,44);value.rectTransform.anchoredPosition=new Vector2(0,-34);
                value.fontSize=22;value.enableAutoSizing=false;value.margin=Vector4.zero;
            }
            if(name=="Traning")
            {
                var training=UnityEngine.Object.FindObjectOfType<TrainingManager>();
                var config=new SerializedObject(training);var progressProperty=config.FindProperty("progressBar");var progress=progressProperty!=null?(Slider)progressProperty.objectReferenceValue:null;
                if(progress && progress.handleRect) {progress.handleRect.gameObject.SetActive(false);progress.handleRect=null;}
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        const string choicePath="Assets/Scenes/ChoiseCharacter.unity";
        if(!File.Exists(Dir+"backups/ChoiseCharacter.unity"))File.Copy(choicePath,Dir+"backups/ChoiseCharacter.unity");
        var choice=EditorSceneManager.OpenScene(choicePath);
        var choiceCanvas=UnityEngine.Object.FindObjectOfType<Canvas>();var choiceScaler=choiceCanvas.GetComponent<CanvasScaler>();
        choiceScaler.referenceResolution=new Vector2(1600,900);choiceScaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
        var background=choiceCanvas.transform.Find("Panel") as RectTransform;
        background.anchorMin=Vector2.zero;background.anchorMax=Vector2.one;background.offsetMin=background.offsetMax=Vector2.zero;
        var content=choiceCanvas.transform.Find("Character Selection") as RectTransform;
        if(!content)content=new GameObject("Character Selection",typeof(RectTransform)).GetComponent<RectTransform>();
        content.SetParent(choiceCanvas.transform,false);Center(content,0,0,1120,720);
        var fitter=content.GetComponent<AternaPanelFitter>();if(!fitter)fitter=content.gameObject.AddComponent<AternaPanelFitter>();
        fitter.authoredSize=new Vector2(1120,720);fitter.contentCenter=Vector2.zero;
        foreach(string name in new[]{"MainPlayer","SecretPlayer","ChoiceTitle"})
        {
            var element=choiceCanvas.GetComponentsInChildren<RectTransform>(true).Single(r=>r.name==name);
            element.SetParent(content,false);
            if(name=="ChoiceTitle")Center(element,0,250,1000,100);
            else {Center(element,name=="MainPlayer"?-260:260,-65,360,360);element.GetComponent<Image>().preserveAspect=true;}
        }
        EditorSceneManager.MarkSceneDirty(choice);EditorSceneManager.SaveScene(choice);
        EditorSceneManager.OpenScene(original);
    }
    static void Center(RectTransform rect,float x,float y,float width,float height)
    {
        rect.anchorMin=rect.anchorMax=rect.pivot=Vector2.one*.5f;rect.anchoredPosition=new Vector2(x,y);
        rect.sizeDelta=new Vector2(width,height);rect.localScale=Vector3.one;rect.localRotation=Quaternion.identity;
    }
    static void TopLeft(RectTransform rect,float x,float y,float width,float height)
    {
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0,1);
        rect.anchoredPosition=new Vector2(x,y);rect.sizeDelta=new Vector2(width,height);rect.localScale=Vector3.one;
        rect.localRotation=Quaternion.identity;
    }
}
