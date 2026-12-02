using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;

[InitializeOnLoad]
public static class AramaRepairInstaller
{
    static AramaRepairInstaller(){EditorApplication.update+=()=>{
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/arama-repair-install.request"))return;
        File.Delete("Temp/arama-repair-install.request");try{Install();File.WriteAllText("Temp/arama-repair-install.result","PASS");}catch(Exception e){File.WriteAllText("Temp/arama-repair-install.result",e.ToString());Debug.LogException(e);}
    };}
    [MenuItem("Tools/Aterna/Repair Arama Readability")]
    public static void Install()
    {
        Directory.CreateDirectory("Temp/AramaRepairBackup");
        var active=SceneManager.GetActiveScene();if(active.isDirty){EditorSceneManager.SaveScene(active,"Temp/AramaRepairBackup/BeforePass-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity",true);EditorSceneManager.SaveScene(active);}
        var setup=EditorSceneManager.GetSceneManagerSetup();
        const string path="Assets/Scenes/Arama.unity";if(!File.Exists("Temp/AramaRepairBackup/Arama.unity"))File.Copy(path,"Temp/AramaRepairBackup/Arama.unity");
        try{
            PlayerAnimationInstaller.NormalizeTechniqueAssets();
            var scene=EditorSceneManager.OpenScene(path);
            foreach(var root in scene.GetRootGameObjects())Region(root,AramaRenderRegion.Area.Surface);
            var depths=GameObject.Find("Arama — Rootways");Region(depths,AramaRenderRegion.Area.Depths);
            if(depths)foreach(Transform child in depths.transform){
                if(child.name.StartsWith("Aftermath shaft")||child.name=="Upper treasury step"||child.name=="Upper root treasury")Region(child.gameObject,AramaRenderRegion.Area.Surface);
                if(child.name.StartsWith("Upper return stair")||child.name=="Return sign")Region(child.gameObject,AramaRenderRegion.Area.Shared);
            }
            foreach(var reward in UnityEngine.Object.FindObjectsOfType<RootReward>(true))if(reward.itemId==RootReward.MossHeart)Region(reward.gameObject,AramaRenderRegion.Area.Surface);
            var refinement=GameObject.Find("Exploration refinement");
            if(refinement)foreach(Transform child in refinement.transform){var area=child.name=="Vault roof masonry"?AramaRenderRegion.Area.DepthsRoof:child.position.y< -7?AramaRenderRegion.Area.Depths:AramaRenderRegion.Area.Surface;Region(child.gameObject,area);}
            if(depths)foreach(var sr in depths.GetComponentsInChildren<SpriteRenderer>(true))if(sr.name=="Arama_RuinedArch")Region(sr.gameObject,AramaRenderRegion.Area.Hidden);
            foreach(var keeper in UnityEngine.Object.FindObjectsOfType<LanternKeeper>(true)){if(!keeper.GetComponent<AramaSanctuaryZone>())keeper.gameObject.AddComponent<AramaSanctuaryZone>();Region(keeper.gameObject,AramaRenderRegion.Area.Surface);}
            foreach(var passage in UnityEngine.Object.FindObjectsOfType<RootPassage>(true)){Region(passage.gameObject,AramaRenderRegion.Area.Surface);if(passage.hint){Region(passage.hint.gameObject,AramaRenderRegion.Area.Surface);passage.hint.rectTransform.anchoredPosition=(Vector2)passage.hint.transform.parent.InverseTransformPoint(passage.transform.position+Vector3.up*(passage.entersDepths?3.7f:2.5f));passage.hint.fontSize=11;}}
            foreach(var hint in UnityEngine.Object.FindObjectsOfType<NearbyWorldHint>(true)){var label=hint.GetComponent<TextMeshPro>();if(label&&label.text.Contains("2 /")){label.fontSize=5;label.rectTransform.anchoredPosition=new Vector2(label.rectTransform.anchoredPosition.x,-.7f);}}
            foreach(var rest in UnityEngine.Object.FindObjectsOfType<LanternRest>(true)){rest.duration=.75f;if(rest.hint)rest.hint.fontSize=2.7f;}
            foreach(var enemy in UnityEngine.Object.FindObjectsOfType<AramaEnemy>(true)){if(!enemy.GetComponent<AramaEnemyMotion>())enemy.gameObject.AddComponent<AramaEnemyMotion>();var config=new SerializedObject(enemy.GetComponent<Health>());config.FindProperty("destroyOnDeath").boolValue=false;config.ApplyModifiedPropertiesWithoutUndo();}
            var hud=UnityEngine.Object.FindObjectOfType<PlayerHUD>();var data=new SerializedObject(hud);var panel=(GameObject)data.FindProperty("notificationPanel").objectReferenceValue;var text=(TMP_Text)data.FindProperty("notificationText").objectReferenceValue;
            Layout(panel,new Vector2(0,-210),new Vector2(740,72),new Vector2(.5f,1));FitText(text,new Vector2(700,62),16,21);
            var route=UnityEngine.Object.FindObjectOfType<AramaRouteSign>(true);if(route){Layout(route.hint,new Vector2(0,-310),new Vector2(760,80),new Vector2(.5f,1));foreach(var label in route.hint.GetComponentsInChildren<TMP_Text>(true))FitText(label,new Vector2(720,72),18,23);}
            Architecture(scene);
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
    static void Region(GameObject go,AramaRenderRegion.Area area){if(!go)return;var region=go.GetComponent<AramaRenderRegion>();if(!region)region=go.AddComponent<AramaRenderRegion>();region.area=area;}
    static void Architecture(Scene scene)
    {
        var previous=GameObject.Find("Arama — repaired architecture");if(previous)UnityEngine.Object.DestroyImmediate(previous);
        var root=new GameObject("Arama — repaired architecture");Region(root,AramaRenderRegion.Area.Surface);
        var tree=AramaLevelBuilder.Named("Arama_Tree");
        foreach(var sr in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>(true).Where(s=>s.name=="Painted stone"&&s.sprite)){
            var t=sr.transform;var scale=t.localScale;scale.y=.65f/sr.sprite.bounds.size.y;t.localScale=scale;var p=t.localPosition;p.y=-.325f;t.localPosition=p;
        }
        foreach(var platform in UnityEngine.Object.FindObjectsOfType<BoxCollider2D>().Where(c=>c.name.StartsWith("Upper")&&c.transform.position.y> -4&&c.transform.position.y<3.5f)){
            var p=platform.transform.position;float bottom=-4.4f;
            // Root braces are scenery only. Keep all traversal colliders untouched.
            RootTree(root.transform,tree,p.x,bottom,p.y-bottom-.25f,.6f);
        }
        foreach(var pendulum in UnityEngine.Object.FindObjectsOfType<AramaPendulum>()){
            if(pendulum.chain){pendulum.chain.startWidth=.055f;pendulum.chain.endWidth=.04f;}
            var p=pendulum.transform.position;RootTree(root.transform,tree,p.x,-4.4f,p.y+4.9f,1);
        }
        AssetDatabase.SaveAssets();
    }
    static void RootTree(Transform parent,Sprite sprite,float x,float floor,float height,float width){if(!sprite||height<=0)return;var go=new GameObject("Painted root support");go.transform.SetParent(parent,false);var paint=AramaLevelBuilder.OpaqueBounds(sprite);float scale=height/paint.size.y;go.transform.localScale=new Vector3(scale*width,scale,1);go.transform.position=new Vector3(x,floor,0)-Vector3.Scale(new Vector3(paint.center.x,paint.min.y,0),go.transform.localScale);var art=go.AddComponent<SpriteRenderer>();art.sprite=sprite;art.sortingOrder=-3;art.color=new Color(.42f,.54f,.5f,.8f);}
    static void Layout(GameObject go,Vector2 position,Vector2 size,Vector2 anchor){if(!go)return;var fitter=go.GetComponent<AternaPanelFitter>();if(fitter)UnityEngine.Object.DestroyImmediate(fitter);var r=go.GetComponent<RectTransform>();r.anchorMin=r.anchorMax=anchor;r.pivot=new Vector2(.5f,.5f);r.anchoredPosition=position;r.sizeDelta=size;r.localScale=Vector3.one;}
    static void FitText(TMP_Text text,Vector2 size,float min,float max){if(!text)return;text.rectTransform.sizeDelta=size;text.fontSize=max;text.enableAutoSizing=true;text.fontSizeMin=min;text.fontSizeMax=max;}
}


