#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
#if UNITY_EDITOR
using UnityEditor;
#endif
namespace Aterna.Arama
{
 public sealed class ExplorationRefinementChecks:MonoBehaviour
 {
  readonly List<string> results=new List<string>();string original;bool existed,restored;GameLanguage language;
  string Dir=>Path.GetFullPath("docs/exploration-refinement-2026-11-24/"+(Application.isEditor?"editor":"windows"))+Path.DirectorySeparatorChar;
  GameObject player;Rigidbody2D body;Health hp;PlayerController control;PlayerAbilities abilities;PlayerEquipment equipment;PlayerTechniqueVisual visual;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Boot(){if(Environment.GetCommandLineArgs().Contains("-refinementQA"))new GameObject("Exploration refinement verification").AddComponent<ExplorationRefinementChecks>();}
  void Check(bool ok,string label){results.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines(Dir+"progress.txt",results);if(!ok)throw new Exception(label);}
  void Bind(){player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();hp=player.GetComponent<Health>();control=player.GetComponent<PlayerController>();abilities=player.GetComponent<PlayerAbilities>();equipment=player.GetComponent<PlayerEquipment>();visual=player.GetComponent<PlayerTechniqueVisual>();control.enabled=false;hp.CanTakeDamage=false;}
  void Move(float x,float y){body.velocity=Vector2.zero;body.position=new Vector2(x,y);player.transform.position=body.position;Physics2D.SyncTransforms();}
  IEnumerator Shot(string name){ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForEndOfFrame();}
  void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,original);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;}
  void OnDestroy(){Restore();}
  IEnumerator Start(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);language=GameSettings.RuntimeLanguage;existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);original=PlayerPrefs.GetString(AramaProgress.SaveKey);PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();var run=Run();while(true){object current;try{if(!run.MoveNext())break;current=run.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return current;}Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
   EditorApplication.isPlaying=false;
#else
   Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
  }
  IEnumerator Run(){
   SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.7f);Bind();
   Check(visual&&visual.frames.Length==12,"Player has twelve connected technique and weapon frames");
   Check(!abilities.HeavyUnlocked&&!abilities.HealUnlocked,"Fresh character must discover techniques separately from focus");
   AramaProgress.Collect(AramaProgress.Hook);equipment.UnlockGrappleHook();yield return null;yield return new WaitForEndOfFrame();
   Check(!abilities.HeavyUnlocked&&visual.CurrentFrame==0,"Hook changes the held sprite but does not automatically teach cleave");yield return Shot("01-hook-equipped");
   body.velocity=new Vector2(3,body.velocity.y);yield return new WaitForSeconds(.15f);Check(visual.walkFrames.Length==8&&visual.IsUsingArmedRun,"Moving with the hook uses dedicated armed running frames instead of sliding an idle pose");yield return Shot("01b-armed-run");body.velocity=Vector2.zero;
   Move(73,-1.67f);yield return new WaitForSeconds(.4f);Check(AramaProgress.Has(AramaProgress.CleaveRune)&&abilities.HeavyUnlocked,"Actual island rune pickup unlocks cleave through exploration");
   equipment.TryEquip(PlayerEquipment.EquippedItem.Sword);yield return new WaitForSeconds(.2f);Check(abilities.TryHeavy(),"Discovered cleave casts with resource available");yield return new WaitForSeconds(.1f);Check(visual.CurrentFrame>=8,"Heavy windup displays its own body pose");yield return Shot("02-cleave-pose");yield return new WaitForSeconds(.5f);
   yield return new WaitForSeconds(3.1f);Move(47.5f,-3.07f);yield return new WaitForSeconds(.2f);var keeper=FindObjectOfType<LanternKeeper>();Check(keeper.Talk()&&abilities.HealUnlocked,"Keeper meeting permanently teaches restoration");yield return null;
   foreach(var lang in new[]{GameLanguage.Russian,GameLanguage.English}){GameSettings.PreviewLanguage(lang);for(int i=0;i<3;i++){Canvas.ForceUpdateCanvases();var words=FindObjectsOfType<TMP_Text>().First(t=>t.name=="Keeper words");words.ForceMeshUpdate();Check(!words.isTextOverflowing,"Dialogue page fits "+lang+" "+i);keeper.Talk();yield return null;}keeper.Talk();}
   GameSettings.PreviewLanguage(GameLanguage.Russian);yield return null;yield return Shot("03-keeper-card");Move(49,-3.07f);yield return new WaitForSeconds(.2f);var rest=FindObjectsOfType<LanternRest>().OrderBy(l=>Vector2.Distance(l.transform.position,player.transform.position)).First();Check(rest.Rest(),"Safe grounded rest begins");yield return new WaitForSeconds(.9f);Check(abilities.Focus==3,"Completed lantern rest replenishes focus for exploration");
   hp.CanTakeDamage=true;hp.TakeDamage(3);Check(abilities.TryHeal()&&abilities.Focus==1,"Healing needs two focus rather than a full meter");yield return new WaitForSeconds(.15f);Check(visual.CurrentFrame==6,"Healing displays a dedicated kneeling pose instead of a sword stance");yield return Shot("04-heal-pose");yield return new WaitForSeconds(.8f);hp.CanTakeDamage=false;
   equipment.UnlockGun();yield return null;yield return new WaitForEndOfFrame();Check(visual.CurrentFrame==4,"Equipping thornshoot replaces the sword with a held launcher");yield return Shot("05-launcher-pose");var shooting=player.GetComponent<PlayerShooting>();Check(!shooting.TryFire(Vector2.right),"Keeper refuge rejects a free protected projectile attack");Move(54,-3.07f);yield return new WaitForSeconds(.25f);Check(shooting.TryFire(Vector2.right),"Launcher fires normally after leaving the refuge");yield return new WaitForEndOfFrame();Check(visual.CurrentFrame==5,"Firing selects its own recoil frame");
   AramaProgress.DefeatBoss();player.GetComponent<AramaDepths>().Enter();Move(98,-10.67f);yield return new WaitForSeconds(.4f);player.GetComponent<AramaDepths>().Enter();rest=FindObjectsOfType<LanternRest>().OrderBy(l=>Vector2.Distance(l.transform.position,player.transform.position)).First();Check(rest.Rest(),"Underground sanctuary lantern remains usable after the boss");yield return new WaitForSeconds(.5f);
   Check(Camera.main.GetComponent<AramaParallax>().AreaSkyOverride,"Rootways replaces surface sky and forest with a vaulted sanctuary backdrop");Check(!FindObjectsOfType<SpriteRenderer>().Any(r=>r.name=="Rootways masonry backdrop"),"Stretched masonry wallpaper no longer covers the underground chambers");yield return new WaitForSeconds(3.1f);yield return Shot("06-sanctuary");
   Move(129.8f,-8.67f);player.transform.localScale=Vector3.one;equipment.TryEquip(PlayerEquipment.EquippedItem.Sword);yield return new WaitForSeconds(.4f);var seal=FindObjectsOfType<TechniqueBramble>().Single(b=>!string.IsNullOrEmpty(b.persistentId));Check(!seal.Broken&&seal.GetComponent<Collider2D>().enabled,"Optional Seed Core vault is initially sealed by physical dry brambles");Check(abilities.TryHeavy(),"Cleave can start on the alcove approach step");yield return new WaitForSeconds(.5f);Check(seal.Broken&&AramaProgress.Has(seal.persistentId),"Actual cleave opens and persistently records the exploration passage");yield return Shot("07-vault-open");
   Check(control.TryJump(),"Raised vault has enough headroom for a real jump");float until=Time.time+1.2f;while(body.position.x<133&&Time.time<until){body.velocity=new Vector2(5,body.velocity.y);yield return new WaitForFixedUpdate();}body.velocity=new Vector2(0,body.velocity.y);yield return new WaitForSeconds(.4f);Check(AramaProgress.Has(RootReward.SeedCore),"Physical jump through the opened vault reaches the real Seed Core");
   SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.7f);Bind();Check(abilities.HeavyUnlocked&&abilities.HealUnlocked&&FindObjectsOfType<TechniqueBramble>().All(b=>b.Broken),"Learned techniques and cut brambles survive reload");
   PlayerPrefs.SetString(AramaProgress.SaveKey,"{\"version\":2,\"items\":[\"arama.grapple\"],\"checkpoint\":1}");AramaProgress.Reload();Check(AramaProgress.Has(AramaProgress.CleaveRune)&&AramaProgress.Has(AramaProgress.Hook),"Version-two saves retain a cleave already granted by the previous design");
  }
 }
}
#endif


