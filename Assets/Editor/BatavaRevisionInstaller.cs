using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Animations;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Batava;
using Aterna.Arama;

public static class BatavaRevisionInstaller
{
    const string Art="Assets/Art/Batava/";
    [MenuItem("Tools/Aterna/Install Painted Batava Revision")]
    public static void Install()
    {
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Save the active scene before installing Batava revision.");
        string previous=SceneManager.GetActiveScene().path;Directory.CreateDirectory("Temp/BatavaRevisionBackup");foreach(var name in new[]{"Map","Batava","Traning"})File.Copy("Assets/Scenes/"+name+".unity","Temp/BatavaRevisionBackup/"+name+"-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".unity");
        var water=ImportSheet(Art+"Water/MarshWaterMotion.png",4,4,true,100);
        var ferry=ImportSheet(Art+"FerrymanMotionV2.png",4,2,false,85);
        var deaths=ImportSheet(Art+"EnemyDeaths.png",4,2,false,100);
        var steam=ImportSheet(Art+"Water/PressureVentMotion.png",4,1,false,240);
        string depthPath=Art+"Water/MarshWaterDepth.png";AssetDatabase.ImportAsset(depthPath,ImportAssetOptions.ForceSynchronousImport);var textureImporter=(TextureImporter)AssetImporter.GetAtPath(depthPath);textureImporter.wrapModeU=TextureWrapMode.Repeat;textureImporter.wrapModeV=TextureWrapMode.Clamp;textureImporter.mipmapEnabled=false;textureImporter.SaveAndReimport();
        Directory.CreateDirectory("Assets/Resources/Batava");const string setPath="Assets/Resources/Batava/MarshWaterAssets.asset";var set=AssetDatabase.LoadAssetAtPath<MarshWaterAssets>(setPath);if(!set){set=ScriptableObject.CreateInstance<MarshWaterAssets>();AssetDatabase.CreateAsset(set,setPath);}set.surface=water.Take(8).ToArray();set.splash=water.Skip(8).Take(4).ToArray();set.surge=water.Skip(12).Take(4).ToArray();set.depth=AssetDatabase.LoadAssetAtPath<Texture2D>(depthPath);
        const string matPath=Art+"Water/PaintedWater.mat";var material=AssetDatabase.LoadAssetAtPath<Material>(matPath);if(!material){material=new Material(Shader.Find("Aterna/Painted Marsh Water"));AssetDatabase.CreateAsset(material,matPath);}material.mainTexture=set.depth;set.bodyMaterial=material;EditorUtility.SetDirty(set);EditorUtility.SetDirty(material);AssetDatabase.SaveAssets();
        const string cuePath=Art+"Water/PaintedCue.mat";var cue=AssetDatabase.LoadAssetAtPath<Material>(cuePath);if(!cue){cue=new Material(Shader.Find("Aterna/Painted Water Cue"));AssetDatabase.CreateAsset(cue,cuePath);}set.warningMaterial=cue;EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();
        var sluice=ImportSluice();
        const string surfacePath=Art+"Water/PaintedSurface.mat";var surface=AssetDatabase.LoadAssetAtPath<Material>(surfacePath);if(!surface){surface=new Material(Shader.Find("Aterna/Painted Water Surface"));AssetDatabase.CreateAsset(surface,surfacePath);}set.surfaceMaterial=surface;EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Batava.unity");var world=UnityEngine.Object.FindObjectOfType<BatavaWorld>();var campaignHero=UnityEngine.Object.FindObjectOfType<PlayerController>();if(!campaignHero.GetComponent<MossVitality>())campaignHero.gameObject.AddComponent<MossVitality>();var old=world.transform.Find("Painted Batava revision");if(old)UnityEngine.Object.DestroyImmediate(old.gameObject);var root=new GameObject("Painted Batava revision").transform;root.SetParent(world.transform,false);
        foreach(var pool in UnityEngine.Object.FindObjectsOfType<BatavaWater>()){var view=pool.GetComponent<MarshWaterView>();if(!view)view=pool.gameObject.AddComponent<MarshWaterView>();view.dimensions=pool.GetComponent<BoxCollider2D>().size;view.offset=pool.GetComponent<BoxCollider2D>().offset;}
        foreach(var actor in UnityEngine.Object.FindObjectsOfType<BatavaActor>())if(actor.kind!=BatavaActor.Kind.Leech){actor.deathFrames=deaths.Skip(actor.kind==BatavaActor.Kind.Jumper?0:4).Take(4).ToArray();actor.deathScale=AramaLevelBuilder.OpaqueBounds(actor.frames[0]).size.y/AramaLevelBuilder.OpaqueBounds(actor.deathFrames[0]).size.y;}
        foreach(var boss in UnityEngine.Object.FindObjectsOfType<BatavaBoss>())
        {
            if(!boss.abbot){boss.frames=ferry;boss.art.sprite=ferry[0];boss.art.transform.localScale=Vector3.one;}
            var animator=boss.art.GetComponent<Animator>();if(!animator)animator=boss.art.gameObject.AddComponent<Animator>();animator.runtimeAnimatorController=BuildBossController(boss.frames,boss.abbot);animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;
            var driver=boss.GetComponent<BatavaBossAnimator>();if(!driver)driver=boss.gameObject.AddComponent<BatavaBossAnimator>();driver.animator=animator;
        }
        foreach(var vent in UnityEngine.Object.FindObjectsOfType<BatavaSteam>()){vent.frames=new[]{steam[0],steam[1],steam[3]};vent.art.sprite=steam[0];Physics2D.SyncTransforms();var ground=Physics2D.Raycast((Vector2)vent.transform.position+Vector2.up,Vector2.down,5,1<<3);if(ground)vent.transform.position=new Vector3(vent.transform.position.x,ground.point.y,0);vent.transform.localScale=Vector3.one;}
        var architecture=world.transform.Find("Campaign polish architecture");if(architecture)foreach(var art in architecture.GetComponentsInChildren<SpriteRenderer>())if(art.sprite&&art.sprite.name=="Arama_RockFill")art.enabled=false;
        for(int i=0;i<4;i++)Picture(root,"Suspended sluice masonry",sluice[0],new Vector2(188,-.5f+i*1.85f),new Vector2(5,1.85f),2);
        foreach(float x in new[]{185.85f,190.15f})Picture(root,"Sluice suspension chain",sluice[1],new Vector2(x,6.9f),new Vector2(.4f,6),1);
        if(architecture)foreach(var art in architecture.GetComponentsInChildren<SpriteRenderer>().Where(a=>a.name=="Copper structural brace"&&Mathf.Abs(Mathf.DeltaAngle(a.transform.eulerAngles.z,90))<1).ToArray()){var b=art.bounds;art.enabled=false;Picture(root,"Pier chain",sluice[1],new Vector2(b.center.x,b.min.y),new Vector2(.45f,b.size.y),-1);}
        HookPickup(root);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Traning.unity");var player=UnityEngine.Object.FindObjectOfType<PlayerController>();if(!player.GetComponent<CampaignPlayer>())player.gameObject.AddComponent<CampaignPlayer>();if(!player.GetComponent<AramaMastery>())player.gameObject.AddComponent<AramaMastery>();if(!player.GetComponent<MossVitality>())player.gameObject.AddComponent<MossVitality>();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        scene=EditorSceneManager.OpenScene("Assets/Scenes/Map.unity");foreach(var button in UnityEngine.Object.FindObjectsOfType<Button>())if(button.name=="BatavaMap"||button.name=="CTownMap")button.interactable=true;EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(previous);if(File.Exists("Assets/Art/CampaignRevision/WorldMap.png"))AuditFixInstaller.Install();
    }
    static void HookPickup(Transform root)
    {
        var go=new GameObject("Batava dock hook");go.transform.SetParent(root,false);go.transform.position=new Vector3(27,0);var art=go.AddComponent<SpriteRenderer>();art.sprite=AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Images/Grapple.png");art.sortingOrder=5;var b=AramaLevelBuilder.OpaqueBounds(art.sprite);go.transform.localScale=Vector3.one*(1.2f/b.size.y);var item=go.AddComponent<BatavaInteraction>();item.kind=BatavaInteraction.Kind.Hook;
        var hint=new GameObject("Hook hint");hint.transform.SetParent(root,false);hint.transform.position=new Vector3(27,3.2f);var text=hint.AddComponent<TextMeshPro>();text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");text.fontSize=2.5f;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(9,2);text.GetComponent<MeshRenderer>().sortingOrder=12;item.hint=text;
    }
    static void Picture(Transform parent,string name,Sprite sprite,Vector2 bottom,Vector2 size,int order)
    {
        var go=new GameObject(name);go.transform.SetParent(parent,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;var b=AramaLevelBuilder.OpaqueBounds(sprite);go.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,1);go.transform.position=(Vector3)(bottom+Vector2.up*size.y*.5f)-Vector3.Scale(b.center,go.transform.localScale);
    }
    static RuntimeAnimatorController BuildBossController(Sprite[] frames,bool abbot)
    {
        string dir=Art+(abbot?"AbbotNative/":"FerrymanNative/");Directory.CreateDirectory(dir);string path=dir+"Boss.controller";var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(path);if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(path);var machine=controller.layers[0].stateMachine;
        void Clip(string name,int[] poses,float[] times,bool loop=false)
        {
            var cp=dir+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(cp);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,cp);}clip.frameRate=30;var keys=times.Select((t,i)=>new ObjectReferenceKeyframe{time=t,value=frames[poses[Mathf.Min(i,poses.Length-1)]]}).ToArray();AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);var state=machine.states.FirstOrDefault(s=>s.state.name==name).state;if(!state)state=machine.AddState(name);state.motion=clip;state.writeDefaultValues=false;if(name=="Idle")machine.defaultState=state;EditorUtility.SetDirty(clip);
        }
        Clip("Idle",abbot?new[]{0,1,0}:new[]{0,0,0},new[]{0f,.8f,1.6f},true);if(!abbot){var idle=AssetDatabase.LoadAssetAtPath<AnimationClip>(dir+"Idle.anim");AnimationUtility.SetEditorCurve(idle,new EditorCurveBinding{path="",type=typeof(Transform),propertyName="m_LocalScale.y"},new AnimationCurve(new Keyframe(0,1),new Keyframe(.8f,1.006f),new Keyframe(1.6f,1)));EditorUtility.SetDirty(idle);}Clip("Walk",abbot?new[]{2,3,2,3,2}:new[]{1,0,2,0,1},new[]{0f,.16f,.32f,.48f,.64f},true);
        Clip("Windup",abbot?new[]{0,4,4}:new[]{0,3,3},new[]{0f,.12f,1.4f});Clip("Sweep",new[]{5,5},new[]{0f,.3f});Clip("Thrust",abbot?new[]{4,5,5}:new[]{3,4,4},new[]{0f,.10f,.35f});Clip("Tide",new[]{6,6},new[]{0f,.4f});Clip("Recovery",abbot?new[]{5,4,0,0}:new[]{6,6,0,0},new[]{0f,.18f,.85f,1.6f});Clip("Death",abbot?new[]{7,7,7}:new[]{6,7,7},new[]{0f,.4f,1.8f});EditorUtility.SetDirty(controller);return controller;
    }
    public static Sprite[] ImportSheet(string path,int columns,int rows,bool water,float ppu)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var texture=new Texture2D(2,2);texture.LoadImage(File.ReadAllBytes(path));var pixels=texture.GetPixels32();int cw=texture.width/columns,ch=texture.height/rows;var bounds=new RectInt[columns*rows];
        for(int i=0;i<bounds.Length;i++){int bx=i%columns*cw,by=(rows-1-i/columns)*ch,minX=cw,minY=ch,maxX=0,maxY=0;for(int y=0;y<ch;y++)for(int x=0;x<cw;x++)if(pixels[(by+y)*texture.width+bx+x].a>64){minX=Mathf.Min(minX,x);maxX=Mathf.Max(maxX,x);minY=Mathf.Min(minY,y);maxY=Mathf.Max(maxY,y);}bounds[i]=new RectInt(minX,minY,maxX-minX+1,maxY-minY+1);}
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Multiple;imp.spritePixelsPerUnit=ppu;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.maxTextureSize=4096;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();
        var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(imp);provider.InitSpriteEditorDataProvider();var previous=provider.GetSpriteRects();var rects=new SpriteRect[bounds.Length];
        for(int i=0;i<rects.Length;i++)
        {
            int bx=i%columns*cw,by=(rows-1-i/columns)*ch;Rect rect=new Rect(bx,by,cw,ch);Vector2 pivot=new Vector2(.5f,bounds[i].y/(float)ch);
            if(water){int start=i<8?0:i<12?8:12,count=i<8?8:4;int w=Mathf.Min(cw,bounds.Skip(start).Take(count).Max(b=>b.width)+4),h=Mathf.Min(ch,bounds.Skip(start).Take(count).Max(b=>b.height)+4);int x=Mathf.Clamp(bounds[i].x-2,0,cw-w),y=Mathf.Clamp(bounds[i].y-2,0,ch-h);rect=new Rect(bx+x,by+y,w,h);pivot=new Vector2(.5f,2f/h);}
            string name=Path.GetFileNameWithoutExtension(path)+i.ToString("D2");rects[i]=new SpriteRect{name=name,rect=rect,alignment=SpriteAlignment.Custom,pivot=pivot,spriteID=previous.FirstOrDefault(r=>r.name==name)?.spriteID??GUID.Generate()};
        }
        provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();imp.SaveAndReimport();UnityEngine.Object.DestroyImmediate(texture);return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
    }
    static Sprite[] ImportSluice()
    {
        string path=Art+"SluiceCounterweight.png";AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Multiple;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.spritePixelsPerUnit=100;imp.SaveAndReimport();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var f=new SpriteDataProviderFactories();f.Init();var p=f.GetSpriteEditorDataProviderFromObject(imp);p.InitSpriteEditorDataProvider();var old=p.GetSpriteRects();var rects=new[]{new SpriteRect{name="SluiceBlock",rect=new Rect(0,0,texture.width,texture.height*.49f),alignment=SpriteAlignment.BottomCenter,pivot=new Vector2(.5f,0),spriteID=old.FirstOrDefault(s=>s.name=="SluiceBlock")?.spriteID??GUID.Generate()},new SpriteRect{name="SluiceChain",rect=new Rect(texture.width*.07f,texture.height*.49f,texture.width*.11f,texture.height*.50f),alignment=SpriteAlignment.BottomCenter,pivot=new Vector2(.5f,0),spriteID=old.FirstOrDefault(s=>s.name=="SluiceChain")?.spriteID??GUID.Generate()}};p.SetSpriteRects(rects);p.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));p.Apply();imp.SaveAndReimport();return AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
    }
}


