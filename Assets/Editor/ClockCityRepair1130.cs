#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ClockCityRepair1130
{
    static Transform root;static Sprite deck,column,stone;
    static ClockCityRepair1130(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        const string request="Temp/clock-city-repair.request";
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists(request))return;
        File.Delete(request);
        try{Install();File.WriteAllText("Temp/clock-city-repair.result","PASS");}
        catch(Exception e){File.WriteAllText("Temp/clock-city-repair.result",e.ToString());Debug.LogException(e);}
    }
    static void Install()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save active scene before installing rooms");
        string previous=UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
        var scene=EditorSceneManager.OpenScene("Assets/Scenes/CTown.unity");
        if(GameObject.Find("CTown workshop revision 1130")){root=GameObject.Find("CTown workshop revision 1130").transform;column=ClockArt.Current.kit[1];if(!root.Find("Stacked workshop piers 1130")){foreach(Transform child in root.Cast<Transform>().Where(t=>t.name=="Workshop load-bearing pier").ToArray())UnityEngine.Object.DestroyImmediate(child.gameObject);var marker=new GameObject("Stacked workshop piers 1130");marker.transform.SetParent(root);foreach(float x in new[]{118f,128f,146f})for(float y=-8;y<12.55f;y+=3.5f)Picture("Stacked workshop masonry",column,new Vector2(x,y),new Vector2(1.45f,Mathf.Min(3.5f,12.55f-y)),-1).transform.SetParent(marker.transform,true);foreach(var h in UnityEngine.Object.FindObjectsOfType<ClockHazard>()){if(!h.art)continue;var b=AramaLevelBuilder.OpaqueBounds(h.art.sprite);float foot=h.art.transform.TransformPoint(new Vector3(b.center.x,b.min.y)).y;var supports=UnityEngine.Object.FindObjectsOfType<BoxCollider2D>().Where(c=>c.gameObject.layer==3&&c.size.y<1&&c.bounds.min.x<h.transform.position.x&&c.bounds.max.x>h.transform.position.x&&c.bounds.max.y<=foot+.4f).OrderByDescending(c=>c.bounds.max.y).ToArray();if(supports.Length>0)h.art.transform.position+=Vector3.up*(supports[0].bounds.max.y-foot);}}EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);EditorSceneManager.OpenScene(previous);return;}
        var art=ClockArt.Current;deck=art.kit[0];column=art.kit[1];stone=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/ClockCity/Masonry.png").OfType<Sprite>().First();
        var devices=BatavaRevisionInstaller.ImportSheet("Assets/Art/ClockCity/DevicesV2.png",2,2,false,100);
        var crypt=BatavaRevisionInstaller.ImportSheet("Assets/Art/ClockCity/CryptV2.png",1,1,false,100)[0];
        root=new GameObject("CTown workshop revision 1130").transform;
        Picture("Crypt interior",crypt,new Vector2(140,-13),new Vector2(57,18),-10);
        for(int i=0;i<3;i++)Deck("Workshop access stair "+i,108+i*4,9+i*1.8f,5);
        Deck("Workshop west gallery",125,12.6f,16);Deck("Workshop dial gallery",145,12.6f,10);
        foreach(float x in new[]{118f,128f,146f})Picture("Workshop load-bearing pier",column,new Vector2(x,-8),new Vector2(1.5f,20.55f),-1);
        var moving=Deck("Clock counterweight",136,12,4);var lift=moving.AddComponent<ClockLift>();lift.minY=10.45f;lift.maxY=12.85f;lift.period=4;
        var anchor=new GameObject("Counterweight chain anchor");anchor.transform.SetParent(root);anchor.transform.position=new Vector3(136,16);anchor.layer=7;anchor.AddComponent<CircleCollider2D>().isTrigger=true;anchor.GetComponent<CircleCollider2D>().radius=.45f;anchor.AddComponent<ClockAnchor>().lift=lift;
        var ring=Picture("Chain anchor clock ring",art.kit[2],new Vector2(136,15.6f),new Vector2(.75f,.85f),4);ring.color=new Color(.6f,.85f,1);ring.transform.SetParent(anchor.transform,true);
        Picture("Suspended anchor chain",column,new Vector2(136,16.3f),new Vector2(.12f,3.2f),-1);
        for(int i=0;i<5;i++)Deck("Workshop descent stair "+i,154+i*4,10.8f-i*1.8f,5);
        var dial=UnityEngine.Object.FindObjectsOfType<ClockInteraction>().First(i=>i.kind==ClockInteraction.Kind.Dial&&i.key=="roof");dial.transform.position=new Vector3(146,12.6f);
        Service("Square service arch",91,0,new Vector2(122,13.93f));Service("Workshop service arch",122,12.6f,new Vector2(91,1.33f));
        var lever=Interaction("Workshop reversing lever",ClockInteraction.Kind.Phase,126,12.6f,devices[1],1.7f);
        var test=Picture("Workshop hazard",devices[2],new Vector2(142,12.6f),new Vector2(1.6f,1.7f),3);test.gameObject.AddComponent<ClockHazard>().art=test;
        // A hidden alcove remains optional; it does not gate the chapter.
        Deck("Workshop upper alcove",127,16.2f,5);Deck("Workshop alcove step",123,14.4f,4);
        var cache=Interaction("Workshop counterweight cache",ClockInteraction.Kind.Chest,127,16.2f,art.kit[5],1.4f);cache.key="city.counterweight-cache";
        foreach(var item in UnityEngine.Object.FindObjectsOfType<ClockInteraction>())
        {
            if(item.kind==ClockInteraction.Kind.Rest)ReplaceArt(item.art,devices[0],2);
            else if(item.kind==ClockInteraction.Kind.Phase)ReplaceArt(item.art,devices[1],1.7f);
        }
        foreach(var hazard in UnityEngine.Object.FindObjectsOfType<ClockHazard>())if(hazard.art&&hazard.art!=test)ReplaceArt(hazard.art,devices[2],1.65f);
        // The cipher is distributed over three readable burial markers instead of one answer sign.
        var answer=GameObject.Find("Engraved clock clue");if(answer)UnityEngine.Object.DestroyImmediate(answer);
        for(int i=0;i<3;i++)
        {
            var marker=Picture("Burial clue "+i,devices[3],new Vector2(122+i*17,-8),new Vector2(2.1f,2.2f),2);
            var label=new GameObject("Clock epitaph");label.transform.SetParent(marker.transform.parent);label.transform.position=new Vector3(122+i*17,-5.3f);var text=label.AddComponent<TMPro.TextMeshPro>();text.text=new[]{"I · IX","II · III","III · VI"}[i];text.fontSize=3;text.alignment=TMPro.TextAlignmentOptions.Center;text.sortingOrder=5;text.rectTransform.sizeDelta=new Vector2(5,1);
        }
        foreach(var guid in AssetDatabase.FindAssets("t:InventoryCatalog")){var catalog=AssetDatabase.LoadAssetAtPath<InventoryCatalog>(AssetDatabase.GUIDToAssetPath(guid));if(catalog.entries==null||catalog.entries.Any(e=>e.id=="city.counterweight-cache"))continue;catalog.entries=catalog.entries.Concat(new[]{new InventoryCatalog.Entry{id="city.counterweight-cache",russianName="Регулятор",englishName="Regulator",russianDescription="Секунда: откат 7 с вместо 8 с.",englishDescription="Second Hand cooldown: 7 s instead of 8 s.",russianHint="Верхняя ниша мастерской.",englishHint="The upper workshop alcove.",category=InventoryCatalog.Category.Relics,icon=devices[1]}}).ToArray();EditorUtility.SetDirty(catalog);}
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);AssetDatabase.SaveAssets();EditorSceneManager.OpenScene(previous);
    }
    static GameObject Deck(string name,float x,float y,float width)
    {
        var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=new Vector3(x,y-.35f);go.layer=3;go.tag="Ground";var shape=go.AddComponent<BoxCollider2D>();shape.size=new Vector2(width,.7f);shape.usedByEffector=true;var e=go.AddComponent<PlatformEffector2D>();e.useOneWay=true;e.useOneWayGrouping=true;e.surfaceArc=160;e.useSideFriction=false;e.useSideBounce=false;
        for(float p=x-width/2;p<x+width/2-.01f;p+=3){float w=Mathf.Min(3,x+width/2-p);Picture(name+" stone deck",deck,new Vector2(p+w/2,y-1.05f),new Vector2(w+.03f,1.05f),1).transform.SetParent(go.transform,true);}return go;
    }
    static void Service(string name,float x,float y,Vector2 destination){var c=Interaction(name,ClockInteraction.Kind.Transit,x,y,ClockArt.Current.kit[4],2.7f);c.destination=destination;}
    static ClockInteraction Interaction(string name,ClockInteraction.Kind kind,float x,float y,Sprite sprite,float height)
    {
        var go=new GameObject(name);go.transform.SetParent(root);go.transform.position=new Vector3(x,y);var c=go.AddComponent<ClockInteraction>();c.kind=kind;var b=AramaLevelBuilder.OpaqueBounds(sprite);c.art=Picture(name+" art",sprite,new Vector2(x,y),new Vector2(height*b.size.x/b.size.y,height),3);c.art.transform.SetParent(go.transform,true);return c;
    }
    static void ReplaceArt(SpriteRenderer renderer,Sprite sprite,float height)
    {
        if(!renderer)return;var old=AramaLevelBuilder.OpaqueBounds(renderer.sprite);Vector3 at=renderer.transform.TransformPoint(new Vector3(old.center.x,old.min.y));renderer.sprite=sprite;var b=AramaLevelBuilder.OpaqueBounds(sprite);float scale=height/b.size.y;renderer.transform.localScale=Vector3.one*scale;renderer.transform.position=new Vector3(at.x-b.center.x*scale,at.y-b.min.y*scale,at.z);
    }
    static SpriteRenderer Picture(string name,Sprite sprite,Vector2 feet,Vector2 size,int order)
    {
        var go=new GameObject(name);go.transform.SetParent(root);var r=go.AddComponent<SpriteRenderer>();r.sprite=sprite;r.sortingOrder=order;var b=AramaLevelBuilder.OpaqueBounds(sprite);go.transform.localScale=new Vector3(size.x/b.size.x,size.y/b.size.y,1);go.transform.position=new Vector3(feet.x-b.center.x*go.transform.localScale.x,feet.y-b.min.y*go.transform.localScale.y);return r;
    }
}
#endif
