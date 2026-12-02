using System;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UI=AternaUIInstaller;
[InitializeOnLoad]
public static class BriarInstaller
{
    static BriarInstaller(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/Briar/install.request"))return;File.Delete("Temp/Briar/install.request");try{Install();File.WriteAllText("Temp/Briar/install.result","PASS");}catch(Exception e){File.WriteAllText("Temp/Briar/install.result",e.ToString());Debug.LogException(e);}};}
    [MenuItem("Tools/Aterna/Install Thornshoot")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new InvalidOperationException("Stop Play Mode and save scene edits before installing Thornshoot.");
        UI.LoadResources();
        foreach(var path in new[]{"Assets/Prefabs/Arama/ThornCrawler.prefab","Assets/Prefabs/Arama/LanternWisp.prefab"})
        {var root=PrefabUtility.LoadPrefabContents(path);try{var enemy=root.GetComponent<AramaEnemy>();var reaction=root.GetComponent<AramaDamageReaction>();if(!reaction)reaction=root.AddComponent<AramaDamageReaction>();reaction.visual=enemy.visual;PrefabUtility.SaveAsPrefabAsset(root,path);}finally{PrefabUtility.UnloadPrefabContents(root);}}
        foreach(string path in new[]{"Assets/Scenes/Traning.unity","Assets/Scenes/Arama.unity"})
        {
            var scene=EditorSceneManager.OpenScene(path);
            foreach(var enemy in UnityEngine.Object.FindObjectsOfType<AramaEnemy>(true))
            {if(enemy.GetComponents<AramaDamageReaction>().Length>1)foreach(var extra in enemy.GetComponents<AramaDamageReaction>().Where(PrefabUtility.IsAddedComponentOverride))UnityEngine.Object.DestroyImmediate(extra);var reaction=enemy.GetComponent<AramaDamageReaction>();if(!reaction)reaction=enemy.gameObject.AddComponent<AramaDamageReaction>();reaction.visual=enemy.visual;}
            foreach(var shooting in UnityEngine.Object.FindObjectsOfType<PlayerShooting>(true)){var so=new SerializedObject(shooting);so.FindProperty("projectilePrefab").objectReferenceValue=null;so.FindProperty("fireRate").floatValue=.45f;so.ApplyModifiedPropertiesWithoutUndo();}
            var pickups=UnityEngine.Object.FindObjectsOfType<AramaPersistentPickup>(true).Where(p=>p.kind==AramaPersistentPickup.Kind.Gun).Select(p=>p.gameObject).Concat(UnityEngine.Object.FindObjectsOfType<GunPickup>(true).Select(p=>p.gameObject)).ToArray();
            foreach(var pickup in pickups)
            {
                foreach(var sr in pickup.GetComponentsInChildren<SpriteRenderer>(true))sr.enabled=false;
                var old=pickup.transform.Find("Living relic");if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
                var visual=new GameObject("Living relic");visual.transform.SetParent(pickup.transform,false);float scale=1.5f/Mathf.Abs(pickup.transform.lossyScale.x);visual.transform.localScale=Vector3.one*scale;visual.AddComponent<BriarVisual>();
            }
            if(path.EndsWith("Arama.unity"))
            {
                foreach(var old in scene.GetRootGameObjects().Where(g=>g.name=="Briar hunter altar"))UnityEngine.Object.DestroyImmediate(old);
                var altar=new GameObject("Briar hunter altar");AramaLevelBuilder.SetAuthoringRoot(altar.transform);AramaLevelBuilder.Decor("Arama_RuinedArch",145,-6.5f,1.6f);AramaLevelBuilder.Decor("Arama_CrystalRocks",143.6f,-6.5f,.7f);
            }
            foreach(var oldCanvas in scene.GetRootGameObjects().Where(g=>g.name=="BriarHUDCanvas"))UnityEngine.Object.DestroyImmediate(oldCanvas);
            if(UnityEngine.Object.FindObjectOfType<PlayerShooting>(true))
            {
            var canvas=UI.Child(null,"BriarHUDCanvas");UI.Canvas(canvas,85);var hud=canvas.GetComponent<BriarHUD>();if(!hud)hud=canvas.AddComponent<BriarHUD>();
            var panel=UI.Child(canvas.transform,"Charges");UI.Place(panel,0,0,360,100);UI.Skin(panel,true);var rect=(RectTransform)panel.transform;rect.anchorMin=rect.anchorMax=new Vector2(1,1);rect.anchoredPosition=new Vector2(-205,-240);hud.panel=panel;
            hud.label=UI.Label(panel.transform,"Label",null,0,22,340,48,23);hud.buds=new Image[3];
            for(int i=0;i<3;i++){var bud=UI.Child(panel.transform,"Seed "+i);UI.Place(bud,-45+i*45,-14,24,18);var image=bud.GetComponent<Image>();if(!image)image=bud.AddComponent<Image>();hud.buds[i]=image;}
            var growth=UI.Child(panel.transform,"Regrowth");UI.Place(growth,0,-37,260,4);var gr=(RectTransform)growth.transform;gr.pivot=new Vector2(0,.5f);gr.anchoredPosition=new Vector2(-130,-37);var fill=growth.GetComponent<Image>();if(!fill)fill=growth.AddComponent<Image>();fill.color=new Color(.4f,1,.8f);hud.growth=fill;
            }
            var boss=UnityEngine.Object.FindObjectOfType<AramaBoss>();if(boss)boss.name="Mor’Grath — Root Devourer";
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
        AramaReviewInstaller.Install();EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
    }
}
