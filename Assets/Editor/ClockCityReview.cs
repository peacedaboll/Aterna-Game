#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using TMPro;
using Aterna.Arama;
using Aterna.Batava;

[InitializeOnLoad]
public static class ClockCityReview
{
    public const string Dir="docs/clock-city-2026-11-29/";
    static Transform root;static ClockArt art;static Sprite masonry;
    static ClockCityReview(){Directory.CreateDirectory(Dir);File.WriteAllText("Temp/clock-city.version","2");EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("ClockCity.Check",false)){SessionState.SetBool("ClockCity.Check",false);new GameObject("Clock city checks").AddComponent<ClockCityChecks>();}};}
    static void Tick()
    {
        if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;
        if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<ClockCityChecks>())EditorApplication.QueuePlayerLoopUpdate();
        if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/clock-city.request"))return;
        var mode=File.ReadAllText("Temp/clock-city.request").Trim();File.Delete("Temp/clock-city.request");
        try{if(mode=="install")Install();else if(mode=="inspect")Inspect();else{SessionState.SetString("ClockCity.Mode",mode);SessionState.SetBool("ClockCity.Check",true);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();EditorApplication.isPlaying=true;return;}File.WriteAllText(Dir+mode+"-result.txt","PASS");}catch(Exception e){File.WriteAllText(Dir+mode+"-result.txt","FAIL "+e);Debug.LogException(e);}
    }
    [MenuItem("Tools/Aterna/Build Clock City and Zero Hour")]
    public static void Install()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save the active scene before authoring");
        if(File.Exists("Assets/Scenes/CTown.unity")||File.Exists("Assets/Scenes/ZeroHour.unity"))throw new InvalidOperationException("Existing chapters are protected from a full rebuild. Use incremental authoring.");
        string previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        const string folder="Assets/Art/ClockCity/";
        var enemies=BatavaRevisionInstaller.ImportSheet(folder+"Enemies.png",4,4,false,100);
        var bosses=BatavaRevisionInstaller.ImportSheet(folder+"Bosses.png",4,4,false,100);
        var kit=BatavaRevisionInstaller.ImportSheet(folder+"Kit.png",4,2,false,100);
        // Wide objects extend into the sheet's unused gutter; preserve their complete silhouettes.
        var importer=(TextureImporter)AssetImporter.GetAtPath(folder+"Kit.png");var factories=new SpriteDataProviderFactories();factories.Init();var provider=factories.GetSpriteEditorDataProviderFromObject(importer);provider.InitSpriteEditorDataProvider();var rects=provider.GetSpriteRects();
        foreach(var r in rects){int i=int.Parse(r.name.Substring(r.name.Length-2));if(i==0||i==4)r.rect=new Rect(0,r.rect.y,500,r.rect.height);if(i==6)r.rect=new Rect(850,0,530,r.rect.height);}
        provider.SetSpriteRects(rects);provider.Apply();importer.SaveAndReimport();kit=AssetDatabase.LoadAllAssetsAtPath(folder+"Kit.png").OfType<Sprite>().OrderBy(s=>s.name).ToArray();
        var city=BatavaRevisionInstaller.ImportSheet(folder+"ClockCity.png",1,1,false,100)[0];var finale=BatavaRevisionInstaller.ImportSheet(folder+"ZeroHour.png",1,1,false,100)[0];
        art=AssetDatabase.LoadAssetAtPath<ClockArt>("Assets/Resources/ClockCity/Art.asset");if(!art){art=ScriptableObject.CreateInstance<ClockArt>();AssetDatabase.CreateAsset(art,"Assets/Resources/ClockCity/Art.asset");}
        art.enemies=enemies;art.bosses=bosses;art.kit=kit;art.city=city;art.finale=finale;art.enemyBounds=enemies.Select(AramaLevelBuilder.OpaqueBounds).ToArray();art.bossBounds=bosses.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(art);
        masonry=BatavaRevisionInstaller.ImportSheet(folder+"Masonry.png",1,1,false,100)[0];Catalog();Build(false);Build(true);
        var scenes=EditorBuildSettings.scenes.ToList();foreach(var name in new[]{"CTown","ZeroHour"}){var path="Assets/Scenes/"+name+".unity";var found=scenes.FirstOrDefault(s=>s.path==path);if(found!=null)found.enabled=true;else scenes.Add(new EditorBuildSettingsScene(path,true));}EditorBuildSettings.scenes=scenes.ToArray();AssetDatabase.SaveAssets();
        if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
        Inspect();
    }
    static void Catalog()
    {
        foreach(var guid in AssetDatabase.FindAssets("t:InventoryCatalog"))
        {
            var c=AssetDatabase.LoadAssetAtPath<InventoryCatalog>(AssetDatabase.GUIDToAssetPath(guid));if(c.entries==null)continue;var list=c.entries.Where(e=>!e.id.StartsWith("city.")).ToList();
            void Add(string id,string rune,string ru,string en,string description,string english,int icon,InventoryCatalog.Category category){list.Add(new InventoryCatalog.Entry{id=id,rune=rune,russianName=ru,englishName=en,russianDescription=description,englishDescription=english,russianHint="Исследуй Город погасших часов.",englishHint="Explore the City of Extinguished Clocks.",icon=art.kit[icon],category=category});}
            Add("city.dial-pulse","G","Секунда","Second Hand","G · Останавливает механизмы на 1,6 с и прерывает подготовку часовых врагов рядом. Цена 1 сосредоточение, откат 8 с.","G · Freeze nearby clockwork for 1.6 s and interrupt clock enemy windups. Cost 1 focus; cooldown 8 s.",2,InventoryCatalog.Category.Abilities);
            Add("city.retrograde","G","Обратный ход","Retrograde","Успешное парирование возвращает готовность Секунды.","A successful parry refreshes Second Hand.",2,InventoryCatalog.Category.Relics);
            Add("city.hourglass","G","Песочные часы","Hourglass","Секунда удерживает механизмы на 0,6 с дольше.","Second Hand freezes clockwork for 0.6 s longer.",3,InventoryCatalog.Category.Relics);
            Add("city.silver-thread","Ctrl","Серебряная нить","Silver Thread","Корневой рывок восстанавливается за 0,85 с вместо 1,2 с. Сам рывок изучается отдельно.","Root dash cooldown becomes 0.85 s instead of 1.2 s. Learn the dash separately.",5,InventoryCatalog.Category.Relics);
            c.entries=list.ToArray();EditorUtility.SetDirty(c);
        }
    }
    static void Build(bool final)
    {
        var destination="Assets/Scenes/"+(final?"ZeroHour":"CTown")+".unity";if(File.Exists(destination))throw new InvalidOperationException("Refusing to overwrite an authored chapter. Apply room changes incrementally; this builder is only for creating a missing scene.");
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/Batava.unity");EditorSceneManager.SaveScene(scene,"Assets/Scenes/"+(final?"ZeroHour":"CTown")+".unity");
        string[] keep={"Player","Main Camera","PlayerHUD","EventSystem","TabCanvasPlayer","HealthCanvas","NotificationCanvas","PauseCanvas","GameOverCanvas","PauseMenuManager","BriarHUDCanvas"};
        foreach(var go in scene.GetRootGameObjects())if(!keep.Contains(go.name))UnityEngine.Object.DestroyImmediate(go);
        root=new GameObject(final?"Zero Hour foundation":"Clock City authored world").transform;var world=root.gameObject.AddComponent<ClockWorld>();world.finale=final;
        var player=GameObject.FindGameObjectWithTag("Player");player.transform.position=new Vector3(0,1.33f);player.transform.localScale=Vector3.one;player.GetComponent<AramaTraversal>().returnBelowY=-18;
        var camera=Camera.main;foreach(var inherited in camera.GetComponents<MonoBehaviour>())if(inherited is BatavaCamera||inherited is BatavaBackdrop||inherited is AramaParallax||inherited is AramaRenderRegion)UnityEngine.Object.DestroyImmediate(inherited);camera.transform.position=new Vector3(0,3,-10);camera.orthographicSize=6.8f;camera.backgroundColor=new Color(.025f,.035f,.08f);var follow=camera.GetComponent<CameraFollow2D>();Set(follow,"followY",true);Set(follow,"clampX",true);Set(follow,"minX",0f);Set(follow,"maxX",final?338f:230f);Set(follow,"followOutsideBounds",false);Set(follow,"offset",new Vector3(0,2,-10));
        var bg=Picture("Distant painted skyline",final?art.finale:art.city,new Vector2(0,-6),final?new Vector2(60,20):new Vector2(64,42),-30);var backdrop=root.gameObject.AddComponent<ClockBackdrop>();backdrop.sky=bg;backdrop.finale=final;
        if(final)Final();else City();Boundary(-10);Boundary(final?344:238);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
    }
    static void City()
    {
        Ground("Arrival",24,0,68);Ground("Marshal street",76,0,36);Ground("Clock square",101,0,14);Ground("Crypt floor",140,-8,40);Ground("Cathedral approach",174,0,8);Ground("Crypt return lip",168,0,6,true);Ground("Widow arena",193,0,34);Ground("Departure",224,0,28);
        Rest(0,0,0);Interaction("Clockmaker",ClockInteraction.Kind.Npc,5,0,7,2.9f);Sanctuary(2,0,14);Rest(1,94,0);Sanctuary(94,0,8);Rest(2,168,0);Sanctuary(168,0,8);
        for(int i=0;i<4;i++){Ground("Stair to rooftops",31+i*4,1.8f*(i+1),5,true);Pillar(31+i*4,0,1.8f*(i+1)-.1f);}
        Ground("Upper roofs",73,7.2f,62,true);for(float x=47;x<106;x+=12)Pillar(x,0,7.1f);
        Interaction("Market dial",ClockInteraction.Kind.Dial,34,0,2,2.5f,"market");Interaction("Rooftop dial",ClockInteraction.Kind.Dial,99,7.2f,2,2.5f,"roof");
        Interaction("Reversing lever",ClockInteraction.Kind.Phase,45,7.2f,2,1.9f);var step=Ground("Reversible balcony",49,9.1f,4,true);step.AddComponent<ClockGate>().rule=ClockGate.Rule.Phase;
        Ground("Hidden belfry",55,11,6,true);Pillar(57,7.2f,3.8f);Interaction("Hourglass cache",ClockInteraction.Kind.Chest,55,11,3,1.7f,"city.hourglass");
        Boss(false,75,0,60,88,300); // Arena includes the roof, closing the obvious bypass.
        for(int i=0;i<3;i++)Ground("Descent into crypt",110+i*5,-2-i*2,4,true);
        Ground("Crypt return stair",156,-6,4,true);Ground("Crypt return stair",161,-4,4,true);Ground("Crypt return stair",165,-2,4,true);
        for(int i=0;i<3;i++){var hand=Interaction("Crypt hand "+i,ClockInteraction.Kind.Hand,130+i*7,-8,2,2.3f);hand.id=i;}
        Sign("IX     III     VI",140,-3.5f,10);Interaction("Crypt dial",ClockInteraction.Kind.Dial,150,-8,2,2.3f,"crypt");Interaction("Silver thread cache",ClockInteraction.Kind.Chest,157,-8,5,1.6f,"city.silver-thread");
        var bridge=Ground("Restored shortcut bridge",114,0,12,true);var bridgeRule=bridge.AddComponent<ClockGate>();bridgeRule.rule=ClockGate.Rule.Shortcut;bridgeRule.surface=true;
        Gate("Cathedral dial gate",175,0,ClockGate.Rule.Widow);Boss(true,196,0,177,209,640);Interaction("City return portal",ClockInteraction.Kind.Exit,229,0,6,3.2f);
        Enemy(false,15,0,"market-1");Enemy(false,26,0,"market-2");Enemy(true,47,3,"market-moth");Enemy(false,52,7.2f,"rooftop-1");Enemy(true,59,10,"roof-moth");Enemy(false,103,0,"square-guard");Enemy(false,125,-8,"crypt-1");Enemy(false,143,-8,"crypt-2");Enemy(true,137,-4,"crypt-moth");Enemy(false,156,-8,"crypt-3");Enemy(true,171,4,"approach-moth");Enemy(false,218,0,"departure-guard");
        Gear(23,1,0);Gear(106,1,1.5f);Gear(134,-6.8f,2);Gear(160,-5,3);Gear(184,1,.8f);
        // Subterranean masonry sits behind the crypt, above the distant sky.
        for(float x=108;x<=164;x+=4)for(float y=-13;y<-4;y+=2.4f)Picture("Crypt masonry",masonry,new Vector2(x,y),new Vector2(4.03f,2.4f),-12).color=new Color(.45f,.46f,.62f);
    }
    static void Final()
    {
        Ground("Vestibule",17,0,54);Rest(0,0,0);Sanctuary(0,0,12);
        Ground("Root trial",73,0,58);Ground("Copper trial",139,0,74);Ground("Dial trial",209,0,66);Ground("Throne causeway",270,0,56);Ground("Final arena foundation",320,0,48);
        Rest(1,106,0);Sanctuary(106,0,6);Rest(2,240,0);Sanctuary(240,0,10);
        for(int i=0;i<3;i++)
        {
            float start=45+i*65;
            for(int n=0;n<4;n++){Enemy(n%3==2,start+5+n*7,n%3==2?3:0,"zero-"+i+"-"+n);if(n%2==0)Gear(start+8+n*7,1,n*.7f);}
            Ground("Trial upper refuge",start+16,4.2f,7,true);Ground("Trial upper refuge",start+28,5.5f,7,true);Pillar(start+17,0,4.2f);
            Boss(i==1,start+47,0,start+35,start+57,420+i*100,true,i);
        }
        Gate("Three seals throne gate",251,0,ClockGate.Rule.FinalThrone);
        for(float x=263;x<296;x+=9){Enemy(false,x,0,"zero-procession-"+x);Gear(x+4,1,x*.1f);}
        // Explicit foundations for the future multi-phase final encounter, not a fake completed ending.
        var scaffold=new GameObject("FINAL BOSS SCAFFOLD - phases not implemented");scaffold.transform.SetParent(root);scaffold.transform.position=new Vector3(317,0);
        for(int i=0;i<3;i++){var phase=new GameObject("Phase "+(i+1)+" anchor");phase.transform.SetParent(scaffold.transform,false);phase.transform.localPosition=new Vector3((i-1)*8,0);}
        Picture("Throne of the eclipse",art.kit[6],new Vector2(317,0),new Vector2(10,11),0).color=new Color(.65f,.55f,.9f,.7f);
        Interaction("Foundation return portal",ClockInteraction.Kind.FinalExit,339,0,6,3.2f);
    }
    static SpriteRenderer Picture(string name,Sprite sprite,Vector2 feet,Vector2 size,int order)
    {
        var go=new GameObject(name);go.transform.SetParent(root,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;var b=AramaLevelBuilder.OpaqueBounds(sprite);go.transform.localScale=new Vector3(size.x/Mathf.Max(.01f,b.size.x),size.y/Mathf.Max(.01f,b.size.y),1);go.transform.position=new Vector3(feet.x-b.center.x*go.transform.localScale.x,feet.y-b.min.y*go.transform.localScale.y);return r;
    }
    static GameObject Ground(string name,float x,float y,float width,bool oneWay=false)
    {
        var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=new Vector3(x,y-.35f);go.layer=3;go.tag="Ground";var c=go.AddComponent<BoxCollider2D>();c.size=new Vector2(width,.7f);if(!oneWay)c.edgeRadius=.05f;
        if(oneWay){var e=go.AddComponent<PlatformEffector2D>();e.useOneWay=true;e.useOneWayGrouping=true;e.surfaceArc=160;e.useSideFriction=false;e.useSideBounce=false;c.usedByEffector=true;}
        float left=x-width/2;for(float p=left;p<x+width/2-.01f;p+=3){float w=Mathf.Min(3,x+width/2-p);var r=Picture(name+" deck",art.kit[0],new Vector2(p+w/2,y-1.05f),new Vector2(w+.04f,1.05f),1);r.transform.SetParent(go.transform,true);if(!oneWay)for(int row=0;row<3;row++){var fill=Picture(name+" stone foundation",masonry,new Vector2(p+w/2,y-7.4f+row*2.4f),new Vector2(w+.03f,2.4f),0);fill.color=new Color(.72f,.75f,.85f);fill.transform.SetParent(go.transform,true);}}return go;
    }
    static void Pillar(float x,float y,float h){Picture("Load-bearing clock column",art.kit[1],new Vector2(x,y),new Vector2(1.2f,h),0);}
    static ClockInteraction Interaction(string name,ClockInteraction.Kind kind,float x,float y,int sprite,float height,string key="")
    {
        var host=new GameObject(name);host.transform.SetParent(root);host.transform.position=new Vector3(x,y);var spriteRef=art.kit[sprite];var b=AramaLevelBuilder.OpaqueBounds(spriteRef);var r=Picture(name+" art",spriteRef,new Vector2(x,y),new Vector2(height*b.size.x/b.size.y,height),3);r.transform.SetParent(host.transform,true);var item=host.AddComponent<ClockInteraction>();item.kind=kind;item.key=key;item.art=r;return item;
    }
    static void Rest(int id,float x,float y){var i=Interaction("Clock lantern "+id,ClockInteraction.Kind.Rest,x,y,3,2);i.id=id;}
    static void Sanctuary(float x,float y,float width){var g=new GameObject("Quiet clock alcove");g.transform.SetParent(root);g.transform.position=new Vector3(x,y+1.5f);var zone=g.AddComponent<AramaSanctuaryZone>();zone.size=new Vector2(width,4);zone.offset=Vector2.zero;}
    static void Gate(string name,float x,float y,ClockGate.Rule rule){var g=new GameObject(name);g.transform.SetParent(root);g.layer=3;g.transform.position=new Vector3(x,y+7);g.AddComponent<BoxCollider2D>().size=new Vector2(1,22);var r=Picture(name+" iron",art.kit[4],new Vector2(x,y),new Vector2(2,14),4);r.transform.SetParent(g.transform,true);g.AddComponent<ClockGate>().rule=rule;}
    static void Boundary(float x){var g=new GameObject("World boundary");g.transform.SetParent(root);g.layer=3;g.transform.position=new Vector3(x,0);g.AddComponent<BoxCollider2D>().size=new Vector2(1,70);}
    static void Enemy(bool moth,float x,float y,string id)
    {
        var g=new GameObject((moth?"Glass moth ":"Clock watchman ")+id);g.transform.SetParent(root);g.transform.position=new Vector3(x,y+(moth?1.5f:1.3f));var body=g.AddComponent<Rigidbody2D>();body.gravityScale=moth?0:3;body.constraints=RigidbodyConstraints2D.FreezeRotation;body.collisionDetectionMode=CollisionDetectionMode2D.Continuous;g.AddComponent<BoxCollider2D>().size=moth?new Vector2(1.4f,1.2f):new Vector2(1.1f,2.6f);var hp=g.AddComponent<Health>();Set(hp,"maxHealth",moth?65f:95f);var r=Picture("Enemy pose",art.enemies[moth?8:0],new Vector2(x,y),new Vector2(moth?2:2.4f,moth?1.5f:2.7f),5);r.transform.SetParent(g.transform,true);var actor=g.AddComponent<ClockEnemy>();actor.moth=moth;actor.art=r;actor.stableId=id;
    }
    static void Boss(bool widow,float x,float y,float left,float right,float health,bool prototype=false,int trial=0)
    {
        var g=new GameObject(prototype?"Prototype trial warden "+trial:widow?"Widow of the Dial":"Bell Marshal");g.transform.SetParent(root);g.transform.position=new Vector3(x,y);Set(g.AddComponent<Health>(),"maxHealth",health);var c=g.AddComponent<BoxCollider2D>();c.isTrigger=true;c.offset=new Vector2(0,widow?2.15f:1.9f);c.size=new Vector2(widow?2.8f:2.2f,widow?4.3f:3.8f);var r=Picture("Boss pose",art.bosses[widow?8:0],new Vector2(x,y),new Vector2(3.3f,widow?4.3f:3.8f),6);r.transform.SetParent(g.transform,true);var b=g.AddComponent<ClockBoss>();b.art=r;b.widow=widow;b.prototype=prototype;b.trial=trial;b.left=left;b.right=right;b.floor=y;
    }
    static void Gear(float x,float y,float offset){var host=new GameObject("Clockwork sweep mechanism");host.transform.SetParent(root);host.transform.position=new Vector3(x,y);var r=Picture("Anchored clockwork pedestal",art.kit[2],new Vector2(x,y-1),new Vector2(1.8f,2),2);r.transform.SetParent(host.transform,true);var h=host.AddComponent<ClockHazard>();h.art=r;h.offset=offset;}
    static void Sign(string text,float x,float y,float width){var g=new GameObject("Engraved clock clue");g.transform.SetParent(root);g.transform.position=new Vector3(x,y);var t=g.AddComponent<TextMeshPro>();t.text=text;t.fontSize=3.5f;t.alignment=TextAlignmentOptions.Center;t.color=AternaUIStyle.Gold;t.rectTransform.sizeDelta=new Vector2(width,2);t.GetComponent<MeshRenderer>().sortingOrder=4;}
    static void Set(UnityEngine.Object o,string field,object value){var s=new SerializedObject(o);var p=s.FindProperty(field);if(p==null)throw new Exception(o.name+" missing "+field);if(value is float f)p.floatValue=f;else if(value is bool b)p.boolValue=b;else if(value is Vector3 v)p.vector3Value=v;s.ApplyModifiedPropertiesWithoutUndo();}
    static void Inspect(){File.WriteAllText(Dir+"scene-manifest.txt",string.Join("\n",EditorBuildSettings.scenes.Select(s=>s.path+" enabled="+s.enabled)));}
}
#endif
