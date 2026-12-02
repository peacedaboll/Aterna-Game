#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using TMPro;
using Aterna.Arama;
using Aterna.Batava;

// Audit instrumentation only. No scene authoring or gameplay changes.
[InitializeOnLoad]
public static class CampaignAudit20261130
{
    static CampaignAudit20261130(){EditorApplication.update+=Tick;EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("CampaignAudit1130",false)){SessionState.SetBool("CampaignAudit1130",false);new GameObject("Temporary campaign audit").AddComponent<CampaignAuditProbe1130>();}};File.WriteAllText("Temp/campaign-audit-1130.version","1");}
    static void Tick(){if(EditorApplication.isCompiling||EditorApplication.isUpdating)return;if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<CampaignAuditProbe1130>())EditorApplication.QueuePlayerLoopUpdate();if(EditorApplication.isPlayingOrWillChangePlaymode||!File.Exists("Temp/campaign-audit-1130.request"))return;if(UnityEngine.SceneManagement.SceneManager.GetActiveScene().isDirty){File.WriteAllText("Temp/campaign-audit-1130.error","Active scene has unsaved changes; audit not started");return;}SessionState.SetString("Audit1130.Mode",File.ReadAllText("Temp/campaign-audit-1130.request").Trim());File.Delete("Temp/campaign-audit-1130.request");SessionState.SetBool("CampaignAudit1130",true);EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")).Focus();EditorApplication.isPlaying=true;}
}
public sealed class CampaignAuditProbe1130:MonoBehaviour
{
    const string Dir="docs/audit-2026-11-30/";readonly Dictionary<string,string> saved=new Dictionary<string,string>();readonly List<string> notes=new List<string>(),errors=new List<string>(),layout=new List<string>();
    bool restored,hadTraining;int training;string journal;GameObject p;Rigidbody2D body;Health hp;PlayerController control;
    [Serializable]class Backup{public string[] keys,values;public bool[] existed;public bool hadTraining;public int training;}
    string Prefix=>SessionState.GetString("Audit1130.Mode","")=="run"?"":SessionState.GetString("Audit1130.Mode","")+"-";
    void Note(string s){notes.Add(s);File.WriteAllLines(Dir+Prefix+"observations.txt",notes);}
    void Log(string s,string stack,LogType type){if(type==LogType.Exception||type==LogType.Error)errors.Add(type+" "+s+"\n"+stack);}
    void Fresh(bool vesper=false){CampaignReset.ClearProgress();if(vesper){BatavaProgress.Current.vesperSpared=true;BatavaProgress.Save();CharacterSelection.SelectVesper();}else CharacterSelection.SelectWanderer();}
    void Restore(){if(restored)return;restored=true;foreach(var kv in saved)if(kv.Value==null)PlayerPrefs.DeleteKey(kv.Key);else PlayerPrefs.SetString(kv.Key,kv.Value);if(hadTraining)PlayerPrefs.SetInt(CampaignProgress.TrainingKey,training);else PlayerPrefs.DeleteKey(CampaignProgress.TrainingKey);PlayerPrefs.Save();AramaProgress.Reload();BatavaProgress.Reload();ClockProgress.Reload();CampaignSaveJournal.OverridePath=journal;Time.timeScale=1;Application.logMessageReceived-=Log;}
    void OnDestroy(){Restore();}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir+"screens");
        foreach(var key in new[]{AramaProgress.SaveKey,BatavaProgress.Key,ClockProgress.Key,ClockProgress.FinalKey,CharacterSelection.Key})saved[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetString(key):null;
        hadTraining=PlayerPrefs.HasKey(CampaignProgress.TrainingKey);training=PlayerPrefs.GetInt(CampaignProgress.TrainingKey);journal=CampaignSaveJournal.OverridePath;
        File.WriteAllText("Temp/game-audit-1130-profile.json",JsonUtility.ToJson(new Backup{keys=saved.Keys.ToArray(),values=saved.Values.ToArray(),existed=saved.Values.Select(v=>v!=null).ToArray(),hadTraining=hadTraining,training=training}));CampaignSaveJournal.OverridePath=Path.GetFullPath("Temp/game-audit-1130-journal.json");Application.logMessageReceived+=Log;
        var stack=new Stack<IEnumerator>();stack.Push(SessionState.GetString("Audit1130.Mode","")=="motion"?MotionOnly():SessionState.GetString("Audit1130.Mode","")=="metrics"?MetricsOnly():Run());while(stack.Count>0){object value=null;bool more=false;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){Note("AUDIT ERROR "+e);stack.Clear();break;}if(!more){stack.Pop();continue;}if(value is IEnumerator nested&&!(value is CustomYieldInstruction))stack.Push(nested);else yield return value;}
        Restore();Note("PROFILE EXACT RESTORE="+saved.All(k=>k.Value==null?!PlayerPrefs.HasKey(k.Key):PlayerPrefs.GetString(k.Key)==k.Value)+" training="+(hadTraining==PlayerPrefs.HasKey(CampaignProgress.TrainingKey)&&(!hadTraining||training==PlayerPrefs.GetInt(CampaignProgress.TrainingKey))));File.WriteAllLines(Dir+Prefix+"runtime-errors.txt",errors);File.WriteAllLines(Dir+Prefix+"scene-layout.tsv",layout);SceneManager.LoadScene("Menu");yield return null;File.WriteAllText(Dir+Prefix+"audit-finished.txt","Inspection completed; original profile restored");EditorApplication.isPlaying=false;
    }
    IEnumerator Load(string scene){Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;yield return new WaitForSeconds(.25f);p=GameObject.FindGameObjectWithTag("Player");if(p){body=p.GetComponent<Rigidbody2D>();hp=p.GetComponent<Health>();control=p.GetComponent<PlayerController>();hp.CanTakeDamage=false;}}
    void Move(float x,float y=1.33f){body.position=new Vector2(x,y);p.transform.position=body.position;body.velocity=Vector2.zero;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){yield return new WaitForSecondsRealtime(.65f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Dir+"screens/"+name+".png");yield return new WaitForSecondsRealtime(.1f);}
    bool Boss(Health h)=>h.GetComponent<AramaBoss>()||h.GetComponent<AramaFinalBoss>()||h.GetComponent<BatavaBoss>()||h.GetComponent<SluiceWarden>()||h.GetComponent<VesperEncounter>()||h.GetComponent<ClockBoss>();
    void SurveyInventory()
    {
        string scene=SceneManager.GetActiveScene().name;var solids=FindObjectsOfType<Collider2D>().Where(c=>c.gameObject.layer==3&&!c.isTrigger&&c.bounds.size.y<10).ToArray();if(solids.Length>0){float min=solids.Min(c=>c.bounds.min.x),max=solids.Max(c=>c.bounds.max.x);Note("SPAN "+scene+" min="+min+" max="+max+" walkSpeed="+new SerializedObject(control).FindProperty("moveSpeed").floatValue+" theoretical-straight-seconds="+((max-min)/new SerializedObject(control).FindProperty("moveSpeed").floatValue).ToString("F1"));}
        foreach(var h in FindObjectsOfType<Health>())if(!h.CompareTag("Player")){layout.Add(scene+"\t"+h.name+"\t"+h.transform.position+"\tHP="+h.MaxHealth+"\tboss="+Boss(h));if(Boss(h))Note("BOSS "+scene+" "+h.name+" hp="+h.MaxHealth+" armor="+h.IncomingDamageScale+" first-vesper-hit="+(420*h.IncomingDamageScale).ToString("F0")+" eclipse="+(3000*h.IncomingDamageScale).ToString("F0"));}
        Note("POPULATION "+scene+" hostile-health="+FindObjectsOfType<Health>().Count(h=>!h.CompareTag("Player"))+" lanterns="+FindObjectsOfType<LanternRest>().Length+" sprite-renderers="+FindObjectsOfType<SpriteRenderer>().Length);
        foreach(var i in FindObjectsOfType<ClockInteraction>())layout.Add(scene+"\t"+i.kind+" "+i.key+"\t"+i.transform.position);
        foreach(var b in FindObjectsOfType<BossArenaSeal>())b.enabled=false;
        foreach(var b in FindObjectsOfType<MonoBehaviour>())if(b is AramaBoss||b is AramaFinalBoss||b is BatavaBoss||b is SluiceWarden||b is VesperEncounter||b is ClockBoss)b.enabled=false;
    }
    IEnumerator Survey(string scene,Vector2[] points)
    {
        Fresh();if(scene=="ZeroHour"){PlayerPrefs.SetString(AramaProgress.SaveKey,JsonUtility.ToJson(new AramaProgress.Data{completed=true,finalBossDefeated=true}));AramaProgress.Reload();BatavaProgress.Current.completed=true;BatavaProgress.Save();ClockProgress.City.completed=true;ClockProgress.Save();}
        yield return Load(scene);SurveyInventory();foreach(var at in points){if(scene=="Arama"&&at.y< -8)p.GetComponent<AramaDepths>()?.Enter();Move(at.x,at.y);yield return Shot(scene+"-"+at.x+"-"+at.y);}
        var inventory=p.GetComponent<InventoryUI>();if(inventory&&inventory.Open()){yield return Shot(scene+"-inventory");inventory.Close();}
    }
    IEnumerator Run()
    {
        Fresh();yield return Load("Menu");Note("Fresh destination="+CharacterSelection.PlayDestination);yield return Shot("menu");yield return Load("ChoiseCharacter");yield return Shot("character-choice");yield return Load("Map");Note("Map training node="+(GameObject.Find("Training chapter")!=null));yield return Shot("map-fresh");
        yield return Survey("Traning",new[]{new Vector2(0,1.33f),new Vector2(24,1.33f),new Vector2(49,1.33f),new Vector2(75,1.33f),new Vector2(99,1.33f)});
        yield return Survey("Arama",new[]{new Vector2(5,1.33f),new Vector2(54,1.33f),new Vector2(96,1.33f),new Vector2(145,1.33f),new Vector2(192,1.33f),new Vector2(235,1.33f),new Vector2(285,1.33f),new Vector2(350,-3.07f),new Vector2(386,-3.07f),new Vector2(120,-12.67f),new Vector2(195,-12.67f)});
        yield return Survey("Batava",new[]{new Vector2(5,1.33f),new Vector2(35,1.33f),new Vector2(72,1.33f),new Vector2(105,1.33f),new Vector2(135,-4.67f),new Vector2(163,-4.67f),new Vector2(188,1.33f)});
        yield return Survey("CTown",new[]{new Vector2(0,1.33f),new Vector2(34,1.33f),new Vector2(55,12.33f),new Vector2(75,1.33f),new Vector2(99,8.53f),new Vector2(140,-6.67f),new Vector2(168,1.33f),new Vector2(196,1.33f),new Vector2(229,1.33f)});
        yield return Survey("ZeroHour",new[]{new Vector2(0,1.33f),new Vector2(66,1.33f),new Vector2(137,1.33f),new Vector2(202,1.33f),new Vector2(275,1.33f),new Vector2(317,1.33f)});
        yield return Secret();yield return Mobility(false);yield return Mobility(true);yield return DamageProbe();
    }
    IEnumerator Secret()
    {
        Fresh();BatavaProgress.Current.abbot=true;BatavaProgress.Current.vesperDoor=true;BatavaProgress.Save();yield return Load("Batava");var room=FindObjectOfType<VesperSanctum>();room.Enter();yield return Shot("vesper-before-trigger");var boss=FindObjectOfType<VesperEncounter>();Note("VESPER before approach state="+boss.State+" visible="+boss.art.enabled+" dialogue="+(GameObject.Find("Vesper dialogue")!=null));Move(35,-28.67f);yield return new WaitForSeconds(.05f);Note("VESPER triggered state="+boss.State+" locked="+control.IsControlLocked+" dialogue="+(GameObject.Find("Vesper dialogue")!=null));yield return Shot("vesper-entrance");yield return new WaitForSeconds(1.3f);Note("VESPER after intro state="+boss.State+" locked="+control.IsControlLocked+" dialogue="+(GameObject.Find("Vesper dialogue")!=null));
        boss.GetComponent<Health>().TryTakeDamage(100000);yield return Shot("vesper-mercy");var panel=GameObject.Find("Conversation");if(panel){var corners=new Vector3[4];panel.GetComponent<RectTransform>().GetWorldCorners(corners);Rect cover=new Rect(corners[0],corners[2]-corners[0]);var b=boss.art.bounds;var low=Camera.main.WorldToScreenPoint(b.min);var high=Camera.main.WorldToScreenPoint(b.max);Rect actor=new Rect(low,high-low);float overlap=Mathf.Max(0,Mathf.Min(cover.xMax,actor.xMax)-Mathf.Max(cover.xMin,actor.xMin))*Mathf.Max(0,Mathf.Min(cover.yMax,actor.yMax)-Mathf.Max(cover.yMin,actor.yMin));Note("VESPER MERCY actor="+actor+" panel="+cover+" coverage="+(overlap/Mathf.Max(1,actor.width*actor.height)).ToString("P1")+" frame="+boss.art.sprite.name);}
        boss.Resolve(true);yield return Shot("vesper-spare");
    }
    IEnumerator MetricsOnly(){foreach(var scene in new[]{"Traning","Arama","Batava","CTown","ZeroHour"}){Fresh();if(scene=="ZeroHour"){PlayerPrefs.SetString(AramaProgress.SaveKey,JsonUtility.ToJson(new AramaProgress.Data{completed=true,finalBossDefeated=true}));AramaProgress.Reload();BatavaProgress.Current.completed=true;BatavaProgress.Save();ClockProgress.City.completed=true;ClockProgress.Save();}yield return Load(scene);SurveyInventory();}}
    IEnumerator MotionOnly(){yield return Mobility(false,true);yield return Mobility(true,true);}
    IEnumerator Mobility(bool vesper,bool release=false)
    {
        Fresh(vesper);yield return Load("CTown");control.enabled=false;var guard=p.GetComponent<PlayerDefence>();guard.enabled=false;Camera.main.GetComponent<CameraFollow2D>().enabled=false;Camera.main.transform.position=new Vector3(-200,26,-10);
        var floor=new GameObject("Audit-only floor");floor.layer=3;floor.tag="Ground";floor.transform.position=new Vector3(-200,19.5f);floor.AddComponent<BoxCollider2D>().size=new Vector2(40,1);
        var wall=new GameObject("Audit-only wall");wall.layer=3;wall.tag="Ground";wall.transform.position=new Vector3(-198.8f,45);wall.AddComponent<BoxCollider2D>().size=new Vector2(.6f,50);
        float walk=new SerializedObject(control).FindProperty("moveSpeed").floatValue;Note("PHYSICS walk="+walk+" jump="+new SerializedObject(control).FindProperty("jumpForce").floatValue+" "+(vesper?"Vesper":"Heroine")+" gravityScale="+body.gravityScale+" gravity="+Physics2D.gravity);
        if(release)for(int j=0;j<2;j++){Move(-210,21.35f);yield return new WaitForSeconds(.2f);float startY=body.position.y;bool begun=control.TryJump();float peak=body.position.y,cutAt=Time.time+.06f,stopAt=Time.time+3;bool cut=false;while(Time.time<stopAt&&body.velocity.y>0){if(j==1&&!cut&&Time.time>=cutAt){body.velocity=new Vector2(body.velocity.x,body.velocity.y*.55f);cut=true;}peak=Mathf.Max(peak,body.position.y);yield return new WaitForFixedUpdate();}Note("NORMAL JUMP "+vesper+" tap="+(j==1)+" started="+begun+" rise="+(peak-startY).ToString("F2"));}
        Move(-199.91f,23);yield return new WaitForSeconds(.12f);float y0=body.position.y,max=y0;int jumps=0;float until=Time.time+3.2f,next=0,keyUpAt=0;bool cutPending=false;
        while(Time.time<until){if(!control.HasForcedMotion)body.velocity=new Vector2(walk,body.velocity.y);if(Time.time>next&&guard.TryWallJump()){jumps++;next=Time.time+.22f;keyUpAt=Time.time+.06f;cutPending=release;}if(cutPending&&Time.time>=keyUpAt){if(body.velocity.y>0)body.velocity=new Vector2(body.velocity.x,body.velocity.y*.55f);cutPending=false;}max=Mathf.Max(max,body.position.y);yield return new WaitForFixedUpdate();}
        Note("WALL "+(vesper?"Vesper":"Heroine")+" same-wall jumps="+jumps+" rise="+(max-y0).ToString("F2")+" over3.2s; simulated KeyUp cut="+release+"; public API, no teleport after start");
        if(vesper){Move(-210,23);yield return new WaitForSeconds(.2f);Vector2 anchor=body.position+Vector2.up*5;float start=body.position.y;bool cast=p.GetComponent<VesperPlayer>().TryShadowAnchor(anchor);float vy=body.velocity.y;max=body.position.y;until=Time.time+5;while(Time.time<until&&body.velocity.y>0){max=Mathf.Max(max,body.position.y);yield return new WaitForFixedUpdate();}Note("CHAIN cast="+cast+" launchVy="+vy+" anchor="+anchor.y+" peak="+max.ToString("F2")+" overshoot="+(max-anchor.y).ToString("F2")+" hasGrappleHook="+p.GetComponent<PlayerEquipment>().hasGrappleHook);}
    }
    IEnumerator DamageProbe()
    {
        Fresh(true);ClockProgress.City.dials.Add("market");ClockProgress.Save();yield return Load("CTown");Move(64);yield return new WaitForSeconds(.2f);var boss=FindObjectsOfType<ClockBoss>().First(b=>!b.widow);Move(boss.transform.position.x-1.6f);control.FaceDirection(1);float before=boss.GetComponent<Health>().CurrentHealth;p.GetComponent<PlayerCombat>().RequestAttack();yield return new WaitForSeconds(.4f);Note("REAL VESPER MELEE Marshal before="+before+" after="+boss.GetComponent<Health>().CurrentHealth+" finished="+boss.Finished);
        Fresh(true);ClockProgress.City.marshal=true;ClockProgress.City.dials.AddRange(new[]{"market","roof","crypt"});ClockProgress.Save();yield return Load("CTown");Move(180);yield return new WaitForSeconds(.2f);boss=FindObjectsOfType<ClockBoss>().First(b=>b.widow);Move(boss.transform.position.x-3);before=boss.GetComponent<Health>().CurrentHealth;bool used=p.GetComponent<VesperPlayer>().TryEclipse();yield return new WaitForSeconds(.8f);Note("REAL VESPER ECLIPSE Widow before="+before+" after="+boss.GetComponent<Health>().CurrentHealth+" cast="+used+" finished="+boss.Finished);yield return Shot("vesper-playable-widow");
    }
}
#endif
