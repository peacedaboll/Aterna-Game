#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;

[InitializeOnLoad]
public static class EncounterExpansion1201
{
    const string Dir="docs/encounter-expansion-2026-12-01/";
    static EncounterExpansion1201(){EditorApplication.update+=Tick;}
    static void Tick()
    {
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating||!File.Exists("Temp/encounter-expansion.request"))return;
        string mode=File.ReadAllText("Temp/encounter-expansion.request").Trim();File.Delete("Temp/encounter-expansion.request");Directory.CreateDirectory(Dir);
        try{
            if(mode=="open-arama"){EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity",OpenSceneMode.Single);File.WriteAllText(Dir+mode+".result","PASS");return;}
            if(mode=="arama-visual"){AramaVisual();File.WriteAllText(Dir+mode+".result","PASS");return;}
            if(mode=="arama-reseat"){var setup=EditorSceneManager.GetSceneManagerSetup();try{var scene=EditorSceneManager.OpenScene("Assets/Scenes/Arama.unity",OpenSceneMode.Single);SeatAramaMeshes();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}File.WriteAllText(Dir+mode+".result","PASS");return;}
            if(mode=="epic-audio"){EncounterScoreComposer.Compose();File.WriteAllText(Dir+mode+".result","PASS");return;}
            if(mode=="prepare"){
                BatavaRevisionInstaller.ImportSheet("Assets/Resources/VesperLegacy/Relics.png",2,2,false,100);
                EncounterScoreComposer.Compose();
            }
            Decorations(mode=="ground");AssetDatabase.SaveAssets();File.WriteAllText(Dir+mode+".result","PASS");
        }catch(Exception e){File.WriteAllText(Dir+mode+".result",e.ToString());Debug.LogException(e);}
    }
    static void AramaVisual()
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Save active scene first");
        var setup=EditorSceneManager.GetSceneManagerSetup();
        try{
            string path="Assets/Scenes/Arama.unity";File.Copy(path,"Temp/Arama-before-visual-refinement.unity",true);
            var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);var log=new List<string>();
            var parallax=UnityEngine.Object.FindObjectOfType<AramaParallax>();var settings=new SerializedObject(parallax);var layers=settings.FindProperty("layers");
            for(int i=0;i<layers.arraySize;i++){var layer=layers.GetArrayElementAtIndex(i);layer.FindPropertyRelative("groundRoots").boolValue=false;if(layer.FindPropertyRelative("name").stringValue=="Ancient trees")layer.FindPropertyRelative("sprite").objectReferenceValue=null;}
            settings.ApplyModifiedPropertiesWithoutUndo();
            var arch=AramaLevelBuilder.Named("Arama_RuinedArch");var fence=AramaLevelBuilder.Named("Arama_BrokenFence");
            foreach(var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>().Where(r=>r.sprite&&r.sprite.name=="Arama_Tree"&&!r.GetComponentInParent<Camera>()).ToArray()){
                var b=AramaLevelBuilder.OpaqueBounds(r.sprite);float top=r.transform.TransformPoint(new Vector3(b.center.x,b.max.y)).y;
                bool support=r.name=="Painted root support";
                bool gate=r.GetComponentInParent<Aterna.Arama.AramaBossGate>()||r.GetComponentInParent<Aterna.Arama.AramaChapterGate>()||r.GetComponentInParent<Aterna.Arama.RootPassage>();
                if(!support&&!gate){r.enabled=false;log.Add("REMOVED tree scenery "+r.name+" "+r.transform.position);continue;}
                r.sprite=support?arch:fence;var paint=AramaLevelBuilder.OpaqueBounds(r.sprite);float baseY=support?-4.46f:-.2f;float height=support?Mathf.Max(1,top-baseY):4.5f;
                float width=support?Mathf.Clamp(height*paint.size.x/paint.size.y,1,4):3;
                var parentScale=r.transform.parent?r.transform.parent.lossyScale:Vector3.one;
                r.transform.localScale=new Vector3(width/paint.size.x/Mathf.Abs(parentScale.x),height/paint.size.y/Mathf.Abs(parentScale.y),1);
                r.transform.position=new Vector3(r.transform.position.x-paint.center.x*r.transform.lossyScale.x,baseY-paint.min.y*r.transform.lossyScale.y,r.transform.position.z);
                r.sortingOrder=support?-8:4;r.color=support?new Color(.6f,.68f,.78f,.8f):new Color(.55f,.8f,.75f);log.Add("REPLACED "+r.name+" with "+r.sprite.name);
            }
            SeatAramaMeshes();EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);File.WriteAllLines(Dir+"arama-visual.txt",log);
        }finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
    }
    static void SeatAramaMeshes()
    {
        foreach(var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>()){
            if(!r.sprite)continue;bool support=r.name=="Painted root support";bool gate=r.GetComponentInParent<Aterna.Arama.AramaBossGate>()||r.GetComponentInParent<Aterna.Arama.AramaChapterGate>()||r.GetComponentInParent<Aterna.Arama.RootPassage>();if(!support&&!gate)continue;
            var vertices=r.sprite.vertices;if(vertices.Length==0)continue;float min=vertices.Min(v=>v.y),max=vertices.Max(v=>v.y),cx=(vertices.Min(v=>v.x)+vertices.Max(v=>v.x))*.5f;float x=r.transform.position.x;
            float baseY=-5.26f;var owner=r.GetComponentInParent<Aterna.Arama.RootPassage>() as Component;if(!owner)owner=r.GetComponentInParent<Aterna.Arama.AramaBossGate>();if(!owner)owner=r.GetComponentInParent<Aterna.Arama.AramaChapterGate>();if(gate&&owner){var ground=Physics2D.RaycastAll(new Vector2(r.transform.position.x,owner.transform.position.y+1),Vector2.down,40,1<<3).Where(h=>h.collider&&!h.collider.isTrigger&&h.normal.y>.65f&&!h.collider.transform.IsChildOf(owner.transform)).OrderBy(h=>h.distance).FirstOrDefault();if(ground.collider)baseY=ground.point.y-.88f;}float top=support?r.bounds.max.y:baseY+4.5f;float height=Mathf.Max(1,top-baseY),width=support?Mathf.Clamp(height*(vertices.Max(v=>v.x)-vertices.Min(v=>v.x))/(max-min),1,4):3;var passage=owner as Aterna.Arama.RootPassage;if(passage&&passage.entersDepths){height=.5f;width=passage.seal?passage.seal.bounds.size.x+.15f:4;baseY=passage.seal?passage.seal.bounds.max.y-.45f:baseY;}
            r.transform.localRotation=Quaternion.identity;r.flipY=false;var parent=r.transform.parent?r.transform.parent.lossyScale:Vector3.one;r.transform.localScale=new Vector3(width/(vertices.Max(v=>v.x)-vertices.Min(v=>v.x))/Mathf.Abs(parent.x),height/(max-min)/Mathf.Abs(parent.y),1);
            var foot=r.bounds;r.transform.position+=new Vector3(x-foot.center.x,baseY-foot.min.y,0);
        }
    }
    static void Decorations(bool apply)
    {
        if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty)throw new Exception("Active scene has unsaved changes");
        var setup=EditorSceneManager.GetSceneManagerSetup();var report=new List<string>();
        try{foreach(string name in new[]{"Arama","Batava","CTown","ZeroHour"}){
            string path="Assets/Scenes/"+name+".unity";var scene=EditorSceneManager.OpenScene(path,OpenSceneMode.Single);Physics2D.SyncTransforms();bool changed=false;
            if(name=="Arama"&&apply){var parallax=UnityEngine.Object.FindObjectOfType<AramaParallax>();if(parallax){var serialized=new SerializedObject(parallax);var layers=serialized.FindProperty("layers");for(int i=0;i<layers.arraySize;i++){var layer=layers.GetArrayElementAtIndex(i);var sprite=layer.FindPropertyRelative("sprite").objectReferenceValue as Sprite;if(sprite&&layer.FindPropertyRelative("name").stringValue=="Ancient trees"){layer.FindPropertyRelative("groundRoots").boolValue=false;layer.FindPropertyRelative("sprite").objectReferenceValue=null;layer.FindPropertyRelative("paintedBounds").boundsValue=AramaLevelBuilder.OpaqueBounds(sprite);report.Add("PARALLAX roots anchored to real ground: "+sprite.name);changed=true;}}serialized.ApplyModifiedPropertiesWithoutUndo();}}
            if(name=="Batava"&&apply){
                var chain=AssetDatabase.LoadAllAssetsAtPath("Assets/Art/Batava/SluiceCounterweight.png").OfType<Sprite>().First(s=>s.name=="SluiceChain");var paint=AramaLevelBuilder.OpaqueBounds(chain);
                foreach(var ring in Resources.FindObjectsOfTypeAll<SpriteRenderer>().Where(r=>r&&r.gameObject.scene==scene&&r.sprite&&(r.name=="Heavy tide ring"||r.name.IndexOf("seal",StringComparison.OrdinalIgnoreCase)>=0&&AssetDatabase.GetAssetPath(r.sprite).EndsWith("MarshAtlas.png"))).ToArray()){
                    var existing=ring.transform.Find("Anchor suspension");if(existing)UnityEngine.Object.DestroyImmediate(existing.gameObject);
                    var root=new GameObject("Anchor suspension");root.transform.SetParent(ring.transform,true);var ringPaint=AramaLevelBuilder.OpaqueBounds(ring.sprite);var top=ring.transform.TransformPoint(new Vector3(ringPaint.center.x,ringPaint.max.y));float from=top.y-.12f;
                    float scale=.18f/paint.size.x,height=paint.size.y*scale;
                    for(float y=from;y<25;y+=height-.03f){var link=new GameObject("Linked suspension");link.transform.SetParent(root.transform,true);link.transform.localScale=Vector3.one*scale;link.transform.position=new Vector3(top.x-paint.center.x*scale,y-paint.min.y*scale);var sr=link.AddComponent<SpriteRenderer>();sr.sprite=chain;sr.sortingOrder=ring.sortingOrder-1;sr.color=new Color(.58f,.48f,.33f);}
                    report.Add("SUSPENDED Batava ring "+ring.transform.position);changed=true;
                }
            }
            foreach(var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>()){
                if(!r.sprite||r.GetComponentInParent<Health>())continue;
                string sprite=r.sprite.name.ToLowerInvariant();string objectName=r.name.ToLowerInvariant();
                bool tree=sprite.Contains("tree");
                bool decoration=tree||sprite.Contains("fence")||sprite.Contains("bush")||sprite.Contains("rocks")||sprite.Contains("mushroom")||sprite.Contains("ruinedarch");
                if(name!="Arama"&&!r.GetComponentInParent<Canvas>()&&!r.GetComponentInParent<Camera>()&&!objectName.Contains("foundation")&&!objectName.Contains("deck")&&!objectName.Contains("masonry")){
                    var paint=AramaLevelBuilder.OpaqueBounds(r.sprite);float bottom=r.transform.TransformPoint(new Vector3(paint.center.x,paint.min.y)).y;
                    report.Add("SURVEY "+name+" | "+r.name+" | "+AssetDatabase.GetAssetPath(r.sprite)+" | pos="+r.transform.position+" | foot="+bottom);
                }
                if(!decoration)continue;
                if(objectName.Contains("painted root support")){
                    if(apply&&tree){var support=AramaLevelBuilder.OpaqueBounds(r.sprite);float baseY=r.transform.TransformPoint(new Vector3(support.center.x,support.min.y)).y;r.transform.position+=Vector3.up*(-4.46f-baseY);changed=true;report.Add("PRESERVED structural root height "+r.transform.position);}
                    continue;
                }
                var b=AramaLevelBuilder.OpaqueBounds(r.sprite);float foot=r.transform.TransformPoint(new Vector3(b.center.x,b.min.y+(tree?b.size.y*.12f:0))).y;
                float x=r.bounds.center.x;
                var hits=Physics2D.RaycastAll(new Vector2(x,foot+.15f),Vector2.down,20,1<<3).Where(h=>h.collider&&!h.collider.isTrigger&&h.normal.y>.65f&&h.collider.transform!=r.transform&&!h.collider.transform.IsChildOf(r.transform)).OrderBy(h=>h.distance).ToArray();
                bool gate=r.GetComponentInParent<Aterna.Arama.AramaBossGate>()!=null||r.GetComponentInParent<Aterna.Arama.AramaChapterGate>()!=null||r.GetComponentInParent<Aterna.Arama.RootPassage>()!=null;
                report.Add(name+" | "+r.name+" | "+r.sprite.name+" | pos="+r.transform.position+" | foot="+foot+" | floor="+(hits.Length>0?hits[0].point.y.ToString():"NONE")+" | collider="+(r.GetComponent<Collider2D>()!=null)+" | gate="+gate);
                if(!apply||hits.Length==0||r.GetComponent<Collider2D>()||gate)continue;
                float delta=hits[0].point.y-foot-.06f;
                if(Mathf.Abs(delta)<.035f||Mathf.Abs(delta)>8)continue;
                r.transform.position+=Vector3.up*delta;changed=true;report.Add("GROUNDED "+name+" "+r.name+" delta="+delta);
            }
            if(changed){string backup="Temp/EncounterExpansion1201/"+name+".unity";Directory.CreateDirectory(Path.GetDirectoryName(backup));if(!File.Exists(backup))File.Copy(path,backup);EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);}
        }}finally{EditorSceneManager.RestoreSceneManagerSetup(setup);}
        File.WriteAllLines(Dir+(apply?"decorations-grounded":"decorations-audit")+".txt",report);
    }
}
#endif
