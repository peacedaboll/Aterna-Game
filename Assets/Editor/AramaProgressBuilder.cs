using System;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UI = AternaUIInstaller;
using L = AramaLevelBuilder;

[InitializeOnLoad]
public static class AramaProgressBuilder
{
    static AramaProgressBuilder() { EditorApplication.update += Tick; }
    static void Tick()
    {
        const string request = "Temp/AramaProgress/install.request";
        if (!File.Exists(request) || EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode) return;
        File.Delete(request);
        try { Install(); File.WriteAllText("Temp/AramaProgress/install.result", "PASS installed"); }
        catch(Exception e) { File.WriteAllText("Temp/AramaProgress/install.result", e.ToString()); Debug.LogException(e); }
    }
    static T Get<T>(GameObject go) where T:Component { var c=go.GetComponent<T>(); return c ? c : go.AddComponent<T>(); }
    static void Wire(GameObject go, UnityEngine.Events.UnityAction action) { var b=go.GetComponent<Button>(); b.onClick=new Button.ButtonClickedEvent(); UnityEventTools.AddPersistentListener(b.onClick,action); }
    static void Delete(string name) { var go=GameObject.Find(name); if(go) UnityEngine.Object.DestroyImmediate(go); }
    static GameObject Panel(Transform parent,string name,float w,float h) { var go=UI.Child(parent,name); UI.Place(go,0,0,w,h);UI.Skin(go,true);UI.Fit(go,w,h);return go; }
    static GameObject Button(Transform parent,string name,string key,float y) { var go=UI.Child(parent,name);UI.Button(go,key,0,y,650,78);return go; }
    [MenuItem("Tools/Aterna/Install Arama Progression")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode) throw new InvalidOperationException("Stop Play Mode before installing progression.");
        if(SceneManager.GetActiveScene().isDirty) throw new InvalidOperationException("Save scene changes before installing progression.");
        UI.LoadResources();
        var scene=EditorSceneManager.OpenScene(L.ScenePath);
        Delete("Arama — Regent aftermath"); Delete("AramaEndCanvas");
        Delete("Unfinished eastern roots");
        var root=new GameObject("Arama — Regent aftermath"); L.SetAuthoringRoot(root.transform);
        L.Ground("08 Released roots",218,-4.4f,12);
        L.Ground("09 Lower thorn passage",234,-4.4f,20);
        L.Ground("10 Forest threshold",250,-4.4f,12);
        L.Ground("Upper aftermath step I",221.5f,-2.9f,3);
        L.Ground("Upper aftermath step II",225.5f,-1.4f,3);
        L.Ground("Upper aftermath step III",229.5f,.2f,3);
        L.Ground("Upper Regent treasury",235,.2f,8);
        L.Place("RootSpikes",new Vector2(229,-4.4f));
        L.Place("RootSpikes",new Vector2(236,-4.4f));
        L.Checkpoint("Aftermath lantern",216,-4.4f); L.Boundary("Eastern forest edge",257);
        L.Decor("Arama_RuinedArch",249,-4.4f,5.5f);
        L.Decor("Arama_Tree",242,-4.4f,7);
        L.Decor("Arama_CrystalRocks",226,-4.4f,1.1f);
        var gate=new GameObject("Regent seal — opens after victory");gate.transform.SetParent(root.transform);gate.transform.position=new Vector3(212,-.2f);gate.layer=3;
        gate.AddComponent<BoxCollider2D>().size=new Vector2(.7f,9);
        var vines=L.Art("Living seal",L.Named("Arama_Tree"),new Vector2(212,-4.4f),8,4);vines.transform.SetParent(gate.transform,true);vines.color=new Color(.5f,.9f,.8f);
        gate.AddComponent<AramaBossGate>();
        var seal=L.Art("Regent's hidden seal",L.Named("Arama_CrystalRocks"),new Vector2(235,.55f),1,4).gameObject;
        var trigger=seal.AddComponent<CircleCollider2D>();trigger.isTrigger=true;trigger.radius=.75f/seal.transform.localScale.x;
        var pickup=seal.AddComponent<AramaPersistentPickup>();pickup.kind=AramaPersistentPickup.Kind.Seal;pickup.itemId=AramaProgress.Seal;
        foreach(var old in UnityEngine.Object.FindObjectsOfType<GrappleItemPickup>(true)) { var go=old.gameObject;UnityEngine.Object.DestroyImmediate(old);var p=Get<AramaPersistentPickup>(go);p.kind=AramaPersistentPickup.Kind.Hook;p.itemId=AramaProgress.Hook; }
        foreach(var old in UnityEngine.Object.FindObjectsOfType<GunPickup>(true)) { var go=old.gameObject;UnityEngine.Object.DestroyImmediate(old);var p=Get<AramaPersistentPickup>(go);p.kind=AramaPersistentPickup.Kind.Gun;p.itemId=AramaProgress.HunterCache; }
        var player=UnityEngine.Object.FindObjectOfType<PlayerController>();Get<AramaRestoreProgress>(player.gameObject);
        var healthCanvas=GameObject.Find("HealthCanvas");
        if(healthCanvas)
        {
            var scaler=healthCanvas.GetComponent<CanvasScaler>();scaler.screenMatchMode=CanvasScaler.ScreenMatchMode.Expand;
            foreach(RectTransform child in healthCanvas.transform)
                if(child.anchorMin==Vector2.one*.5f&&child.anchorMax==Vector2.one*.5f)
                { child.anchoredPosition+=new Vector2(960,-540);child.anchorMin=child.anchorMax=new Vector2(0,1); }
        }
        int id=0;foreach(var cp in UnityEngine.Object.FindObjectsOfType<AramaCheckpoint>().Where(c=>c.checkpointId<100).OrderBy(c=>c.spawnPoint.position.x))
        { cp.checkpointId=id++; cp.stableId=AramaProgress.LegacyCheckpointKey(cp.checkpointId); }
        var camera=UnityEngine.Object.FindObjectOfType<CameraFollow2D>();var cs=new SerializedObject(camera);cs.FindProperty("maxX").floatValue=245;cs.ApplyModifiedPropertiesWithoutUndo();
        var boss=UnityEngine.Object.FindObjectOfType<AramaBoss>();boss.name="Hollow Regent";var hp=Get<Health>(boss.gameObject);var hs=new SerializedObject(hp);hs.FindProperty("maxHealth").floatValue=350;hs.FindProperty("destroyOnDeath").boolValue=false;hs.FindProperty("countsForTraining").boolValue=false;hs.ApplyModifiedPropertiesWithoutUndo();
        var canvas=UI.Child(null,"AramaEndCanvas");UI.Canvas(canvas,180);var end=canvas.AddComponent<AramaEndUI>();end.boss=boss;
        var bar=Panel(canvas.transform,"BossBar",900,115);var br=(RectTransform)bar.transform;br.anchorMin=br.anchorMax=new Vector2(.5f,1);br.anchoredPosition=new Vector2(0,-88);UnityEngine.Object.DestroyImmediate(bar.GetComponent<AternaPanelFitter>());
        UI.Label(bar.transform,"Name","arama.boss",0,30,800,40,26);
        var track=UI.Child(bar.transform,"Health");UI.Place(track,0,-7,760,18);track.AddComponent<Image>().color=new Color(.08f,.13f,.17f);
        var fill=UI.Child(track.transform,"Fill");UI.Stretch(fill);fill.AddComponent<Image>().color=new Color(.35f,.85f,.72f);
        var slider=track.AddComponent<Slider>();slider.interactable=false;slider.transition=Selectable.Transition.None;slider.fillRect=(RectTransform)fill.transform;slider.minValue=0;slider.maxValue=350;slider.value=350;end.healthBar=slider;
        end.healthValue=UI.Label(bar.transform,"Value",null,0,-37,700,30,20);end.bossBar=bar;bar.SetActive(false);
        var modal=UI.Child(canvas.transform,"LevelCompletionPanel");UI.Stretch(modal);modal.AddComponent<Image>().color=new Color(.01f,.02f,.04f,.88f);
        var frame=Panel(modal.transform,"Frame",1050,650);
        end.title=UI.Label(frame.transform,"Title","arama.level_victory",0,220,950,100,42).GetComponent<LocalizedText>();
        end.description=UI.Label(frame.transform,"Description","arama.level_victory_body",0,50,880,190,28).GetComponent<LocalizedText>();
        var primary=Button(frame.transform,"MapButton","arama.map",-125);Wire(primary,end.Primary);end.primaryLabel=primary.GetComponentInChildren<LocalizedText>();
        var secondary=Button(frame.transform,"MainMenuButton","pause.main",-225);Wire(secondary,end.MainMenu);end.secondaryLabel=secondary.GetComponentInChildren<LocalizedText>();end.panel=modal;modal.SetActive(false);
        var exit=new GameObject("Forest exit — press E");exit.transform.SetParent(root.transform);exit.transform.position=new Vector3(249,-2.5f);var box=exit.AddComponent<BoxCollider2D>();box.isTrigger=true;box.size=new Vector2(4,4);var e=exit.AddComponent<AramaExit>();e.ui=end;
        var hints=UI.Child(canvas.transform,"ExitHint");UI.Place(hints,0,-215,650,65);UI.Skin(hints);UI.Label(hints.transform,"Text","arama.exit_hint",0,0,630,60,28);e.hint=hints;hints.SetActive(false);
        var route=UI.Child(canvas.transform,"RouteHint");UI.Place(route,0,230,850,110);UI.Skin(route,true);UI.Label(route.transform,"Text","arama.fork_hint",0,0,820,100,26);route.SetActive(false);
        var sign=new GameObject("Aftermath route sign");sign.transform.SetParent(root.transform);sign.transform.position=new Vector3(219,-2.5f);var area=sign.AddComponent<BoxCollider2D>();area.isTrigger=true;area.size=new Vector2(9,5);sign.AddComponent<AramaRouteSign>().hint=route;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Map.unity");Delete("AramaCompletedCanvas");
        var map=UnityEngine.Object.FindObjectOfType<AramaMap>(true);
        var badge=UI.Child(map.transform,"CompletedBadge");UI.Place(badge,0,-175,260,45);UI.Skin(badge);UI.Label(badge.transform,"Label","arama.completed",0,0,250,42,20);Get<AramaMapStatus>(map.gameObject).completedBadge=badge;badge.SetActive(false);
        var mc=UI.Child(null,"AramaCompletedCanvas");UI.Canvas(mc,220);
        var popup=UI.Child(mc.transform,"CompletedPanel");UI.Stretch(popup);popup.AddComponent<Image>().color=new Color(.01f,.02f,.04f,.88f);
        frame=Panel(popup.transform,"Frame",820,420);UI.Label(frame.transform,"Title","arama.already",0,125,760,80,36);UI.Label(frame.transform,"Description","arama.already_body",0,15,700,120,27);
        var ok=Button(frame.transform,"OKButton","ok",-125);UnityEventTools.AddBoolPersistentListener(ok.GetComponent<Button>().onClick,popup.SetActive,false);map.completedPanel=popup;popup.SetActive(false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(L.ScenePath);BriarInstaller.Install();if(File.Exists("Assets/Art/Arama/Rootways/Rootways_Wall.png"))RootwaysInstaller.Install();
    }
}
