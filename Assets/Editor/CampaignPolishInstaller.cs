using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Batava;
using Aterna.Arama;

public static class CampaignPolishInstaller
{
    [MenuItem("Tools/Aterna/Prepare Campaign Release")]
    public static void PrepareRelease(){Install();CleanCopyRelease.Clean();}
    [MenuItem("Tools/Aterna/Apply Campaign Polish")]
    public static void Install()
    {
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Save current scene before campaign polish.");
        Directory.CreateDirectory("Temp/PolishBackup");
        foreach(string name in new[]{"Batava","Arama","Map"})File.Copy("Assets/Scenes/"+name+".unity","Temp/PolishBackup/"+name+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".unity");
        string previous=SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Batava.unity");
        var root=UnityEngine.Object.FindObjectOfType<BatavaWorld>().transform;
        var old=root.Find("Campaign polish architecture");if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);
        var decor=new GameObject("Campaign polish architecture").transform;decor.SetParent(root,false);
        var atlas=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Batava/MarshAtlas.png").OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
        Directory.CreateDirectory("Assets/Resources/Campaign");const string skinPath="Assets/Resources/Campaign/UISkin.asset";
        var skin=AssetDatabase.LoadAssetAtPath<AternaUISkin>(skinPath);if(!skin){skin=ScriptableObject.CreateInstance<AternaUISkin>();AssetDatabase.CreateAsset(skin,skinPath);}
        var inventory=UnityEngine.Object.FindObjectOfType<InventoryUI>();skin.panel=inventory.panelSprite;skin.button=inventory.buttonSprite;skin.font=inventory.font;EditorUtility.SetDirty(skin);
        SpearHeavy(UnityEngine.Object.FindObjectOfType<PlayerTechniqueVisual>().animationSet);
        foreach(var guid in AssetDatabase.FindAssets("t:InventoryCatalog"))
        {
            var catalog=AssetDatabase.LoadAssetAtPath<InventoryCatalog>(AssetDatabase.GUIDToAssetPath(guid));
            foreach(var item in catalog.entries)item.icon=CampaignIconFactory.Get(item.id);EditorUtility.SetDirty(catalog);
        }
        foreach(var item in UnityEngine.Object.FindObjectsOfType<BatavaInteraction>())
        {
            if(item.kind==BatavaInteraction.Kind.Spear){var r=item.GetComponent<SpriteRenderer>();r.sprite=CampaignIconFactory.Get("copperspear");r.transform.localScale=Vector3.one*2;}
            if(item.kind==BatavaInteraction.Kind.Keeper){var frames=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Arama/Rootways/Rootways_Characters.png").OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).Skip(4).Take(3).ToArray();var r=item.GetComponent<SpriteRenderer>();r.sprite=frames[0];r.color=new Color(.91f,.78f,.58f);float h=AramaLevelBuilder.OpaqueBounds(frames[0]).size.y;item.transform.localScale=Vector3.one*(2.6f/h);item.GetComponent<BatavaMechanicMotion>().frames=frames;}
        }
        // Move the ordinary guard into the gallery approach, outside the final encounter.
        foreach(var enemy in UnityEngine.Object.FindObjectsOfType<BatavaActor>())if(enemy.stableId=="mine-a")enemy.transform.position=new Vector3(135,.7f,0);
        foreach(var lantern in UnityEngine.Object.FindObjectsOfType<BatavaInteraction>())if(lantern.kind==BatavaInteraction.Kind.Lantern&&lantern.id==0){lantern.transform.position=new Vector3(-4,0,0);lantern.spawn=new Vector3(0,1.33f,0);}
        // The exit is a submerged culvert, with a solid roof preventing a jump bypass.
        ReshapeShore("East shore collision",7,atlas[12]);ReshapeShore("Dawn shore collision",7,atlas[12]);
        foreach(var pool in UnityEngine.Object.FindObjectsOfType<BatavaWater>())if(Mathf.Abs(pool.transform.position.x-188)<1){pool.transform.position=new Vector3(188.25f,-1);pool.GetComponent<BoxCollider2D>().size=new Vector2(10.5f,5);}
        var roof=new GameObject("Submerged culvert roof");roof.transform.SetParent(decor,false);roof.layer=3;roof.tag="Ground";roof.transform.position=new Vector3(188,3.2f,0);roof.AddComponent<BoxCollider2D>().size=new Vector2(5,7.4f);
        var masonry=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Arama/Terrain/Arama_Terrain_Sheet.png").OfType<Sprite>().First(s=>s.name=="Arama_RockFill");
        for(int column=0;column<2;column++)for(int row=0;row<3;row++)Deck(decor,masonry,new Vector2(186.7f+column*2.5f,1+row*2.2f),new Vector2(2.7f,2.7f),0);
        for(int i=0;i<2;i++)Deck(decor,atlas[12],new Vector2(186.75f+i*2.5f,-.4f),new Vector2(2.5f,.8f),2);
        // Grounded piers and suspended gallery braces make platform silhouettes purposeful.
        foreach(var c in UnityEngine.Object.FindObjectsOfType<BoxCollider2D>().Where(c=>c.gameObject.layer==3&&!c.usedByEffector&&!c.isTrigger&&c.size.x>=7&&c.transform.position.y>=-7).ToArray())
        {
            if(c==roof.GetComponent<BoxCollider2D>())continue;
            float y=c.bounds.max.y;for(float x=c.bounds.min.x+2;x<c.bounds.max.x-1;x+=7)Deck(decor,atlas[12],new Vector2(x,y-3.5f),new Vector2(7,.65f),-1,90);
        }
        foreach(float x in new[]{88f,97f,109f,121f}){Deck(decor,atlas[12],new Vector2(x,2),new Vector2(6,.5f),-1,90);Deck(decor,atlas[12],new Vector2(x-1,4.2f),new Vector2(3,.4f),-1,45);}
        var backdrop=Camera.main.GetComponent<BatavaBackdrop>();if(!backdrop)backdrop=Camera.main.gameObject.AddComponent<BatavaBackdrop>();backdrop.picture=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Batava/CopperMarsh.png").OfType<Sprite>().First();
        if(Camera.main.GetComponent<AramaParallax>())Camera.main.GetComponent<AramaParallax>().enabled=false;
        foreach(var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(r=>r.name=="Distant copper monastery"))r.enabled=false;
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
        var previousDecor=GameObject.Find("Campaign stone edges");if(previousDecor)UnityEngine.Object.DestroyImmediate(previousDecor);
        var stoneRoot=new GameObject("Campaign stone edges").transform;stoneRoot.gameObject.AddComponent<AramaRenderRegion>().area=AramaRenderRegion.Area.Depths;
        var rock=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Arama/Terrain/Arama_Terrain_Sheet.png").OfType<Sprite>().First(s=>s.name=="Arama_RockFill");
        foreach(var fill in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(r=>r.name.StartsWith("Masonry foundation")))
        {
            var b=fill.bounds;fill.enabled=false;
            for(float x=b.min.x+1.2f;x<b.max.x;x+=2.2f)for(int row=0;row<3;row++)
            {var go=new GameObject("Rooted stone foundation");go.transform.SetParent(stoneRoot,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=rock;r.sortingOrder=-2;r.color=new Color(.31f,.4f,.43f);go.transform.position=new Vector3(x,b.max.y-.9f-row*2.1f);var rb=AramaLevelBuilder.OpaqueBounds(rock);go.transform.localScale=new Vector3(2.7f/rb.size.x,2.7f/rb.size.y,1);}
        }
        // Keep the relocated keeper clear of the central landing and interaction point.
        foreach(var keeper in UnityEngine.Object.FindObjectsOfType<LanternKeeper>())if(keeper.transform.position.y< -8)keeper.transform.position=new Vector3(94,-12,0);
        var previousArena=GameObject.Find("Campaign final arena");if(previousArena)UnityEngine.Object.DestroyImmediate(previousArena);
        var arena=new GameObject("Campaign final arena").transform;arena.gameObject.AddComponent<AramaRenderRegion>().area=AramaRenderRegion.Area.Surface;
        for(float x=343;x<375;x+=2.2f)for(int row=0;row<3;row++)
        {var go=new GameObject("Ancient root bedrock");go.transform.SetParent(arena,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=rock;r.sortingOrder=-2;r.color=new Color(.33f,.36f,.47f);go.transform.position=new Vector3(x,-6.1f-row*2.1f);var rb=AramaLevelBuilder.OpaqueBounds(rock);go.transform.localScale=new Vector3(2.7f/rb.size.x,2.7f/rb.size.y,1);}
        foreach(float x in new[]{340f,376f}){var go=new GameObject("Mother's ancient boundary arch");go.transform.SetParent(arena,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=AramaLevelBuilder.Named("Arama_RuinedArch");r.sortingOrder=-5;r.color=new Color(.47f,.5f,.66f);float h=AramaLevelBuilder.OpaqueBounds(r.sprite).size.y;go.transform.localScale=Vector3.one*(6.4f/h);go.transform.position=new Vector3(x,-4.4f);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Map.unity");
        foreach(var button in UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.Button>())
        {
            if(button.name=="Back to main menu"){var image=button.GetComponent<UnityEngine.UI.Image>();AternaUIStyle.Frame(image,skin.button,5);continue;}
            var marker=button.transform.Find("Map marker");if(!marker)continue;var icon=marker.GetComponent<UnityEngine.UI.Image>();if(icon){icon.sprite=CampaignIconFactory.Get(button.name=="AramaMap"?"sprout":button.name=="BatavaMap"?"tideanchor":"tidememory");icon.preserveAspect=true;}
        }
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();BatavaRevisionInstaller.Install();EditorSceneManager.OpenScene(previous);
    }
    static void Deck(Transform parent,Sprite sprite,Vector2 pos,Vector2 size,int order,float angle=0)
    {
        var go=new GameObject("Copper structural brace");go.transform.SetParent(parent,false);go.transform.rotation=Quaternion.Euler(0,0,angle);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;r.color=new Color(.5f,.59f,.56f);var bounds=AramaLevelBuilder.OpaqueBounds(sprite);go.transform.localScale=new Vector3(size.x/bounds.size.x,size.y/bounds.size.y,1);go.transform.position=(Vector3)pos-go.transform.rotation*Vector3.Scale(bounds.center,go.transform.localScale);
    }
    static void ReshapeShore(string name,float width,Sprite deck)
    {
        var ground=GameObject.Find(name);var c=ground.GetComponent<BoxCollider2D>();c.size=new Vector2(width,c.size.y);
        foreach(Transform child in ground.transform.Cast<Transform>().ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);
        float left=ground.transform.position.x-width*.5f,right=left+width;
        for(float x=left;x<right;x+=3){float w=Mathf.Min(3,right-x);Deck(ground.transform,deck,new Vector2(x+w*.5f,c.bounds.max.y-.55f),new Vector2(w+.02f,1.1f),1);}
    }
    static void SpearHeavy(PlayerAnimationSet set)
    {
        var attack=set.Get("SpearAttack");if(attack==null)return;
        const string path="Assets/Art/Batava/SpearHeavy.anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}
        clip.frameRate=25;var frames=new[]{attack.sprites[0],attack.sprites[0],attack.sprites[1],attack.sprites[2]};float[] times={0,.12f,.24f,.44f,.65f};
        AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},times.Select((t,i)=>new ObjectReferenceKeyframe{time=t,value=frames[Mathf.Min(i,3)]}).ToArray());
        var controller=(AnimatorController)set.controller;var machine=controller.layers[0].stateMachine;var state=machine.states.FirstOrDefault(s=>s.state.name=="SpearHeavy").state;if(!state)state=machine.AddState("SpearHeavy");state.motion=clip;state.writeDefaultValues=false;
        set.actions=set.actions.Where(a=>a.name!="SpearHeavy").Concat(new[]{new PlayerAnimationSet.Action{name="SpearHeavy",clip=clip,sprites=frames,duration=.65f,loop=false}}).ToArray();EditorUtility.SetDirty(clip);EditorUtility.SetDirty(set);EditorUtility.SetDirty(controller);
    }
}
