using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.EventSystems;
using TMPro;

[InitializeOnLoad]
public static class TrainingRebuild
{
    const string Sheet="Assets/Art/Training/MossSentinel.png";
    static Transform root;static Sprite[] frames;
    static TrainingRebuild(){EditorApplication.update+=()=>{
        if(EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/training-rebuild.request"))return;
        bool retry=File.ReadAllText("Temp/training-rebuild.request").Trim()=="retry";
        File.Delete("Temp/training-rebuild.request");try{if(retry)EditorSceneManager.OpenScene("Assets/Scenes/Traning.unity");Build();File.WriteAllText("Temp/training-rebuild.result","PASS");}catch(Exception e){File.WriteAllText("Temp/training-rebuild.result",e.ToString());Debug.LogException(e);}
    };}
    [MenuItem("Tools/Aterna/Rebuild Keeper Training")]
    public static void Build()
    {
        if(SceneManager.GetActiveScene().isDirty)throw new Exception("Save scene edits before rebuilding training.");
        Directory.CreateDirectory("Temp/TrainingBackup");if(!File.Exists("Temp/TrainingBackup/Traning-before.unity"))File.Copy("Assets/Scenes/Traning.unity","Temp/TrainingBackup/Traning-before.unity");
        ImportArt();if(!AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Training/AnchorGlow.mat"))AssetDatabase.CreateAsset(new Material(Shader.Find("Sprites/Default")),"Assets/Art/Training/AnchorGlow.mat");
        AssetDatabase.SaveAssets();var scene=EditorSceneManager.OpenScene("Assets/Scenes/Traning.unity");
        var player=GameObject.FindGameObjectWithTag("Player");var camera=Camera.main;
        foreach(var go in scene.GetRootGameObjects()){
            if(go==player||go==camera.gameObject||go.GetComponent<Canvas>()||go.GetComponent<EventSystem>()||go.GetComponentInChildren<PlayerHUD>(true)||go.name=="PauseMenuManager")continue;
            UnityEngine.Object.DestroyImmediate(go);
        }
        foreach(var old in UnityEngine.Object.FindObjectsOfType<TrainingManager>(true))UnityEngine.Object.DestroyImmediate(old);
        var legacy=GameObject.Find("TraningCanvas");if(legacy)legacy.SetActive(false);
        var canvasHUD=GameObject.Find("CanvasHUD");if(canvasHUD)canvasHUD.SetActive(false);
        root=new GameObject("Training — Keeper's Courtyard").transform;AramaLevelBuilder.SetAuthoringRoot(root);
        player.transform.position=new Vector3(0,1.33f);player.transform.localScale=Vector3.one;
        var body=player.GetComponent<Rigidbody2D>();body.interpolation=RigidbodyInterpolation2D.Interpolate;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;
        body.sharedMaterial=AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>("Assets/Physics/PlayerMotion.physicsMaterial2D");
        var eq=player.GetComponent<PlayerEquipment>();eq.hasGrappleHook=eq.hasGun=false;eq.currentItem=PlayerEquipment.EquippedItem.Sword;
        if(!player.GetComponent<TrainingStudent>())player.AddComponent<TrainingStudent>();
        var traversal=player.GetComponent<Aterna.Arama.AramaTraversal>();if(traversal)UnityEngine.Object.DestroyImmediate(traversal);
        InventoryInstaller.Configure(player);
        var grapple=Ensure<PlayerGrapple>(player);
        var oldRope=player.transform.Find("Training grapple rope");if(oldRope)UnityEngine.Object.DestroyImmediate(oldRope.gameObject);
        var ropeObject=new GameObject("Training grapple rope");ropeObject.transform.SetParent(player.transform,false);
        var rope=ropeObject.AddComponent<LineRenderer>();rope.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Training/AnchorGlow.mat");rope.startColor=rope.endColor=new Color(.45f,.95f,.85f);rope.startWidth=rope.endWidth=.045f;rope.positionCount=2;rope.sortingOrder=10;rope.enabled=false;
        Set(grapple,"equipment",eq);Set(grapple,"lineRenderer",rope);Set(grapple,"grappleLayer",1<<7);Set(grapple,"maxDistance",12f);Set(grapple,"pullSpeed",14f);
        var manager=root.gameObject.AddComponent<TrainingManager>();manager.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");
        // Warm Cyrillic glyphs for the standalone build as well.
        manager.font.TryAddCharacters(File.ReadAllText("Assets/Scripts/Training/TrainingManager.cs")+"ДВОРХРАНИТЕЛЯСтражиПереправаПРОБЕЛ",out string missing);EditorUtility.SetDirty(manager.font);
        Floor("Entrance terrace",6,0,28);Floor("Practice courtyard",33,0,26);Floor("Far bank",78,0,44);Floor("Exit dais",102,0,12);
        Floor("Upper first step",5,1.5f,3);Floor("Upper second step",10,3,3);Floor("Upper overlook",16,4.2f,6);
        Floor("Upper hook launch",44,2,4);Floor("Upper landing",59,2,5);
        Wall("West boundary",-8);Wall("East boundary",108);
        var follow=Ensure<CameraFollow2D>(camera.gameObject);Set(follow,"target",player.transform);Set(follow,"autoYFromStart",false);Set(follow,"followY",false);Set(follow,"lockedY",3.8f);Set(follow,"clampX",true);Set(follow,"minX",4f);Set(follow,"maxX",99f);Set(follow,"followOutsideBounds",false);
        camera.orthographicSize=7;camera.transform.position=new Vector3(4,3.8f,-10);
        var background=Ensure<AramaParallax>(camera.gameObject);Set(background,"sky",AramaLevelBuilder.SpriteAt("Assets/Art/Training/KeepersCourtyard.png"));Set(background,"skyOverscan",1.12f);Set(background,"skyFollow",.985f);Set(background,"referenceCameraPosition",new Vector2(4,3.8f));background.RefreshLayers();
        Decor("Arama_RuinedArch",0,0,5.2f);Decor("Arama_RuinedArch",101,0,5.8f);
        foreach(float x in new[]{-4f,21f,40f,64f,96f})AramaLevelBuilder.Art("Practice lantern",AramaLevelBuilder.SpriteAt("Assets/Images/Lamp.png"),new Vector2(x,0),2.3f,3);
        foreach(float x in new[]{-6f,18f,36f,68f,94f,106f})Decor("Arama_CrystalRocks",x,0,.9f);
        Sentinel(28,1.15f,1.25f,1.5f);Sentinel(74,1.3f,1.45f,1.5f);Sentinel(80,.9f,1.7f,1.5f);Sentinel(87,1.4f,1.2f,1.5f);Sentinel(93,1f,1.8f,1.2f);Floor("Upper optional trial",22,3.2f,8);Sentinel(16,.8f,1.7f,1.2f,true,4.2f);Sentinel(23,1.2f,1.4f,1.4f,true,3.2f);
        var hook=AramaLevelBuilder.Art("Practice hook stand",AramaLevelBuilder.SpriteAt("Assets/Images/Grapple.png"),new Vector2(40,2.1f),1.1f,5);hook.color=new Color(.5f,1,.9f);
        var anchor=new GameObject("Training grapple ring");anchor.transform.SetParent(root);anchor.transform.position=new Vector3(52,6.5f);anchor.layer=7;anchor.AddComponent<CircleCollider2D>().radius=.75f;anchor.GetComponent<CircleCollider2D>().isTrigger=true;
        var ring=anchor.AddComponent<LineRenderer>();ring.sharedMaterial=AssetDatabase.LoadAssetAtPath<Material>("Assets/Art/Arama/GrappleAnchor.mat");if(!ring.sharedMaterial){ring.sharedMaterial=new Material(Shader.Find("Sprites/Default"));Directory.CreateDirectory("Assets/Art/Training");AssetDatabase.CreateAsset(ring.sharedMaterial,"Assets/Art/Training/AnchorGlow.mat");}rope.sharedMaterial=ring.sharedMaterial;if(!rope.sharedMaterial)throw new Exception("Training rope material was not imported");ring.useWorldSpace=false;ring.loop=true;ring.positionCount=32;ring.startWidth=ring.endWidth=.07f;ring.startColor=ring.endColor=new Color(.25f,1,.8f);ring.sortingOrder=7;for(int i=0;i<32;i++)ring.SetPosition(i,new Vector3(Mathf.Cos(i*Mathf.PI/16),Mathf.Sin(i*Mathf.PI/16))*.65f);
        Label("Courtyard sign",new Vector2(1,6.8f),"ДВОР ХРАНИТЕЛЯ","KEEPER'S COURTYARD");Label("Hook sign",new Vector2(40,5.4f),"E · УЧЕБНЫЙ КРЮК","E · PRACTICE HOOK");Label("Rest sign",new Vector2(64,4.4f),"E · ОТДЫХ","E · REST");Label("Exit sign",new Vector2(101,6.4f),"E · КАРТА","E · WORLD MAP");
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
    }
    static T Ensure<T>(GameObject go) where T:Component {var value=go.GetComponent<T>();return value?value:go.AddComponent<T>();}
    static void Set(UnityEngine.Object obj,string key,object value){var data=new SerializedObject(obj);var p=data.FindProperty(key);if(p==null)throw new Exception(key);if(value is UnityEngine.Object o)p.objectReferenceValue=o;else if(value is bool b)p.boolValue=b;else if(value is float f)p.floatValue=f;else if(value is int i)p.intValue=i;else if(value is Vector2 v)p.vector2Value=v;data.ApplyModifiedPropertiesWithoutUndo();}
    static void Floor(string name,float x,float y,float width)=>AramaLevelBuilder.Ground(name,x,y,width);
    static void Decor(string name,float x,float y,float height)=>AramaLevelBuilder.Decor(name,x,y,height);
    static void Wall(string name,float x){var go=new GameObject(name);go.transform.SetParent(root);go.layer=3;go.tag="Ground";go.transform.position=new Vector3(x,4);go.AddComponent<BoxCollider2D>().size=new Vector2(1,16);}
    static void Label(string name,Vector2 point,string ru,string en){var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=point;var t=go.AddComponent<TextMeshPro>();t.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");t.fontSize=4;t.alignment=TextAlignmentOptions.Center;t.rectTransform.sizeDelta=new Vector2(18,2);t.color=new Color(.8f,1,.9f);t.GetComponent<MeshRenderer>().sortingOrder=8;var text=go.AddComponent<Aterna.Arama.RootwaysLabel>();text.russian=ru;text.english=en;}
    static void Sentinel(float x,float speed,float cooldown,float radius,bool optional=false,float floorY=0){
        var go=new GameObject("Moss sentinel "+x);go.transform.SetParent(root);go.transform.position=new Vector3(x,floorY+1.15f);var rb=go.AddComponent<Rigidbody2D>();rb.constraints=RigidbodyConstraints2D.FreezeRotation;rb.interpolation=RigidbodyInterpolation2D.Interpolate;rb.gravityScale=3;
        var shape=go.AddComponent<BoxCollider2D>();shape.size=new Vector2(1.2f,2.3f);var hp=go.AddComponent<Health>();Set(hp,"maxHealth",60f);Set(hp,"countsForTraining",!optional);if(optional)go.AddComponent<TrainingOptionalTrial>();Set(hp,"destroyOnDeath",false);
        var art=new GameObject("Animated sentinel art");art.transform.SetParent(go.transform,false);art.transform.localPosition=new Vector3(0,-1.15f);var sr=art.AddComponent<SpriteRenderer>();sr.sprite=frames[0];sr.sortingOrder=5;
        var anim=go.AddComponent<TrainingEnemyAnimation>();anim.visual=sr;anim.frames=frames;
        var ai=go.AddComponent<EnemyAI>();Set(ai,"moveSpeed",speed);Set(ai,"damage",1f);Set(ai,"attackCooldown",cooldown+1.5f);Set(ai,"patrolRadius",radius);Set(ai,"chaseRange",6f);
    }
    static void ImportArt(){
        AssetDatabase.Refresh();foreach(string path in new[]{Sheet,"Assets/Art/Training/KeepersCourtyard.png"}){var importer=(TextureImporter)AssetImporter.GetAtPath(path);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=path==Sheet?SpriteImportMode.Multiple:SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.spritePixelsPerUnit=path==Sheet?140:100;importer.maxTextureSize=2048;importer.SaveAndReimport();}
        var ti=(TextureImporter)AssetImporter.GetAtPath(Sheet);var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);var factory=new SpriteDataProviderFactories();factory.Init();var provider=factory.GetSpriteEditorDataProviderFromObject(ti);provider.InitSpriteEditorDataProvider();var old=provider.GetSpriteRects();var rects=new SpriteRect[12];for(int i=0;i<12;i++){var name="Sentinel_"+i.ToString("D2");float w=texture.width/4f,h=texture.height/3f;rects[i]=new SpriteRect{name=name,rect=new Rect(Mathf.Round(i%4*w),Mathf.Round((2-i/4)*h),Mathf.Round(w),Mathf.Round(h)),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,.05f),spriteID=old.FirstOrDefault(r=>r.name==name)?.spriteID??GUID.Generate()};}provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();ti.SaveAndReimport();frames=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
    }
}
