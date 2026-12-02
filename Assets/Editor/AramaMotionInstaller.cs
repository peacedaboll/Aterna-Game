using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEditor.Animations;
using Aterna.Arama;
public static class AramaMotionInstaller
{
    const string Mother="Assets/Art/Arama/Motion/MotherMotion.png",Enemies="Assets/Art/Arama/Motion/EnemyMotion.png";
    [InitializeOnLoadMethod]static void Watch(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/arama-motion-install.request"))return;File.Delete("Temp/arama-motion-install.request");try{Install();File.WriteAllText("Temp/arama-motion-install.result","PASS");}catch(Exception e){File.WriteAllText("Temp/arama-motion-install.result",e.ToString());Debug.LogException(e);}};}
    [MenuItem("Tools/Aterna/Install Arama Motion Pass")]
    public static void Install()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save scene edits before installing the motion pass.");
        Directory.CreateDirectory("Temp/AramaMotionBackup");File.Copy("Assets/Scenes/Arama.unity","Temp/AramaMotionBackup/Arama-"+DateTime.Now.ToString("yyyyMMdd-HHmmssfff")+".unity");
        PlayerAnimationInstaller.BuildMotionSet();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
        var boss=UnityEngine.Object.FindObjectOfType<AramaFinalBoss>();float oldHeight=AramaLevelBuilder.OpaqueBounds(boss.poses[0]).size.y;
        var bounds=Paint(Mother);Import(Mother,"MotherMotion_",bounds[0].height/oldHeight,bounds,false);Import(Enemies,"EnemyMotion_",100,Paint(Enemies),true);
        var motherFrames=Frames(Mother);var enemyFrames=Frames(Enemies);
        var motion=boss.GetComponent<AramaMotherMotion>();if(!motion)motion=boss.gameObject.AddComponent<AramaMotherMotion>();motion.frames=motherFrames;Blend(boss.visual);
        foreach(var enemy in UnityEngine.Object.FindObjectsOfType<AramaEnemy>(true)){
            var view=enemy.GetComponent<AramaEnemyMotion>();if(!view)view=enemy.gameObject.AddComponent<AramaEnemyMotion>();var frames=enemy.kind==AramaEnemy.Kind.ThornCrawler?enemyFrames.Take(8).ToArray():enemyFrames.Skip(8).Take(4).ToArray();var art=enemy.visual;
            if(art.sprite&&AssetDatabase.GetAssetPath(art.sprite)!=Enemies){var old=AramaLevelBuilder.OpaqueBounds(art.sprite);var next=AramaLevelBuilder.OpaqueBounds(frames[0]);float factor=old.size.y/next.size.y;var scale=art.transform.localScale;var pos=art.transform.localPosition;float foot=pos.y+old.min.y*scale.y;scale*=factor;pos.y=foot-next.min.y*scale.y;art.transform.localScale=scale;art.transform.localPosition=pos;}
            view.frames=frames;art.sprite=frames[0];Blend(art);var hp=new SerializedObject(enemy.GetComponent<Health>());hp.FindProperty("destroyOnDeath").boolValue=false;hp.ApplyModifiedPropertiesWithoutUndo();
        }
        foreach(var guard in UnityEngine.Object.FindObjectsOfType<RootGuard>(true))Blend(guard.visual);
        Regent();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
    static void Blend(SpriteRenderer art){if(!art)return;var blend=art.GetComponent<SpritePoseBlend>();if(!blend)blend=art.gameObject.AddComponent<SpritePoseBlend>();blend.seconds=.035f;}
    static void Regent(){var view=UnityEngine.Object.FindObjectOfType<AramaBossGrabAnimation>();const string path="Assets/Art/Arama/Motion/RegentPursuit.png";var binding=AnimationUtility.GetObjectReferenceCurveBindings(view.livingIdle).First();var original=(Sprite)AnimationUtility.GetObjectReferenceCurve(view.livingIdle,binding)[0].value;var paint=Paint(path,2,2);Import(path,"RegentStep_",paint[0].height/AramaLevelBuilder.OpaqueBounds(original).size.y,paint,false,2,2);var frames=Frames(path);const string clipPath="Assets/Animations/AramaBoss/MorGrath_Pursuit.anim";var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath);if(!clip){clip=new AnimationClip();AssetDatabase.CreateAsset(clip,clipPath);}clip.frameRate=6.25f;var keys=new ObjectReferenceKeyframe[5];for(int i=0;i<5;i++)keys[i]=new ObjectReferenceKeyframe{time=i*.16f,value=frames[i%4]};AnimationUtility.SetObjectReferenceCurve(clip,new EditorCurveBinding{path="",type=typeof(SpriteRenderer),propertyName="m_Sprite"},keys);var settings=AnimationUtility.GetAnimationClipSettings(clip);settings.loopTime=true;AnimationUtility.SetAnimationClipSettings(clip,settings);view.pursuit=clip;var controller=(AnimatorController)view.controller;var machine=controller.layers[0].stateMachine;var state=machine.states.FirstOrDefault(s=>s.state.name=="Pursuit").state;if(!state)state=machine.AddState("Pursuit");state.motion=clip;state.writeDefaultValues=false;EditorUtility.SetDirty(clip);EditorUtility.SetDirty(controller);}
    static Sprite[] Frames(string path)=>AssetDatabase.LoadAllAssetsAtPath(path).OfType<Sprite>().OrderBy(s=>s.name,StringComparer.Ordinal).ToArray();
    static Rect[] Paint(string path,int columns=4,int rows=3){var image=new Texture2D(2,2);image.LoadImage(File.ReadAllBytes(path));var pixels=image.GetPixels32();var result=new Rect[columns*rows];for(int i=0;i<result.Length;i++){int x=Mathf.RoundToInt(i%columns*image.width/(float)columns),x2=Mathf.RoundToInt((i%columns+1)*image.width/(float)columns),y=Mathf.RoundToInt((rows-1-i/columns)*image.height/(float)rows),y2=Mathf.RoundToInt((rows-i/columns)*image.height/(float)rows);int minX=x2,minY=y2,maxX=x,maxY=y;for(int py=y;py<y2;py++)for(int px=x;px<x2;px++)if(pixels[py*image.width+px].a>=128){minX=Mathf.Min(minX,px);minY=Mathf.Min(minY,py);maxX=Mathf.Max(maxX,px);maxY=Mathf.Max(maxY,py);}result[i]=new Rect(minX-x,minY-y,maxX-minX+1,maxY-minY+1);}UnityEngine.Object.DestroyImmediate(image);return result;}
    static void Import(string path,string prefix,float ppu,Rect[] paint,bool enemies,int columns=4,int rows=3){AssetDatabase.ImportAsset(path,ImportAssetOptions.ForceSynchronousImport);var imp=(TextureImporter)AssetImporter.GetAtPath(path);imp.textureType=TextureImporterType.Sprite;imp.spriteImportMode=SpriteImportMode.Multiple;imp.spritePixelsPerUnit=ppu;imp.alphaIsTransparency=true;imp.mipmapEnabled=false;imp.maxTextureSize=2048;imp.filterMode=FilterMode.Bilinear;imp.textureCompression=TextureImporterCompression.Uncompressed;imp.SaveAndReimport();var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(path);var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(imp);provider.InitSpriteEditorDataProvider();var old=provider.GetSpriteRects();var rects=new SpriteRect[columns*rows];for(int i=0;i<rects.Length;i++){int x=Mathf.RoundToInt(i%columns*texture.width/(float)columns),x2=Mathf.RoundToInt((i%columns+1)*texture.width/(float)columns),y=Mathf.RoundToInt((rows-1-i/columns)*texture.height/(float)rows),y2=Mathf.RoundToInt((rows-i/columns)*texture.height/(float)rows);string name=prefix+i.ToString("D2");float pivot=enemies?(i<8?paint[i].yMin+paint[0].height*.5f:paint[i].center.y):paint[i].yMin;rects[i]=new SpriteRect{name=name,rect=new Rect(x,y,x2-x,y2-y),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,pivot/(y2-y)),spriteID=old.FirstOrDefault(s=>s.name==name)?.spriteID??GUID.Generate()};}provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();imp.SaveAndReimport();}
}
