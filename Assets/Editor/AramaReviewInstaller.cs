using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Aterna.Arama;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UI = AternaUIInstaller;

[InitializeOnLoad]
public static class AramaReviewInstaller
{
    static AramaReviewInstaller() { EditorApplication.update += Tick; }
    static void Tick()
    {
        if (EditorApplication.isCompiling || EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/AramaReview/install.request")) return;
        File.Delete("Temp/AramaReview/install.request");
        try { Install(); File.WriteAllText("Temp/AramaReview/install.result", "PASS"); }
        catch (Exception e) { File.WriteAllText("Temp/AramaReview/install.result", e.ToString()); Debug.LogException(e); }
    }
    static void Wire(Button button, UnityEngine.Events.UnityAction action)
    { button.onClick = new Button.ButtonClickedEvent(); UnityEventTools.AddPersistentListener(button.onClick, action); }
    static void Y(Transform root, string name, float y)
    { var r = root.Find(name) as RectTransform; if (r) r.anchoredPosition = new Vector2(r.anchoredPosition.x, y); }

    [MenuItem("Tools/Aterna/Apply UI and Arama revisions")]
    public static void Install()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode || UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)
            throw new InvalidOperationException("Stop Play Mode and save scene changes first.");
        UI.LoadResources();
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");
        Directory.CreateDirectory("Temp/AramaReview/backups");
        foreach (string path in new[] { "Menu", "Arama", "Traning", "Map", "ChoiseCharacter" })
        {
            string backup = "Temp/AramaReview/backups/" + path + ".unity";
            if (!File.Exists(backup)) File.Copy("Assets/Scenes/" + path + ".unity", backup);
        }
        var settings = UnityEngine.Object.FindObjectOfType<SettingsMenuController>(true);
        var root = settings.transform;
        UI.Place(root.gameObject, 0, 0, 820, 880); UI.Fit(root.gameObject, 820, 880);
        Y(root,"SettingsText",340);
        foreach (string name in new[]{"ResolutionDropdown","Resolution Label"}) Y(root,name,220);
        foreach (string name in new[]{"AudioSlider","Volume Label","Volume Value"}) Y(root,name,110);
        foreach (string name in new[]{"WindowToggle","Window Label"}) Y(root,name,0);
        foreach (string name in new[]{"LaguageDropdown","Language Label"}) Y(root,name,-110);
        var clear = UI.Child(root,"ClearCacheButton"); UI.Button(clear,"settings.clear",0,-270,440,66); Wire(clear.GetComponent<Button>(),settings.ClearCache);
        settings.clearStatus = UI.Label(root,"Clear Status","settings.clear_info",0,-207,700,38,20).GetComponent<LocalizedText>();
        if(PrefabUtility.IsPartOfPrefabInstance(settings))PrefabUtility.RecordPrefabInstancePropertyModifications(settings);
        UI.Button(root.Find("ExitSettings").gameObject,"settings.back",0,-355,440,66);
        FinishScene(scene);

        scene = EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
        var exit = UnityEngine.Object.FindObjectOfType<AramaExit>(true);
        var hint = exit.hint;
        UI.Button(hint,"arama.exit_hint",0,-215,650,65);
        Wire(hint.GetComponent<Button>(),exit.Complete);
        var seal = UnityEngine.Object.FindObjectsOfType<AramaPersistentPickup>(true).Single(p=>p.itemId==AramaProgress.Seal);
        // Keep the saved item ID, but move its reward to an optional ledge before the boss.
        var sealArt = seal.GetComponent<SpriteRenderer>();
        var bounds = sealArt.bounds;
        seal.transform.position += new Vector3(164.3f - bounds.center.x, -.95f - bounds.min.y, 0);
        seal.name = "Sword upgrade";
        var old = GameObject.Find("Sword upgrade altar"); if (old) UnityEngine.Object.DestroyImmediate(old);
        var altar = new GameObject("Sword upgrade altar"); AramaLevelBuilder.SetAuthoringRoot(altar.transform);
        AramaLevelBuilder.Decor("Arama_RuinedArch",164.3f,-1.3f,2.1f);

