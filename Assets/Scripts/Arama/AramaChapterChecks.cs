#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using Aterna.Arama;

public sealed class AramaChapterChecks:MonoBehaviour
{
    string batavaOriginal;bool hadBatava;
    readonly List<string> results=new List<string>();
    string Dir=>Path.GetFullPath("docs/arama-full-chapter-2026-11-25/"+(Application.isEditor?"editor":"windows"))+"/";
    bool existed,restored;string save;GameLanguage language;GameObject player;PlayerController control;Rigidbody2D body;Health hp;AramaFinalBoss boss;AramaEndUI ui;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Bootstrap(){if(Environment.GetCommandLineArgs().Contains("-aramaChapterQA"))new GameObject("Arama full chapter verification").AddComponent<AramaChapterChecks>();}
    void Check(bool ok,string label){results.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines(Dir+"progress.txt",results);if(!ok)throw new Exception(label+" at "+(body?body.position.ToString():"unbound"));}
    void Restore(){if(restored)return;restored=true;if(hadBatava)PlayerPrefs.SetString(Aterna.Batava.BatavaProgress.Key,batavaOriginal);else PlayerPrefs.DeleteKey(Aterna.Batava.BatavaProgress.Key);Aterna.Batava.BatavaProgress.Reload();if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,save);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;}
    void OnDestroy(){Restore();}void OnApplicationQuit(){Restore();}
    void Bind(){player=GameObject.FindGameObjectWithTag("Player");control=player.GetComponent<PlayerController>();control.enabled=false;body=player.GetComponent<Rigidbody2D>();hp=player.GetComponent<Health>();hp.CanTakeDamage=false;boss=FindObjectOfType<AramaFinalBoss>();ui=FindObjectOfType<AramaEndUI>();}
    void Move(float x,float y=-3.07f){body.velocity=Vector2.zero;body.position=new Vector2(x,y);player.transform.position=body.position;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForEndOfFrame();}
    static void Size(int w,int h){
#if UNITY_EDITOR
        Type.GetType("AternaUIReview, Assembly-CSharp-Editor").GetMethod("SetSize",BindingFlags.NonPublic|BindingFlags.Static).Invoke(null,new object[]{w,h});
#else
        Screen.SetResolution(w,h,false);
#endif
    }
    IEnumerator Start(){DontDestroyOnLoad(gameObject);hadBatava=PlayerPrefs.HasKey(Aterna.Batava.BatavaProgress.Key);batavaOriginal=PlayerPrefs.GetString(Aterna.Batava.BatavaProgress.Key);PlayerPrefs.DeleteKey(Aterna.Batava.BatavaProgress.Key);Aterna.Batava.BatavaProgress.Reload();Directory.CreateDirectory(Dir);Application.runInBackground=true;existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);save=PlayerPrefs.GetString(AramaProgress.SaveKey);language=GameSettings.RuntimeLanguage;var stack=new Stack<IEnumerator>();stack.Push(Run());while(stack.Count>0){object value;try{if(!stack.Peek().MoveNext()){stack.Pop();continue;}value=stack.Peek().Current;}catch(Exception e){results.Add("FAIL "+e);break;}if(value is IEnumerator nested&&!(value is CustomYieldInstruction)){stack.Push(nested);continue;}yield return value;}Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
    UnityEditor.EditorApplication.isPlaying=false;
