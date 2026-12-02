using System;
using System.IO;
using System.Linq;
using Aterna.Arama;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class RootwaysInstaller
{
 const string Sheet="Assets/Art/Arama/Rootways/Rootways_Characters.png";
 static Transform root;static Sprite[] frames;
 static RootwaysInstaller(){EditorApplication.update+=()=>{if(EditorApplication.isCompiling||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/rootways-install.request"))return;File.Delete("Temp/rootways-install.request");try{Install();File.WriteAllText("Temp/rootways-install.result","PASS");}catch(Exception e){File.WriteAllText("Temp/rootways-install.result",e.ToString());Debug.LogException(e);}};}
 [MenuItem("Tools/Aterna/Install Rootways Expansion")]
 public static void Install(){
  if(SceneManager.GetActiveScene().isDirty)throw new Exception("Save scene edits before installing Rootways.");
  ImportArt();var scene=EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity");
  var existing=GameObject.Find("Arama — Rootways");if(existing)UnityEngine.Object.DestroyImmediate(existing);
  root=new GameObject("Arama — Rootways").transform;AramaLevelBuilder.SetAuthoringRoot(root);
  const string wallPath="Assets/Art/Arama/Rootways/Rootways_Wall.png";
  AssetDatabase.ImportAsset(wallPath,ImportAssetOptions.ForceSynchronousImport);var wallImporter=(TextureImporter)AssetImporter.GetAtPath(wallPath);wallImporter.textureType=TextureImporterType.Sprite;wallImporter.spriteImportMode=SpriteImportMode.Single;var wallSettings=new TextureImporterSettings();wallImporter.ReadTextureSettings(wallSettings);wallSettings.spriteMeshType=SpriteMeshType.FullRect;wallImporter.SetTextureSettings(wallSettings);wallImporter.mipmapEnabled=false;wallImporter.spritePixelsPerUnit=100;wallImporter.SaveAndReimport();
  var background=new GameObject("Rootways masonry backdrop");background.transform.SetParent(root);background.transform.position=new Vector3(141,-14);var backgroundArt=background.AddComponent<SpriteRenderer>();backgroundArt.sprite=AssetDatabase.LoadAssetAtPath<Sprite>(wallPath);backgroundArt.sortingOrder=-4;backgroundArt.drawMode=SpriteDrawMode.Tiled;backgroundArt.size=new Vector2(166,backgroundArt.sprite.bounds.size.y);background.transform.localScale=new Vector3(1,16/backgroundArt.sprite.bounds.size.y,1);
  foreach(var cp in UnityEngine.Object.FindObjectsOfType<AramaCheckpoint>())if(cp.checkpointId<7)cp.stableId=AramaProgress.LegacyCheckpointKey(cp.checkpointId);
  var player=UnityEngine.Object.FindObjectOfType<PlayerController>().gameObject;
  InventoryInstaller.Configure(player);
  if(!player.GetComponent<PlayerGraceVisual>())player.AddComponent<PlayerGraceVisual>();
  const string motionPath="Assets/Physics/PlayerMotion.physicsMaterial2D";
  Directory.CreateDirectory("Assets/Physics");AssetDatabase.Refresh();var motion=AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(motionPath);if(!motion){motion=new PhysicsMaterial2D("PlayerMotion"){friction=0,bounciness=0};AssetDatabase.CreateAsset(motion,motionPath);}player.GetComponent<Collider2D>().sharedMaterial=motion;
  if(!player.GetComponent<AramaDepths>())player.AddComponent<AramaDepths>();
  if(!player.GetComponent<AramaRootStep>())player.AddComponent<AramaRootStep>();
  if(!player.GetComponent<MossVitality>())player.AddComponent<MossVitality>();
  if(!player.GetComponent<RootwaysMap>())player.AddComponent<RootwaysMap>();
  var uiFont=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");player.GetComponent<RootwaysMap>().mapFont=uiFont;uiFont.TryAddCharacters(new string(Enumerable.Range(0x400,256).Select(c=>(char)c).ToArray()),out string missingGlyphs);EditorUtility.SetDirty(uiFont);
  // Leave a real shaft beneath the marked floor seal; the upper exit route remains jumpable.
  var old=GameObject.Find("08 Released roots");if(old)old.GetComponent<BoxCollider2D>().enabled=false;
  Ground("Aftermath shaft west rim",214.5f,-4.4f,5);
  Ground("Aftermath shaft east rim",222.5f,-4.4f,3);
  Passage("Eastern Rootwell",new Vector2(219,-4.15f),new Vector2(4,.45f),new Vector2(0,-4.5f),true);
  Ground("Rootwell landing",219,-12,10);
  Ground("Shield hall",201,-12,20);
  Ground("Rootwell bridge",212.5f,-12,2);
  Ground("Drowned steps",178,-13,18);
  Ground("Drowned bridge",189,-12.5f,3);
  Ground("Seed garden",153,-12,20);
  Ground("Garden bridge",166,-12.5f,3);
  Ground("Below the old bridge",127,-13,22);
  Ground("Underpass bridge",140.5f,-12.5f,3);
  Ground("Lantern sanctuary",99,-12,24);
  Ground("Sanctuary bridge",113.5f,-12.5f,2);
  Ground("Western return roots",70,-11.8f,24);
  Ground("Western return bridge",84.5f,-11.9f,2);
  // Ceiling separates the new chambers from the old ravines. Before acquiring
  // Rootstep the original fall-return rule still prevents entering from above.
  Ceiling("Western vaulted ceiling",108,-6,56);
  Ceiling("Under-cache ceiling",144,-7.8f,16);
  Ceiling("Eastern vaulted ceiling",183,-6,62);
  Ground("Upper return stair I",60,-10.3f,3);
  Ground("Upper return stair II",62,-8.8f,3);
  Ground("Upper return stair III",64,-7.3f,3);
  var wisp=AramaLevelBuilder.Place("LanternWisp",new Vector2(151,-9));wisp.name="Rootways garden wisp";
  var crawler=AramaLevelBuilder.Place("ThornCrawler",new Vector2(176,-12.97f));crawler.name="Rootways drowned crawler";
  Guard(201,-12);Guard(119,-13);
  Checkpoint("Rootwell lantern",216,-12,100,"rootwell");Checkpoint("Sanctuary lantern",98,-12,101,"sanctuary");
  Ground("Upper Seed alcove step I",125,-11.5f,3);
  Ground("Upper Seed alcove step II",129,-10,3);
  Ground("Upper Seed altar",133,-9.5f,4);
  Reward("Bridge Seed Core",RootReward.SeedCore,new Vector2(133,-9));
  // A second, visibly sealed branch in a familiar upper part of the forest.
  Ground("Upper treasury step",22,1.7f,3);Ground("Upper root treasury",28,3.2f,8);
  Passage("Western sealed treasury",new Vector2(26,4.5f),new Vector2(.6f,2.6f),Vector2.right*4,false);
  Reward("Western Moss Heart",RootReward.MossHeart,new Vector2(30,3.65f));
  Keeper();
  foreach(float x in new[]{69f,94f,122f,151f,177f,203f,220f}){
   AramaLevelBuilder.Decor("Arama_RuinedArch",x,x==177?-13:-12,4.3f);
   AramaLevelBuilder.Decor("Arama_CrystalRocks",x+3,x==177?-13:-12,.8f);
  }
  Label("Rootwell sign",new Vector2(219,-9.4f),"КОРНЕВЫЕ РУИНЫ\nЗапад: путь к роще", "ROOTWAYS\nWest: return to the grove",.22f);
  Label("Return sign",new Vector2(64,-8.7f),"Наверх — знакомые зацепы", "Above: familiar grapple anchors",.19f);
  // Compact pickup notices keep the ground and pits visible.
  var hud=UnityEngine.Object.FindObjectOfType<PlayerHUD>();var hudData=new SerializedObject(hud);var notice=(GameObject)hudData.FindProperty("notificationPanel").objectReferenceValue;var note=(TMP_Text)hudData.FindProperty("notificationText").objectReferenceValue;if(notice){var rect=notice.GetComponent<RectTransform>();rect.anchorMin=rect.anchorMax=new Vector2(.5f,1);rect.anchoredPosition=new Vector2(0,-185);rect.sizeDelta=new Vector2(870,100);note.enableAutoSizing=true;note.fontSizeMin=18;note.fontSizeMax=25;}
  EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();
 }
 static void ImportArt(){
  AssetDatabase.ImportAsset(Sheet,ImportAssetOptions.ForceSynchronousImport);var importer=(TextureImporter)AssetImporter.GetAtPath(Sheet);importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Multiple;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.textureCompression=TextureImporterCompression.Uncompressed;importer.maxTextureSize=4096;importer.SaveAndReimport();
  var texture=AssetDatabase.LoadAssetAtPath<Texture2D>(Sheet);importer.spritePixelsPerUnit=texture.height/2f*.92f/3.1f;
  var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var previous=provider.GetSpriteRects();var rects=new SpriteRect[8];
  for(int i=0;i<8;i++){int x=Mathf.RoundToInt(i%4*texture.width/4f),x2=Mathf.RoundToInt((i%4+1)*texture.width/4f),y=Mathf.RoundToInt((1-i/4)*texture.height/2f),y2=Mathf.RoundToInt((2-i/4)*texture.height/2f);string name="Rootways_"+i;rects[i]=new SpriteRect{name=name,rect=new Rect(x,y,x2-x,y2-y),pivot=new Vector2(.5f,.055f),alignment=SpriteAlignment.Custom,spriteID=previous.FirstOrDefault(r=>r.name==name)?.spriteID??GUID.Generate()};}
  provider.SetSpriteRects(rects);provider.GetDataProvider<ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(rects.Select(r=>new SpriteNameFileIdPair(r.name,r.spriteID)));provider.Apply();importer.SaveAndReimport();frames=AssetDatabase.LoadAllAssetsAtPath(Sheet).OfType<Sprite>().OrderBy(s=>s.name).ToArray();
 }
 static void Ground(string name,float x,float y,float width){AramaLevelBuilder.Ground(name,x,y,width);}
 static void Ceiling(string name,float x,float y,float width){Ground(name,x,y,width);var ceiling=GameObject.Find(name);var effector=ceiling.AddComponent<PlatformEffector2D>();effector.useOneWay=true;effector.rotationalOffset=180;effector.surfaceArc=165;ceiling.GetComponent<BoxCollider2D>().usedByEffector=true;}
 static TextMeshPro Label(string name,Vector2 pos,string ru,string en,float scale){var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=pos;go.transform.localScale=Vector3.one*scale;var text=go.AddComponent<TextMeshPro>();text.font=AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Art/UI/AternaUI/AternaUI SDF.asset");text.text=ru;text.fontSize=10;text.alignment=TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(24,8);text.GetComponent<MeshRenderer>().sortingOrder=10;var bilingual=go.AddComponent<RootwaysLabel>();bilingual.russian=ru;bilingual.english=en;return text;}
 static void Passage(string name,Vector2 pos,Vector2 size,Vector2 travel,bool depths){var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=pos;go.layer=3;go.tag="Ground";var box=go.AddComponent<BoxCollider2D>();box.size=size;var passage=go.AddComponent<RootPassage>();passage.seal=box;passage.travel=travel;passage.entersDepths=depths;
  var sprite=AramaLevelBuilder.Named("Arama_Tree");var art=AramaLevelBuilder.Art("Root seal",sprite,new Vector2(pos.x,pos.y-size.y*.5f),depths?1.4f:3.2f,4);art.transform.SetParent(go.transform,true);art.color=new Color(.35f,1,.72f);if(depths)art.transform.localScale=new Vector3(art.transform.localScale.x*2.5f,art.transform.localScale.y,1);
  passage.hint=Label(name+" hint",pos+Vector2.up*2.2f,"","",.2f);UnityEngine.Object.DestroyImmediate(passage.hint.GetComponent<RootwaysLabel>());
 }
 static void Checkpoint(string name,float x,float y,int id,string key){AramaLevelBuilder.Checkpoint(name,x,y);var cp=GameObject.Find(name).GetComponent<AramaCheckpoint>();cp.checkpointId=id;cp.stableId=key;}
 static void Reward(string name,string id,Vector2 pos){var sr=AramaLevelBuilder.Art(name,AramaLevelBuilder.Named("Arama_CrystalRocks"),pos,.8f,6);sr.transform.SetParent(root,true);sr.color=id==RootReward.MossHeart?new Color(.5f,1,.6f):new Color(1,.65f,.3f);var col=sr.gameObject.AddComponent<CircleCollider2D>();col.radius=.7f/sr.transform.localScale.x;col.isTrigger=true;sr.gameObject.AddComponent<RootReward>().itemId=id;}
 static void Guard(float x,float y){var go=new GameObject("Root Guard");go.transform.SetParent(root);go.transform.position=new Vector3(x,y);var body=go.AddComponent<Rigidbody2D>();body.constraints=RigidbodyConstraints2D.FreezeRotation;body.interpolation=RigidbodyInterpolation2D.Interpolate;var shape=go.AddComponent<BoxCollider2D>();shape.size=new Vector2(1.8f,2.7f);shape.offset=new Vector2(0,1.35f);var hp=go.AddComponent<Health>();var data=new SerializedObject(hp);data.FindProperty("maxHealth").floatValue=90;data.ApplyModifiedPropertiesWithoutUndo();var art=new GameObject("Guard art");art.transform.SetParent(go.transform,false);var sr=art.AddComponent<SpriteRenderer>();sr.sprite=frames[0];sr.sortingOrder=5;var ai=go.AddComponent<RootGuard>();ai.visual=sr;ai.frames=frames.Take(4).ToArray();ai.floorY=y;go.AddComponent<AramaDamageReaction>().visual=sr;}
 static void Keeper(){var go=new GameObject("Lantern Keeper");go.transform.SetParent(root);go.transform.position=new Vector3(46,-4.4f);var sr=go.AddComponent<SpriteRenderer>();sr.sprite=frames[4];sr.sortingOrder=5;var npc=go.AddComponent<LanternKeeper>();npc.visual=sr;npc.frames=frames.Skip(4).ToArray();npc.speech=Label("Keeper dialogue",new Vector2(46,-.4f),"","",.2f);npc.speech.transform.SetParent(go.transform,true);UnityEngine.Object.DestroyImmediate(npc.speech.GetComponent<RootwaysLabel>());}
}
