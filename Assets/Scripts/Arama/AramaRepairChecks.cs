#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.SceneManagement;
using TMPro;
using Aterna.Arama;
#if UNITY_EDITOR
using UnityEditor;
#endif
public sealed class AramaRepairChecks:MonoBehaviour
{
    readonly List<string> results=new List<string>();
    string Dir=>Path.GetFullPath("docs/arama-repair-2026-11-25/"+(Application.isEditor?"editor":"windows"))+Path.DirectorySeparatorChar;
    string save;bool existed,restored;GameLanguage language;GameObject player;Rigidbody2D body;Health hp;PlayerController control;
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]static void Bootstrap(){if(Environment.GetCommandLineArgs().Contains("-aramaRepairQA"))new GameObject("Arama repair QA").AddComponent<AramaRepairChecks>();}
    void Check(bool ok,string label){results.Add((ok?"PASS ":"FAIL ")+label);File.WriteAllLines(Dir+"progress.txt",results);if(!ok)throw new Exception(label+" at "+body.position);}
    void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,save);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;Time.captureDeltaTime=0;}
    void OnDestroy(){Restore();}
    void Move(float x,float y=-3.07f){body.velocity=Vector2.zero;body.position=new Vector2(x,y);player.transform.position=body.position;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForEndOfFrame();}
    static Rect ScreenRect(RectTransform rect){var corners=new Vector3[4];rect.GetWorldCorners(corners);return Rect.MinMaxRect(corners.Min(p=>p.x),corners.Min(p=>p.y),corners.Max(p=>p.x),corners.Max(p=>p.y));}
    Rect PlayerRect(){var bounds=player.GetComponent<Collider2D>().bounds;var min=Camera.main.WorldToScreenPoint(bounds.min);var max=Camera.main.WorldToScreenPoint(bounds.max);return Rect.MinMaxRect(min.x,min.y,max.x,max.y);}
    static void Size(int width,int height){
#if UNITY_EDITOR
        Type.GetType("AternaUIReview, Assembly-CSharp-Editor").GetMethod("SetSize",BindingFlags.Static|BindingFlags.NonPublic).Invoke(null,new object[]{width,height});
#else
        Screen.SetResolution(width,height,false);
#endif
    }
    IEnumerator Start(){DontDestroyOnLoad(gameObject);Application.runInBackground=true;Directory.CreateDirectory(Dir);existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);save=PlayerPrefs.GetString(AramaProgress.SaveKey);language=GameSettings.RuntimeLanguage;PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();var run=Run();while(true){object value;try{if(!run.MoveNext())break;value=run.Current;}catch(Exception e){results.Add("FAIL "+e);break;}yield return value;}Restore();File.WriteAllLines(Dir+"results.txt",results);
#if UNITY_EDITOR
    EditorApplication.isPlaying=false;
#else
    Application.Quit(results.Any(r=>r.StartsWith("FAIL"))?1:0);
#endif
    }
    IEnumerator Run()
    {
        SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.8f);player=GameObject.FindGameObjectWithTag("Player");control=player.GetComponent<PlayerController>();control.enabled=false;body=player.GetComponent<Rigidbody2D>();hp=player.GetComponent<Health>();hp.CanTakeDamage=false;
#if UNITY_EDITOR
        if(File.Exists("Temp/arama-region-probe.request")){File.Delete("Temp/arama-region-probe.request");AramaProgress.Collect(LanternKeeper.Helped);AramaProgress.DefeatBoss();Move(219);yield return new WaitForSeconds(1);var p=FindObjectsOfType<RootPassage>().First(r=>r.entersDepths);var lines=new List<string>{"player="+body.position+" inside="+player.GetComponent<AramaDepths>().IsInside};foreach(var r in p.GetComponentsInChildren<Renderer>(true).Concat(new[]{p.hint.GetComponent<Renderer>()})){var region=r.GetComponentInParent<AramaRenderRegion>(true);lines.Add(r.name+" active="+r.gameObject.activeInHierarchy+" enabled="+r.enabled+" forceOff="+r.forceRenderingOff+" region="+(region?region.area.ToString():"NONE")+" parent="+r.transform.parent.name);}File.WriteAllLines(Dir+"region-details.txt",lines);yield return Shot("rootwell-region-probe");yield break;}
