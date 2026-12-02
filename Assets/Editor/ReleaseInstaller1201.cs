#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;

[InitializeOnLoad]
public static class ReleaseInstaller1201
{
    const string Dir="docs/release-2026-12-01/";
    static ReleaseInstaller1201(){EditorApplication.update+=Tick;Directory.CreateDirectory("Temp/UIIntegration");Directory.CreateDirectory(Dir);}
    static void Tick()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/release1201.request"))return;
        string mode=File.ReadAllText("Temp/release1201.request").Trim();File.Delete("Temp/release1201.request");
        try{
            if(mode=="install"){Import();Ground();AssetDatabase.SaveAssets();}if(mode=="decor"){Ground();AssetDatabase.SaveAssets();}
            if(mode=="core"){typeof(PlayerAnimationInstaller).GetMethod("Normalize",System.Reflection.BindingFlags.Static|System.Reflection.BindingFlags.NonPublic).Invoke(null,new object[]{"Assets/Art/PlayerUnified/WandererCore.png",4,4,"Core_",0,new[]{8,9,10},new Func<int,float>(i=>i<4?.52f:i<12?.57f:.51f),true});Import();AssetDatabase.SaveAssets();}if(mode=="skills"){BatavaRevisionInstaller.ImportSheet("Assets/Art/Vesper/VesperSkillsV2.png",4,4,false,100);Import();AssetDatabase.SaveAssets();}if(mode=="skills-outline")SkillsOutlines();if(mode=="edition3")SetEdition(true);if(mode=="build2"||mode=="build3"||mode=="build4")Build(mode=="build4"?4:mode=="build3"?3:2);
            File.WriteAllText(Dir+mode+".result","PASS");
        }catch(Exception e){File.WriteAllText(Dir+mode+".result",e.ToString());Debug.LogException(e);}
    }
    public static void SetEdition(bool extended)
    {
        var config=AssetDatabase.LoadAssetAtPath<ReleasePresentation>("Assets/Resources/ReleasePresentation.asset");if(!config){config=ScriptableObject.CreateInstance<ReleasePresentation>();AssetDatabase.CreateAsset(config,"Assets/Resources/ReleasePresentation.asset");}config.extendedEnding=extended;EditorUtility.SetDirty(config);AssetDatabase.SaveAssets();
    }
    public static void BuildFourFromCommandLine()
    {
        try{Build(4);EditorApplication.Exit(0);}
        catch(Exception e){Directory.CreateDirectory(Dir);File.WriteAllText(Dir+"build4.commandline-error.txt",e.ToString());Debug.LogException(e);EditorApplication.Exit(1);}
    }
    static void Build(int number)
    {
        SetEdition(number>=3);var desktop=Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);string folder=Path.Combine(desktop,number.ToString());Directory.CreateDirectory(folder);string output=Path.Combine(folder,"Aterna.exe");
        var report=BuildPipeline.BuildPlayer(EditorBuildSettings.scenes.Where(s=>s.enabled).Select(s=>s.path).ToArray(),output,BuildTarget.StandaloneWindows64,BuildOptions.CompressWithLz4HC);
        File.WriteAllText(Dir+"build"+number+".txt",report.summary.result+"\nErrors="+report.summary.totalErrors+" Warnings="+report.summary.totalWarnings+"\nBytes="+report.summary.totalSize+"\nDuration="+report.summary.totalTime+"\nOutput="+output+"\nExtendedEnding="+(number>=3));
        if(report.summary.result!=UnityEditor.Build.Reporting.BuildResult.Succeeded)throw new Exception("Build failed: "+number);
        string version=number==2?"ATERNA 2\nТри полные полосы здоровья финальных боссов, сцена Архивариуса, анимированные титры.\n":number==3?"ATERNA 3\nВсе исправления версии 2. Дополнительно: разные реплики Странницы и Веспера, сцена после титров.\n":"ATERNA 4\nОбновлённые реплики Веспера, карта Batava приведена к единому стилю.\n";File.WriteAllText(Path.Combine(folder,"ВЕРСИЯ.txt"),version+"Переносите всю папку сборки.");
    }
    static void Import()
    {
        AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
        var ending=(TextureImporter)AssetImporter.GetAtPath("Assets/Resources/Ending/Archivist.png");ending.textureType=TextureImporterType.Sprite;ending.spriteImportMode=SpriteImportMode.Single;ending.mipmapEnabled=false;ending.textureCompression=TextureImporterCompression.Uncompressed;ending.wrapMode=TextureWrapMode.Clamp;ending.maxTextureSize=2048;ending.SaveAndReimport();SetEdition(false);
        var report=new List<string>();
        foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Art/PlayerUnified","Assets/Art/PlayerAbilities","Assets/Art/Vesper","Assets/Art/ClockCity","Assets/Art/Arama/Encounters","Assets/Art/Batava"})){
            string path=AssetDatabase.GUIDToAssetPath(guid);var importer=AssetImporter.GetAtPath(path) as TextureImporter;
            if(!importer||importer.spriteImportMode!=SpriteImportMode.Multiple||!path.EndsWith(".png"))continue;
            if(path.Contains("/Obstacles/")||path.Contains("/Traps/"))continue;if(path.Contains("/Batava/")&&!(path.EndsWith("WandererBatava.png")||path.EndsWith("AbbotMotion.png")||path.EndsWith("BossAtlas.png")||path.EndsWith("EnemyDeaths.png")||path.EndsWith("FerrymanMotionV2.png")))continue;if(path.Contains("Masonry")||path.EndsWith("Kit.png")||path.EndsWith("ClockCity.png")||path.EndsWith("ZeroHour.png"))continue;
            string backup="Temp/Release1201SpriteBackup/"+path+".meta";Directory.CreateDirectory(Path.GetDirectoryName(backup));if(!File.Exists(backup))File.Copy(path+".meta",backup);var image=new Texture2D(2,2);image.LoadImage(File.ReadAllBytes(path));var pixels=image.GetPixels32();var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var cells=provider.GetSpriteRects();var outlines=new Dictionary<GUID,Vector2[]>();int changed=0;
            foreach(var cell in cells){if(path.EndsWith("VesperStoryV2.png")&&cell.name.EndsWith("15"))continue;Rect before=cell.rect;Rect sample=before;sample.xMin=Mathf.Max(0,before.xMin-64);sample.xMax=Mathf.Min(image.width,before.xMax+64);sample.yMin=Mathf.Max(0,before.yMin-64);sample.yMax=Mathf.Min(image.height,before.yMax+64);Rect bounds=MainBounds(pixels,image.width,sample);if(bounds.width<8||bounds.height<8)continue;bounds.xMin=Mathf.Max(sample.xMin,bounds.xMin-3);bounds.yMin=Mathf.Max(sample.yMin,bounds.yMin-3);bounds.xMax=Mathf.Min(sample.xMax,bounds.xMax+3);bounds.yMax=Mathf.Min(sample.yMax,bounds.yMax+3);if(path.EndsWith("VesperSkillsV2.png")){bounds.xMin=before.xMin;bounds.xMax=before.xMax;bounds.yMax=Mathf.Max(bounds.yMax,before.yMax);}if(mainOutline!=null&&mainOutline.Length>=3&&!path.EndsWith("VesperSkillsV2.png"))outlines[cell.spriteID]=mainOutline.Select(p=>new Vector2(Mathf.Clamp(p.x,bounds.xMin,bounds.xMax)-bounds.center.x,Mathf.Clamp(p.y,bounds.yMin,bounds.yMax)-bounds.center.y)).Distinct().ToArray();if(bounds==before)continue;
                Vector2 absolute=new Vector2(before.x+cell.pivot.x*before.width,before.y+cell.pivot.y*before.height);cell.rect=bounds;cell.pivot=new Vector2((absolute.x-bounds.x)/bounds.width,(absolute.y-bounds.y)/bounds.height);cell.alignment=SpriteAlignment.Custom;changed++;}
            importer.mipmapEnabled=false;importer.wrapMode=TextureWrapMode.Clamp;importer.textureCompression=TextureImporterCompression.Uncompressed;
            provider.SetSpriteRects(cells);var outlineProvider=provider.GetDataProvider<ISpriteOutlineDataProvider>();foreach(var outline in outlines)outlineProvider.SetOutlines(outline.Key,new List<Vector2[]>{outline.Value});var settings=new TextureImporterSettings();importer.ReadTextureSettings(settings);settings.spriteMeshType=SpriteMeshType.Tight;importer.SetTextureSettings(settings);provider.Apply();importer.SaveAndReimport();UnityEngine.Object.DestroyImmediate(image);report.Add(path+" cropped="+changed+" cells="+cells.Length);
        }
        foreach(var guid in AssetDatabase.FindAssets("t:FinalArtSet")){var set=AssetDatabase.LoadAssetAtPath<FinalArtSet>(AssetDatabase.GUIDToAssetPath(guid));set.rootBounds=set.root.Select(AramaLevelBuilder.OpaqueBounds).ToArray();set.copperBounds=set.copper.Select(AramaLevelBuilder.OpaqueBounds).ToArray();set.dialBounds=set.dial.Select(AramaLevelBuilder.OpaqueBounds).ToArray();set.hourBounds=set.hour.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(set);}
        foreach(var guid in AssetDatabase.FindAssets("t:VesperMotionSet")){var set=AssetDatabase.LoadAssetAtPath<VesperMotionSet>(AssetDatabase.GUIDToAssetPath(guid));set.locomotionBounds=set.locomotion.Select(AramaLevelBuilder.OpaqueBounds).ToArray();set.combatBounds=set.combat.Select(AramaLevelBuilder.OpaqueBounds).ToArray();set.storyBounds=set.story.Select(AramaLevelBuilder.OpaqueBounds).ToArray();set.skillsBounds=set.skills.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(set);}
        foreach(var guid in AssetDatabase.FindAssets("t:ClockArt")){var set=AssetDatabase.LoadAssetAtPath<ClockArt>(AssetDatabase.GUIDToAssetPath(guid));set.enemyBounds=set.enemies.Select(AramaLevelBuilder.OpaqueBounds).ToArray();set.bossBounds=set.bosses.Select(AramaLevelBuilder.OpaqueBounds).ToArray();if(set.specialists!=null)set.specialistBounds=set.specialists.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(set);}
        File.WriteAllLines(Dir+"sprite-import.txt",report);
    }
    // Import metadata only: preserve the PNG and stable sprite IDs; ignore tiny detached neighbours.
    public static Rect MainBounds(Color32[] pixels,int textureWidth,Rect rect)
    {
        mainOutline=null;int[] mainPoints=null;int biggest=0;int x0=(int)rect.x,y0=(int)rect.y,w=(int)rect.width,h=(int)rect.height;var visited=new bool[w*h];var queue=new int[w*h];var components=new List<(int area,int l,int b,int r,int t)>();
        for(int i=0;i<visited.Length;i++){
            if(visited[i])continue;visited[i]=true;int px=i%w,py=i/w;if(pixels[(y0+py)*textureWidth+x0+px].a<24)continue;int head=0,tail=0;queue[tail++]=i;int l=px,r=px,b=py,t=py;
            while(head<tail){int q=queue[head++],x=q%w,y=q/w;l=Math.Min(l,x);r=Math.Max(r,x);b=Math.Min(b,y);t=Math.Max(t,y);foreach(int n in new[]{x>0?q-1:-1,x<w-1?q+1:-1,y>0?q-w:-1,y<h-1?q+w:-1,x>0&&y>0?q-w-1:-1,x<w-1&&y>0?q-w+1:-1,x>0&&y<h-1?q+w-1:-1,x<w-1&&y<h-1?q+w+1:-1}){if(n<0||visited[n])continue;visited[n]=true;if(pixels[(y0+n/w)*textureWidth+x0+n%w].a>=24)queue[tail++]=n;}}
            if(tail>biggest){biggest=tail;mainPoints=queue.Take(tail).ToArray();}components.Add((tail,l,b,r,t));
        }
        if(components.Count==0)return rect;var edgePoints=new List<Vector2>();foreach(var row in mainPoints.GroupBy(i=>i/w)){int min=row.Min(i=>i%w),max=row.Max(i=>i%w);edgePoints.Add(new Vector2(x0+min-1,y0+row.Key-1));edgePoints.Add(new Vector2(x0+max+2,y0+row.Key-1));edgePoints.Add(new Vector2(x0+min-1,y0+row.Key+2));edgePoints.Add(new Vector2(x0+max+2,y0+row.Key+2));}mainOutline=Hull(edgePoints);int largest=components.Max(c=>c.area);var keep=components.Where(c=>c.area==largest).Take(1).ToArray();if(keep.Length==0)return rect;return Rect.MinMaxRect(x0+keep.Min(c=>c.l),y0+keep.Min(c=>c.b),x0+keep.Max(c=>c.r)+1,y0+keep.Max(c=>c.t)+1);
    }
    static void SkillsOutlines()
    {
        string path="Assets/Art/Vesper/VesperSkillsV2.png";var image=new Texture2D(2,2);image.LoadImage(File.ReadAllBytes(path));var pixels=image.GetPixels32();var importer=(TextureImporter)AssetImporter.GetAtPath(path);var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var outlines=provider.GetDataProvider<ISpriteOutlineDataProvider>();int count=0;
        foreach(var cell in provider.GetSpriteRects()){
            if(!new[]{"00","03","04","07","08","11","15"}.Any(id=>cell.name.EndsWith(id)))continue;
            MainBounds(pixels,image.width,cell.rect);if(mainOutline==null||mainOutline.Length<3)continue;var rect=cell.rect;outlines.SetOutlines(cell.spriteID,new List<Vector2[]>{mainOutline.Select(p=>new Vector2(Mathf.Clamp(p.x,rect.xMin,rect.xMax)-rect.center.x,Mathf.Clamp(p.y,rect.yMin,rect.yMax)-rect.center.y)).Distinct().ToArray()});count++;
        }provider.Apply();importer.SaveAndReimport();UnityEngine.Object.DestroyImmediate(image);File.WriteAllText(Dir+"skills-outline.txt","Native outlines cleaned in "+count+" non-effect poses; casting effects preserved.");
    }

    static Vector2[] mainOutline;
    static float Cross(Vector2 a,Vector2 b,Vector2 c)=>(b.x-a.x)*(c.y-a.y)-(b.y-a.y)*(c.x-a.x);
    static Vector2[] Hull(List<Vector2> points)
    {
        var sorted=points.Distinct().OrderBy(p=>p.x).ThenBy(p=>p.y).ToArray();var hull=new List<Vector2>();foreach(var p in sorted){while(hull.Count>=2&&Cross(hull[hull.Count-2],hull[hull.Count-1],p)<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}int lower=hull.Count;for(int i=sorted.Length-2;i>=0;i--){var p=sorted[i];while(hull.Count>lower&&Cross(hull[hull.Count-2],hull[hull.Count-1],p)<=0)hull.RemoveAt(hull.Count-1);hull.Add(p);}if(hull.Count>1)hull.RemoveAt(hull.Count-1);hull.Reverse();return hull.ToArray();
    }
    static void Ground()
    {
        if(!File.Exists("Temp/Release1201Arama.unity"))File.Copy("Assets/Scenes/Arama.unity","Temp/Release1201Arama.unity");
        var setup=EditorSceneManager.GetSceneManagerSetup();try{
            if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Scene has unsaved changes");
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity",OpenSceneMode.Single);Physics2D.SyncTransforms();var report=new List<string>();
            foreach(var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>()){
                if(!r.sprite||!r.name.StartsWith("Arama_")||r.GetComponentInParent<Health>()||r.GetComponent<Collider2D>())continue;
                if(!(r.name.Contains("Tree")||r.name.Contains("Fence")||r.name.Contains("Rocks")||r.name.Contains("Bush")||r.name.Contains("Mushroom")||r.name.Contains("RuinedArch")))continue;
                var paint=AramaLevelBuilder.OpaqueBounds(r.sprite);float foot=r.transform.TransformPoint(new Vector3(paint.center.x,paint.min.y)).y;float x=r.bounds.center.x;
                var surfaces=Physics2D.RaycastAll(new Vector2(x,foot+5),Vector2.down,13,1<<3).Where(h=>h.collider&&!h.collider.isTrigger&&h.normal.y>.65f).OrderBy(h=>Mathf.Abs(h.point.y-foot)).ToArray();
                if(surfaces.Length==0){r.enabled=false;report.Add("HIDDEN unsupported "+r.name+" "+r.transform.position);continue;}float dy=surfaces[0].point.y-foot;report.Add("CHECK "+r.name+" at="+r.transform.position+" foot="+foot+" delta="+dy);if(Mathf.Abs(dy)>.035f){r.transform.position+=Vector3.up*dy;report.Add("GROUNDED "+r.name+" dy="+dy);}
            }
            EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllLines(Dir+"arama-decorations.txt",report);
        }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
}
#endif
