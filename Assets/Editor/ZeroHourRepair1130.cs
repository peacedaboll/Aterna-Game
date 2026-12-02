#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Aterna.Arama;

[InitializeOnLoad]
public static class ZeroHourRepair1130
{
    static Transform root;static ClockArt kit;static Sprite stone,rootSprite;static GameObject watchman,moth;
    static ZeroHourRepair1130(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        const string file="Temp/zero-hour-repair.request";
        if(EditorApplication.isCompiling||EditorApplication.isUpdating||EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists(file))return;File.Delete(file);
        try{Install();File.WriteAllText("Temp/zero-hour-repair.result","PASS");}catch(Exception e){File.WriteAllText("Temp/zero-hour-repair.result",e.ToString());Debug.LogException(e);}
    }
    static void Install()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save active scene first");string previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        var set=AssetDatabase.LoadAssetAtPath<FinalArtSet>("Assets/Resources/ClockCity/FinalArt.asset");if(!set){set=ScriptableObject.CreateInstance<FinalArtSet>();AssetDatabase.CreateAsset(set,"Assets/Resources/ClockCity/FinalArt.asset");}
        string[] names={"RootCantorV2","FurnaceWardenV2","DialSeraphV2","NamelessHourV2"};var sprites=new Sprite[4][];var bounds=new Bounds[4][];
        for(int i=0;i<4;i++){sprites[i]=BatavaRevisionInstaller.ImportSheet("Assets/Art/ClockCity/"+names[i]+".png",4,4,false,100);bounds[i]=sprites[i].Select(AramaLevelBuilder.OpaqueBounds).ToArray();}
        set.dawn=BatavaRevisionInstaller.ImportSheet("Assets/Art/ClockCity/DawnV2.png",1,1,false,100)[0];set.memories=new[]{AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CampaignIcons/arama.dawn-memory.png"),AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/UI/CampaignIcons/tidememory.png"),ClockArt.Current.kit[3]};
        PatchCatalog(set.memories);set.root=sprites[0];set.copper=sprites[1];set.dial=sprites[2];set.hour=sprites[3];set.rootBounds=bounds[0];set.copperBounds=bounds[1];set.dialBounds=bounds[2];set.hourBounds=bounds[3];EditorUtility.SetDirty(set);AssetDatabase.SaveAssets();
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/ZeroHour.unity");if(GameObject.Find("Zero Hour authored campaign 1130")){foreach(var collider in GameObject.Find("Zero Hour authored campaign 1130").GetComponentsInChildren<BoxCollider2D>())if(collider.CompareTag("Ground")&&!collider.usedByEffector&&collider.size.y<1)collider.edgeRadius=.05f;PatchPassages();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(previous);return;}
        kit=ClockArt.Current;stone=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/ClockCity/Masonry.png").OfType<Sprite>().First();rootSprite=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arama/RootSpikes.prefab").GetComponentInChildren<SpriteRenderer>().sprite;
        var actors=UnityEngine.Object.FindObjectsOfType<ClockEnemy>();watchman=UnityEngine.Object.Instantiate(actors.First(e=>!e.moth).gameObject);moth=UnityEngine.Object.Instantiate(actors.First(e=>e.moth).gameObject);watchman.transform.SetParent(null);moth.transform.SetParent(null);
        var world=UnityEngine.Object.FindObjectOfType<ClockWorld>();var sky=world.GetComponent<ClockBackdrop>().sky;
        foreach(Transform child in world.transform.Cast<Transform>().ToArray())if(child!=sky.transform)UnityEngine.Object.DestroyImmediate(child.gameObject);
        root=new GameObject("Zero Hour authored campaign 1130").transform;root.SetParent(world.transform);root.gameObject.AddComponent<FinalEnding>();
        GameObject.FindGameObjectWithTag("Player").GetComponent<AramaTraversal>().returnBelowY=-40;
        Ground("Convergence vestibule",10,0,40);Rest(0,0,0);Quiet(0,0,10);
        Passage("Root seal",5,0,new Vector2(43,1.33f),"zero.root",new Color(.5f,.9f,.65f));Passage("Copper seal",14,0,new Vector2(122,-14.67f),"zero.copper",new Color(1,.7f,.4f));Passage("Dial seal",23,0,new Vector2(191,15.33f),"zero.dial",new Color(.75f,.65f,1));Passage("Throne seal",29,0,new Vector2(259,1.33f),"zero.throne",Color.white);
        Boundary(31,0);Boundary(-10,0);
        // The root trial is a vertical knot with three strikeable growths.
        Ground("Root chamber",74,0,72);Boundary(37,0);Boundary(111,0);Passage("Root return",41,0,new Vector2(5,1.33f),"zero.back",new Color(.5f,.9f,.65f));
        var roots=Trial(0,39,110,0,3);for(int i=0;i<4;i++)Ground("Root branch stair",59+i*5,1.8f*(i+1),5,true);Ground("Root crown gallery",80,7.2f,10,true);Ground("Root secret branch",84,9,4,true);
        Goal(roots,0,54,0,true);Goal(roots,1,65,3.6f,true);Goal(roots,2,79,7.2f,true);Boss(0,98,0,85,109,360,roots);Enemy(false,61,0,"zero.root.watch");Crawler(71,0);Enemy(true,74,5,"zero.root.moth");
        Chest("Root memory",84,9,"zero.root-memory");
        // The copper trial combines pressure valves with a finite assault.
        Ground("Copper boiler hall",150,-16,64);Boundary(117,-16);Boundary(183,-16);Passage("Copper return",121,-16,new Vector2(14,1.33f),"zero.back",new Color(1,.7f,.4f));
        var copper=Trial(1,119,182,-16,2);Ground("Boiler access step",131,-14.2f,5,true);Ground("Boiler valve balcony",137,-12.4f,8,true);Goal(copper,0,127,-16,false);Goal(copper,1,138,-12.4f,false);
        copper.waves=new[]{Enemy(false,145,-16,"zero.copper.wave1",true),Enemy(true,136,-10,"zero.copper.wave2",true),Enemy(false,152,-16,"zero.copper.wave3",true)};
        Hazard(143,-15);Hazard(150,-15);Boss(1,170,-16,157,181,440,copper);Ground("Boiler secret step",149,-14.2f,4,true);Ground("Boiler secret alcove",153,-12.4f,4,true);Chest("Copper memory",153,-12.4f,"zero.copper-memory");
        // The dial trial climbs counterweights; the ground remains a safe retry route.
        Ground("Dial tower base",218,14,62);Boundary(186,14);Boundary(250,14);Passage("Dial return",190,14,new Vector2(23,1.33f),"zero.back",new Color(.75f,.65f,1));
        var dial=Trial(2,188,249,14,2);Ground("Dial ascent first",195,15.8f,5,true);Ground("Dial ascent second",199,17.6f,5,true);Goal(dial,0,199,17.6f,false);
        var moving=Ground("Dial counterweight",206,19.4f,5,true).AddComponent<ClockLift>();moving.minY=17.25f;moving.maxY=20.85f;moving.period=4;dial.mechanisms=new[]{moving};Ground("Dial upper landing",212,21.2f,5,true);Ground("Dial upper control",217,23,6,true);Goal(dial,1,217,23,false);Ground("Dial secret ledge",222,24.8f,4,true);Chest("Dial memory",222,24.8f,"zero.dial-memory");
        Anchor(206,23,moving);Enemy(true,204,18,"zero.dial.moth1");Enemy(true,215,20,"zero.dial.moth2");Boss(2,236,14,223,248,400,dial);
        // All paths return to the hub. The final passage opens only after the three real wardens.
        Ground("Hall of convergence",274,0,40);Passage("Hall return",257,0,new Vector2(29,1.33f),"zero.back",Color.white);Rest(1,259,0);Quiet(259,0,6);
        var hall=Trial(3,264,288,0,0);hall.waves=new[]{Enemy(false,270,0,"zero.hall.watch1",true),Enemy(true,278,4,"zero.hall.moth",true),Enemy(false,285,0,"zero.hall.watch2",true)};Hazard(275,1);Gate(291,0,ClockGate.Rule.Convergence);
        Ground("Last sanctuary",294,0,8);Rest(2,294,0);Quiet(294,0,6);Ground("Nameless throne arena",320,0,48);Boss(3,321,0,301,340,1400,null);Interaction("Ending return portal",ClockInteraction.Kind.FinalExit,342,0,kit.kit[6],3);
        Boundary(345,0);Picture("Empty throne eclipse",kit.kit[6],new Vector2(320,0),new Vector2(12,11),-3).color=new Color(.6f,.5f,.85f,.5f);
        foreach(float x in new[]{49f,81f,125f,149f,195f,217f,271f,287f,306f,335f}){float y=x>185&&x<250?14:x>116&&x<184?-16:0;Picture("Anchored trial column",kit.kit[1],new Vector2(x,y),new Vector2(1.6f,9),-2);}
        PatchPassages();UnityEngine.Object.DestroyImmediate(watchman);UnityEngine.Object.DestroyImmediate(moth);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(previous);
    }
    static void PatchPassages(){foreach(var passage in UnityEngine.Object.FindObjectsOfType<ClockInteraction>()){if(passage.kind!=ClockInteraction.Kind.Transit||passage.key==null||!passage.key.StartsWith("zero.")||passage.transform.Find("Seal identity"))continue;passage.tint=passage.key=="zero.root"?new Color(.5f,.9f,.65f):passage.key=="zero.copper"?new Color(1,.7f,.4f):passage.key=="zero.dial"?new Color(.75f,.65f,1):Color.white;var g=new GameObject("Seal identity");g.transform.SetParent(passage.transform,false);g.transform.localPosition=new Vector3(0,3.6f);var text=g.AddComponent<TMPro.TextMeshPro>();text.text=passage.PassageName;text.fontSize=2.8f;text.alignment=TMPro.TextAlignmentOptions.Center;text.rectTransform.sizeDelta=new Vector2(6,1.2f);text.color=AternaUIStyle.TextColor;text.outlineWidth=.15f;text.outlineColor=new Color(.02f,.02f,.05f);text.sortingOrder=5;var label=g.AddComponent<FinalPassageLabel>();label.passage=passage;label.label=text;}}
    static void PatchCatalog(Sprite[] icons){foreach(var guid in AssetDatabase.FindAssets("t:InventoryCatalog")){var catalog=AssetDatabase.LoadAssetAtPath<InventoryCatalog>(AssetDatabase.GUIDToAssetPath(guid));if(catalog.entries==null)continue;var entries=catalog.entries.ToList();string[] ids={"zero.root-memory","zero.copper-memory","zero.dial-memory"},ru={"Память Корня","Память Меди","Память Стрелки"},en={"Root Memory","Copper Memory","Dial Memory"};for(int i=0;i<3;i++)if(!entries.Any(e=>e.id==ids[i]))entries.Add(new InventoryCatalog.Entry{id=ids[i],russianName=ru[i],englishName=en[i],russianDescription="При находке возвращает здоровье и сосредоточение.",englishDescription="Restores health and focus when found.",russianHint="Исследуй испытания Нулевого часа.",englishHint="Explore the Zero Hour trials.",category=InventoryCatalog.Category.Relics,icon=icons[i]});catalog.entries=entries.ToArray();EditorUtility.SetDirty(catalog);}}
    static FinalTrial Trial(int id,float left,float right,float floor,int goals){var g=new GameObject("Trial coordinator "+id);g.transform.SetParent(root);var t=g.AddComponent<FinalTrial>();t.id=id;t.left=left;t.right=right;t.floor=floor;t.required=goals;return t;}
    static void Goal(FinalTrial trial,int id,float x,float y,bool strike)
    {
        var g=new GameObject("Trial "+trial.id+" goal "+id);g.transform.SetParent(root);g.transform.position=new Vector3(x,y);var goal=g.AddComponent<FinalTrialGoal>();goal.trial=trial;goal.id=id;goal.strike=strike;
        var sprite=strike?rootSprite:kit.kit[2];var b=AramaLevelBuilder.OpaqueBounds(sprite);goal.art=Picture("Trial device",sprite,new Vector2(x,y),new Vector2(1.7f*b.size.x/b.size.y,1.7f),3);goal.art.transform.SetParent(g.transform,true);
        if(strike){var h=g.AddComponent<Health>();Set(h,"maxHealth",20);var c=g.AddComponent<CircleCollider2D>();c.isTrigger=true;c.radius=.7f;c.offset=Vector2.up*.7f;}
        else{var i=g.AddComponent<ClockInteraction>();i.kind=ClockInteraction.Kind.FinalGoal;i.art=goal.art;}
    }
    static void Boss(int kind,float x,float y,float left,float right,float health,FinalTrial trial)
    {
        var g=new GameObject("Final encounter "+kind);g.transform.SetParent(root);g.transform.position=new Vector3(x,y);Set(g.AddComponent<Health>(),"maxHealth",health);var c=g.AddComponent<BoxCollider2D>();c.isTrigger=true;c.size=new Vector2(kind==3?3.8f:3.2f,kind==3?5.7f:4.4f);c.offset=Vector2.up*c.size.y*.5f;var art=new GameObject("Encounter drawing");art.transform.SetParent(g.transform,false);var renderer=art.AddComponent<SpriteRenderer>();renderer.sortingOrder=6;FinalArtSet.Current.Draw(renderer,kind,0,kind==3?5.7f:4.4f);var boss=g.AddComponent<FinalEncounter>();boss.kind=kind;boss.left=left;boss.right=right;boss.floor=y;boss.art=renderer;boss.trial=trial;
    }
    static GameObject Enemy(bool flying,float x,float y,string id,bool wave=false){var g=UnityEngine.Object.Instantiate(flying?moth:watchman);g.name=id;g.transform.SetParent(root);g.transform.position=new Vector3(x,y+(flying?1.5f:1.3f));g.GetComponent<ClockEnemy>().stableId=id;if(wave)g.SetActive(false);return g;}
    static void Crawler(float x,float y){var g=(GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arama/ThornCrawler.prefab"));g.transform.SetParent(root);g.transform.position=new Vector3(x,y+1);g.name="Convergence root crawler";}
    static void Anchor(float x,float y,ClockLift lift){var g=new GameObject("Trial chain anchor");g.transform.SetParent(root);g.transform.position=new Vector3(x,y);g.layer=7;var c=g.AddComponent<CircleCollider2D>();c.isTrigger=true;c.radius=.45f;g.AddComponent<ClockAnchor>().lift=lift;Picture("Anchor ring",kit.kit[2],new Vector2(x,y-.4f),new Vector2(.7f,.8f),4).transform.SetParent(g.transform,true);}
    static void Chest(string name,float x,float y,string key){Interaction(name,ClockInteraction.Kind.Chest,x,y,kit.kit[5],1.5f).key=key;}
    static void Passage(string name,float x,float y,Vector2 destination,string key,Color color){var i=Interaction(name,ClockInteraction.Kind.Transit,x,y,kit.kit[4],2.8f);i.destination=destination;i.key=key;i.tint=color;i.art.color=color;}
    static void Rest(int id,float x,float y){Interaction("Final lantern "+id,ClockInteraction.Kind.Rest,x,y,kit.kit[3],2).id=id;}
    static void Quiet(float x,float y,float width){var g=new GameObject("Final quiet alcove");g.transform.SetParent(root);g.transform.position=new Vector3(x,y+1.5f);var z=g.AddComponent<AramaSanctuaryZone>();z.size=new Vector2(width,4);z.offset=Vector2.zero;}
    static void Gate(float x,float y,ClockGate.Rule rule){var g=new GameObject("Convergence threshold");g.transform.SetParent(root);g.transform.position=new Vector3(x,y+8);g.layer=3;g.AddComponent<BoxCollider2D>().size=new Vector2(1,22);g.AddComponent<ClockGate>().rule=rule;Picture("Threshold iron",kit.kit[4],new Vector2(x,y),new Vector2(2,14),4).transform.SetParent(g.transform,true);}
    static void Boundary(float x,float y){var g=new GameObject("Trial boundary");g.transform.SetParent(root);g.transform.position=new Vector3(x,y+12);g.layer=3;g.AddComponent<BoxCollider2D>().size=new Vector2(.6f,70);}
    static void Hazard(float x,float y){var g=new GameObject("Trial pressure mechanism");g.transform.SetParent(root);g.transform.position=new Vector3(x,y);var r=Picture("Pressure housing",kit.kit[2],new Vector2(x,y-1),new Vector2(1.8f,2),2);r.transform.SetParent(g.transform,true);g.AddComponent<ClockHazard>().art=r;}
    static ClockInteraction Interaction(string name,ClockInteraction.Kind kind,float x,float y,Sprite sprite,float height){var g=new GameObject(name);g.transform.SetParent(root);g.transform.position=new Vector3(x,y);var b=AramaLevelBuilder.OpaqueBounds(sprite);var i=g.AddComponent<ClockInteraction>();i.kind=kind;i.art=Picture(name+" art",sprite,new Vector2(x,y),new Vector2(height*b.size.x/b.size.y,height),3);i.art.transform.SetParent(g.transform,true);return i;}
    static GameObject Ground(string name,float x,float y,float width,bool oneWay=false)
    {
        var g=new GameObject(name);g.transform.SetParent(root);g.transform.position=new Vector3(x,y-.35f);g.layer=3;g.tag="Ground";var c=g.AddComponent<BoxCollider2D>();c.size=new Vector2(width,.7f);if(!oneWay)c.edgeRadius=.05f;if(oneWay){var e=g.AddComponent<PlatformEffector2D>();e.useOneWay=true;e.useOneWayGrouping=true;e.surfaceArc=160;c.usedByEffector=true;}
        for(float p=x-width/2;p<x+width/2-.01f;p+=3){float w=Mathf.Min(3,x+width/2-p);Picture(name+" deck",kit.kit[0],new Vector2(p+w/2,y-1.05f),new Vector2(w+.03f,1.05f),1).transform.SetParent(g.transform,true);if(!oneWay)for(int row=0;row<3;row++)Picture(name+" foundation",stone,new Vector2(p+w/2,y-7.4f+row*2.4f),new Vector2(w+.03f,2.4f),0).transform.SetParent(g.transform,true);}return g;
    }
    static SpriteRenderer Picture(string name,Sprite sprite,Vector2 feet,Vector2 size,int order){var g=new GameObject(name);g.transform.SetParent(root);var r=g.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;var b=AramaLevelBuilder.OpaqueBounds(sprite);g.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,1);g.transform.position=new Vector3(feet.x-b.center.x*g.transform.localScale.x,feet.y-b.min.y*g.transform.localScale.y);return r;}
    static void Set(UnityEngine.Object target,string name,float value){var so=new SerializedObject(target);so.FindProperty(name).floatValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
}
#endif