#else
    Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    IEnumerator Leap(float x){Check(control.IsGrounded,"Physical staircase jump begins grounded toward "+x);Check(control.TryJump(),"Ordinary jump accepted toward "+x);float deadline=Time.time+1.5f;while(Mathf.Abs(body.position.x-x)>.15f&&Time.time<deadline){body.velocity=new Vector2(Mathf.Sign(x-body.position.x)*5,body.velocity.y);yield return new WaitForFixedUpdate();}body.velocity=new Vector2(0,body.velocity.y);yield return new WaitForSeconds(1.2f);Check(control.IsGrounded,"Physical staircase jump lands toward "+x);}
    IEnumerator Run()
    {
        PlayerPrefs.SetString(AramaProgress.SaveKey,"{\"version\":3,\"bossDefeated\":true,\"completed\":true,\"checkpoint\":3,\"checkpointKey\":\"bridge\",\"items\":[\"arama.grapple\",\"arama.regent-seal\"],\"rooms\":[]}");AramaProgress.Reload();
        Check(AramaProgress.BossDefeated&&!AramaProgress.FinalBossDefeated&&!AramaProgress.Completed,"Legacy exit completion migrates to miniboss victory without skipping final boss");
        Check(AramaProgress.Has(AramaProgress.Hook)&&AramaProgress.Has(AramaProgress.Seal)&&AramaProgress.CheckpointKey=="bridge"&&AramaProgress.Experience==25,"Migration preserves items, checkpoint and grants earned miniboss mastery");
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.8f);Bind();Size(1920,1080);yield return new WaitForSecondsRealtime(.3f);
        Check(boss&&ui.finalBoss==boss&&boss.poses.Length==6,"Separate final boss has six imported poses and a connected HUD");
        Check(!FindObjectsOfType<AramaExit>().Any(e=>e.transform.position.x<300),"Former x249 exit is disabled in the authored scene");
        Check(FindObjectsOfType<AramaExit>(true).Length==1,"Only the true ending owns an exit component, including inactive objects");
        Move(249);yield return new WaitForSeconds(.3f);Check(!AramaProgress.Complete()&&!ui.IsOpen,"Miniboss victory cannot complete the chapter at the old arch");yield return Shot("old-arch-now-continuation");
        Move(345);yield return new WaitForSeconds(.2f);Check(!boss.IsEngaged&&!boss.GetComponent<Health>().CanTakeDamage,"Final boss refuses combat before all three nodes are cleansed");
        var gate=FindObjectsOfType<AramaChapterGate>().First(g=>!g.afterFinalBoss);Check(gate.GetComponent<Collider2D>().enabled,"Three-node gate blocks entry before the objective");
        var passage=FindObjectsOfType<RootPassage>().First(p=>p.name=="Eastern living root passage");Move(257);yield return new WaitForSeconds(.3f);Check(player.GetComponent<AramaRootStep>().TryStep(passage)&&body.position.x>261,"Earned Rootstep crosses the new eastern seal without teleporting into geometry");
        var node=FindObjectsOfType<AramaRootNode>().First(n=>n.nodeId=="west");Move(276);yield return new WaitForSeconds(.3f);Check(!node.TryCleanse(),"A living node guardian cannot be bypassed with E");
        var source=node.guardian.GetComponent<AramaExperienceSource>();string sourceId=source.stableId;int xp=AramaProgress.Experience;node.guardian.TakeDamage(10000);yield return new WaitForSeconds(.6f);
        Check(AramaProgress.Experience==xp+15&&!AramaProgress.AwardExperience(sourceId,15),"Actual guardian death awards persistent XP once and rejects duplicate farming");
        Time.timeScale=0;Check(!node.TryCleanse(),"Pause prevents cleansing");Time.timeScale=1;Move(280);Check(!node.TryCleanse(),"Node interaction rejects a distant player");Move(276);yield return new WaitForSeconds(.2f);Check(node.TryCleanse()&&AramaProgress.CleansedNodes==1&&!node.TryCleanse(),"Nearby defeated node cleanses once and saves its seal");yield return Shot("first-node-cleansed");
        Move(286.5f);yield return new WaitForSeconds(.4f);yield return Leap(289);yield return Leap(292.5f);yield return Leap(296);
        Check(body.position.y>0&&Mathf.Abs(body.position.x-298)<2.8f&&!AramaProgress.DoubleJumpUnlocked,"Upper node is reachable before the final movement reward");
        node=FindObjectsOfType<AramaRootNode>().First(n=>n.nodeId=="crown");Check(!node.TryCleanse(),"Upper guardian also protects its objective");node.guardian.TakeDamage(10000);yield return new WaitForSeconds(.6f);Check(node.TryCleanse(),"Upper branch node cleanses after a real staircase route");yield return Shot("upper-node-route");
        Check(AramaProgress.MasteryLevel==3&&AramaProgress.DashUnlocked,"Compulsory guardian victories unlock dash and improved healing without farming");
        node=FindObjectsOfType<AramaRootNode>().First(n=>n.nodeId=="heart");Move(320);yield return new WaitForSeconds(.3f);node.guardian.TakeDamage(10000);yield return new WaitForSeconds(.6f);Check(node.TryCleanse()&&AramaProgress.CleansedNodes==3,"All three objective seals persist");yield return null;Check(!gate.GetComponent<Collider2D>().enabled,"Third node opens the final-boss gate");
        Move(334);yield return new WaitForSeconds(.4f);Check(AramaProgress.CheckpointKey=="forest-heart","New pre-boss lantern saves a stable checkpoint");
        AramaProgress.Collect(LanternKeeper.Helped);hp.CanTakeDamage=true;hp.ResetToFull();hp.TakeDamage(4);var ability=player.GetComponent<PlayerAbilities>();ability.RefillFocus();Check(ability.TryHeal(),"Mastery healing begins through the learned Q cast");yield return new WaitForSeconds(.9f);Check(hp.CurrentHealth==9,"Mastery III makes learned healing restore three HP");hp.CanTakeDamage=false;
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.8f);Bind();Check(AramaProgress.CleansedNodes==3&&FindObjectsOfType<AramaRootNode>().All(n=>!n.guardian||!n.guardian.gameObject.activeSelf),"Reload preserves cleansed nodes and does not resurrect their guardians");Check(Mathf.Abs(body.position.x-334)<1,"Reload returns to the new pre-boss lantern");
        var mastery=player.GetComponent<AramaMastery>();Move(257);player.transform.localScale=new Vector3(Mathf.Abs(player.transform.localScale.x),player.transform.localScale.y,1);yield return new WaitForSeconds(.3f);Check(mastery.TryDash(),"Unlocked dash starts through the real controller");yield return new WaitForSeconds(.3f);Check(body.position.x<259,"Dash respects the solid root seal instead of clipping through it");Time.timeScale=0;Check(!mastery.TryDash(),"Dash cannot be used on pause");Time.timeScale=1;
        Move(346);yield return new WaitForSeconds(1);Check(boss.IsEngaged&&ui.GetComponent<BossHealthView>().Visible,"Final arena starts the separate Mother encounter");var camera=Camera.main;var view=camera.WorldToViewportPoint(boss.visual.bounds.max);Check(view.x<1&&camera.WorldToViewportPoint(player.transform.position).x>0,"Arena framing keeps the boss and player inside the viewport");yield return Shot("mother-first-phase");
        Check(Aterna.Audio.AternaAudio.Instance.MusicName=="Boss","Final encounter switches exploration music to the boss score");
        Size(1280,960);yield return new WaitForSecondsRealtime(.8f);Check(camera.WorldToViewportPoint(boss.visual.bounds.max).x<1&&camera.WorldToViewportPoint(player.transform.position).x>0,"Arena framing also fits the player and Mother at 4:3");yield return Shot("mother-4x3");Size(1920,1080);yield return new WaitForSecondsRealtime(.3f);
        Move(357.6f);yield return new WaitForSeconds(.2f);float swordBefore=boss.GetComponent<Health>().CurrentHealth;typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(player.GetComponent<PlayerCombat>(),null);yield return new WaitForSeconds(.35f);Check(boss.GetComponent<Health>().CurrentHealth<swordBefore,"Normal sword reaches the Mother from outside her contact hurtbox");Move(346);
        yield return new WaitForSeconds(11);Check(boss.AttacksPerformed>=3,"Mother executes wave, seed fan and fixed-target blossom rain");
        hp.ResetToFull();hp.CanTakeDamage=true;var probe=new GameObject("QA actual mother projectile");probe.transform.position=body.position+Vector2.right*2;probe.AddComponent<AramaFinalShot>().Launch(boss,boss.seedSprite,Vector2.left*7,2);yield return new WaitForSeconds(.45f);Check(hp.CurrentHealth==8,"Mother projectile hits real player collider for two HP instead of an instant kill");hp.CanTakeDamage=false;
        var bossHp=boss.GetComponent<Health>();bossHp.TakeDamage((bossHp.CurrentHealth-bossHp.MaxHealth*.5f)/bossHp.IncomingDamageScale);yield return null;Check(boss.Phase==2,"Mother enters the second phase at reduced HP");yield return Shot("mother-second-phase");bossHp.TakeDamage((bossHp.CurrentHealth-bossHp.MaxHealth*.2f)/bossHp.IncomingDamageScale);yield return null;Check(boss.Phase==3,"Mother enters her last stand at quarter HP");
        Move(337);yield return new WaitForSeconds(.3f);Check(!boss.IsEngaged&&bossHp.CurrentHealth==bossHp.MaxHealth&&FindObjectsOfType<AramaFinalShot>().Length==0,"Retreat resets final boss health and removes all owned attacks");
        Move(346);yield return new WaitForSeconds(.2f);bossHp.TakeDamage(10000);yield return new WaitForSeconds(.1f);Check(boss.IsDefeated&&AramaProgress.FinalBossDefeated&&!AramaProgress.Completed&&!boss.GetComponent<Collider2D>().enabled,"Final victory saves immediately, removes hurtbox and does not skip the ending");yield return Shot("mother-death");Move(386);yield return new WaitForSeconds(.15f);FindObjectsOfType<AramaExit>().Single().Complete();Check(!ui.IsOpen&&!AramaProgress.Completed,"True exit waits for the death animation before opening the epilogue");Move(346);yield return new WaitForSeconds(2.7f);Check(boss.DeathFinished&&!boss.visual.enabled&&AramaProgress.DoubleJumpUnlocked,"Final death fades completely and unlocks Sprout");yield return Shot("mother-gone-sprout-reward");
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.8f);Bind();Check(boss.IsDefeated&&boss.DeathFinished&&!boss.visual.enabled,"Saved final victory cannot resurrect a standing boss silhouette");
        control.enabled=true;Move(334);yield return new WaitForSeconds(.4f);Check(control.TryJump(),"Sprout test begins with an ordinary grounded jump");yield return new WaitForSeconds(.2f);Check(control.TryJump(),"Final reward enables one genuine midair jump");yield return new WaitForSeconds(.15f);Check(!control.TryJump(),"Sprout cannot create unlimited midair jumps");yield return new WaitForSeconds(1.5f);Check(control.IsGrounded&&control.TryJump(),"Landing restores the jump cycle");yield return new WaitForSeconds(1.5f);control.enabled=false;
        control.enabled=true;Move(382);yield return new WaitForSeconds(.4f);Check(control.TryJump(),"Dawn secret begins with the ordinary first jump");yield return new WaitForSeconds(.45f);Check(control.TryJump(),"Sprout supplies the extra height for the optional Dawn ledge");yield return new WaitForSeconds(1.4f);Check(control.IsGrounded&&body.position.y>.8f&&AramaProgress.Has(AramaDawnMemory.Item),"Real double jump reaches and collects the new post-boss secret");yield return Shot("sprout-dawn-secret");control.enabled=false;
        var inventory=player.GetComponent<InventoryUI>();Check(inventory.Open()&&inventory.SelectEntry("sprout"),"New movement reward is accessible in the paged inventory");yield return new WaitForEndOfFrame();Check(inventory.Panel.GetComponentsInChildren<TMP_Text>().Any(t=>t.text.Contains("Росток")||t.text.Contains("Sprout")),"Inventory renders the selected skill beyond the first three cards");yield return Shot("mastery-inventory");inventory.Close();
        var map=player.GetComponent<RootwaysMap>();Check(map.Open(),"Extended chapter map opens");yield return Shot("full-chapter-map");map.Close();
        Move(386);yield return new WaitForSeconds(.3f);var exit=FindObjectsOfType<AramaExit>().Single();Check(exit.hint.activeSelf,"True exit prompt appears only beyond the defeated final boss");exit.Complete();yield return null;Check(ui.IsOpen&&AramaProgress.Completed&&Time.timeScale==0,"Dawn Arch records the true completed chapter");
        foreach(var lang in new[]{GameLanguage.Russian,GameLanguage.English}){GameSettings.PreviewLanguage(lang);yield return null;foreach(var text in ui.panel.GetComponentsInChildren<TMP_Text>()){text.ForceMeshUpdate();Check(!text.isTextOverflowing,"Final epilogue text fits in "+lang+": "+text.name);}yield return Shot("final-epilogue-"+lang);}
        ui.ContinueExploring();yield return null;Check(AramaProgress.Completed&&Time.timeScale==1,"Exploration remains possible after the true ending");exit.Complete();yield return null;ui.Primary();yield return new WaitForSecondsRealtime(.8f);Check(SceneManager.GetActiveScene().name=="Map"&&AramaProgress.Completed,"Only the final chapter ending returns to the world map as complete");
    }
}
#endif

