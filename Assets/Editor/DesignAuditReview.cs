#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using Aterna.Arama;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;
[InitializeOnLoad]
public static class DesignAuditReview {
 static DesignAuditReview(){
  EditorApplication.update+=()=>{if(EditorApplication.isCompiling)return;if(EditorApplication.isPlaying&&UnityEngine.Object.FindObjectOfType<DesignAuditChecks>())EditorApplication.QueuePlayerLoopUpdate();if(!EditorApplication.isPlayingOrWillChangePlaymode&&File.Exists("Temp/design-audit.request")){File.Delete("Temp/design-audit.request");SessionState.SetBool("Design.Audit",true);EditorApplication.isPlaying=true;}};
  EditorApplication.playModeStateChanged+=s=>{if(s==PlayModeStateChange.EnteredPlayMode&&SessionState.GetBool("Design.Audit",false)){SessionState.SetBool("Design.Audit",false);new GameObject("Design audit reproduction").AddComponent<DesignAuditChecks>();}};
 }
}
public class DesignAuditChecks:MonoBehaviour {
 List<string> lines=new List<string>();string save;bool existed,restored;
 void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,save);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();Time.timeScale=1;}
 void OnDestroy(){Restore();}
 IEnumerator Start(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);save=PlayerPrefs.GetString(AramaProgress.SaveKey);PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();var run=Checks();while(true){object value;try{if(!run.MoveNext())break;value=run.Current;}catch(Exception e){lines.Add("ERROR "+e);break;}yield return value;}Restore();Directory.CreateDirectory("docs/design-audit-2026-11-22");File.WriteAllLines("docs/design-audit-2026-11-22/reproductions.txt",lines);EditorApplication.isPlaying=false;}
 IEnumerator Checks(){
  foreach(string scene in new[]{"Menu","ChoiseCharacter","Traning","Map"}){
   SceneManager.LoadScene(scene);yield return new WaitForSeconds(.5f);ScreenCapture.CaptureScreenshot("docs/design-audit-2026-11-22/"+scene+".png");yield return new WaitForEndOfFrame();
  }
  SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.5f);var p=GameObject.FindGameObjectWithTag("Player");var body=p.GetComponent<Rigidbody2D>();p.GetComponent<PlayerController>().enabled=false;body.bodyType=RigidbodyType2D.Kinematic;body.velocity=Vector2.zero;body.position=new Vector2(-100,20);p.transform.position=body.position;Physics2D.SyncTransforms();
  p.GetComponent<Health>().CanTakeDamage=false;var follow=Camera.main.GetComponent<CameraFollow2D>();follow.enabled=false;
  var stops=new[]{new Vector2(10,-3.07f),new Vector2(54,-3.07f),new Vector2(76,-1.67f),new Vector2(116,-3.07f),new Vector2(145,-5.17f),new Vector2(167,-3.07f),new Vector2(191,-3.07f),new Vector2(235,1.53f)};
  for(int i=0;i<stops.Length;i++){
   body.position=stops[i];p.transform.position=body.position;Physics2D.SyncTransforms();Camera.main.transform.position=new Vector3(stops[i].x,-1.1f,-10);yield return new WaitForSeconds(.25f);ScreenCapture.CaptureScreenshot("docs/design-audit-2026-11-22/Arama-"+i+".png");yield return new WaitForEndOfFrame();
  }
  body.position=new Vector2(-100,20);p.transform.position=body.position;Physics2D.SyncTransforms();p.GetComponent<Health>().CanTakeDamage=true;
  var equip=p.GetComponent<PlayerEquipment>();equip.hasGrappleHook=true;equip.TryEquip(PlayerEquipment.EquippedItem.GrappleHook);
  var wall=new GameObject("Solid intervening wall");wall.layer=3;wall.transform.position=new Vector3(-97.5f,20);wall.AddComponent<BoxCollider2D>().size=new Vector2(.6f,6);
  var anchor=new GameObject("Anchor beyond solid wall");anchor.layer=7;anchor.transform.position=new Vector3(-95,20);anchor.AddComponent<CircleCollider2D>().isTrigger=true;Physics2D.SyncTransforms();
  var grapple=p.GetComponent<PlayerGrapple>();bool accepted=grapple.TryStartGrapple(anchor.transform.position);
  lines.Add((accepted?"CONFIRMED":"NOT REPRODUCED")+" Grapple acquires a trigger anchor through an intervening Ground-layer solid wall");grapple.StopGrapple();Destroy(wall);Destroy(anchor);yield return null;
  equip.TryEquip(PlayerEquipment.EquippedItem.Sword);var combat=p.GetComponent<PlayerCombat>();var point=(Transform)typeof(PlayerCombat).GetField("attackPoint",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(combat);
  var enemy=Instantiate(AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Arama/ThornCrawler.prefab"),point.position-Vector3.up*.4f,Quaternion.identity);enemy.GetComponent<AramaEnemy>().enabled=false;enemy.GetComponent<Rigidbody2D>().bodyType=RigidbodyType2D.Kinematic;Physics2D.SyncTransforms();
  var eh=enemy.GetComponent<Health>();float initial=eh.CurrentHealth;typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(combat,null);equip.TryEquip(PlayerEquipment.EquippedItem.GrappleHook);yield return new WaitForSeconds(.3f);
  lines.Add((eh.CurrentHealth<initial?"CONFIRMED":"NOT REPRODUCED")+" Sword attack still deals damage after switching to hook during its hit delay: "+initial+" -> "+eh.CurrentHealth);Destroy(enemy);
  var hp=p.GetComponent<Health>();hp.ResetToFull();
  for(int i=0;i<2;i++){var trap=new GameObject("Independent hazard "+i);trap.AddComponent<BoxCollider2D>().isTrigger=true;trap.AddComponent<AramaHazard>().TryHit(p.GetComponent<Collider2D>());Destroy(trap);}
  lines.Add((hp.CurrentHealth==8?"CONFIRMED":"NOT REPRODUCED")+" Two independent hazards can each damage the player in the same frame: 10 -> "+hp.CurrentHealth);
 }
}
#endif
