using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using TMPro;
using Aterna.Arama;
using L=AramaLevelBuilder;

[InitializeOnLoad]
public static class AramaFinaleInstaller
{
    const string Sheet="Assets/Art/Arama/Finale/MotherOfRoots.png";
    static Transform root;static TMP_FontAsset font;
    static AramaFinaleInstaller(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/arama-finale-install.request"))return;File.Delete("Temp/arama-finale-install.request");try{Install();File.WriteAllText("Temp/arama-finale-install.result","PASS");}catch(Exception e){File.WriteAllText("Temp/arama-finale-install.result",e.ToString());Debug.LogException(e);}};}
    [MenuItem("Tools/Aterna/Install Full Arama Chapter")]
    public static void Install()
    {
        var active=UnityEngine.SceneManagement.SceneManager.GetActiveScene();if(active.isDirty)throw new Exception("Save scene edits before installing the Arama finale.");
        Directory.CreateDirectory("Temp/AramaFinaleBackup");File.Copy(L.ScenePath,"Temp/AramaFinaleBackup/Arama-"+DateTime.Now.ToString("yyyyMMdd-HHmmss")+".unity");
        Import();var scene=EditorSceneManager.OpenScene(L.ScenePath);
        var previous=GameObject.Find("Arama — forest heart");if(previous)UnityEngine.Object.DestroyImmediate(previous);
        root=new GameObject("Arama — forest heart").transform;root.gameObject.AddComponent<AramaRenderRegion>().area=AramaRenderRegion.Area.Surface;L.SetAuthoringRoot(root);
        font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");
        var boundary=GameObject.Find("Eastern forest edge");if(boundary)UnityEngine.Object.DestroyImmediate(boundary);
        var end=UnityEngine.Object.FindObjectOfType<AramaEndUI>();
        foreach(var exit in UnityEngine.Object.FindObjectsOfType<AramaExit>(true)){if(exit.hint)exit.hint.SetActive(false);exit.gameObject.SetActive(false);UnityEngine.Object.DestroyImmediate(exit);}
        L.Ground("11 Root threshold",263,-4.4f,14);
        L.Ground("12 Outer node garden",278,-4.4f,16);
        L.Ground("13 Crown garden",299,-4.4f,26);
        L.Ground("14 Heartward walk",320,-4.4f,16);
        L.Ground("15 Quiet approach",334,-4.4f,12);
        L.Ground("16 Mother arena",358,-4.4f,36);
        L.Ground("17 Dawn threshold",384,-4.4f,16);
        // Small safe jumps; no post-boss movement upgrade is required here.
        L.Ground("Upper crown stair I",289,-2.9f,3);
        L.Ground("Upper crown stair II",292.5f,-1.4f,3);
        L.Ground("Upper crown node balcony",298,-.2f,8);
        L.Ground("Upper dawn memory alcove",382,-.2f,4);
        var memory=L.Art("Dawn memory",L.Named("Arama_CrystalRocks"),new Vector2(382,.1f),.8f,5).gameObject;memory.AddComponent<CircleCollider2D>().isTrigger=true;memory.GetComponent<CircleCollider2D>().radius=.6f/memory.transform.localScale.x;memory.AddComponent<AramaDawnMemory>();
        Passage();
        Node("west",276,-4.4f);
        Node("crown",298,-.2f);
        Node("heart",320,-4.4f);
        var crawler=L.Place("ThornCrawler",new Vector2(283,-3.6f));crawler.name="Heart garden bramble crawler";crawler.GetComponent<AramaEnemy>().speed=1.8f;
        var wisp=L.Place("LanternWisp",new Vector2(308,-1.5f));wisp.name="Heart garden pollen wisp";
        Gate("Three feeding roots",340,false);Gate("Mother's eastern seal",376,true);
        L.Checkpoint("Heart lantern",334,-4.4f);var cp=root.GetComponentsInChildren<AramaCheckpoint>().Single();cp.checkpointId=102;cp.stableId="forest-heart";cp.gameObject.AddComponent<LanternRest>().hint=Label("Heart lantern rest",new Vector2(334,-.5f),"E · отдых","E · rest",.2f,false);
        var boss=new GameObject("Mother of Roots — final boss");boss.transform.SetParent(root,false);boss.transform.position=new Vector3(360,-4.4f);var hp=boss.AddComponent<Health>();var hs=new SerializedObject(hp);hs.FindProperty("maxHealth").floatValue=420;hs.FindProperty("destroyOnDeath").boolValue=false;hs.ApplyModifiedPropertiesWithoutUndo();var collider=boss.AddComponent<BoxCollider2D>();collider.isTrigger=true;collider.offset=new Vector2(0,2);collider.size=new Vector2(3,4);
        var art=new GameObject("Mother painted body");art.transform.SetParent(boss.transform,false);var sr=art.AddComponent<SpriteRenderer>();var poses=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().OrderBy(s=>s.name).ToArray();sr.sprite=poses[0];sr.sortingOrder=4;art.transform.localScale=Vector3.one*(5.2f/(512f/100));
        var final=boss.AddComponent<AramaFinalBoss>();final.visual=sr;final.poses=poses;final.seedSprite=L.SpriteAt("Assets/Art/Arama/Encounters/Enemies/LanternWisp.png");end.finalBoss=final;
        root.gameObject.AddComponent<AramaArenaCamera>();
        var exitGo=new GameObject("Dawn arch — true chapter exit");exitGo.transform.SetParent(root,false);exitGo.transform.position=new Vector3(386,-2.5f);var exitBox=exitGo.AddComponent<BoxCollider2D>();exitBox.isTrigger=true;exitBox.size=new Vector2(4,4);var trueExit=exitGo.AddComponent<AramaExit>();trueExit.ui=end;var oldHint=GameObject.FindObjectsOfType<Transform>(true).First(t=>t.name=="ExitHint").gameObject;trueExit.hint=oldHint;
        Label("Former exit is the continuation",new Vector2(249,-.3f),"СЕРДЦЕ ЛЕСА →\nВосточная арка ведёт к трём узлам","FOREST HEART →\nThree feeding roots lie beyond this arch",.19f);
        Label("Mother objective",new Vector2(337,-.1f),"Три очищенных узла откроют сердце","Three cleansed nodes will expose the heart",.18f);
        Label("Dawn arch sign",new Vector2(386,.1f),"РАССВЕТНАЯ АРКА\nВыход после победы над Матерью","DAWN ARCH\nExit after defeating the Mother",.19f);
        foreach(float x in new[]{266f,281,310,327,338,378,386})L.Decor("Arama_RuinedArch",x,-4.4f,x==386?6:4);
        foreach(float x in new[]{271f,287,304,325,390})L.Decor("Arama_Tree",x,-4.4f,7);
        L.Boundary("Final eastern forest edge",393);
        var player=UnityEngine.Object.FindObjectOfType<PlayerController>();if(!player.GetComponent<AramaMastery>())player.gameObject.AddComponent<AramaMastery>();
        foreach(var enemy in UnityEngine.Object.FindObjectsOfType<AramaEnemy>(true)){if(!enemy.GetComponent<AramaEnemyMotion>())enemy.gameObject.AddComponent<AramaEnemyMotion>();SetHP(enemy.GetComponent<Health>(),0,false);}
        foreach(var health in UnityEngine.Object.FindObjectsOfType<Health>(true).Where(h=>h.GetComponent<AramaEnemy>()||h.GetComponent<RootGuard>())){var source=health.GetComponent<AramaExperienceSource>();if(!source)source=health.gameObject.AddComponent<AramaExperienceSource>();if(string.IsNullOrEmpty(source.stableId)||health.transform.IsChildOf(root))source.stableId="arama.enemy."+health.name+"."+health.transform.position.x.ToString("F2",System.Globalization.CultureInfo.InvariantCulture)+"."+health.transform.position.y.ToString("F2",System.Globalization.CultureInfo.InvariantCulture);source.experience=health.GetComponent<RootGuard>()?15:5;}
        var camera=UnityEngine.Object.FindObjectOfType<CameraFollow2D>();var cameraSettings=new SerializedObject(camera);cameraSettings.FindProperty("maxX").floatValue=385;cameraSettings.ApplyModifiedPropertiesWithoutUndo();
        Catalog();
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        AramaRepairInstaller.Install();
        // These labels use a deliberately scaled world canvas.
        var restHint=GameObject.Find("Heart lantern rest");if(restHint)restHint.GetComponent<TextMeshPro>().fontSize=10;
        EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
        if(File.Exists("Assets/Art/Arama/Motion/MotherMotion.png"))AramaMotionInstaller.Install();
    }
    static void SetHP(Health hp,float max,bool destroy){var s=new SerializedObject(hp);if(max>0)s.FindProperty("maxHealth").floatValue=max;s.FindProperty("destroyOnDeath").boolValue=destroy;s.ApplyModifiedPropertiesWithoutUndo();}
    static void Node(string id,float x,float floor){var go=new GameObject("Feeding node "+id);go.transform.SetParent(root,false);go.transform.position=new Vector3(x,floor);var node=go.AddComponent<AramaRootNode>();node.nodeId=id;var art=L.Art("Living node crystal",L.Named("Arama_CrystalRocks"),new Vector2(x,floor),1.3f,3);art.transform.SetParent(go.transform,true);node.visual=art;node.hint=Label("Node "+id+" hint",new Vector2(x,floor+3.4f),"","",.18f,false);
        var template=UnityEngine.Object.FindObjectsOfType<RootGuard>().First(g=>!g.name.StartsWith("Node guardian"));var guard=UnityEngine.Object.Instantiate(template,root);guard.name="Node guardian "+id;guard.transform.position=new Vector3(x+1,floor+1.3f);guard.floorY=floor;SetHP(guard.GetComponent<Health>(),75,false);node.guardian=guard.GetComponent<Health>();}
    static TextMeshPro Label(string name,Vector2 pos,string ru,string en,float scale,bool localized=true){var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.position=pos;go.transform.localScale=Vector3.one*scale;var text=go.AddComponent<TextMeshPro>();text.font=font;text.fontSize=10;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(32,7);text.text=ru;text.GetComponent<MeshRenderer>().sortingOrder=10;if(localized){var label=go.AddComponent<RootwaysLabel>();label.russian=ru;label.english=en;}return text;}
    static void Passage(){var go=new GameObject("Eastern living root passage");go.transform.SetParent(root,false);go.transform.position=new Vector3(259,-3.1f);go.layer=3;go.tag="Ground";var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(.6f,10);box.offset=new Vector2(0,2.9f);var passage=go.AddComponent<RootPassage>();passage.seal=box;passage.travel=Vector2.right*6;passage.hint=Label("Eastern rootstep hint",new Vector2(257,1.2f),"","",.18f,false);var art=L.Art("Eastern root seal",L.Named("Arama_Tree"),new Vector2(259,-4.4f),9,4);art.transform.SetParent(go.transform,true);art.color=new Color(.5f,1,.8f);}
    static void Gate(string name,float x,bool final){var go=new GameObject(name);go.transform.SetParent(root,false);go.transform.position=new Vector3(x,-.2f);go.layer=3;go.tag="Ground";go.AddComponent<BoxCollider2D>().size=new Vector2(.7f,11);var art=L.Art(name+" art",L.Named("Arama_Tree"),new Vector2(x,-4.4f),10,4);art.transform.SetParent(go.transform,true);art.color=new Color(.65f,.55f,1);go.AddComponent<AramaChapterGate>().afterFinalBoss=final;}
    static void Import(){AssetDatabase.ImportAsset(Sheet,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(Sheet);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.spritePixelsPerUnit=100;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=2048;importer.SaveAndReimport();var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var old=provider.GetSpriteRects();var names=new[]{"Mother_0_Idle","Mother_1_Anticipation","Mother_2_Sweep","Mother_3_Open","Mother_4_Hurt","Mother_5_Death"};provider.SetSpriteRects(names.Select((name,i)=>new SpriteRect{name=name,rect=new Rect(i%3*512,(1-i/3)*512,512,512),alignment=SpriteAlignment.Custom,pivot=new Vector2(.5f,.055f),spriteID=old.FirstOrDefault(s=>s.name==name)?.spriteID??GUID.Generate()}).ToArray());provider.Apply();importer.SaveAndReimport();}
    static void Catalog(){var catalog=AssetDatabase.LoadAssetAtPath<InventoryCatalog>("Assets/Resources/Inventory/PlayerInventory.asset");var entries=catalog.entries.Where(e=>e.id!="rootdash"&&e.id!="livingmoss"&&e.id!="sprout"&&e.id!=AramaDawnMemory.Item).ToList();entries.Add(new InventoryCatalog.Entry{id="rootdash",category=InventoryCatalog.Category.Abilities,rune="»",russianName="Корневой рывок",englishName="Root dash",russianDescription="Left Ctrl: короткий рывок по направлению взгляда. Откат 1.2 с. Не даёт неуязвимости и не проходит сквозь стены.",englishDescription="Left Ctrl: short dash in your facing direction. 1.2 s cooldown. No invulnerability or passage through walls.",russianHint="Мастерство II: 20 опыта за уникальные победы.",englishHint="Mastery II: earn 20 XP from unique victories."});entries.Add(new InventoryCatalog.Entry{id="livingmoss",category=InventoryCatalog.Category.Abilities,rune="+",russianName="Живой мох",englishName="Living moss",russianDescription="Изученное Q лечит 3 HP вместо 2. Цена остаётся 2 focus. Урон прерывает лечение.",englishDescription="Learned Q restores 3 HP instead of 2. Still costs 2 focus. Damage interrupts healing.",russianHint="Мастерство III: 50 опыта. Q изучается у Хранителя.",englishHint="Mastery III: 50 XP. Learn Q from the Keeper."});entries.Add(new InventoryCatalog.Entry{id="sprout",category=InventoryCatalog.Category.Abilities,rune="↑",russianName="Росток",englishName="Sprout",russianDescription="Повторный Space в воздухе: второй прыжок. Восстанавливается при приземлении. Открывает высокие пути следующей главы.",englishDescription="Press Space again in midair for a second jump. Resets on landing. Opens high routes in the next chapter.",russianHint="Победи Матерь корней, финального босса Arama.",englishHint="Defeat the Mother of Roots, Arama's final boss."});entries.Add(new InventoryCatalog.Entry{id=AramaDawnMemory.Item,category=InventoryCatalog.Category.Relics,rune="*",russianName="Воспоминание рассвета",englishName="Dawn memory",russianDescription="Эхо освобождённого леса указывает на Медные топи Batava. Найдено с помощью второго прыжка. Даёт 15 опыта один раз.",englishDescription="An echo of the freed forest points to the copper marshes of Batava. Reached with the second jump. Grants 15 XP once.",russianHint="Высокий уступ у Рассветной арки. Нужен Росток.",englishHint="High ledge at the Dawn Arch. Requires Sprout."});catalog.entries=entries.ToArray();EditorUtility.SetDirty(catalog);AssetDatabase.SaveAssets();}
}
