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

// Opt-in observation tools. Never saves scenes or changes authoring assets.
[InitializeOnLoad]
public static class AramaDeepAuditEntry
{
    static AramaDeepAuditEntry()
    {
        EditorApplication.update += () => {
            if(EditorApplication.isCompiling || EditorApplication.isUpdating) return;
            if(EditorApplication.isPlaying && UnityEngine.Object.FindObjectOfType<AramaDeepAudit>()) EditorApplication.QueuePlayerLoopUpdate();
            if(EditorApplication.isPlayingOrWillChangePlaymode || !File.Exists("Temp/arama-deep-audit.request")) return;
            File.Delete("Temp/arama-deep-audit.request"); SessionState.SetBool("Arama.Deep.Audit",true); EditorApplication.isPlaying=true;
        };
        EditorApplication.playModeStateChanged += state => {
            if(state!=PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool("Arama.Deep.Audit",false))return;
            SessionState.SetBool("Arama.Deep.Audit",false);
            var window=EditorWindow.GetWindow(typeof(Editor).Assembly.GetType("UnityEditor.GameView")); window.Show();window.Focus();
            new GameObject("Arama read-only audit").AddComponent<AramaDeepAudit>();
        };
    }
}
public sealed class AramaDeepAudit:MonoBehaviour
{
    const string Dir="docs/arama-deep-audit-2026-11-24/";
    string original; bool existed,restored,background; GameLanguage language;
    GameObject player; Rigidbody2D body; PlayerController control; Health hp;
    readonly List<string> log=new List<string>();
    void Log(string s){log.Add(DateTime.Now.ToString("HH:mm:ss")+" "+s);try{File.WriteAllLines(Dir+"observations.txt",log);}catch(IOException){/* A report reader may briefly hold the file; keep entries for the next flush. */}}
    void Restore(){if(restored)return;restored=true;if(existed)PlayerPrefs.SetString(AramaProgress.SaveKey,original);else PlayerPrefs.DeleteKey(AramaProgress.SaveKey);PlayerPrefs.Save();AramaProgress.Reload();Time.timeScale=1;GameSettings.PreviewLanguage(language);Application.runInBackground=background;}
    void OnDestroy(){Restore();}
    string ReadCommand(){try{return File.ReadAllText("Temp/arama-deep-audit.command").Trim();}catch(IOException){return null;}}
    void Bind(){player=GameObject.FindGameObjectWithTag("Player");body=player.GetComponent<Rigidbody2D>();control=player.GetComponent<PlayerController>();hp=player.GetComponent<Health>();control.enabled=false;hp.CanTakeDamage=false;}
    void Move(float x,float y){var hook=player.GetComponent<PlayerGrapple>();if(hook.IsGrappling)hook.StopGrapple();if(control.IsControlLocked)control.ReleaseFromBoss(Vector2.zero,0);body.velocity=Vector2.zero;body.position=new Vector2(x,y);player.transform.position=body.position;Physics2D.SyncTransforms();if(y< -8)player.GetComponent<AramaDepths>().Enter();}
    string Status(){var boss=FindObjectOfType<AramaBoss>();return "position="+body.position+" velocity="+body.velocity+" grounded="+control.IsGrounded+" hp="+hp.CurrentHealth+" focus="+player.GetComponent<PlayerAbilities>().Focus+" state="+player.GetComponent<PlayerTechniqueVisual>().CurrentState+" safe="+player.GetComponent<AramaTraversal>().SafePosition+" boss="+(boss?boss.CurrentAttack:"none")+" camera="+Camera.main.transform.position;}
    IEnumerator Photo(string name){yield return new WaitForEndOfFrame();Log("SHOT "+name+" "+Status());ScreenCapture.CaptureScreenshot(Path.GetFullPath(Dir+name+".png"));yield return new WaitForEndOfFrame();}
    void Inventory()
    {
        var lines=new List<string>();foreach(var t in FindObjectsOfType<Transform>(true).OrderBy(t=>t.position.x)){
            if(t.GetComponentInParent<Canvas>())continue;
            var col=t.GetComponent<Collider2D>();var sr=t.GetComponent<SpriteRenderer>();var text=t.GetComponent<TMP_Text>();var cp=t.GetComponent<AramaCheckpoint>();
            if(!col&&!sr&&!text)continue;
            lines.Add(t.name+"\t"+t.position.ToString("F2")+"\tactive="+t.gameObject.activeInHierarchy+"\tlayer="+t.gameObject.layer+"\t"+(col?("collider="+col.GetType().Name+" bounds="+col.bounds+" trigger="+col.isTrigger+" enabled="+col.enabled):"")+"\t"+(sr?("sprite="+(sr.sprite?AssetDatabase.GetAssetPath(sr.sprite):"NULL")+" order="+sr.sortingOrder):"")+"\t"+(text?("text="+(text.text??"").Replace('\n','/')):"")+"\t"+(cp?("checkpoint="+cp.PersistentId+" spawn="+(cp.spawnPoint?cp.spawnPoint.position.ToString():"NULL")):""));
        }File.WriteAllLines(Dir+"scene-inventory.tsv",lines);
        Log("COUNTS enemy="+FindObjectsOfType<AramaEnemy>().Length+" guards="+FindObjectsOfType<RootGuard>().Length+" hazards="+FindObjectsOfType<AramaHazard>().Length+" checkpoints="+FindObjectsOfType<AramaCheckpoint>().Length+" renderers="+FindObjectsOfType<SpriteRenderer>().Length);
    }
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Directory.CreateDirectory(Dir);existed=PlayerPrefs.HasKey(AramaProgress.SaveKey);original=PlayerPrefs.GetString(AramaProgress.SaveKey);language=GameSettings.RuntimeLanguage;background=Application.runInBackground;Application.runInBackground=true;
        File.WriteAllText(Dir+"original-save-presence.txt",existed?"Existing save backed up in memory; contents not included in report.":"No original save.");
        PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.7f);Bind();Inventory();
        if(!File.Exists("Temp/arama-deep-audit.manual")){
        float[] xs={-9,0,12,23,32,46,58,67,76,88,100,110,121,133,145,157,168,178,189,201};
        for(int i=0;i<xs.Length;i++){float y=xs[i]==23||xs[i]==32?1.53f:xs[i]==67?-4.87f:xs[i]==76?-1.67f:xs[i]==145?-5.17f:-3.07f;Move(xs[i],y);yield return new WaitForSeconds(.8f);yield return Photo("surface-"+i.ToString("D2")+"-x"+xs[i]);}
        AramaProgress.DefeatBoss();yield return new WaitForSeconds(1.4f);
        foreach(float x in new[]{216f,219f,229f,235f,249f}){Move(x,x==235?1.53f:-3.07f);yield return new WaitForSeconds(.8f);yield return Photo("aftermath-x"+x);}
        foreach(var p in new[]{new Vector2(219,-10.67f),new Vector2(201,-10.67f),new Vector2(178,-11.67f),new Vector2(153,-10.67f),new Vector2(133,-8.67f),new Vector2(127,-11.67f),new Vector2(99,-10.67f),new Vector2(70,-10.47f),new Vector2(60,-8.97f)}){Move(p.x,p.y);yield return new WaitForSeconds(.8f);yield return Photo("depths-x"+p.x);}
        var map=player.GetComponent<RootwaysMap>();map.Open();yield return Photo("map-full-route");map.Close();
        }
        Log("READY command file Temp/arama-deep-audit.command; scene changes are runtime only.");
        while(true){
            if(!File.Exists("Temp/arama-deep-audit.command")){yield return null;continue;}
            var command=ReadCommand();if(string.IsNullOrEmpty(command)){yield return null;continue;}File.Delete("Temp/arama-deep-audit.command");var a=command.Split(' ');Log("COMMAND "+command);
            if(a[0]=="stop")break;
            if(a[0]=="probes")yield return Probes();
            if(a[0]=="fresh"){PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.7f);Bind();}
            if(a[0]=="move"){Move(float.Parse(a[1],System.Globalization.CultureInfo.InvariantCulture),float.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture));yield return new WaitForSeconds(.7f);}
            if(a[0]=="photo")yield return Photo(a[1]);
            if(a[0]=="jump")Log("JUMP accepted="+control.TryJump());
            if(a[0]=="walk"){float seconds=float.Parse(a[1],System.Globalization.CultureInfo.InvariantCulture),speed=float.Parse(a[2],System.Globalization.CultureInfo.InvariantCulture);float until=Time.time+seconds;while(Time.time<until&&!hp.IsDead){body.velocity=new Vector2(speed,body.velocity.y);yield return new WaitForFixedUpdate();}body.velocity=new Vector2(0,body.velocity.y);}
            if(a[0]=="fall"){var before=hp.CurrentHealth;Move(body.position.x,-25);yield return new WaitForSeconds(.3f);Log("FALL hp="+before+" -> "+hp.CurrentHealth+" "+Status());}
            if(a[0]=="damage"){hp.CanTakeDamage=true;hp.TakeDamage(float.Parse(a[1]));Log(Status());}
            if(a[0]=="immune")hp.CanTakeDamage=false;
            if(a[0]=="rest"){var rest=FindObjectsOfType<LanternRest>().OrderBy(r=>Vector2.Distance(r.transform.position,body.position)).First();Log("REST "+rest.name+" result="+rest.Rest()+" "+Status());}
            if(a[0]=="talk"){Log("TALK "+FindObjectOfType<LanternKeeper>().Talk());}
            if(a[0]=="map")player.GetComponent<RootwaysMap>().Open();
            if(a[0]=="closemap")player.GetComponent<RootwaysMap>().Close();
            if(a[0]=="unlock"){AramaProgress.Collect(AramaProgress.Hook);AramaProgress.Collect(AramaProgress.CleaveRune);AramaProgress.Collect(LanternKeeper.Helped);player.GetComponent<PlayerEquipment>().UnlockGrappleHook();}
            if(a[0]=="bossdead")AramaProgress.DefeatBoss();
            if(a[0]=="step"){var p=FindObjectsOfType<RootPassage>().OrderBy(r=>Vector2.Distance(r.transform.position,body.position)).First();Log("STEP "+p.name+" "+player.GetComponent<AramaRootStep>().TryStep(p));}
            if(a[0]=="pause")Time.timeScale=0;
            if(a[0]=="resume")Time.timeScale=1;
            if(a[0]=="control")control.enabled=a[1]=="on";
            if(a[0]=="wait")yield return new WaitForSecondsRealtime(float.Parse(a[1],System.Globalization.CultureInfo.InvariantCulture));
            Log(Status());File.WriteAllText(Dir+"command-done.txt",command);
        }
        Restore();Log("RESTORED original save/language/background; stopping play without saving scene.");EditorApplication.isPlaying=false;
    }
    IEnumerator Probes()
    {
        Move(-9,-3.07f);yield return new WaitForSeconds(.3f);hp.CanTakeDamage=true;hp.TakeDamage(3);
        float before=hp.CurrentHealth;Move(-9,-25);yield return new WaitForSeconds(.25f);Log("PROBE fall while damage enabled: hp="+before+" -> "+hp.CurrentHealth+" "+Status());
        control.TryJump();yield return new WaitForSeconds(.12f);var rest=FindObjectsOfType<LanternRest>().OrderBy(r=>Vector2.Distance(r.transform.position,body.position)).First();Log("PROBE airborne rest grounded="+control.IsGrounded+" accepted="+rest.Rest()+" "+Status());
        yield return Photo("probe-instant-air-rest");yield return new WaitForSeconds(.8f);
        var enemy=FindObjectsOfType<AramaEnemy>().First(e=>e.kind==AramaEnemy.Kind.ThornCrawler&&e.transform.position.x<15);Vector3 start=enemy.transform.position;Sprite sprite=enemy.visual.sprite;
        yield return new WaitForSeconds(1.1f);Log("PROBE crawler patrol="+start+" -> "+enemy.transform.position+" sameSprite="+(sprite==enemy.visual.sprite)+" animator="+(enemy.GetComponentInChildren<Animator>()!=null));
        Move(67,-4.87f);yield return new WaitForSeconds(.5f);var ledge=GameObject.Find("Ravine rescue ledge");Log("PROBE rescue ledge solid="+ledge.GetComponent<Collider2D>().enabled+" ground="+control.IsGrounded+" renderers="+string.Join(";",ledge.GetComponentsInChildren<SpriteRenderer>().Select(r=>r.name+":forceOff="+r.forceRenderingOff)));
        yield return Photo("probe-invisible-rescue");
        Move(-9,-3.07f);yield return new WaitForSeconds(.3f);control.enabled=true;hp.CanTakeDamage=true;hp.TakeDamage(1000);body.position=new Vector2(-9,-25);player.transform.position=body.position;
        yield return new WaitForSeconds(.1f);Log("PROBE dead fall returns corpse: "+Status());yield return Photo("probe-dead-fall");yield return new WaitForSecondsRealtime(.7f);Time.timeScale=1;
        PlayerPrefs.DeleteKey(AramaProgress.SaveKey);AramaProgress.Reload();SceneManager.LoadScene("Arama");yield return new WaitForSeconds(.7f);Bind();
    }
}
#endif
