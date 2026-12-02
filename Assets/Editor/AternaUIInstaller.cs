using System;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.TextCore.LowLevel;

[InitializeOnLoad]
public static class AternaUIInstaller
{
    const string Art="Assets/Art/UI/AternaUI/";
    static Sprite button,panel;
    static TMP_FontAsset font;
    static readonly Color Cream=new Color(.96f,.91f,.79f);
    static readonly Color Cyan=new Color(.4f,.9f,.88f);
    static AternaUIInstaller() { EditorApplication.update+=Poll; }
    static void Poll()
    {
        if(EditorApplication.isCompiling || EditorApplication.isUpdating || EditorApplication.isPlayingOrWillChangePlaymode) return;
        if(!File.Exists("Temp/UIIntegration/install.request")) return;
        File.Delete("Temp/UIIntegration/install.request");
        try { Install(); File.WriteAllText("Temp/UIIntegration/install.result","PASS"); }
        catch(Exception e) { File.WriteAllText("Temp/UIIntegration/install.result",e.ToString()); Debug.LogException(e); }
    }
    [MenuItem("Tools/Aterna/Install scene UI")]
    public static void Install()
    {
        if(EditorSceneManager.GetActiveScene().isDirty) throw new Exception("Save current scene before installing UI.");
        string previous=EditorSceneManager.GetActiveScene().path;
        button=AssetDatabase.LoadAllAssetsAtPath(Art+"Aterna_Button.png").OfType<Sprite>().Single();
        panel=AssetDatabase.LoadAllAssetsAtPath(Art+"Aterna_Panel.png").OfType<Sprite>().Single();
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Art+"AternaUI SDF.asset");
        if(!font)
        {
            var source=AssetDatabase.LoadAssetAtPath<Font>("Assets/Font/LiberationSans.ttf");
            if(!source) source=AssetDatabase.LoadAssetAtPath<Font>("Assets/TextMesh Pro/Fonts/LiberationSans.ttf");
            font=TMP_FontAsset.CreateFontAsset(source,64,8,GlyphRenderMode.SDFAA,2048,2048,AtlasPopulationMode.Dynamic,true);
            font.name="AternaUI SDF"; font.isMultiAtlasTexturesEnabled=true;
            AssetDatabase.CreateAsset(font,Art+"AternaUI SDF.asset");
            AssetDatabase.AddObjectToAsset(font.material,font);
            foreach(var texture in font.atlasTextures) AssetDatabase.AddObjectToAsset(texture,font);
            string chars=string.Concat(AternaLocalization.AllStrings)+"РусскийEnglish0123456789 ×%ATERNA";
            font.TryAddCharacters(chars,out string missing); if(!string.IsNullOrEmpty(missing)) Debug.LogWarning("UI font missing: "+missing);
            EditorUtility.SetDirty(font);
        }
        foreach(string scene in new[]{"Menu","Traning","Arama"})
        {
            var s=EditorSceneManager.OpenScene("Assets/Scenes/"+scene+".unity");
            if(scene=="Menu") Menu(); else Gameplay();
            EditorSceneManager.MarkSceneDirty(s); EditorSceneManager.SaveScene(s);
        }
        AssetDatabase.SaveAssets();
        AternaPauseSettingsInstaller.Install();
        if(!string.IsNullOrEmpty(previous)) EditorSceneManager.OpenScene(previous);
    }
    internal static void LoadResources()
    {
        button=AssetDatabase.LoadAllAssetsAtPath(Art+"Aterna_Button.png").OfType<Sprite>().Single();
        panel=AssetDatabase.LoadAllAssetsAtPath(Art+"Aterna_Panel.png").OfType<Sprite>().Single();
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Art+"AternaUI SDF.asset");
    }
    static T Get<T>(GameObject go) where T:Component { var component=go.GetComponent<T>(); return component ? component : go.AddComponent<T>(); }
    static GameObject Find(string name) { return UnityEngine.Object.FindObjectsOfType<Transform>(true).First(t=>t.name==name).gameObject; }
    internal static GameObject Child(Transform p,string name) { var t=p?p.Find(name):null; if(t) return t.gameObject; var go=new GameObject(name,typeof(RectTransform)); go.transform.SetParent(p,false); return go; }
    internal static void Place(GameObject go,float x,float y,float w,float h)
    {
        var r=(RectTransform)go.transform; r.anchorMin=r.anchorMax=r.pivot=Vector2.one*.5f; r.localScale=Vector3.one; r.localRotation=Quaternion.identity; r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(w,h);
    }
    internal static void Stretch(GameObject go,float inset=0)
    {
        var r=(RectTransform)go.transform; r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.pivot=Vector2.one*.5f;r.offsetMin=Vector2.one*inset;r.offsetMax=-Vector2.one*inset;r.localScale=Vector3.one;
    }
    internal static Image Skin(GameObject go,bool isPanel=false)
    {
        var im=Get<Image>(go);
        if(isPanel)
        {
            im.sprite=null;im.color=new Color(.025f,.035f,.065f,1);
            var border=Child(go.transform,"Aterna Border");Stretch(border);border.SetActive(true);border.transform.SetAsFirstSibling();
            var art=Get<Image>(border);art.sprite=panel;art.type=Image.Type.Sliced;art.pixelsPerUnitMultiplier=2.2f;art.color=Color.white;art.raycastTarget=false;
        }
        else { im.sprite=button;im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=5;im.color=Color.white; }
        return im;
    }
    internal static TMP_Text Text(GameObject go,string key,int size=28)
    {
        var old=go.GetComponent<Text>(); if(old) UnityEngine.Object.DestroyImmediate(old);
        foreach(var effect in go.GetComponents<BaseMeshEffect>()) UnityEngine.Object.DestroyImmediate(effect);
        var t=Get<TextMeshProUGUI>(go);t.font=font;t.fontSharedMaterial=font.material;t.fontSize=size;t.enableAutoSizing=false;t.color=Cream;t.alignment=TextAlignmentOptions.Center;t.enableWordWrapping=true;t.overflowMode=TextOverflowModes.Overflow;t.raycastTarget=false;t.margin=new Vector4(8,4,8,4);
        if(!string.IsNullOrEmpty(key)) { Get<LocalizedText>(go).SetKey(key); t.text=AternaLocalization.Get(key,GameLanguage.Russian); }
        return t;
    }
    internal static TMP_Text Label(Transform parent,string name,string key,float x,float y,float w,float h,int size=28)
    { var go=Child(parent,name);Place(go,x,y,w,h);return Text(go,key,size); }
    internal static void Button(GameObject go,string key,float x,float y,float w=440,float h=70)
    {
        Place(go,x,y,w,h);var im=Skin(go);var b=Get<Button>(go); b.targetGraphic=im;Colors(b);
        var texts=go.GetComponentsInChildren<Graphic>(true).Where(g=>g is Text || g is TMP_Text).ToArray();
        GameObject label=texts.Length>0?texts[0].gameObject:Child(go.transform,"Label");
        foreach(var extra in texts.Skip(1)) extra.gameObject.SetActive(false);
        Stretch(label,12);Text(label,key,28);
    }
    static void Colors(Selectable control)
    {
        control.transition=Selectable.Transition.ColorTint;control.spriteState=default;
        var c=control.colors;c.normalColor=Color.white;c.highlightedColor=new Color(.78f,1f,1f);c.selectedColor=c.highlightedColor;c.pressedColor=new Color(.55f,.75f,.8f);c.disabledColor=new Color(.4f,.4f,.4f,.7f);c.fadeDuration=.1f;control.colors=c;
        var n=control.navigation;n.mode=Navigation.Mode.Automatic;control.navigation=n;
    }
    internal static void Canvas(GameObject go,int order)
    {
        var c=Get<Canvas>(go);c.enabled=true;c.renderMode=RenderMode.ScreenSpaceOverlay;c.worldCamera=null;c.sortingOrder=order;c.pixelPerfect=false;
        var scaler=Get<CanvasScaler>(go);scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1600,900);scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;scaler.referencePixelsPerUnit=100;Get<GraphicRaycaster>(go);
        go.transform.localScale=Vector3.one;
    }
    internal static void Fit(GameObject go,float w,float h,Vector2 center=default)
    { var f=Get<AternaPanelFitter>(go);f.authoredSize=new Vector2(w,h);f.contentCenter=center; }
    internal static void Backdrop(GameObject target)
    {
        var go=Child(target.transform.parent,target.name+" Dim");Stretch(go);var im=Get<Image>(go);im.sprite=null;im.color=new Color(.015f,.025f,.05f,.86f);im.raycastTarget=true;Get<AternaModalBackdrop>(go).panel=target;go.transform.SetSiblingIndex(target.transform.GetSiblingIndex());target.transform.SetSiblingIndex(go.transform.GetSiblingIndex()+1);im.enabled=target.activeSelf;
    }
    internal static void Confirm(GameObject root,string key,string prompt)
    {
        Place(root,0,0,760,390);Skin(root,true);Fit(root,760,390);
        Label(root.transform,prompt,key,0,70,620,155,30);
        Button(root.transform.Find("YesButton").gameObject,"yes",-155,-105,260,74);
        Button(root.transform.Find("NoButton").gameObject,"no",155,-105,260,74);
        Backdrop(root);
    }
    static void Dropdown(TMP_Dropdown dropdown)
    {
        Skin(dropdown.gameObject);Colors(dropdown);
        foreach(var t in dropdown.GetComponentsInChildren<TMP_Text>(true)) { t.font=font;t.fontSize=24;t.color=Cream;t.enableAutoSizing=false;t.margin=new Vector4(12,2,12,2); }
        var template=dropdown.template;template.sizeDelta=new Vector2(0,240);
        var bg=template.GetComponent<Image>();if(bg){bg.sprite=panel;bg.type=Image.Type.Sliced;bg.pixelsPerUnitMultiplier=5;bg.color=Color.white;}
        foreach(var image in template.GetComponentsInChildren<Image>(true))
        { if(image==bg)continue;if(image.name.Contains("Background"))image.color=new Color(.12f,.2f,.25f);else image.color=Cyan; }
        var item=dropdown.itemText.transform.parent as RectTransform;if(item)item.sizeDelta=new Vector2(item.sizeDelta.x,42);
        var arrow=dropdown.transform.Find("Arrow");if(arrow)Get<Image>(arrow.gameObject).color=Cyan;
        dropdown.captionText.alignment=TextAlignmentOptions.MidlineLeft;
        if(arrow)arrow.gameObject.SetActive(false);
        var indicator=Label(dropdown.transform,"Aterna Arrow",null,140,0,30,40,22);indicator.text="v";indicator.color=Cyan;
    }
    static void Menu()
    {
        var canvas=Find("CanvasMenu");Canvas(canvas,0);
        var background=canvas.transform.Find("Image");if(background){Stretch(background.gameObject);var im=Get<Image>(background.gameObject);im.sprite=null;im.color=new Color(.025f,.04f,.065f);im.raycastTarget=false;}
        var menu=canvas.transform.Find("Menu").gameObject;Place(menu,0,0,700,700);Skin(menu,true);Fit(menu,700,700);
        foreach(var child in menu.GetComponentsInChildren<Graphic>(true)) if(child.gameObject!=menu && child.name!="Aterna Border" && !child.GetComponent<Button>() && !child.GetComponentInParent<Button>()) child.gameObject.SetActive(false);
        var title=Label(menu.transform,"Aterna Title",null,0,230,560,100,64);title.text="ATERNA";title.gameObject.SetActive(true);
        var start=Find("StartButton");start.transform.SetParent(menu.transform,false);Button(start,"menu.start",0,85);
        var exit=Find("ExitButton");exit.transform.SetParent(menu.transform,false);Button(exit,"menu.exit",0,-145);
        var settings=Find("SettingsMenu");var controller=settings.GetComponent<SettingsMenuController>();
        var sb=Find("SettingsButton");sb.transform.SetParent(menu.transform,false);Button(sb,"menu.settings",0,-30);
        sb.GetComponent<Button>().onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(sb.GetComponent<Button>().onClick,controller.OpenSettings);
        Place(settings,0,0,820,780);Skin(settings,true);Fit(settings,820,780);Backdrop(settings);
        var old=settings.transform.Find("SettingsText");Place(old.gameObject,0,288,650,78);Text(old.gameObject,"settings.title",42);
        var rd=settings.transform.Find("ResolutionDropdown").GetComponent<TMP_Dropdown>();Place(rd.gameObject,150,165,330,64);Dropdown(rd);
        Label(settings.transform,"Resolution Label","settings.resolution",-180,165,230,64,26);
        var slider=settings.transform.Find("AudioSlider").GetComponent<Slider>();Place(slider.gameObject,120,55,280,40);
        Label(settings.transform,"Volume Label","settings.volume",-180,55,230,64,26);
        controller.volumeValueLabel=Label(settings.transform,"Volume Value",null,310,55,90,50,24);controller.volumeValueLabel.text="100%";
        foreach(var im in slider.GetComponentsInChildren<Image>(true)) { im.sprite=button;im.type=Image.Type.Sliced;im.pixelsPerUnitMultiplier=12;im.color=im.name=="Fill"||im.name=="Handle"?Cyan:Color.white; }
        var fill=slider.fillRect;fill.anchorMin=Vector2.zero;fill.anchorMax=Vector2.one;fill.offsetMin=fill.offsetMax=Vector2.zero;
        slider.handleRect.sizeDelta=new Vector2(14,0);var handleImage=slider.handleRect.GetComponent<Image>();handleImage.sprite=null;handleImage.color=Cyan;Colors(slider);
        var toggle=settings.transform.Find("WindowToggle").GetComponent<Toggle>();Place(toggle.gameObject,150,-55,330,64);
        var label=toggle.GetComponentInChildren<Text>(true);if(label)label.gameObject.SetActive(false);var tl=toggle.GetComponentInChildren<TMP_Text>(true);if(tl)tl.gameObject.SetActive(false);
        Label(settings.transform,"Window Label","settings.windowed",-180,-55,230,64,26);
        var tb=toggle.transform.Find("Background").gameObject;Place(tb,0,0,48,48);Skin(tb);var check=toggle.graphic as Image;check.color=Cyan;Place(check.gameObject,0,0,24,24);Colors(toggle);
        var ld=settings.transform.Find("LaguageDropdown").GetComponent<TMP_Dropdown>();Place(ld.gameObject,150,-165,330,64);Dropdown(ld);
        Label(settings.transform,"Language Label","settings.language",-180,-165,230,64,26);
        Button(settings.transform.Find("ExitSettings").gameObject,"settings.back",0,-285);
        var confirm=Find("ConfirmationPanel");Confirm(confirm,"settings.confirm","ConfirmationPrompt");
        settings.SetActive(false);confirm.SetActive(false);menu.SetActive(true);sb.SetActive(true);
    }
    static void Wire(Button button, UnityEngine.Events.UnityAction action)
    { button.onClick=new Button.ButtonClickedEvent();UnityEventTools.AddPersistentListener(button.onClick,action); }
    static void Gameplay()
    {
        var pause=Find("PauseCanvas");Canvas(pause,100);var pi=Get<Image>(pause);pi.sprite=null;pi.color=new Color(.01f,.02f,.04f,.78f);
        var root=pause.transform.Find("PauseMenuPanel").gameObject;Place(root,0,0,960,1080);
        var ri=root.GetComponent<Image>();if(ri){ri.sprite=null;ri.color=Color.clear;}
        var frame=Child(root.transform,"Aterna Frame");Place(frame,97.816f,0,920,1080);Skin(frame,true);frame.transform.SetAsFirstSibling();Get<Image>(frame).raycastTarget=false;
        Fit(root,960,1080,new Vector2(97.816f,0));
        var title=root.transform.Find("TitleText");Place(title.gameObject,97.816f,420,760,110);Text(title.gameObject,"pause.title",48);
        Button(root.transform.Find("ResumeButton").gameObject,"pause.resume",97.816f,244,669,125);
        Button(root.transform.Find("MainMenuButton").gameObject,"pause.main",97.816f,-212,669,125);
        Button(root.transform.Find("QuitButton").gameObject,"pause.quit",97.816f,-418,669,124);
        // Shared artwork only; the future in-level settings action keeps its existing wiring.
        var settingsButton=root.transform.Find("SettingsButton").gameObject;
        var settingsImage=Skin(settingsButton);var settingsControl=settingsButton.GetComponent<Button>();settingsControl.targetGraphic=settingsImage;Colors(settingsControl);
        var settingsLabel=settingsButton.GetComponentsInChildren<Graphic>(true).First(g=>g is Text || g is TMP_Text).gameObject;
        Stretch(settingsLabel,12);Text(settingsLabel,"menu.settings",28);
        var confirm=pause.transform.Find("ConfirmExitPanel").gameObject;Confirm(confirm,"pause.confirm","QuestionText");confirm.SetActive(false);
        var controller=UnityEngine.Object.FindObjectOfType<PauseMenuController>(true);
        if(!controller)controller=new GameObject("PauseMenuManager").AddComponent<PauseMenuController>();
        var so=new SerializedObject(controller);so.FindProperty("mainMenuSceneName").stringValue="Menu";
        so.FindProperty("pauseRoot").objectReferenceValue=pause;so.FindProperty("pauseMenuPanel").objectReferenceValue=root;so.FindProperty("confirmExitPanel").objectReferenceValue=confirm;so.ApplyModifiedPropertiesWithoutUndo();
        Wire(root.transform.Find("ResumeButton").GetComponent<Button>(),controller.ResumeGame);
        Wire(root.transform.Find("MainMenuButton").GetComponent<Button>(),controller.OpenExitConfirmation);
        Wire(root.transform.Find("QuitButton").GetComponent<Button>(),controller.QuitGame);
        Wire(confirm.transform.Find("YesButton").GetComponent<Button>(),controller.ConfirmExitToMainMenu);
        Wire(confirm.transform.Find("NoButton").GetComponent<Button>(),controller.CancelExitConfirmation);
        var excludedLabel=root.transform.Find("SettingsButton").GetComponentInChildren<Text>(true);
        if(excludedLabel)Get<LocalizedText>(excludedLabel.gameObject).SetKey("menu.settings");
        var tab=Find("TabCanvasPlayer");Canvas(tab,80);tab.SetActive(true);
        var player=tab.transform.Find("PlayerPanel").gameObject;
        foreach(Transform sibling in tab.transform) if(sibling.gameObject!=player) sibling.gameObject.SetActive(false);
        Place(player,0,0,1050,760);Skin(player,true);Fit(player,1050,760);
        Label(player.transform,"Character Title","character.title",0,285,900,70,42);
        var info=player.transform.Find("CharackterInfo");Place(info.gameObject,-220,-5,440,450);var text=Text(info.gameObject,null,24);text.alignment=TextAlignmentOptions.TopLeft;
        Label(player.transform,"Equipment Title","equipment.title",240,180,380,60,28);
        var equip=Get<AternaEquipmentView>(player);
        for(int i=0;i<3;i++) { var row=Child(player.transform,"Equipment Row "+i);Place(row,240,80-i*120,360,96);Skin(row);var rt=Label(row.transform,"Text",null,0,0,300,90,25);if(i==0)equip.sword=rt;if(i==1)equip.hook=rt;if(i==2)equip.gun=rt; }
        Label(player.transform,"Close Hint","character.close",0,-292,800,50,24);
        foreach(var hud in UnityEngine.Object.FindObjectsOfType<PlayerHUD>(true))
        {
            var hs=new SerializedObject(hud);hs.FindProperty("characterPanel").objectReferenceValue=player;hs.FindProperty("characterInfo").objectReferenceValue=text;hs.FindProperty("equipment").objectReferenceValue=UnityEngine.Object.FindObjectOfType<PlayerEquipment>();hs.ApplyModifiedPropertiesWithoutUndo();
        }
        player.SetActive(false);
        foreach(var t in UnityEngine.Object.FindObjectsOfType<TMP_Text>(true)) if(t.transform.IsChildOf(tab.transform)) { t.font=font;t.fontSharedMaterial=font.material; }
        pause.SetActive(false);
    }
}
