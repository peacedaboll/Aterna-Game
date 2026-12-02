#if UNITY_EDITOR
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using Aterna.Arama;
using Aterna.Batava;
using TMPro;

public sealed class PolishChecks:MonoBehaviour
{
    const string Dir="docs/polish-2026-11-27/";
    readonly Dictionary<string,string> saved=new Dictionary<string,string>();readonly List<string> results=new List<string>();
    GameLanguage language;bool restored;GameObject player;Rigidbody2D body;Health hp;
    void Check(bool ok,string text){results.Add((ok?"PASS ":"FAIL ")+text);File.WriteAllLines(Dir+"progress.txt",results);if(!ok)throw new Exception(text);}
    void Restore(){if(restored)return;restored=true;foreach(var p in saved){if(p.Value==null)PlayerPrefs.DeleteKey(p.Key);else PlayerPrefs.SetString(p.Key,p.Value);}PlayerPrefs.Save();AramaProgress.Reload();BatavaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;}
    void OnDestroy(){Restore();}
    IEnumerator Start(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);language=GameSettings.RuntimeLanguage;foreach(var k in new[]{AramaProgress.SaveKey,BatavaProgress.Key,CharacterSelection.Key})saved[k]=PlayerPrefs.HasKey(k)?PlayerPrefs.GetString(k):null;var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){object next;try{if(!stack.Peek().MoveNext()){stack.Pop();continue;}next=stack.Peek().Current;}catch(Exception e){results.Add("FAIL "+e);break;}if(next is IEnumerator nested&&!(next is CustomYieldInstruction)){stack.Push(nested);continue;}yield return next;}Restore();File.WriteAllLines(Dir+SessionState.GetString("Polish.Mode","checks")+"-results.txt",results);EditorApplication.isPlaying=false;}
    IEnumerator Load(string scene){Time.timeScale=1;SceneManager.LoadScene(scene);yield return new WaitForSeconds(.8f);player=GameObject.FindGameObjectWithTag("Player");if(player){body=player.GetComponent<Rigidbody2D>();hp=player.GetComponent<Health>();}}
    void Move(float x,float floor){body.velocity=Vector2.zero;body.position=new Vector2(x,floor+1.33f);player.transform.position=body.position;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){yield return new WaitForSecondsRealtime(.2f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForEndOfFrame();}
    IEnumerator Run()
    {
        PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.DeleteKey(BatavaProgress.Key);AramaProgress.Reload();BatavaProgress.Reload();AramaProgress.Collect(AramaProgress.Hook);AramaProgress.Collect(AramaProgress.CleaveRune);AramaProgress.Collect(LanternKeeper.Helped);AramaProgress.DefeatBoss();foreach(var id in new[]{"west","crown","heart"})AramaProgress.CleanseNode(id);AramaProgress.DefeatFinalBoss();BatavaProgress.Current.ferryman=true;BatavaProgress.Current.valve=true;BatavaProgress.Current.spear=true;for(int i=0;i<3;i++)BatavaProgress.Ring(i);BatavaProgress.Save();
        if(SessionState.GetString("Polish.Mode","").StartsWith("visuals")){yield return Visuals();yield break;}
        if(SessionState.GetString("Polish.Mode","")=="route")
        {
            BatavaProgress.Current.abbot=true;BatavaProgress.Save();yield return Load("Batava");player.GetComponent<PlayerController>().enabled=false;hp.CanTakeDamage=false;Move(184.3f,0);yield return new WaitForSeconds(.2f);
            yield return SwimTo(new Vector2(184.3f,-2.5f));yield return SwimTo(new Vector2(188,-2.5f));Check(player.GetComponent<BatavaArms>().Swimming,"Dive crosses beneath the solid culvert roof");yield return Shot("route-under-roof");
            yield return SwimTo(new Vector2(191.4f,-2.5f));yield return SwimTo(new Vector2(191.4f,1.5f));yield return SwimTo(new Vector2(194.5f,1.5f));yield return new WaitForSeconds(.4f);Check(body.position.x>194&&player.GetComponent<PlayerController>().IsGrounded&&!player.GetComponent<BatavaArms>().Swimming,"Exit shaft reaches real dry ground without teleporting or passing through terrain");yield return Shot("route-exit");yield break;
        }
        if(SessionState.GetString("Polish.Mode","")=="manual")
        {
            yield return Load("Batava");Move(28,0);hp.TryTakeDamage(2);yield return new WaitForSeconds(1);File.WriteAllText("Temp/polish-manual.ready","Ready for actual keyboard input; original profile is restored on stop.");
            float until=Time.realtimeSinceStartup+180;while(File.Exists("Temp/polish-manual.ready")&&Time.realtimeSinceStartup<until){foreach(var key in new[]{KeyCode.Alpha4,KeyCode.Tab,KeyCode.R,KeyCode.Q,KeyCode.M,KeyCode.Escape,KeyCode.Space})if(Input.GetKeyDown(key)){yield return new WaitForEndOfFrame();File.AppendAllText(Dir+"manual-input.txt",key+" | inventory="+InventoryUI.IsOpen+" map="+BatavaWorld.MapOpen+" spear="+player.GetComponent<BatavaArms>().SpearHeld+" animation="+player.GetComponent<PlayerTechniqueVisual>().CurrentState+" focus="+player.GetComponent<PlayerAbilities>().Focus+" hp="+hp.CurrentHealth+"\n");}yield return null;}player.GetComponent<InventoryUI>().Close();yield break;
        }
        yield return Load("Batava");var control=player.GetComponent<PlayerController>();control.enabled=false;
        if(SessionState.GetString("Polish.Mode","").StartsWith("baseline"))
        {
            Move(151,-4);yield return new WaitForSeconds(.5f);hp.ResetToFull();float initial=hp.CurrentHealth;var boss=FindObjectsOfType<BatavaBoss>().Single(b=>b.abbot);if(SessionState.GetString("Polish.Mode","").EndsWith("-low"))boss.GetComponent<Health>().TakeDamage(300);yield return new WaitForSeconds(18);Check(boss.Attacks>=3,"Baseline samples at least three committed attacks");results.Add("OBSERVATION raised refuge HP "+initial+" -> "+hp.CurrentHealth+"; attacks="+boss.Attacks);if(SessionState.GetString("Polish.Mode","").Contains("fixed"))Check(hp.CurrentHealth<initial&&hp.CurrentHealth>0,"Later phase reaches a stationary camper without instant death");yield return Shot(SessionState.GetString("Polish.Mode","")+"-refuge");yield break;
        }
        Move(151,-4);yield return new WaitForSeconds(.5f);hp.ResetToFull();float before=hp.CurrentHealth;var abbot=FindObjectsOfType<BatavaBoss>().Single(b=>b.abbot);yield return new WaitForSeconds(18);Check(hp.CurrentHealth<before,"Abbot can threaten a stationary ranged camper on the raised refuge without the ordinary arena guard");Check(hp.CurrentHealth>0,"Raised-position punishment is bounded, not instant death");yield return Shot("abbot-health");
        hp.CanTakeDamage=false;Move(135,0);yield return new WaitForSeconds(.5f);Check(!abbot.Engaged,"Leaving arena resets boss and hides health");
        var inv=player.GetComponent<InventoryUI>();Check(inv.Open(),"Inventory opens");inv.SelectEntry("copperspear");Check(inv.EquipSelected(),"Spear equips from inventory");yield return Shot("inventory-equipment");inv.Close();
        Move(28,0);yield return new WaitForSeconds(.5f);var combat=player.GetComponent<PlayerCombat>();combat.RequestAttack();yield return new WaitForSeconds(.12f);Check(combat.IsAttacking,"Spear is still winding up at 0.12 seconds");yield return new WaitForSeconds(.17f);Check(!combat.IsAttacking&&combat.HasAttackPose,"Spear hit resolves in extended pose, then recovers");
        yield return new WaitForSeconds(.7f);var dummy=new GameObject("Heavy spear timing target");dummy.transform.position=player.transform.position+Vector3.right*1.5f;dummy.AddComponent<BoxCollider2D>();var dummyHP=dummy.AddComponent<Health>();yield return null;Check(player.GetComponent<PlayerAbilities>().TryHeavy(),"Heavy spear technique starts");yield return new WaitForSeconds(.12f);Check(player.GetComponent<PlayerTechniqueVisual>().CurrentState=="SpearHeavy"&&dummyHP.CurrentHealth==100,"Heavy spear has a distinct harmless windup");yield return new WaitForSeconds(.16f);Check(Mathf.Abs(dummyHP.CurrentHealth-(100-combat.Damage*1.5f))<.01f,"Heavy spear damage resolves at the extended thrust");Check(player.GetComponent<PlayerAbilities>().IsBusy,"Heavy spear keeps its recovery instead of snapping to idle");yield return new WaitForSeconds(.45f);Check(!player.GetComponent<PlayerAbilities>().IsBusy,"Heavy spear recovery ends");Destroy(dummy);
        BatavaProgress.Current.abbot=true;BatavaProgress.Save();Move(188,-2);yield return new WaitForSeconds(.4f);Check(player.GetComponent<BatavaArms>().Swimming&&body.gravityScale==0,"Dive takes ownership of underwater motion");control.ApplyBossKnockback(new Vector2(6,2),.5f);yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();Check(!player.GetComponent<BatavaArms>().Swimming&&body.velocity.x>4,"Water does not erase forced knockback");yield return new WaitForSeconds(.6f);Check(player.GetComponent<BatavaArms>().Swimming,"Swimming resumes after forced motion ends");Move(197,0);yield return new WaitForSeconds(.3f);Check(body.gravityScale>0&&!player.GetComponent<BatavaArms>().Swimming,"Leaving water restores gravity");
        Move(24,0);yield return new WaitForSeconds(.4f);hp.CanTakeDamage=true;hp.TryTakeDamage(2);float damaged=hp.CurrentHealth;var lantern=FindObjectsOfType<BatavaInteraction>().Single(i=>i.kind==BatavaInteraction.Kind.Lantern&&i.id==1);Check(lantern.Use(player),"Batava rest begins at safe lantern");Check(hp.CurrentHealth==damaged,"Rest does not heal instantly");yield return new WaitForSeconds(.2f);Move(24.5f,0);yield return new WaitForSeconds(.7f);Check(hp.CurrentHealth==damaged&&BatavaProgress.Current.checkpoint==0,"Movement interrupts rest without healing or saving");Move(24,0);yield return new WaitForSeconds(.3f);Check(lantern.Use(player),"Interrupted rest can be started again");yield return new WaitForSeconds(.9f);Check(hp.CurrentHealth==hp.MaxHealth&&BatavaProgress.Current.checkpoint==1,"Completed rest heals and saves checkpoint");
        yield return Shot("batava-hub");yield return Load("Arama");Move(346,-4.4f);hp.CanTakeDamage=false;yield return new WaitForSeconds(1);yield return Shot("arama-boss-health");Check(FindObjectsOfType<BossHealthView>().Count(v=>v.Visible)==0,"Defeated Arama bosses do not resurrect their HUD");
        results.Add("NOTE: staged regression checks, not a complete manual playthrough.");
    }
    IEnumerator View(string name,float x,float floor)
    {
        Move(x,floor);player.GetComponent<PlayerController>().enabled=false;hp.CanTakeDamage=false;yield return new WaitForSeconds(1);
        yield return Shot(SessionState.GetString("Polish.Mode","visuals")+"-"+name);
        Canvas.ForceUpdateCanvases();foreach(var t in FindObjectsOfType<TMP_Text>())if(t.GetComponentInParent<Canvas>()&&t.gameObject.activeInHierarchy){t.ForceMeshUpdate();Check(!t.isTextOverflowing,"Visible UI fits: "+name+" / "+t.name);}
    }
    IEnumerator SwimTo(Vector2 target)
    {
        float until=Time.time+5;while(Vector2.Distance(body.position,target)>.06f&&Time.time<until){body.MovePosition(Vector2.MoveTowards(body.position,target,4*Time.fixedDeltaTime));yield return new WaitForFixedUpdate();}
        Check(Vector2.Distance(body.position,target)<.15f,"Physics traversal reaches "+target+"; actual="+body.position);
    }
    IEnumerator Visuals()
    {
        bool english=SessionState.GetString("Polish.Mode","").EndsWith("en");GameSettings.PreviewLanguage(english?GameLanguage.English:GameLanguage.Russian);
        Type.GetType("AternaUIReview, Assembly-CSharp-Editor").GetMethod("SetSize",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Static).Invoke(null,new object[]{english?1280:1920,english?960:1080});yield return new WaitForSecondsRealtime(.4f);
        Check(Screen.width==(english?1280:1920)&&Screen.height==(english?960:1080),"Actual visual review viewport is "+Screen.width+"x"+Screen.height);
        BatavaProgress.Current.ferryman=false;BatavaProgress.Current.abbot=false;BatavaProgress.Save();yield return Load("Batava");yield return View("ferryman",64,0);Check(FindObjectsOfType<BossHealthView>().Count(v=>v.Visible)==1,"Ferryman uses exactly one shared health panel");
        BatavaProgress.Current.ferryman=true;BatavaProgress.Save();yield return Load("Batava");yield return View("abbot",148,-6);Check(FindObjectsOfType<BossHealthView>().Count(v=>v.Visible)==1,"Abbot uses exactly one shared health panel");
        Move(24,0);yield return new WaitForSeconds(.4f);var inventory=player.GetComponent<InventoryUI>();inventory.Open();inventory.SelectEntry("copperspear");yield return Shot(SessionState.GetString("Polish.Mode","")+"-inventory");Canvas.ForceUpdateCanvases();foreach(var t in inventory.Panel.GetComponentsInChildren<TMP_Text>()){t.ForceMeshUpdate();Check(!t.isTextOverflowing,"Inventory text fits: "+t.name);}inventory.SelectCategory(InventoryCatalog.Category.Abilities);yield return Shot(SessionState.GetString("Polish.Mode","")+"-abilities");inventory.Close();
        BatavaProgress.Current.abbot=true;BatavaProgress.Save();yield return View("dive-tunnel",188,-4);
        var aramaData=JsonUtility.FromJson<AramaProgress.Data>(PlayerPrefs.GetString(AramaProgress.SaveKey));aramaData.bossDefeated=false;aramaData.finalBossDefeated=false;PlayerPrefs.SetString(AramaProgress.SaveKey,JsonUtility.ToJson(aramaData));AramaProgress.Reload();yield return Load("Arama");yield return View("regent",191,-4.4f);Check(FindObjectsOfType<BossHealthView>().Count(v=>v.Visible)==1,"Regent uses exactly one shared health panel");
        AramaProgress.DefeatBoss();yield return Load("Arama");yield return View("mother",346,-4.4f);Check(FindObjectsOfType<BossHealthView>().Count(v=>v.Visible)==1,"Mother uses exactly one shared health panel");
        player.GetComponent<AramaDepths>().Enter();player.GetComponent<AramaTraversal>().SetCheckpoint(new Vector3(92,-12));Move(92,-13.3f);Camera.main.GetComponent<CameraFollow2D>().enabled=false;Camera.main.transform.position=new Vector3(92,-10,-10);yield return Shot(SessionState.GetString("Polish.Mode","")+"-depths");
        yield return Load("Map");yield return Shot(SessionState.GetString("Polish.Mode","")+"-map");yield return Load("CTown");Check(SceneManager.GetActiveScene().name=="CTown"&&FindObjectOfType<ClockWorld>(),"CTown loads the playable clock city");yield return Load("Traning");yield return Shot(SessionState.GetString("Polish.Mode","")+"-training");
    }
}
#endif
