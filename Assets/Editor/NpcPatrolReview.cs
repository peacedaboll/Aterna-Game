#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Aterna.Arama;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class NpcPatrolReview
{
    static NpcPatrolReview()
    {
        EditorApplication.update += () => {
            if(EditorApplication.isCompiling) return;
            if(EditorApplication.isPlaying && UnityEngine.Object.FindObjectOfType<NpcPatrolChecks>()) EditorApplication.QueuePlayerLoopUpdate();
            if(!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists("Temp/npc-patrol.request")) {
                SessionState.SetString("NPC.Patrol.Report",File.ReadAllText("Temp/npc-patrol.request").Trim());
                Directory.CreateDirectory("docs/npc-patrol-2026-11-22");
                File.WriteAllLines("docs/npc-patrol-2026-11-22/scenes.txt",EditorBuildSettings.scenes.Select(s=>{
                    var deps=AssetDatabase.GetDependencies(s.path,true);
                    return s.path+": "+string.Join(", ",new[]{"Assets/Prefabs/Enemy.prefab","Assets/Prefabs/Arama/ThornCrawler.prefab","Assets/Prefabs/Arama/LanternWisp.prefab","Assets/Scripts/Arama/AramaBoss.cs"}.Where(deps.Contains));
                }));
                File.Delete("Temp/npc-patrol.request");SessionState.SetBool("NPC.Patrol.QA",true);EditorApplication.isPlaying=true;
            }
        };
        EditorApplication.playModeStateChanged += state => {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("NPC.Patrol.QA",false)) {
                SessionState.SetBool("NPC.Patrol.QA",false);new GameObject("All NPC patrol verification").AddComponent<NpcPatrolChecks>();
            }
        };
    }
}
public class NpcPatrolChecks : MonoBehaviour
{
    readonly List<string> results=new List<string>();string save;bool existed,restored;
    void Check(bool ok,string message){results.Add((ok?"PASS ":"FAIL ")+message);}
    void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,save);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();Time.timeScale=1;}
    void OnDestroy(){Restore();}
    IEnumerator Start(){
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);save=PlayerPrefs.GetString(AramaProgress.SaveKey);PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();
        var run=Checks();while(true){object next;try{if(!run.MoveNext())break;next=run.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return next;}
        Restore();Directory.CreateDirectory("docs/npc-patrol-2026-11-22");string name=SessionState.GetString("NPC.Patrol.Report","results");File.WriteAllLines("docs/npc-patrol-2026-11-22/"+name+".txt",results);EditorApplication.isPlaying=false;
    }
    IEnumerator Checks(){
        foreach(string scene in new[]{"Arama","Traning"}){
            SceneManager.LoadScene(scene);yield return new WaitForSeconds(.5f);
            var player=GameObject.FindGameObjectWithTag("Player");player.GetComponent<PlayerController>().enabled=false;player.GetComponent<Health>().CanTakeDamage=false;
            var pb=player.GetComponent<Rigidbody2D>();pb.bodyType=RigidbodyType2D.Kinematic;pb.velocity=Vector2.zero;pb.position=new Vector2(-500,30);player.transform.position=pb.position;Physics2D.SyncTransforms();
            var actors=FindObjectsOfType<MonoBehaviour>().Where(m=>m is AramaEnemy || m is EnemyAI || m is RootGuard).OrderBy(m=>m.transform.position.x).ToArray();
            Check(actors.Length==(scene=="Arama"?18:7),scene+" contains all expected regular enemies: "+actors.Length);
            var minimum=actors.Select(a=>a.transform.position.x).ToArray();var maximum=(float[])minimum.Clone();var lateMin=(float[])minimum.Clone();var lateMax=(float[])minimum.Clone();
            var first=actors.Select(a=>a.transform.position).ToArray();var previous=(Vector3[])first.Clone();var signs=new float[actors.Length];var flips=new int[actors.Length];
            for(int frame=0;frame<400;frame++){
                yield return new WaitForFixedUpdate();
                for(int i=0;i<actors.Length;i++){
                    float x=actors[i].transform.position.x;minimum[i]=Mathf.Min(minimum[i],x);maximum[i]=Mathf.Max(maximum[i],x);
                    if(frame==250){lateMin[i]=x;lateMax[i]=x;}if(frame>=250){lateMin[i]=Mathf.Min(lateMin[i],x);lateMax[i]=Mathf.Max(lateMax[i],x);}
                    float dx=x-previous[i].x;if(Mathf.Abs(dx)>.002f){float sign=Mathf.Sign(dx);if(sign*signs[i]<0)flips[i]++;signs[i]=sign;}previous[i]=actors[i].transform.position;
                }
            }
            for(int i=0;i<actors.Length;i++){
                string label=scene+" "+actors[i].name+" @ "+first[i].ToString("F2");
                Check(maximum[i]-minimum[i]>.4f && lateMax[i]-lateMin[i]>.25f && flips[i]<25,label+" patrols without player and keeps moving after reaching an endpoint; span="+(maximum[i]-minimum[i]).ToString("F2")+", late="+(lateMax[i]-lateMin[i]).ToString("F2")+", reversals="+flips[i]);
                Check(Mathf.Abs(actors[i].transform.position.y-first[i].y)<2,label+" stays on its traversable ground/flight lane");
            }
            Time.timeScale=0;yield return null; // Allow Rigidbody interpolation to present the last completed physics step.
            var frozen=actors.Select(a=>a.transform.position).ToArray();yield return new WaitForSecondsRealtime(.15f);
            Check(actors.Select((a,i)=>a.transform.position==frozen[i]).All(v=>v),scene+" pause freezes every NPC");Time.timeScale=1;
        }
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.5f);
        var p=GameObject.FindGameObjectWithTag("Player");p.GetComponent<PlayerController>().enabled=false;
        var body=p.GetComponent<Rigidbody2D>();body.bodyType=RigidbodyType2D.Kinematic;body.velocity=Vector2.zero;
        var hp=p.GetComponent<Health>();hp.CanTakeDamage=false;
        var ground=new GameObject("NPC verification floor");ground.layer=3;ground.transform.position=new Vector3(-100,19,0);ground.AddComponent<BoxCollider2D>().size=new Vector2(30,1);
        foreach(string asset in new[]{"Assets/Prefabs/Arama/ThornCrawler.prefab","Assets/Prefabs/Arama/LanternWisp.prefab","Assets/Prefabs/Enemy.prefab"}){
            bool wisp=asset.Contains("Wisp");bool legacy=asset.EndsWith("/Enemy.prefab");
            body.position=new Vector2(-95,20.8f);p.transform.position=body.position;Physics2D.SyncTransforms();
            var actor=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(asset),new Vector3(-100,wisp?20.8f:legacy?20f:19.5f,0),Quaternion.identity);
            var collider=actor.GetComponent<Collider2D>();var actorBody=actor.GetComponent<Rigidbody2D>();
            yield return new WaitForSeconds(.6f);
            Check(actor.transform.position.x>-99.5f,actor.name+" leaves its patrol to pursue a visible player");
            hp.ResetToFull();hp.CanTakeDamage=true;
            body.position=new Vector2(collider.bounds.center.x+collider.bounds.extents.x+p.GetComponent<Collider2D>().bounds.extents.x+.05f,20.8f);p.transform.position=body.position;Physics2D.SyncTransforms();
            yield return new WaitForSeconds(1.05f);
            Check(hp.CurrentHealth==(legacy?7:9),actor.name+" deals its configured damage at actual collider contact");hp.CanTakeDamage=false;
            body.position=new Vector2(-500,30);p.transform.position=body.position;Physics2D.SyncTransforms();
            float min=actor.transform.position.x,max=min;
            for(int i=0;i<300;i++){yield return new WaitForFixedUpdate();min=Mathf.Min(min,actor.transform.position.x);max=Mathf.Max(max,actor.transform.position.x);}
            Check(max-min>1f && Mathf.Abs(actor.transform.position.x+100)<(legacy?2.3f:2.8f),actor.name+" resumes its home patrol after losing the player");
            // Ground enemies must stop before a real gap rather than walk off it.
            if(!wisp){
                Destroy(actor);yield return null;
                body.position=new Vector2(-83,20.8f);p.transform.position=body.position;
                actor=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>(asset),new Vector3(-86.4f,legacy?20f:19.5f,0),Quaternion.identity);
                collider=actor.GetComponent<Collider2D>();Physics2D.SyncTransforms();
                yield return new WaitForSeconds(1f);
                Check(actor.transform.position.x>-86.35f && collider.bounds.max.x<-84.9f && collider.bounds.min.y>19.3f,actor.name+" approaches a visible target but stops before the platform edge");
            }
            Destroy(actor);yield return null;
        }
    }
}
#endif