        // Backdrop trees stay behind traversal; remove unsupported clutter over gaps.
        var decor = UnityEngine.Object.FindObjectsOfType<SpriteRenderer>(true).Where(r=>r.sprite && r.sortingOrder<0).ToArray();
        Physics2D.SyncTransforms();
        var thorns=UnityEngine.Object.FindObjectsOfType<AramaRootTrap>(true);
        var audit = new List<string>();
        foreach (var art in decor)
        {
            if(art.sprite.name=="Arama_Tree" && art.bounds.center.x>210 && art.bounds.center.x<215)
            { art.gameObject.SetActive(false); continue; }
            if (art.sprite.name == "Arama_Tree")
            {
                audit.Add(art.name+" x="+art.bounds.center.x+" bottom="+art.bounds.min.y+" height="+art.bounds.size.y);
                art.color = new Color(.6f,.7f,.82f,.75f); art.sortingOrder=-12;
            }
            if (art.sprite.name=="Arama_BrokenFence")
            {
                var b=art.bounds;
                if (!Physics2D.Raycast(new Vector2(b.center.x,b.min.y+.15f),Vector2.down,.8f,1<<3)) art.gameObject.SetActive(false);
            }
            if(art.sprite.name=="Arama_Roots" && thorns.Any(t=>Mathf.Abs(t.transform.position.x-art.bounds.center.x)<2.2f)) art.gameObject.SetActive(false);
        }
        // Set the large eastern tree back from the exit instead of covering its approach.
        foreach (var tree in decor.Where(r=>r.sprite.name=="Arama_Tree" && ((r.bounds.center.x>230 && r.bounds.center.x<250)||Mathf.Abs(r.bounds.center.x-218.5f)<1)))
        {
            var paint=AramaLevelBuilder.OpaqueBounds(tree.sprite);
            float scale=5.1f/(paint.size.y*tree.transform.lossyScale.y);
            tree.transform.localScale*=scale;
            var bottom=tree.transform.TransformPoint(new Vector3(paint.center.x,paint.min.y));
            tree.transform.position+=new Vector3(218.5f-bottom.x,-4.4f-bottom.y,0);
            tree.name="Aftermath backdrop tree";
        }
        foreach(var tree in decor.Where(r=>r.sprite.name=="Arama_Tree" && (r.bounds.center.x < -16 || r.bounds.center.x > 256)))
        {
            var paint=AramaLevelBuilder.OpaqueBounds(tree.sprite);bool west=tree.bounds.center.x<0;
            tree.transform.localScale*= (west?7f:6.8f)/(paint.size.y*tree.transform.lossyScale.y);
            var bottom=tree.transform.TransformPoint(new Vector3(paint.center.x,paint.min.y));
            tree.transform.position+=new Vector3((west?-15f:254.8f)-bottom.x,-4.4f-bottom.y,0);
        }
        File.WriteAllLines("Temp/AramaReview/trees-before.txt",audit);
        FinishScene(scene);

