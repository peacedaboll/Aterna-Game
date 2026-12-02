#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Aterna.Arama;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;

[InitializeOnLoad]
public static class AramaPursuitReview
{
    static AramaPursuitReview()
    {
        EditorApplication.update += () => {
            if(EditorApplication.isCompiling) return;
            if(EditorApplication.isPlaying && UnityEngine.Object.FindObjectOfType<AramaPursuitChecks>()) EditorApplication.QueuePlayerLoopUpdate();
            if(!EditorApplication.isPlayingOrWillChangePlaymode && File.Exists("Temp/arama-pursuit.request")) {
                File.Delete("Temp/arama-pursuit.request"); SessionState.SetBool("Arama.Pursuit.QA",true); EditorApplication.isPlaying=true;
            }
        };
        EditorApplication.playModeStateChanged += state => {
            if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool("Arama.Pursuit.QA",false)) {
                SessionState.SetBool("Arama.Pursuit.QA",false); new GameObject("Pursuit checks").AddComponent<AramaPursuitChecks>();
            }
        };
    }
}
public class AramaPursuitChecks : MonoBehaviour
{
    List<string> results=new List<string>(); string save; bool existed,restored;
    void Assert(bool ok,string text) { if(!ok) throw new Exception(text); results.Add("PASS "+text); }
    void Restore() { if(restored)return; restored=true; if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,save);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey); AramaProgress.Reload(); Time.timeScale=1; }
    void OnDestroy(){Restore();}
    IEnumerator Start() {
        DontDestroyOnLoad(gameObject); Application.runInBackground=true; existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);save=PlayerPrefs.GetString(AramaProgress.SaveKey);PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();
        var routine=Checks(); while(true) { object next;try{if(!routine.MoveNext())break;next=routine.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return next; }
        Restore(); File.WriteAllLines("Temp/arama-pursuit-results.txt",results); EditorApplication.isPlaying=false;
    }
    IEnumerator Checks() {
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.5f);
        var p=GameObject.FindGameObjectWithTag("Player");var rb=p.GetComponent<Rigidbody2D>();var hp=p.GetComponent<Health>();p.GetComponent<PlayerController>().enabled=false;
        var enemy=FindObjectsOfType<AramaEnemy>().First(e=>e.kind==AramaEnemy.Kind.ThornCrawler);
        var ground=new GameObject("Isolated physical ground");ground.layer=3;ground.transform.position=new Vector3(-100,19,0);ground.AddComponent<BoxCollider2D>().size=new Vector2(30,1);
        enemy.transform.position=new Vector3(-100,19.5f,0);enemy.GetComponent<Rigidbody2D>().position=enemy.transform.position;
        rb.position=new Vector2(-98.2f,20.8f);p.transform.position=rb.position;Physics2D.SyncTransforms();
        // Keep this real scene enemy's leash centred on the isolated test floor.
        typeof(AramaEnemy).GetField("home",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(enemy,new Vector2(-100,19.5f));
        yield return new WaitForSeconds(1.4f);
        Assert(hp.CurrentHealth==9,"Crawler reaches and damages a touching player once after its windup (10 -> 9)");
        rb.bodyType=RigidbodyType2D.Kinematic;rb.velocity=Vector2.zero;rb.position=new Vector2(enemy.transform.position.x+.08f,23.5f);p.transform.position=rb.position;Physics2D.SyncTransforms();
        float start=enemy.transform.position.x;int flips=0;float previous=0;
        for(int i=0;i<60;i++){yield return new WaitForFixedUpdate();float v=enemy.GetComponent<Rigidbody2D>().velocity.x;if(v*previous<0)flips++;if(Mathf.Abs(v)>.01f)previous=v;}
        Assert(flips==0 && Mathf.Abs(enemy.transform.position.x-start)<.3f,"Crawler waits below an elevated aligned target without left/right oscillation");
        Assert(hp.CurrentHealth==9,"Crawler cannot bite a player out of vertical reach");
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.5f);
        p=GameObject.FindGameObjectWithTag("Player");rb=p.GetComponent<Rigidbody2D>();hp=p.GetComponent<Health>();p.GetComponent<PlayerController>().enabled=false;
        var boss=FindObjectOfType<AramaBoss>();rb.position=new Vector2(191,-3.07f);p.transform.position=rb.position;Physics2D.SyncTransforms();hp.CanTakeDamage=false;
        float home=boss.transform.position.x;yield return new WaitForSeconds(4.7f);
        Assert(boss.transform.position.x<home-.3f && boss.transform.position.x>=home-4,"Boss advances during recovery within its four-unit leash");
        float locked=boss.transform.position.x;while(boss.CurrentAttack=="Recovery")yield return null;locked=boss.transform.position.x;yield return new WaitForSeconds(.25f);
        Assert(Mathf.Abs(boss.transform.position.x-locked)<.001f,"Boss remains stationary during its attack tell");
        boss.StopAllCoroutines();hp.CanTakeDamage=true;rb.bodyType=RigidbodyType2D.Kinematic;rb.velocity=Vector2.zero;
        rb.position=new Vector2(boss.transform.position.x-3.6f,-3.07f);p.transform.position=rb.position;Physics2D.SyncTransforms();hp.ResetToFull();
        typeof(AramaBoss).GetMethod("GroundSlam",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,new object[]{-1f});yield return new WaitForSeconds(.25f);
        Assert(hp.CurrentHealth==8 && !hp.IsDead,"Normal ground slam takes two HP from full health, without an instant kill");
        yield return new WaitForSeconds(.85f);hp.ResetToFull();boss.GetComponent<Health>().TakeDamage(180);
        rb.position=new Vector2(boss.transform.position.x-3.6f,-3.07f);p.transform.position=rb.position;Physics2D.SyncTransforms();
        typeof(AramaBoss).GetMethod("GroundSlam",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,new object[]{-1f});yield return new WaitForSeconds(.25f);
        Assert(hp.CurrentHealth==7 && !hp.IsDead,"Enraged slam takes three HP from full health without an instant kill");
        yield return new WaitForSeconds(.85f);hp.TakeDamage(5);yield return new WaitForSeconds(.7f);rb.position=new Vector2(boss.transform.position.x-3.6f,-3.07f);p.transform.position=rb.position;Physics2D.SyncTransforms();
        typeof(AramaBoss).GetMethod("GroundSlam",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(boss,new object[]{-1f});yield return new WaitForSeconds(.25f);
        Assert(hp.IsDead,"An enraged three-HP slam is lethal at two remaining HP");
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.5f);
        p=GameObject.FindGameObjectWithTag("Player");rb=p.GetComponent<Rigidbody2D>();hp=p.GetComponent<Health>();p.GetComponent<PlayerController>().enabled=false;boss=FindObjectOfType<AramaBoss>();
        rb.bodyType=RigidbodyType2D.Kinematic;rb.position=new Vector2(201,-2);p.transform.position=rb.position;Physics2D.SyncTransforms();yield return new WaitForSeconds(.1f);boss.StopAllCoroutines();
        for(int i=0;i<60;i++){rb.velocity=Vector2.zero;rb.position=new Vector2(201,-2);p.transform.position=rb.position;Physics2D.SyncTransforms();yield return new WaitForFixedUpdate();}
        Assert(boss.IntrusionCount==1 && hp.CurrentHealth>=8,"One sustained body overlap does not escalate to repeated four/six-HP offences");
    }
}
#endif
