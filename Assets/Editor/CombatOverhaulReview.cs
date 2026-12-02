#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using Aterna.Arama;
using Aterna.Batava;
[InitializeOnLoad]
public static class CombatOverhaulReview
{
    public const string Dir="docs/combat-overhaul-2026-11-29/";
    static Sprite stone;static Transform root;
    static CombatOverhaulReview(){Directory.CreateDirectory(Dir);File.WriteAllText("Temp/combat-overhaul.version","15");EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("CombatOverhaul.Check",false)){SessionState.SetBool("CombatOverhaul.Check",false);new GameObject("Combat overhaul checks").AddComponent<CombatOverhaulChecks>();}};}
    static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<CombatOverhaulChecks>())EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/combat-overhaul.request"))return;string mode=File.ReadAllText("Temp/combat-overhaul.request").Trim();File.Delete("Temp/combat-overhaul.request");try{if(mode=="install")Install();else if(mode=="inspect")Inspect();else{SessionState.SetString("CombatOverhaul.Mode",mode);SessionState.SetBool("CombatOverhaul.Check",true);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();EditorApplication.isPlaying=true;return;}File.WriteAllText(Dir+mode+"-result.txt","PASS");}catch(Exception e){File.WriteAllText(Dir+mode+"-result.txt","FAIL "+e);Debug.LogException(e);}}
    static void Install()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Active scene has unsaved changes");
        string previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        Directory.CreateDirectory("Assets/Resources/CombatRevision");AssetDatabase.Refresh();
        var frames=BatavaRevisionInstaller.ImportSheet("Assets/Art/Vesper/CombatMotion.png",4,2,false,100);
        var motion=AssetDatabase.LoadAssetAtPath<CombatMotionAssets>("Assets/Resources/CombatRevision/Motion.asset");if(!motion){motion=ScriptableObject.CreateInstance<CombatMotionAssets>();AssetDatabase.CreateAsset(motion,"Assets/Resources/CombatRevision/Motion.asset");}motion.arenaColumn=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Vesper/PressureKit.png").OfType<Sprite>().OrderBy(s=>s.name).First();motion.frames=frames;motion.bounds=frames.Select(AramaLevelBuilder.OpaqueBounds).ToArray();EditorUtility.SetDirty(motion);
        var portrait=BatavaRevisionInstaller.ImportSheet("Assets/Art/Vesper/VesperPortrait.png",1,1,false,100)[0];var art=AssetDatabase.LoadAssetAtPath<VesperArt>("Assets/Resources/Vesper/Art.asset");art.authoredPortrait=portrait;EditorUtility.SetDirty(art);
        string waterPath="Assets/Art/Batava/Water/QuietMarshMotion.png";if(File.Exists(waterPath)){var water=AssetDatabase.LoadAssetAtPath<MarshWaterAssets>("Assets/Resources/Batava/MarshWaterAssets.asset");water.surface=BatavaRevisionInstaller.ImportSheet(waterPath,4,2,true,100);EditorUtility.SetDirty(water);}
        stone=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Arama/Terrain/Arama_Terrain_Sheet.png").OfType<Sprite>().First(s=>s.name=="Arama_RockFill");
        foreach(string name in new[]{"Batava","Arama"})
        {
            var scene=EditorSceneManager.OpenScene("Assets/Scenes/"+name+".unity");
            var old=GameObject.Find("Combat overhaul — refuges and secrets");if(old)UnityEngine.Object.DestroyImmediate(old);root=new GameObject("Combat overhaul — refuges and secrets").transform;
            if(name=="Batava")
            {
                root.gameObject.AddComponent<BatavaRoomVisibility>();
                RepairWaterline();
                var piston=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Vesper/PressureKit.png").OfType<Sprite>().OrderBy(sp=>sp.name).ElementAt(5);
                foreach(var perch in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(r=>r.name=="Leech copper wall support")){var b=AramaLevelBuilder.OpaqueBounds(piston);float x=UnityEngine.Object.FindObjectsOfType<BatavaActor>().Where(a=>a.kind==BatavaActor.Kind.Leech).OrderBy(a=>Mathf.Abs(a.transform.position.x-perch.transform.position.x)).First().transform.position.x;perch.sprite=piston;perch.transform.rotation=Quaternion.identity;perch.transform.localScale=new Vector3(.75f/b.size.x,2.8f/b.size.y,1);perch.transform.position=new Vector3(x,0)-Vector3.Scale(new Vector3(b.center.x,b.min.y),perch.transform.localScale);}

                foreach(var sign in UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshPro>())if(sign.name=="Sign")sign.gameObject.SetActive(false);
                RelocateCitizen("Retired diver",new Vector2(23,4));RelocateCitizen("Pressure keeper",new Vector2(141,7.4f));
                Solid("Pump refuge balcony",new Vector2(23,3.6f),new Vector2(6,.8f));Solid("Eastern refuge step",new Vector2(135,3.6f),new Vector2(6,.8f));Solid("Eastern refuge balcony",new Vector2(141,7),new Vector2(6,.8f));
                foreach(var item in UnityEngine.Object.FindObjectsOfType<BatavaInteraction>())if(item.kind==BatavaInteraction.Kind.Lantern&&item.id==3){item.gameObject.SetActive(false);if(item.hint)item.hint.gameObject.SetActive(false);}
                // A wall-climb pocket sits above the pump hub, outside all enemy patrols.
                Solid("Pump shaft west",new Vector2(16,4),new Vector2(.8f,8));Solid("Pump shaft east",new Vector2(20,7),new Vector2(.8f,7));Solid("Pump wall-jump cache ledge",new Vector2(18,10),new Vector2(5,.8f));Cache(new Vector2(18,11.2f),"batava.wall-cache","Медная манжета · стойкость восстанавливается быстрее","Copper Cuff · faster guard recovery");
                foreach(float x in new[]{23.5f,50.5f})Solid("Duel wall shoulder",new Vector2(x,-27),new Vector2(.8f,6));
                Solid("Duel west springboard",new Vector2(25,-25.6f),new Vector2(2.2f,.6f));Solid("Duel east springboard",new Vector2(49,-25.6f),new Vector2(2.2f,.6f));
            }
            else
            {
                root.gameObject.AddComponent<AramaRenderRegion>().area=AramaRenderRegion.Area.Surface;
                var keeper=UnityEngine.Object.FindObjectOfType<LanternKeeper>();if(keeper){Vector3 delta=new Vector3(57,-4.4f)-keeper.transform.position;keeper.transform.position+=delta;if(keeper.speech&&!keeper.speech.transform.IsChildOf(keeper.transform))keeper.speech.transform.position+=delta;var refuge=keeper.GetComponent<AramaSanctuaryZone>();if(refuge){refuge.size=new Vector2(7,4);refuge.offset=new Vector2(0,1.5f);}}
                Solid("Western wall secret ledge",new Vector2(-14,3.3f),new Vector2(4,.7f));Cache(new Vector2(-14,4.6f),"arama.wall-cache","Осколок коры · парирование быстрее возвращает стойкость","Bark Shard · parries restore more guard");
            }
            AlignDecor(name);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        }
        foreach(var path in new[]{"Assets/Resources/Inventory/PlayerInventory.asset","Assets/Art/Batava/BatavaInventory.asset","Assets/Resources/Campaign/BatavaRewards.asset"})
        {
            var cat=AssetDatabase.LoadAssetAtPath<InventoryCatalog>(path);if(!cat)continue;var list=cat.entries.Where(e=>e.id!="vesper.execution-relic"&&e.id!="batava.wall-cache"&&e.id!="arama.wall-cache").ToList();
            list.Add(Relic("vesper.execution-relic","Осколок затмения","Eclipse Shard","Казнь Веспера. Контратака после парирования наносит 250% вместо 150% урона в течение 1,1 с.","Execute Vesper. Counterattacks after a parry deal 250% instead of 150% damage for 1.1 s.",portrait));
            list.Add(Relic("batava.wall-cache","Медная манжета","Copper Cuff","Восстановление стойкости: 2/с вместо 1,5/с.","Guard recovery: 2/s instead of 1.5/s.",frames[6]));
            list.Add(Relic("arama.wall-cache","Осколок коры","Bark Shard","Парирование возвращает 1 стойкости вместо 0,5.","Parries restore 1 guard instead of 0.5.",frames[3]));cat.entries=list.ToArray();EditorUtility.SetDirty(cat);
        }
        AssetDatabase.SaveAssets();if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);
    }
    static InventoryCatalog.Entry Relic(string id,string ru,string en,string rd,string ed,Sprite icon)=>new InventoryCatalog.Entry{id=id,russianName=ru,englishName=en,russianDescription=rd,englishDescription=ed,category=InventoryCatalog.Category.Relics,rune="◈",icon=icon};
    static void RelocateCitizen(string name,Vector2 at){var npc=GameObject.Find(name)?.GetComponent<BatavaCitizen>();if(!npc)return;var b=AramaLevelBuilder.OpaqueBounds(npc.art.sprite);Vector2 bottom=npc.art.transform.TransformPoint(new Vector3(b.center.x,b.min.y));Vector3 delta=(Vector3)(at-bottom);npc.transform.position+=delta;if(npc.prompt&&!npc.prompt.transform.IsChildOf(npc.transform))npc.prompt.transform.position+=delta;var zone=npc.GetComponent<AramaSanctuaryZone>();if(zone){zone.size=new Vector2(6,3.3f);zone.offset=new Vector2(0,1.5f);}}
    static void Solid(string name,Vector2 center,Vector2 size)
    {
        var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=center;go.layer=3;go.tag="Ground";go.AddComponent<BoxCollider2D>().size=size;
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name=="Batava")
        {
            var kit=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Vesper/PressureKit.png").OfType<Sprite>().OrderBy(sp=>sp.name).ToArray();
            var deck=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Batava/MarshAtlas.png").OfType<Sprite>().OrderBy(sp=>sp.name).ElementAt(12);
            if(size.x>size.y)
            {
                int count=Mathf.CeilToInt(size.x/3);for(int i=0;i<count;i++)Picture(go.transform,"Copper deck",deck,new Vector2(-size.x*.5f+(i+.5f)*size.x/count,size.y*.5f-1.1f),new Vector2(size.x/count+.1f,1.1f),1);
                if(center.y>0){Physics2D.SyncTransforms();foreach(float x in new[]{-size.x*.4f,size.x*.4f}){var hits=Physics2D.RaycastAll(new Vector2(center.x+x,center.y-size.y*.5f-.06f),Vector2.down,20,1<<3).Where(h=>h.collider&&h.collider.gameObject!=go&&!h.collider.isTrigger).OrderBy(h=>h.distance).ToArray();float bottom=hits.Length>0?hits[0].point.y-center.y:-center.y;float top=size.y*.5f-1;if(top>bottom+.2f)Piers(go.transform,kit[0],x,bottom,top);}}
            }
            else Piers(go.transform,kit[0],0,-size.y*.5f,size.y*.5f);
        }
        else{var drawing=new GameObject("Grounded masonry");drawing.transform.SetParent(go.transform,false);var r=drawing.AddComponent<SpriteRenderer>();r.sprite=stone;r.sortingOrder=0;r.color=new Color(.7f,.8f,.85f);var b=AramaLevelBuilder.OpaqueBounds(stone);drawing.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,1);drawing.transform.localPosition=-Vector3.Scale(b.center,drawing.transform.localScale);}

    }
    static void Cache(Vector2 at,string id,string ru,string en){var go=new GameObject("Unmarked wall cache");go.transform.SetParent(root);go.transform.position=at;go.AddComponent<CircleCollider2D>().isTrigger=true;var cache=go.AddComponent<WallSecretCache>();cache.itemId=id;cache.russian=ru;cache.english=en;var r=go.AddComponent<SpriteRenderer>();r.sprite=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Vesper/PressureKit.png").OfType<Sprite>().OrderBy(s=>s.name).ElementAt(3);r.sortingOrder=4;go.transform.localScale=Vector3.one*.25f;go.GetComponent<CircleCollider2D>().radius=2;}
    static void AlignDecor(string scene)
    {
        Physics2D.SyncTransforms();var log=new List<string>();
        foreach(var art in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(r=>r.enabled&&r.sprite&&(r.sprite.name.Contains("Tree")||r.sprite.name.Contains("Fence"))&&!r.GetComponentInParent<RootPassage>()&&!r.GetComponentInParent<AramaBossGate>()&&!r.GetComponentInParent<AramaBoss>()))
        {
            if(art.sortingOrder< -3)continue;
            var paint=AramaLevelBuilder.OpaqueBounds(art.sprite);Vector2 bottom=art.transform.TransformPoint(new Vector3(paint.center.x,paint.min.y));
            var hits=Physics2D.RaycastAll(bottom+Vector2.up*1.7f,Vector2.down,5,1<<3).Where(h=>h.collider&&!h.collider.isTrigger&&h.collider.bounds.size.x>1.5f&&h.collider!=art.GetComponent<Collider2D>()).OrderBy(h=>Mathf.Abs(h.point.y-bottom.y)).ToArray();
            if(hits.Length>0&&Mathf.Abs(hits[0].point.y-bottom.y)<2.4f){float dy=hits[0].point.y-bottom.y;art.transform.position+=Vector3.up*dy;log.Add("GROUNDED "+art.name+" delta="+dy);}
            else if(!art.GetComponentInParent<Collider2D>()){art.enabled=false;log.Add("REMOVED floating decorative silhouette "+art.name+" at "+bottom);}
            if(art.sprite.name.Contains("Fence")&&!art.GetComponentInParent<Collider2D>()){art.sortingOrder=-4;art.color=new Color(.4f,.5f,.55f,.65f);}
        }
        foreach(var wall in UnityEngine.Object.FindObjectsOfType<DestructibleWall>()){wall.seedHits=3;log.Add("WEAK WALL three impacts: "+wall.name);}
        File.WriteAllLines(Dir+scene+"-decor.txt",log);
    }
    static void Picture(Transform parent,string name,Sprite sprite,Vector2 bottom,Vector2 size,int order){var go=new GameObject(name);go.transform.SetParent(parent,false);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;var b=AramaLevelBuilder.OpaqueBounds(sprite);go.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,1);go.transform.localPosition=(Vector3)bottom-Vector3.Scale(new Vector3(b.center.x,b.min.y),go.transform.localScale);}
    static void Piers(Transform parent,Sprite sprite,float x,float bottom,float top){int count=Mathf.Max(1,Mathf.CeilToInt((top-bottom)/5));float h=(top-bottom)/count;for(int i=0;i<count;i++)Picture(parent,"Grounded copper pier",sprite,new Vector2(x,bottom+i*h),new Vector2(1.1f,h+.1f),-1);}
    static void RepairWaterline(){foreach(var pool in UnityEngine.Object.FindObjectsOfType<BatavaWater>()){var c=pool.GetComponent<BoxCollider2D>();float x=pool.transform.position.x;if(Mathf.Abs(x-33)<1||Mathf.Abs(x-50)<1||Mathf.Abs(x-188)<1){float bottom=x>180?-3.5f:-2.7f;float top=-.4f;c.size=new Vector2(x>180?6:x<40?4:2,top-bottom);c.offset=new Vector2(0,(top+bottom)*.5f-pool.transform.position.y);var view=pool.GetComponent<MarshWaterView>();if(view){view.dimensions=c.size;view.offset=c.offset;}}}}
    static void Inspect(){string previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;EditorSceneManager.OpenScene("Assets/Scenes/Batava.unity");var actors=UnityEngine.Object.FindObjectsOfType<BatavaActor>();var lines=actors.Select(c=>c.name+" "+c.transform.position).ToList();foreach(var c in UnityEngine.Object.FindObjectsOfType<BatavaCitizen>())lines.Add(c.name+" "+c.transform.position+" closest="+actors.OrderBy(a=>Vector2.Distance(a.transform.position,c.transform.position)).First().name+" distance="+actors.Min(a=>Vector2.Distance(a.transform.position,c.transform.position)));File.WriteAllLines(Dir+"state.txt",lines);if(!string.IsNullOrEmpty(previous))EditorSceneManager.OpenScene(previous);}
}
#endif