#endif
        foreach(var fixture in new[]{new Vector2(67,-4.87f),new Vector2(145,-5.17f)}){
            Move(fixture.x,fixture.y);yield return new WaitForSeconds(.65f);var surface=GameObject.Find(fixture.x==67?"Ravine rescue ledge":"Hidden hunter cache");Check(control.IsGrounded,"Real player lands on lower surface shelf "+fixture.x);Check(surface.GetComponentsInChildren<SpriteRenderer>().All(r=>r.enabled&&!r.forceRenderingOff),"Lower shelf graphics remain visible outside Rootways "+fixture.x);yield return Shot("shelf-"+fixture.x);
        }
        Move(-9);yield return new WaitForSeconds(.4f);hp.CanTakeDamage=true;hp.TakeDamage(3);var rest=FindObjectsOfType<LanternRest>().OrderBy(r=>Vector2.Distance(r.transform.position,body.position)).First();
        Check(rest.Rest()&&rest.IsResting&&hp.CurrentHealth==7,"Grounded rest begins without instant healing");yield return new WaitForSeconds(.2f);Check(hp.CurrentHealth==7,"Rest anticipation cannot heal early");Time.timeScale=0;yield return new WaitForSecondsRealtime(.25f);Check(rest.IsResting&&hp.CurrentHealth==7,"Pause freezes rest without granting healing");Time.timeScale=1;yield return new WaitForSeconds(.7f);Check(!rest.IsResting&&hp.CurrentHealth==10,"Completed safe rest heals and exits its animation");
        hp.TakeDamage(2);Check(control.TryJump(),"Actual jump starts at the lantern");yield return new WaitForSeconds(.1f);Check(!rest.Rest()&&hp.CurrentHealth==8,"Airborne rest is rejected without healing");yield return new WaitForSeconds(1.5f);
        Check(rest.Rest(),"Rest can start after landing");yield return new WaitForSeconds(.1f);body.velocity=new Vector2(3,0);yield return new WaitForSeconds(.15f);Check(!rest.IsResting&&hp.CurrentHealth==8,"Movement cancels rest without granting its reward");Move(-9);yield return new WaitForSeconds(.4f);
        Check(rest.Rest(),"Another grounded rest starts");yield return new WaitForSeconds(.12f);hp.TakeDamage(1);yield return new WaitForSeconds(.12f);Check(!rest.IsResting&&hp.CurrentHealth==7,"Damage interrupts rest without later invisible healing");yield return new WaitForSeconds(.8f);Check(hp.CurrentHealth==7,"Cancelled rest never heals on its former completion time");
        var keeper=FindObjectOfType<LanternKeeper>();Check(keeper.GetComponent<AramaSanctuaryZone>(),"Keeper owns a real patrol exclusion zone");Move(41);yield return new WaitForSeconds(.4f);float until=Time.time+6;while(Time.time<until){body.velocity=new Vector2(1,body.velocity.y);yield return new WaitForFixedUpdate();}body.velocity=Vector2.zero;hp.ResetToFull();Check(keeper.Talk(),"Keeper conversation opens after real slow approach");yield return new WaitForSeconds(8);Check(hp.CurrentHealth==10,"Crawler cannot damage a player reading in the Keeper niche");yield return Shot("keeper-safe");var gear=player.GetComponent<PlayerEquipment>();gear.TryEquip(PlayerEquipment.EquippedItem.Sword);var combat=player.GetComponent<PlayerCombat>();typeof(PlayerCombat).GetMethod("TryAttack",BindingFlags.NonPublic|BindingFlags.Instance).Invoke(combat,null);Check(!combat.IsAttacking,"Refuge cannot be used to make protected sword attacks");AramaProgress.Collect(AramaProgress.CleaveRune);int focus=player.GetComponent<PlayerAbilities>().Focus;Check(!player.GetComponent<PlayerAbilities>().TryHeavy()&&player.GetComponent<PlayerAbilities>().Focus==focus,"Refuge rejects offensive casts without spending focus");gear.TryEquip(PlayerEquipment.EquippedItem.Gun);var shooting=player.GetComponent<PlayerShooting>();int chargesBefore=shooting.Charges;Check(!shooting.TryFire(Vector2.left)&&shooting.Charges==chargesBefore,"Refuge rejects protected shots without consuming ammunition");Move(35);yield return new WaitForSeconds(1);Check(FindObjectsOfType<AramaEnemy>().Any(e=>e.GetComponent<Rigidbody2D>().velocity.sqrMagnitude>.1f),"Enemies continue moving outside the sanctuary");
        var crawler=FindObjectsOfType<AramaEnemy>().First(e=>e.kind==AramaEnemy.Kind.ThornCrawler);var enemyArt=crawler.visual;Check(crawler.GetComponent<AramaEnemyMotion>(),"Crawler has connected secondary motion and death animation");crawler.GetComponent<Health>().TakeDamage(1000);yield return new WaitForSeconds(.18f);Check(crawler&&!crawler.GetComponent<Collider2D>().enabled&&enemyArt.color.a<1,"Lethal hit immediately removes enemy collision but preserves a fading death pose");yield return new WaitForSeconds(.6f);Check(!crawler,"Enemy death animation finishes and removes its body");
        AramaProgress.DefeatBoss();Move(219);yield return new WaitForSeconds(.7f);
        var route=FindObjectOfType<AramaRouteSign>();var charges=FindObjectOfType<BriarHUD>().panel;var hud=FindObjectOfType<PlayerHUD>();var note=(GameObject)typeof(PlayerHUD).GetField("notificationPanel",BindingFlags.NonPublic|BindingFlags.Instance).GetValue(hud);
        foreach(var size in new[]{new Vector2Int(1920,1080),new Vector2Int(1600,900),new Vector2Int(1280,960)}){Size(size.x,size.y);yield return new WaitForSecondsRealtime(.4f);hud.ShowNotification("Корневой шаг получен!\nSHIFT у светящихся корней восточнее арены. M — карта.");yield return new WaitForEndOfFrame();Canvas.ForceUpdateCanvases();var rr=ScreenRect(route.hint.GetComponent<RectTransform>());var nr=ScreenRect(note.GetComponent<RectTransform>());var cr=ScreenRect(charges.GetComponent<RectTransform>());Check(!rr.Overlaps(cr)&&!nr.Overlaps(cr)&&!rr.Overlaps(nr),"Fork, notification and charge panels do not overlap at "+size);Check(!nr.Overlaps(PlayerRect()),"Notification keeps the player visible at "+size);Check(rr.xMin>=0&&rr.xMax<=Screen.width&&nr.xMin>=0&&nr.xMax<=Screen.width,"Message panels stay inside the screen at "+size);yield return Shot("fork-"+size.x+"x"+size.y);}
        Size(1920,1080);var passage=FindObjectsOfType<RootPassage>().First(p=>p.entersDepths);Check(passage.GetComponentsInChildren<SpriteRenderer>().All(r=>!r.forceRenderingOff)&&!passage.hint.GetComponent<Renderer>().forceRenderingOff,"Rootwell seal and its hint remain visible on the surface");Check(GameObject.Find("Upper root treasury").GetComponentsInChildren<SpriteRenderer>().All(r=>!r.forceRenderingOff),"Western upper treasury is visible before entering Rootways");Check(GameObject.Find("Upper return stair III").GetComponentsInChildren<SpriteRenderer>().All(r=>!r.forceRenderingOff),"Transition stair remains visible from the surface");Check(passage.hint.transform.position.y>player.GetComponent<Collider2D>().bounds.max.y,"Rootstep world hint sits above the player's body");
        player.GetComponent<AramaDepths>().Enter();Move(201,-10.67f);yield return new WaitForSeconds(.7f);Check(player.GetComponent<AramaDepths>().IsInside,"Rootways area still activates");Check(GameObject.Find("Upper return stair III").GetComponentsInChildren<SpriteRenderer>().All(r=>!r.forceRenderingOff),"Transition stair also remains visible from inside Rootways");Check(FindObjectsOfType<SpriteRenderer>().Any(r=>r.name.StartsWith("Masonry foundation")&&!r.forceRenderingOff),"Underground masonry renders inside its explicit region");Check(!keeper.visual.forceRenderingOff&&keeper.transform.position.y< -8,"Relocated Keeper stays visible in the sanctuary region");yield return Shot("depths");
        var map=player.GetComponent<RootwaysMap>();foreach(var key in new[]{"entrance","ruins","grove","ravine","pendulum","bridge","bellwood","arena","aftermath"})AramaProgress.Discover("forest-"+key);
        foreach(var lang in new[]{GameLanguage.Russian,GameLanguage.English}){GameSettings.PreviewLanguage(lang);Check(map.Open(),"Area map opens in "+lang);yield return new WaitForEndOfFrame();var label=FindObjectsOfType<TMP_Text>().First(t=>t.text.Contains(lang==GameLanguage.Russian?"Колокольный":"Bellwood"));label.ForceMeshUpdate();Check(!label.isTextOverflowing,"Bellwood map label fits in "+lang);yield return Shot("map-"+lang);map.Close();}
        Move(-9);yield return new WaitForSeconds(.4f);hp.ResetToFull();control.enabled=true;hp.TakeDamage(1000);body.position=new Vector2(-9,-20);player.transform.position=body.position;yield return new WaitForSeconds(.12f);Check(hp.IsDead&&body.position.y< -15,"Dead falling body is not teleported back to a lantern");yield return new WaitForSecondsRealtime(4);Check(Time.timeScale==0,"Death still reaches game over after a lethal fall");
    }
}
#endif




