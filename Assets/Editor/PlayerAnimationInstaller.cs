using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using Aterna.Arama;

[InitializeOnLoad]
public static class PlayerAnimationInstaller
{
    public const string SetPath="Assets/Resources/PlayerAnimation/WandererSet.asset";
    const string ControllerPath="Assets/Resources/PlayerAnimation/Wanderer.controller";
    const string Art="Assets/Art/PlayerUnified/";
    static PlayerAnimationSet set;static Sprite[] core,air,tech,run,motion;
    public static void BuildMotionSet(){NormalizeAll();BuildSet();}
    static PlayerAnimationInstaller(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/player-animation-install.request"))return;File.Delete("Temp/player-animation-install.request");try{Install();File.WriteAllText("Temp/player-animation-install.result","PASS");}catch(Exception e){File.WriteAllText("Temp/player-animation-install.result",e.ToString());Debug.LogException(e);}};}
    [MenuItem("Tools/Aterna/Install Unified Player Animation")]
    public static void Install()
    {
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Save manual scene edits before installing player animation.");
        Directory.CreateDirectory("Temp/PlayerAnimationBackup");Directory.CreateDirectory(Art+"Clips");Directory.CreateDirectory("Assets/Resources/PlayerAnimation");
        var setup=EditorSceneManager.GetSceneManagerSetup();
        NormalizeAll();BuildSet();
        var portraitImporter=(TextureImporter)AssetImporter.GetAtPath(Art+"WandererPortrait.png");portraitImporter.textureType=TextureImporterType.Sprite;portraitImporter.spriteImportMode=SpriteImportMode.Single;portraitImporter.mipmapEnabled=false;portraitImporter.maxTextureSize=512;portraitImporter.SaveAndReimport();
        var portrait=AssetDatabase.LoadAllAssetsAtPath(Art+"WandererPortrait.png").OfType<Sprite>().First();
        var report=new List<string>();
        try{
            foreach(var entry in EditorBuildSettings.scenes.Where(s=>s.enabled)){
                var scene=EditorSceneManager.OpenScene(entry.path);var players=UnityEngine.Object.FindObjectsOfType<PlayerController>(true);
                var images=UnityEngine.Object.FindObjectsOfType<Image>(true).Where(i=>i.sprite&&AssetDatabase.GetAssetPath(i.sprite)=="Assets/Images/MainPlayer.png").ToArray();
                if(players.Length==0&&images.Length==0)continue;
                string backup="Temp/PlayerAnimationBackup/"+Path.GetFileName(entry.path);if(!File.Exists(backup))File.Copy(entry.path,backup);
                foreach(var player in players)Configure(player.gameObject);
                foreach(var image in images){image.sprite=portrait;image.preserveAspect=true;}
                EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);report.Add(entry.path+" players="+players.Length+" portraits="+images.Length);
            }
            foreach(var guid in AssetDatabase.FindAssets("t:Prefab",new[]{"Assets/Prefabs"})){
                string path=AssetDatabase.GUIDToAssetPath(guid);var prefab=PrefabUtility.LoadPrefabContents(path);try{var players=prefab.GetComponentsInChildren<PlayerController>(true);if(players.Length==0)continue;string backup="Temp/PlayerAnimationBackup/"+guid+".prefab";if(!File.Exists(backup))File.Copy(path,backup);foreach(var p in players)Configure(p.gameObject);PrefabUtility.SaveAsPrefabAsset(prefab,path);report.Add(path+" players="+players.Length);}finally{PrefabUtility.UnloadPrefabContents(prefab);}
            }
            AssetDatabase.SaveAssets();File.WriteAllLines("docs/player-animation-2026-11-24/installation.txt",report);
        }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
    public static void Configure(GameObject player)
    {
        var library=AssetDatabase.LoadAssetAtPath<PlayerAnimationSet>(SetPath);if(!library)return;
        var animator=player.GetComponent<Animator>();if(!animator)animator=player.AddComponent<Animator>();animator.runtimeAnimatorController=library.controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.updateMode=AnimatorUpdateMode.Normal;
        var view=player.GetComponent<PlayerTechniqueVisual>();if(!view)view=player.AddComponent<PlayerTechniqueVisual>();view.animationSet=library;view.frames=Sprites("Assets/Art/PlayerAbilities/WandererTechniques.png");view.walkFrames=Sprites("Assets/Art/PlayerAbilities/WandererArmedRun.png");
        var visual=player.GetComponent<SpriteRenderer>();if(visual){visual.sharedMaterial=library.material;visual.sprite=library.Get("SwordIdle").sprites[0];}
        if(!player.GetComponent<PlayerGraceVisual>())player.AddComponent<PlayerGraceVisual>();
        foreach(var component in player.GetComponents<Component>())if(component is PlayerController||component is PlayerCombat){var config=new SerializedObject(component);var p=config.FindProperty("animator");if(p!=null){p.objectReferenceValue=animator;config.ApplyModifiedPropertiesWithoutUndo();}}
    }
    static Sprite[] Sprites(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
    public static void NormalizeTechniqueAssets(){
        if(!File.Exists("Assets/Art/PlayerAbilities/WandererTechniques.png"))return;
        Normalize("Assets/Art/PlayerAbilities/WandererTechniques.png",4,3,"Technique_",0,new[]{1,2,3},i=>i<4?.52f:i<8?.52f:.5f,true);
        Normalize("Assets/Art/PlayerAbilities/WandererArmedRun.png",4,2,"ArmedRun_",0,Array.Empty<int>(),i=>.60f,false);
    }
    static void NormalizeAll(){AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        Normalize(Art+"WandererCore.png",4,4,"Core_",0,new[]{8,9,10},i=>i<4?.52f:i<12?.57f:.51f,true);
        Normalize(Art+"WandererAirReactions.png",4,4,"Air_",8,new[]{0,1,2,4,5,6,10,11},i=>i<8?.58f:.52f,true);
        NormalizeTechniqueAssets();core=Sprites(Art+"WandererCore.png");air=Sprites(Art+"WandererAirReactions.png");tech=Sprites("Assets/Art/PlayerAbilities/WandererTechniques.png");run=Sprites("Assets/Art/PlayerAbilities/WandererArmedRun.png");
        if(File.Exists(Art+"WandererMotion.png")){Normalize(Art+"WandererMotion.png",4,3,"Motion_",10,new[]{4,5,6,7},i=>i<4?.6f:i<8?.58f:.5f,true);motion=Sprites(Art+"WandererMotion.png");}
    }
    static void Normalize(string path,int columns,int rows,string prefix,int standing,int[] airborne,Func<int,float> pivotX,bool paddedNumber)
    {
        AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.filterMode=FilterMode.Bilinear;importer.maxTextureSize=2048;importer.SaveAndReimport();
        var image=new Texture2D(2,2);image.LoadImage(File.ReadAllBytes(path));var pixels=image.GetPixels32();var rects=new Rect[columns*rows];var bounds=new Rect[rects.Length];
        for(int i=0;i<rects.Length;i++){int x=Mathf.RoundToInt(i%columns*image.width/(float)columns),x2=Mathf.RoundToInt((i%columns+1)*image.width/(float)columns),y=Mathf.RoundToInt((rows-1-i/columns)*image.height/(float)rows),y2=Mathf.RoundToInt((rows-i/columns)*image.height/(float)rows);rects[i]=new Rect(x,y,x2-x,y2-y);int minY=y2,maxY=y;for(int py=y;py<y2;py++)for(int px=x;px<x2;px++)if(pixels[py*image.width+px].a>=128){minY=Mathf.Min(minY,py);maxY=Mathf.Max(maxY,py);}bounds[i]=new Rect(0,minY-y,1,maxY-minY+1);}
        float ppu=bounds[standing].height/2.55f;importer.spritePixelsPerUnit=ppu;
        var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var old=provider.GetSpriteRects();var cells=new SpriteRect[rects.Length];
        for(int i=0;i<cells.Length;i++){string name=prefix+(paddedNumber?i.ToString("D2"):i.ToString());float anchor=airborne.Contains(i)?bounds[i].yMax-ppu*1.255f:bounds[i].yMin+ppu*1.295f;
            // The launcher poses include a detached painted ground streak below the boots.
            // Use the actual boot baseline, rather than aligning that streak to the floor.
            if(path.EndsWith("WandererTechniques.png")&&(i==4||i==5))anchor+=rects[i].height*.055f;
            cells[i]=new SpriteRect{name=name,rect=rects[i],alignment=SpriteAlignment.Custom,pivot=new Vector2(pivotX(i),anchor/rects[i].height),spriteID=old.FirstOrDefault(r=>r.name==name)?.spriteID??GUID.Generate()};}
        provider.SetSpriteRects(cells);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(cells.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();UnityEngine.Object.DestroyImmediate(image);
    }
    static void BuildSet()
    {
        set=AssetDatabase.LoadAssetAtPath<PlayerAnimationSet>(SetPath);if(!set){set=ScriptableObject.CreateInstance<PlayerAnimationSet>();AssetDatabase.CreateAsset(set,SetPath);}
        var material=AssetDatabase.LoadAssetAtPath<Material>(Art+"PlayerSprite.mat");if(!material){material=new Material(Shader.Find("Aterna/Player Sprite"));AssetDatabase.CreateAsset(material,Art+"PlayerSprite.mat");}else material.shader=Shader.Find("Aterna/Player Sprite");set.material=material;
        var actions=new List<PlayerAnimationSet.Action>();
        void Add(string name,Sprite[] sprites,float fps,bool loop=false,float[] times=null){string path=Art+"Clips/"+name+".anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,path);}clip.frameRate=fps;var keys=new ObjectReferenceKeyframe[sprites.Length+1];for(int i=0;i<sprites.Length;i++)keys[i]=new ObjectReferenceKeyframe{time=times!=null?times[i]:i/fps,value=sprites[i]};float end=times!=null?times[times.Length-1]+1/fps:sprites.Length/fps;keys[keys.Length-1]=new ObjectReferenceKeyframe{time=end,value=loop?sprites[0]:sprites[sprites.Length-1]};AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=loop;AnimationUtility.SetAnimationClipSettings(clip,settings);EditorUtility.SetDirty(clip);actions.Add(new PlayerAnimationSet.Action{name=name,clip=clip,sprites=sprites,duration=end,loop=loop});}
        Add("SwordIdle",core.Take(4).ToArray(),3,true);Add("SwordRun",core.Skip(4).Take(4).ToArray(),9,true);
        Add("SwordRise",new[]{core[8]},10);Add("SwordApex",new[]{core[9]},10);Add("SwordFall",new[]{core[10]},10);Add("SwordLand",new[]{core[11]},10);
        Add("SwordAttack",core.Skip(12).Take(4).ToArray(),10,false,new[]{0f,.15f,.24f,.33f});
        Add("HookIdle",new[]{tech[0]},3,true);Add("HookRun",run.Take(4).ToArray(),9,true);Add("HookCast",new[]{tech[1],tech[2]},10,false,new[]{0f,.12f});Add("HookPull",new[]{tech[3]},3,true);
        Add("GunIdle",new[]{tech[4]},3,true);Add("GunRun",run.Skip(4).Take(4).ToArray(),9,true);Add("GunFire",new[]{tech[5]},6);
        for(int group=0;group<2;group++){string prefix=group==0?"Hook":"Gun";string[] names={"Rise","Apex","Fall","Land"};for(int i=0;i<4;i++)Add(prefix+names[i],new[]{air[group*4+i]},10);}
        Add("Heal",new[]{tech[6],tech[7]},2.5f,false,new[]{0f,.4f});Add("Heavy",tech.Skip(8).Take(4).ToArray(),11.111111f,false,new[]{0f,.12f,.24f,.36f});Add("Rootstep",new[]{tech[7]},3.3333f);
        Add("Hurt",air.Skip(8).Take(2).ToArray(),10);Add("Captured",air.Skip(10).Take(2).ToArray(),4,true);Add("Death",air.Skip(12).Take(4).ToArray(),8);
        if(motion!=null&&motion.Length==12){Add("Dash",motion.Take(4).ToArray(),20,false,new[]{0f,.04f,.1f,.16f});Add("Sprout",motion.Skip(4).Take(4).ToArray(),16,false,new[]{0f,.06f,.13f,.2f});Add("GunUpIdle",new[]{motion[8]},3,true);Add("GunUpFire",new[]{motion[9]},6);Add("GunDownIdle",new[]{motion[10]},3,true);Add("GunDownFire",new[]{motion[11]},6);}
        set.actions=actions.ToArray();
        var controller=AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);if(!controller)controller=AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);
        var machine=controller.layers[0].stateMachine;foreach(var transition in machine.anyStateTransitions)machine.RemoveAnyStateTransition(transition);foreach(var state in machine.states)machine.RemoveState(state.state);
        foreach(var p in controller.parameters)controller.RemoveParameter(p);controller.AddParameter("VisualState",AnimatorControllerParameterType.Int);controller.AddParameter("isRunning",AnimatorControllerParameterType.Bool);controller.AddParameter("isJumping",AnimatorControllerParameterType.Bool);foreach(var name in new[]{"Attack","Damage","Death"})controller.AddParameter(name,AnimatorControllerParameterType.Trigger);
        for(int i=0;i<actions.Count;i++){var state=machine.AddState(actions[i].name,new Vector3((i%5)*240,(i/5)*90));state.motion=actions[i].clip;state.writeDefaultValues=false;var transition=machine.AddAnyStateTransition(state);transition.hasExitTime=false;transition.duration=0;transition.canTransitionToSelf=false;transition.AddCondition(AnimatorConditionMode.Equals,i,"VisualState");if(i==0)machine.defaultState=state;}
        set.controller=controller;EditorUtility.SetDirty(controller);EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();
    }
}
