#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Aterna.Arama;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif
public class RootwaysChecks:MonoBehaviour {
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Bootstrap(){if(Environment.GetCommandLineArgs().Contains("-rootwaysQA"))new GameObject("Rootways Windows verification").AddComponent<RootwaysChecks>();}
 List<string> results=new List<string>();string original;bool existed,restored;GameObject player;Rigidbody2D body;Health hp;PlayerController control;
 static string Dir=>Path.GetFullPath(Application.isEditor?"docs/rootways-2026-11-22/":"docs/rootways-2026-11-22/windows/")+Path.DirectorySeparatorChar;
 void Check(bool ok,string message){results.Add((ok?"PASS ":"FAIL ")+message);File.WriteAllLines(Dir+"progress.txt",results);if(!ok)throw new Exception(message+"; player="+(player?player.transform.position.ToString():"null"));}
 void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,original);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();Time.timeScale=1;}
 void OnDestroy(){Restore();}
 void Bind(){player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();hp=player.GetComponent<Health>();control=player.GetComponent<PlayerController>();control.enabled=false;}
 void Move(Vector2 p){body.velocity=Vector2.zero;body.position=p;player.transform.position=p;Physics2D.SyncTransforms();}
 void Attack(){typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(player.GetComponent<PlayerCombat>(),null);}
 IEnumerator Start(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);original=PlayerPrefs.GetString(AramaProgress.SaveKey);var run=Checks();while(true){object next;try{if(!run.MoveNext())break;next=run.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return next;}Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
EditorApplication.isPlaying=false;
#else
Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
}
 IEnumerator Checks(){
  PlayerPrefs.SetString(AramaProgress.SaveKey,"{\"version\":1,\"checkpoint\":3,\"items\":[\"arama.grapple\",\"arama.hunter-cache\"]}");AramaProgress.Reload();
  Check(AramaProgress.CheckpointKey=="bridge"&&!AramaProgress.RootStepUnlocked,"Version-one checkpoint migrates to stable bridge ID without granting Rootstep");
  SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.6f);Bind();
  Check(Mathf.Abs(body.position.x-132)<.1f,"Legacy save respawns at its original bridge lantern after new lanterns are added");
  var gates=FindObjectsOfType<RootPassage>().Where(g=>g.name!="Eastern living root passage").ToArray();Check(gates.Length==2&&FindObjectsOfType<RootGuard>().Count(g=>g.floorY< -8)==2&&FindObjectOfType<LanternKeeper>(),"Both sealed routes, two guards and the Lantern Keeper are installed");
  var step=player.GetComponent<AramaRootStep>();var entrance=gates.Single(g=>g.entersDepths);Move(new Vector2(219,-3.07f));Check(!step.TryStep(entrance),"Rootstep is locked before defeating the boss");
  hp.CanTakeDamage=false;Move(new Vector2(85,0));yield return new WaitForSeconds(1.8f);
  Check(Mathf.Abs(body.position.x-132)<.5f&&!player.GetComponent<AramaDepths>().IsInside,"A pre-boss ravine fall still returns to the old checkpoint instead of entering the underground roof");
  body.bodyType=RigidbodyType2D.Kinematic;Move(new Vector2(-100,20));var equip=player.GetComponent<PlayerEquipment>();equip.UnlockGrappleHook();
  var wall=new GameObject("QA solid wall");wall.layer=3;wall.transform.position=new Vector3(-97.5f,20);wall.AddComponent<BoxCollider2D>().size=new Vector2(.5f,6);var anchor=new GameObject("QA anchor");anchor.layer=7;anchor.transform.position=new Vector3(-95,20);anchor.AddComponent<CircleCollider2D>().isTrigger=true;Physics2D.SyncTransforms();
  Check(!player.GetComponent<PlayerGrapple>().TryStartGrapple(anchor.transform.position),"A solid wall blocks grappling to an anchor behind it");Destroy(wall);yield return null;Physics2D.SyncTransforms();
  Check(player.GetComponent<PlayerGrapple>().TryStartGrapple(anchor.transform.position),"The same anchor works when the obstruction is removed");player.GetComponent<PlayerGrapple>().StopGrapple();Destroy(anchor);
  equip.TryEquip(PlayerEquipment.EquippedItem.Sword);var combat=player.GetComponent<PlayerCombat>();var point=(Transform)typeof(PlayerCombat).GetField("attackPoint",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(combat);var enemy=Instantiate(FindObjectsOfType<AramaEnemy>().First(e=>e.kind==AramaEnemy.Kind.ThornCrawler).gameObject,point.position-Vector3.up*.4f,Quaternion.identity);enemy.GetComponent<AramaEnemy>().enabled=false;enemy.GetComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;Physics2D.SyncTransforms();float before=enemy.GetComponent<Health>().CurrentHealth;Attack();equip.TryEquip(PlayerEquipment.EquippedItem.GrappleHook);equip.TryEquip(PlayerEquipment.EquippedItem.Sword);yield return new WaitForSeconds(.3f);
  Check(enemy.GetComponent<Health>().CurrentHealth==before,"Switching away and back cancels the pending sword hit");Destroy(enemy);
  hp.CanTakeDamage=true;hp.ResetToFull();Check(hp.TryTakeDamage(1)&&!hp.TryTakeDamage(1)&&hp.CurrentHealth==9,"Global player grace blocks stacked same-frame damage");yield return new WaitForSeconds(.7f);Check(hp.TryTakeDamage(1)&&hp.CurrentHealth==8,"Damage works again when the shared grace expires");hp.CanTakeDamage=false;
  var keeper=FindObjectOfType<LanternKeeper>();Move(new Vector2(47,-3.07f));Check(keeper.Talk()&&AramaProgress.Has(LanternKeeper.Helped),"Keeper conversation records the meeting");yield return new WaitForSeconds(.5f);ScreenCapture.CaptureScreenshot(Dir+"keeper-dialogue.png");yield return new WaitForEndOfFrame();
  AramaProgress.DefeatBoss();yield return null;Check(AramaProgress.RootStepUnlocked,"Defeating the boss unlocks Rootstep persistently");Move(new Vector2(219,-2f));body.bodyType=RigidbodyType2D.Dynamic;yield return new WaitForSeconds(.5f);
  Check(step.TryStep(entrance),"Unlocked Rootstep traverses the marked eastern floor seal");yield return new WaitForSeconds(1.1f);
  Check(player.GetComponent<AramaDepths>().IsInside&&body.position.y<-9&&body.position.y>-12,"Player lands in the Rootwell with the underground fall boundary and camera region");
  ScreenCapture.CaptureScreenshot(Dir+"rootwell.png");yield return new WaitForEndOfFrame();
  // Traverse the authored route with real gravity/collisions, jumps, and actual sword attacks.
  // Invulnerability isolates traversal from combat balance; guard damage is tested separately below.
  equip.TryEquip(PlayerEquipment.EquippedItem.Sword);player.transform.localScale=new Vector3(-1,1,1);float deadline=Time.time+60;float trace=0;
  while(body.position.x>98&&Time.time<deadline){
   var bounds=player.GetComponent<Collider2D>().bounds;bool ahead=Physics2D.Raycast(new Vector2(bounds.min.x-.35f,bounds.min.y+.12f),Vector2.down,.65f,1<<3);
   bool wallAhead=Physics2D.Raycast(new Vector2(bounds.center.x,bounds.min.y+.25f),Vector2.left,bounds.extents.x+.3f,1<<3);
   if((!ahead||wallAhead)&&control.IsGrounded)control.TryJump();
   body.velocity=new Vector2(-5,body.velocity.y);
   if(Time.time>trace){trace=Time.time+2;File.AppendAllText(Dir+"route-motion.txt",Time.time.ToString("F1")+" "+body.position+" grounded="+control.IsGrounded+" jump="+wallAhead+"\n");}
   if(FindObjectsOfType<RootGuard>().Any(g=>Mathf.Abs(g.transform.position.x-body.position.x)<3)||FindObjectsOfType<AramaEnemy>().Any(e=>Mathf.Abs(e.transform.position.x-body.position.x)<2&&Mathf.Abs(e.transform.position.y-body.position.y)<2))Attack();
   yield return new WaitForFixedUpdate();
  }
  Check(body.position.x<=98&&body.position.y<-8,"Real physics route reaches the sanctuary through the halls, gaps and guard encounters");
  Check(AramaProgress.CheckpointKey=="sanctuary","New sanctuary lantern saves its stable ID");
  Check(keeper.transform.position.y<-8,"A helped Keeper relocates to the underground sanctuary after victory");ScreenCapture.CaptureScreenshot(Dir+"sanctuary.png");yield return new WaitForEndOfFrame();
  var areaMap=player.GetComponent<RootwaysMap>();Check(areaMap.Open()&&Time.timeScale==0&&AramaProgress.Visited("sanctuary"),"Area map records visited rooms and pauses safely");yield return null;ScreenCapture.CaptureScreenshot(Dir+"area-map.png");yield return new WaitForEndOfFrame();yield return null;areaMap.Close();Check(Time.timeScale==1&&!RootwaysMap.IsOpen,"Closing the area map restores gameplay");
  deadline=Time.time+15;
  while(body.position.x>60&&Time.time<deadline){var b=player.GetComponent<Collider2D>().bounds;bool floor=Physics2D.Raycast(new Vector2(b.min.x-.35f,b.min.y+.12f),Vector2.down,.65f,1<<3);bool wallAhead=Physics2D.Raycast(new Vector2(b.center.x,b.min.y+.25f),Vector2.left,b.extents.x+.3f,1<<3);if((!floor||wallAhead)&&control.IsGrounded)control.TryJump();body.velocity=new Vector2(-5,body.velocity.y);yield return new WaitForFixedUpdate();}
  Check(body.position.x<=60,"Western underground hall reaches the physical return staircase");
  player.transform.localScale=Vector3.one;
  foreach(var stair in new[]{new Vector2(60,-10.3f),new Vector2(62,-8.8f),new Vector2(64,-7.3f),new Vector2(67,-6.2f)}){
   deadline=Time.time+6;
   while(Time.time<deadline){var b=player.GetComponent<Collider2D>().bounds;if(control.IsGrounded&&Mathf.Abs(body.position.x-stair.x)<.25f&&b.min.y>stair.y-.1f)break;if(control.IsGrounded&&b.min.y<stair.y-.1f)control.TryJump();float delta=stair.x-body.position.x;body.velocity=new Vector2(Mathf.Abs(delta)>.12f?Mathf.Sign(delta)*5:0,body.velocity.y);yield return new WaitForFixedUpdate();}
   Check(Mathf.Abs(body.position.x-stair.x)<.3f&&player.GetComponent<Collider2D>().bounds.min.y>stair.y-.1f,"Real jump reaches return stair at "+stair);
  }
  body.velocity=Vector2.zero;equip.TryEquip(PlayerEquipment.EquippedItem.GrappleHook);
  Check(player.GetComponent<PlayerGrapple>().TryStartGrapple(new Vector2(64.5f,2.5f)),"The return route reconnects to the original grapple anchor");yield return new WaitForSeconds(.5f);
  deadline=Time.time+2;while(body.position.x>59&&Time.time<deadline){body.velocity=new Vector2(-5,body.velocity.y);yield return new WaitForFixedUpdate();}
  Check(body.position.x<61&&!player.GetComponent<AramaDepths>().IsInside,"The complete underground loop physically returns to the original relic grove");ScreenCapture.CaptureScreenshot(Dir+"returned-grove.png");yield return new WaitForEndOfFrame();
  Move(new Vector2(125,-11.67f));
  foreach(var shelf in new[]{new Vector2(125,-11.5f),new Vector2(129,-10),new Vector2(133,-9.5f)}){
   if(shelf.x>132){body.velocity=Vector2.zero;Check(player.GetComponent<PlayerAbilities>().TryHeavy(),"Learned cleave can be used from the optional vault approach");yield return new WaitForSeconds(.5f);Check(FindObjectsOfType<TechniqueBramble>().All(b=>b.Broken),"Optional vault traversal first cuts its new bramble seal");}
   deadline=Time.time+6;while(Time.time<deadline){var b=player.GetComponent<Collider2D>().bounds;if(control.IsGrounded&&Mathf.Abs(body.position.x-shelf.x)<.25f&&b.min.y>shelf.y-.1f)break;if(control.IsGrounded&&b.min.y<shelf.y-.1f)control.TryJump();float dx=shelf.x-body.position.x;body.velocity=new Vector2(Mathf.Abs(dx)>.12f?Mathf.Sign(dx)*5:0,body.velocity.y);yield return new WaitForFixedUpdate();}
   Check(Mathf.Abs(body.position.x-shelf.x)<.3f&&player.GetComponent<Collider2D>().bounds.min.y>shelf.y-.1f,"Real jump reaches optional Seed Core shelf "+shelf);
  }
  yield return new WaitForSeconds(.1f);Check(AramaProgress.Has(RootReward.SeedCore)&&player.GetComponent<PlayerShooting>().MaxCharges==4,"Optional under-bridge reward unlocks the fourth Thornshoot charge");equip.TryEquip(PlayerEquipment.EquippedItem.Gun);yield return new WaitForSeconds(2.6f);Check(player.GetComponent<PlayerShooting>().Charges==4,"Upgraded fourth charge regrows and is displayed by the HUD");ScreenCapture.CaptureScreenshot(Dir+"seed-core-hud.png");yield return new WaitForEndOfFrame();
  Move(new Vector2(24,4.53f));body.bodyType=RigidbodyType2D.Kinematic;yield return new WaitForSeconds(.9f);Check(step.TryStep(gates.Single(g=>!g.entersDepths)),"Rootstep opens the previously visible western treasury route");
  var heart=FindObjectsOfType<RootReward>().Single(r=>r.itemId==RootReward.MossHeart);Move(heart.GetComponent<Collider2D>().bounds.center);yield return new WaitForSeconds(.1f);Check(hp.MaxHealth==12&&AramaProgress.Has(RootReward.MossHeart),"Western reward increases maximum health by two");
  AramaProgress.SetCheckpoint(101,"sanctuary");foreach(var id in new[]{"west","crown","heart"})AramaProgress.CleanseNode(id);AramaProgress.DefeatFinalBoss();AramaProgress.Complete();SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.6f);Bind();
  Check(AramaProgress.Completed&&AramaProgress.RootStepUnlocked&&hp.MaxHealth==12&&body.position.x>95&&body.position.x<100&&body.position.y<-8,"Completion/restart preserves ability, rewards and subterranean checkpoint");
  Check(!FindObjectsOfType<RootReward>(true).Any(r=>r.gameObject.activeSelf),"Collected optional rewards do not respawn");
  hp.CanTakeDamage=false;var guard=FindObjectsOfType<RootGuard>().OrderBy(g=>g.transform.position.x).First();Move(new Vector2(guard.transform.position.x-5,-11.67f));yield return new WaitForSeconds(.1f);float guardHP=guard.GetComponent<Health>().CurrentHealth;guard.GetComponent<Health>().TakeDamage(10);Check(guard.GetComponent<Health>().CurrentHealth==guardHP-2,"Root Guard's frontal shield reduces damage while braced");
  Move(new Vector2(guard.transform.position.x+5,-11.67f));guardHP=guard.GetComponent<Health>().CurrentHealth;yield return new WaitForSeconds(.1f);guard.GetComponent<Health>().TakeDamage(10);Check(guard.GetComponent<Health>().CurrentHealth==guardHP-10,"Root Guard is vulnerable from behind during its deliberate turn");
  yield return new WaitForSeconds(.8f);body.bodyType=RigidbodyType2D.Kinematic;Move(new Vector2(guard.transform.position.x+2,-11.67f));hp.ResetToFull();hp.CanTakeDamage=true;float strikeDeadline=Time.time+2.5f;while(hp.CurrentHealth==hp.MaxHealth&&Time.time<strikeDeadline)yield return null;Check(hp.CurrentHealth==hp.MaxHealth-2,"Root Guard's telegraphed strike deals two HP through the shared damage system HP="+hp.CurrentHealth+"/"+hp.MaxHealth+" state="+guard.State+" strike="+guard.LastStrikeAt+" now="+Time.time+" guard="+guard.transform.position);
  SceneManager.LoadScene("Map");yield return new WaitForSeconds(.4f);FindObjectOfType<AramaMap>().AramaPress();yield return new WaitForSeconds(1f);
  Check(SceneManager.GetActiveScene().name=="Arama","Completed Arama can be revisited from the world map");
 }
}

#endif