        foreach (string name in new[]{"Traning","Map","ChoiseCharacter"})
        {
            scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            if(name=="Map")
                foreach(var button in UnityEngine.Object.FindObjectsOfType<Button>(true).Where(b=>b.transform.Find("Region Caption"))) MapButton(button);
            FinishScene(scene);
        }
        foreach(string path in new[]{"Assets/Prefabs/UI/Aterna/SharedSettingsPanel.prefab","Assets/Prefabs/UI/Aterna/SettingsConfirmation.prefab"})
        {
            var prefab=PrefabUtility.LoadPrefabContents(path);
            try { StyleButtons(prefab.GetComponentsInChildren<Button>(true)); StyleControls(prefab); PrefabUtility.SaveAsPrefabAsset(prefab,path); }
            finally { PrefabUtility.UnloadPrefabContents(prefab); }
        }
        AssetDatabase.SaveAssets(); RenderOverview(); EditorSceneManager.OpenScene("Assets/Scenes/Menu.unity");
    }
    static void FinishScene(UnityEngine.SceneManagement.Scene scene)
    {
        var roots=scene.GetRootGameObjects();
        StyleButtons(roots.SelectMany(r=>r.GetComponentsInChildren<Button>(true)));
        foreach(var root in roots)StyleControls(root);
        foreach(var text in roots.SelectMany(r=>r.GetComponentsInChildren<LocalizedText>(true))) text.SetKey(text.Key);
        foreach(var component in roots.SelectMany(r=>r.GetComponentsInChildren<Component>(true)))
            if(component && PrefabUtility.IsPartOfPrefabInstance(component))PrefabUtility.RecordPrefabInstancePropertyModifications(component);
        EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
    }
    static void StyleButtons(IEnumerable<Button> buttons)
    {
        foreach(var button in buttons)
        {
            var image=button.targetGraphic as Image;
            if(image)
            {
                if(image.sprite)
                {
                    var importer=AssetImporter.GetAtPath(AssetDatabase.GetAssetPath(image.sprite)) as TextureImporter;
                    if(importer && (!importer.isReadable || importer.crunchedCompression)){importer.isReadable=true;importer.crunchedCompression=false;importer.SaveAndReimport();}
                    if(image.sprite.texture.isReadable && !UnityEngine.Experimental.Rendering.GraphicsFormatUtility.IsCrunchFormat(image.sprite.texture.format)) image.alphaHitTestMinimumThreshold=0;
                }
                image.raycastPadding=Vector4.zero;
            }
            if(!button.GetComponent<AternaButtonFeedback>())button.gameObject.AddComponent<AternaButtonFeedback>();
            var feedback=button.GetComponent<AternaButtonFeedback>();
            foreach(var graphic in button.GetComponentsInChildren<Graphic>(true))
                if(graphic.GetComponentInParent<Button>()==button) graphic.raycastTarget=graphic==button.targetGraphic || graphic==feedback.additionalGraphic;
        }
    }
    static void StyleControls(GameObject root)
    {
        foreach(var control in root.GetComponentsInChildren<Selectable>(true))
            if((control is TMPro.TMP_Dropdown || control is Toggle) && !control.GetComponent<AternaControlHitArea>())control.gameObject.AddComponent<AternaControlHitArea>();
    }
    static void MapButton(Button button)
    {
        if(button.transform.Find("Map marker"))return;
        var caption=button.transform.Find("Region Caption") as RectTransform;
        var oldImage=button.targetGraphic as Image;var color=oldImage.color;var sprite=oldImage.sprite;
        var key=caption.GetComponentInChildren<LocalizedText>(true).Key;
        var rect=(RectTransform)button.transform;float offset=caption.anchoredPosition.y;var iconSize=rect.sizeDelta;
        rect.anchoredPosition+=Vector2.up*offset;
        foreach(RectTransform child in rect)child.anchoredPosition-=Vector2.up*offset;
        rect.sizeDelta=caption.sizeDelta;caption.gameObject.SetActive(false);
        button.targetGraphic=UI.Skin(button.gameObject);
        UI.Label(rect,"Map Label",key,0,0,280,55,24);
        var marker=UI.Child(rect,"Map marker");UI.Place(marker,0,-offset,iconSize.x,iconSize.y);var image=marker.AddComponent<Image>();image.sprite=sprite;image.color=color;
        var feedback=button.GetComponent<AternaButtonFeedback>();if(!feedback)feedback=button.gameObject.AddComponent<AternaButtonFeedback>();feedback.additionalGraphic=image;
        var oldHover=button.GetComponent<UnityEngine.EventSystems.EventTrigger>();if(oldHover)UnityEngine.Object.DestroyImmediate(oldHover);
    }
    static void RenderOverview()
    {
        EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
        string dir="docs/art/arama-review/overview/";Directory.CreateDirectory(dir);
        var camera=UnityEngine.Object.FindObjectOfType<Camera>();camera.GetComponent<CameraFollow2D>().enabled=false;
        foreach(float x in new[]{-4f,25f,54f,76f,110f,145f,164f,196f,220f,247f})
        {
            var target=new RenderTexture(1440,810,24);var texture=new Texture2D(1440,810,TextureFormat.RGB24,false);var previous=RenderTexture.active;
            try{camera.targetTexture=target;camera.aspect=16f/9f;camera.transform.position=new Vector3(x,-1.1f,-10);camera.GetComponent<AramaParallax>().RefreshLayers();camera.Render();RenderTexture.active=target;texture.ReadPixels(new Rect(0,0,1440,810),0,0);texture.Apply();File.WriteAllBytes(dir+x+".png",texture.EncodeToPNG());}
            finally{camera.targetTexture=null;RenderTexture.active=previous;UnityEngine.Object.DestroyImmediate(target);UnityEngine.Object.DestroyImmediate(texture);}
        }
    }
}
