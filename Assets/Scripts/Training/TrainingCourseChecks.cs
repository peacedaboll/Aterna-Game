#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;
#if UNITY_EDITOR
using UnityEditor;
#endif

public sealed class TrainingCourseChecks : MonoBehaviour
{
    readonly List<string> results=new List<string>();
    string Dir=>Path.GetFullPath("docs/training-courtyard-2026-11-23/"+(Application.isEditor?"editor":"windows"))+Path.DirectorySeparatorChar;
    GameLanguage originalLanguage;GameObject player;Rigidbody2D body;Health hp;PlayerController control;TrainingManager course;string save;bool existed;bool restored,hadTraining;int trainingSave;readonly Dictionary<string,string> originals=new Dictionary<string,string>();
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Boot(){if(Environment.GetCommandLineArgs().Contains("-trainingCourseQA"))new GameObject("Training course verification").AddComponent<TrainingCourseChecks>();}
    void Check(bool value,string label){results.Add((value?"PASS ":"FAIL ")+label);File.WriteAllLines(Dir+"progress.txt",results);if(!value)throw new Exception(label);}
    void Move(float x,float y=1.33f){body.velocity=Vector2.zero;body.position=new Vector2(x,y);player.transform.position=body.position;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForEndOfFrame();}
    void Restore(){if(restored)return;restored=true;foreach(var pair in originals){if(pair.Value==null)PlayerPrefs.DeleteKey(pair.Key);else PlayerPrefs.SetString(pair.Key,pair.Value);}if(hadTraining)PlayerPrefs.SetInt(CampaignProgress.TrainingKey,trainingSave);else PlayerPrefs.DeleteKey(CampaignProgress.TrainingKey);PlayerPrefs.Save();AramaProgress.Reload();Aterna.Batava.BatavaProgress.Reload();GameSettings.PreviewLanguage(originalLanguage);Time.timeScale=1;}
    void OnDestroy(){Restore();}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);originalLanguage=GameSettings.RuntimeLanguage;existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);save=PlayerPrefs.GetString(AramaProgress.SaveKey);
        foreach(var key in new[]{AramaProgress.SaveKey,Aterna.Batava.BatavaProgress.Key,ClockProgress.Key,ClockProgress.FinalKey,CharacterSelection.Key}){originals[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetString(key):null;PlayerPrefs.DeleteKey(key);}hadTraining=PlayerPrefs.HasKey(CampaignProgress.TrainingKey);trainingSave=PlayerPrefs.GetInt(CampaignProgress.TrainingKey);PlayerPrefs.DeleteKey(CampaignProgress.TrainingKey);AramaProgress.Reload();Aterna.Batava.BatavaProgress.Reload();var routine=Run();while(true){object current;try{if(!routine.MoveNext())break;current=routine.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return current;}
        Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
        EditorApplication.isPlaying=false;
#else
        Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    IEnumerator Run()
    {
        SceneManager.LoadScene("Traning");yield return new WaitForSeconds(.7f);
        player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();hp=player.GetComponent<Health>();control=player.GetComponent<PlayerController>();control.enabled=false;course=FindObjectOfType<TrainingManager>();
        var equipment=player.GetComponent<PlayerEquipment>();var abilities=player.GetComponent<PlayerAbilities>();var grapple=player.GetComponent<PlayerGrapple>();
        Check(course&&FindObjectsOfType<EnemyAI>().Count(e=>!e.GetComponent<TrainingOptionalTrial>())==5&&FindObjectsOfType<EnemyAI>().Length==7,"Training contains five core sentinels and two optional opponents");
        Check(FindObjectsOfType<TrainingEnemyAnimation>().All(a=>a.frames.Length==12),"All sentinels have twelve walk, attack and death frames");
        Check(!equipment.hasGrappleHook&&!equipment.hasGun&&!abilities.HealUnlocked,"Practice starts without importing Arama unlocks");
        Check(Camera.main.GetComponent<AramaParallax>()&&Camera.main.GetComponent<CameraFollow2D>(),"New courtyard background and bounded camera are installed");
        Check(player.GetComponentInChildren<LineRenderer>().sharedMaterial,"Practice rope has a saved material rather than a missing-shader fallback");
        yield return Shot("01-entrance");
        Check(!course.TryLeave(),"Exit cannot be activated remotely or before objectives");
        Move(5,1.5f+1.33f);yield return new WaitForSeconds(.3f);Check(control.IsGrounded,"Player lands on the first practice step");
        Check(control.TryJump(),"Real controller jump starts from the training platform");yield return new WaitForSeconds(.2f);Check(body.position.y>3.5f,"Actual jump gains enough height for the next practice step");
        Move(10,4.33f);yield return new WaitForSeconds(.3f);Check(control.IsGrounded,"Second practice step supports the player");
        hp.CanTakeDamage=false;Move(21);yield return new WaitForSeconds(.2f);
        var first=FindObjectsOfType<EnemyAI>().Where(e=>!e.GetComponent<TrainingOptionalTrial>()).OrderBy(e=>e.transform.position.x).First();var firstBody=first.GetComponent<Rigidbody2D>();var firstHP=first.GetComponent<Health>();var animation=first.GetComponent<TrainingEnemyAnimation>();float patrolX=firstBody.position.x;
        yield return new WaitForSeconds(.7f);Check(Mathf.Abs(firstBody.position.x-patrolX)>.1f,"Sentinel patrols without waiting for contact");
        Move(firstBody.position.x-1.8f);hp.CanTakeDamage=true;hp.ResetToFull();float timeout=Time.time+6;while(!first.IsWindingUp&&Time.time<timeout)yield return null;
        Check(first.IsWindingUp,"Nearby sentinel starts an animated readable windup");float before=hp.CurrentHealth;yield return new WaitForSeconds(.25f);Check(hp.CurrentHealth==before,"Windup does not deal immediate contact damage");yield return Shot("02-windup");
        yield return new WaitForSeconds(.65f);Check(hp.CurrentHealth==before-1,"A committed sentinel strike deals exactly one health");
        hp.CanTakeDamage=false;Move(21);yield return new WaitForSeconds(2.4f);Move(firstBody.position.x-1.8f);timeout=Time.time+6;while(!first.IsWindingUp&&Time.time<timeout)yield return null;
        Check(first.IsWindingUp,"Sentinel can attack again after recovery");Move(firstBody.position.x-5);hp.CanTakeDamage=true;before=hp.CurrentHealth;yield return new WaitForSeconds(.9f);Check(hp.CurrentHealth==before,"Leaving the attack range during its tell avoids damage");hp.CanTakeDamage=false;
        Move(firstBody.position.x-1.4f);player.transform.localScale=Vector3.one;yield return new WaitForSeconds(.2f);float enemyBefore=firstHP.CurrentHealth;var combat=player.GetComponent<PlayerCombat>();typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(combat,null);yield return new WaitForSeconds(.3f);Check(firstHP.CurrentHealth==enemyBefore-combat.Damage,"Normal sword attack damages the new sentinel through its real hitbox");
        firstHP.TakeDamage(1000);yield return null;Check(course.CurrentKills==1&&animation.State=="Death"&&!first.GetComponent<Collider2D>().enabled,"Death registers once, starts animation and removes the standing collider");yield return Shot("03-death-recoil");yield return new WaitForSeconds(.6f);Check(animation.visual.sprite==animation.frames[11],"Death advances to the collapsed frame");yield return Shot("04-death-collapse");yield return new WaitForSeconds(1);Check(!first,"Dead sentinel disappears after its death sequence");
        Move(40);yield return null;Check(course.TakeHook()&&equipment.hasGrappleHook&&abilities.HeavyUnlocked,"Actual practice stand grants hook and cleave locally");
        Check(AramaProgress.Has(AramaProgress.Hook)&&AramaProgress.Has(AramaProgress.CleaveRune),"Learned training equipment is stored in the shared profile");
        Move(40);yield return new WaitForSeconds(.3f);Check(control.TryJump(),"Actual jump begins the approach to the hook launch ledge");
        float launchUntil=Time.time+1.2f;while(body.position.x<44&&Time.time<launchUntil){body.velocity=new Vector2(5,body.velocity.y);yield return new WaitForFixedUpdate();}body.velocity=new Vector2(0,body.velocity.y);yield return new WaitForSeconds(.4f);
        Check(body.position.x>=44&&body.position.y>3,"Normal jump and horizontal movement reach the launch ledge without teleporting");
        Check(grapple.TryStartGrapple(new Vector2(52,6.5f)),"New ring can be targeted by the actual hook from the launch ledge");
        yield return new WaitForSeconds(.35f);Check(course.UsedHook&&body.position.x>47,"Actual hook pulls the player across the first half of the gap");yield return Shot("05-hook-crossing");
        timeout=Time.time+2;while(grapple.IsGrappling&&Time.time<timeout)yield return null;Check(!grapple.IsGrappling,"Hook releases safely near the ring");
        // Continue rightward in physics, as the ordinary controller does on D.
        timeout=Time.time+2;while(body.position.x<59&&Time.time<timeout){body.velocity=new Vector2(5,body.velocity.y);yield return new WaitForFixedUpdate();}
        yield return new WaitForSeconds(.4f);Check(course.CrossedGap&&body.position.x>=59&&body.position.y>-1,"Actual hook and continued horizontal motion reach the far bank");
        Move(62);yield return null;Move(52,-7);yield return null;Check(course.Falls==1&&Vector2.Distance(body.position,new Vector2(60,1.33f))<1,"Falling restores the far-bank checkpoint instead of softlocking the course");
        Move(64);yield return null;Check(course.Rest()&&abilities.HealUnlocked&&hp.CurrentHealth==hp.MaxHealth,"Training lantern heals and unlocks local restoration");
        hp.CanTakeDamage=true;hp.TakeDamage(3);Check(abilities.TryHeal(),"Practice healing can actually be cast");yield return new WaitForSeconds(.9f);Check(hp.CurrentHealth==hp.MaxHealth-1,"Practice restoration heals exactly two health");hp.CanTakeDamage=false;
        Move(68.4f);equipment.TryEquip(PlayerEquipment.EquippedItem.Sword);yield return new WaitForSeconds(.3f);Check(abilities.TryHeavy(),"Practice cleave is usable on the final courtyard floor");yield return new WaitForSeconds(.6f);
        Check(FindObjectsOfType<TechniqueBramble>().All(b=>b.Broken),"Actual heavy strike opens the dry bramble training passage");float beforeOptionalMax=hp.MaxHealth;foreach(var enemy in FindObjectsOfType<EnemyAI>())enemy.GetComponent<Health>().TakeDamage(1000);yield return null;Check(course.CurrentKills==course.RequiredKills&&course.ObjectiveCompleted,"Five core deaths and a crossing complete the course; optional kills are separate");
        Check(course.OptionalKills==2&&hp.MaxHealth==beforeOptionalMax+2,"Optional upper-ruins victories grant a real session-only health reward");yield return new WaitForSeconds(2);Check(SceneManager.GetActiveScene().name=="Traning","Completion keeps the player in the courtyard until they choose to leave");
        Move(101);yield return new WaitForSeconds(.3f);yield return Shot("06-exit-ready");
        foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English}){GameSettings.PreviewLanguage(language);foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1280,960)}){
#if UNITY_EDITOR
            Type.GetType("AternaUIReview, Assembly-CSharp-Editor").GetMethod("SetSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{size.x,size.y});
#else
            Screen.SetResolution(size.x,size.y,false);
#endif
            yield return new WaitForSecondsRealtime(.3f);Canvas.ForceUpdateCanvases();var texts=FindObjectsOfType<TMP_Text>().Where(t=>t.GetComponentInParent<Canvas>()&&t.transform.root.name=="Training course guidance").ToArray();foreach(var t in texts)t.ForceMeshUpdate();Check(texts.Length==2&&texts.All(t=>!t.isTextOverflowing),"Course UI fits "+language+" "+size);yield return Shot("ui-"+language+"-"+size.x);
        }}
        var inventory=player.GetComponent<InventoryUI>();inventory.Open();Check(!course.TryLeave()&&!course.TakeHook()&&!course.Rest(),"Paused inventory cannot trigger course interactions");
        foreach(var language in new[]{GameLanguage.Russian,GameLanguage.English}){GameSettings.PreviewLanguage(language);yield return null;Canvas.ForceUpdateCanvases();var labels=inventory.Panel.GetComponentsInChildren<TMP_Text>();foreach(var label in labels)label.ForceMeshUpdate();Check(labels.All(t=>!t.isTextOverflowing),"Practice inventory and session-only footer fit "+language+" at 4:3");}
        inventory.Close();
        Check(!AramaProgress.Completed&&AramaProgress.Has(LanternKeeper.Helped),"Training skills persist without falsely completing Arama");
        Check(course.TryLeave(),"Exit accepts E-equivalent interaction after the course");yield return null;Check(SceneManager.GetActiveScene().name=="Map"&&CampaignProgress.TrainingCompleted,"Course exit loads the real map with completion saved");save=PlayerPrefs.GetString(AramaProgress.SaveKey);
        SceneManager.LoadScene("Traning");yield return new WaitForSeconds(.7f);var fresh=GameObject.FindGameObjectWithTag("Player");fresh.GetComponent<Health>().TakeDamage(1000);yield return new WaitForSecondsRealtime(1.1f);
        Check(Time.timeScale==0&&FindObjectOfType<GameOverMenu>(),"Player death still opens a usable restart screen");FindObjectOfType<GameOverMenu>().RestartGame();yield return new WaitForSeconds(.7f);
        Check(FindObjectOfType<TrainingManager>().CurrentKills==0&&GameObject.FindGameObjectWithTag("Player").GetComponent<PlayerEquipment>().hasGrappleHook,"Restart resets course opponents and keeps earned equipment");
        Check(PlayerPrefs.GetString(AramaProgress.SaveKey)==save,"Death and restart preserve earned campaign progress");
    }
}
#endif
