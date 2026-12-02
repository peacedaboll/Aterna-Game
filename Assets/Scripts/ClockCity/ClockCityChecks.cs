#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor;
using Aterna.Arama;
using Aterna.Batava;

public sealed class ClockCityChecks:MonoBehaviour
{
    const string Dir="docs/clock-city-2026-11-29/";readonly List<string> results=new List<string>();readonly Dictionary<string,string> saved=new Dictionary<string,string>();
    bool restored,hadTraining;int training,exceptions;string journal;GameLanguage language;GameObject player;Rigidbody2D body;Health hp;
    void Check(bool value,string label){results.Add((value?"PASS ":"FAIL ")+label);File.WriteAllLines(Dir+SessionState.GetString("ClockCity.Mode","checks")+"-results.txt",results);}
    void Log(string text,string stack,LogType type){if(type==LogType.Exception){exceptions++;results.Add("EXCEPTION "+text+" "+stack);}}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;language=GameSettings.RuntimeLanguage;journal=CampaignSaveJournal.OverridePath;
        foreach(var key in new[]{AramaProgress.SaveKey,BatavaProgress.Key,ClockProgress.Key,ClockProgress.FinalKey,CharacterSelection.Key})saved[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetString(key):null;
        hadTraining=PlayerPrefs.HasKey(CampaignProgress.TrainingKey);training=PlayerPrefs.GetInt(CampaignProgress.TrainingKey);CampaignSaveJournal.OverridePath=Path.GetFullPath("Temp/clock-city-qa-recovery.json");Application.logMessageReceived+=Log;
        var stack=new Stack<IEnumerator>();string mode=SessionState.GetString("ClockCity.Mode","checks");stack.Push(mode=="reveal"?RevealOnly():mode=="verify"?Verification():mode=="all"?All():mode=="duel"?Duel():mode=="route"?Route():Run());
        while(stack.Count>0){object value=null;bool more=false;try{more=stack.Peek().MoveNext();if(more)value=stack.Peek().Current;}catch(Exception e){results.Add("FAIL "+e);stack.Clear();break;}if(!more){stack.Pop();continue;}if(value is IEnumerator next&&!(value is CustomYieldInstruction))stack.Push(next);else yield return value;}
        Restore();Check(exceptions==0,"No runtime exceptions");Check(saved.All(k=>k.Value==null?!PlayerPrefs.HasKey(k.Key):PlayerPrefs.GetString(k.Key)==k.Value)&&hadTraining==PlayerPrefs.HasKey(CampaignProgress.TrainingKey)&&(!hadTraining||PlayerPrefs.GetInt(CampaignProgress.TrainingKey)==training),"Exact original profile restored");File.WriteAllLines(Dir+mode+"-results.txt",results);SceneManager.LoadScene("Menu");yield return null;EditorApplication.isPlaying=false;
    }
    void Restore(){if(restored)return;restored=true;foreach(var k in saved)if(k.Value==null)PlayerPrefs.DeleteKey(k.Key);else PlayerPrefs.SetString(k.Key,k.Value);if(hadTraining)PlayerPrefs.SetInt(CampaignProgress.TrainingKey,training);else PlayerPrefs.DeleteKey(CampaignProgress.TrainingKey);PlayerPrefs.Save();AramaProgress.Reload();BatavaProgress.Reload();ClockProgress.Reload();CampaignSaveJournal.OverridePath=journal;GameSettings.PreviewLanguage(language);Time.timeScale=1;}
    void OnDestroy(){Restore();Application.logMessageReceived-=Log;}
    IEnumerator Load(string name){Time.timeScale=1;yield return SceneManager.LoadSceneAsync(name);yield return null;yield return new WaitForSeconds(.2f);player=GameObject.FindGameObjectWithTag("Player");if(player){body=player.GetComponent<Rigidbody2D>();hp=player.GetComponent<Health>();}}
    void Move(float x,float y=1.33f){body.position=new Vector2(x,y);player.transform.position=body.position;body.velocity=Vector2.zero;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){yield return new WaitForSecondsRealtime(.8f);yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForSecondsRealtime(.15f);}
    ClockInteraction Item(ClockInteraction.Kind kind,string key="")=>FindObjectsOfType<ClockInteraction>().First(i=>i.kind==kind&&(key==""||i.key==key));
    IEnumerator RevealOnly()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();PlayerPrefs.SetString(AramaProgress.SaveKey,JsonUtility.ToJson(new AramaProgress.Data{completed=true,finalBossDefeated=true}));AramaProgress.Reload();BatavaProgress.Current.completed=true;BatavaProgress.Save();ClockProgress.City.completed=true;ClockProgress.Save();yield return Load("Map");
        var reveal=FindObjectOfType<FinaleMapReveal>();Check(reveal.Revealing&&reveal.Origins.Length==3,"Final reveal starts with three chapter seals");Check(Vector2.Distance(reveal.Origins[0],reveal.Origins[1])>200&&Vector2.Distance(reveal.Origins[1],reveal.Origins[2])>200&&Vector2.Distance(reveal.Origins[0],reveal.Origins[2])>200,"Camera-canvas chapter positions remain distinct on the overlay canvas");Check(reveal.Seals.All(s=>s&&s.sprite),"Converging seals use the real chapter glyphs");yield return new WaitForSecondsRealtime(.65f);yield return Shot("final-reveal");yield return new WaitForSecondsRealtime(2);Check(!reveal.Revealing&&ClockProgress.Finale.revealSeen&&reveal.Portal.interactable&&reveal.Seals.All(s=>!s),"Reveal converges, removes glyphs and persists completion");yield return Shot("final-map");reveal.Portal.transform.Find("Name plate").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(1);Check(SceneManager.GetActiveScene().name=="ZeroHour","Revealed portal title opens the final foundation");
    }
    IEnumerator Duel()
    {
        for(int battle=0;battle<2;battle++)
        {
            CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();if(battle==0){ClockProgress.City.dials.Add("market");ClockProgress.Save();}else{ClockProgress.City.marshal=true;ClockProgress.City.dials.AddRange(new[]{"market","roof","crypt"});ClockProgress.Save();}
            yield return Load("CTown");foreach(var e in FindObjectsOfType<ClockEnemy>())Destroy(e.gameObject);foreach(var h in FindObjectsOfType<ClockHazard>())Destroy(h.gameObject);yield return null;
            var boss=FindObjectsOfType<ClockBoss>().First(b=>b.widow==(battle==1));Move(boss.left+4);var control=player.GetComponent<PlayerController>();var defence=player.GetComponent<PlayerDefence>();var combat=player.GetComponent<PlayerCombat>();control.enabled=false;defence.enabled=false;hp.ResetToFull();hp.CanTakeDamage=true;yield return new WaitForSeconds(.2f);
            Check(hp.MaxHealth==10&&AramaProgress.ItemCount==0&&AramaProgress.Experience==0,"Isolated "+boss.Title+" duel uses unupgraded 10 HP heroine");
            float began=Time.time,deadline=Time.time+140,stateAt=Time.time;string previous="";bool jumped=false;
            while(boss.Engaged&&!hp.IsDead&&Time.time<deadline)
            {
                if(previous!=boss.State){previous=boss.State;stateAt=Time.time;jumped=false;}
                float age=Time.time-stateAt,bx=boss.transform.position.x,px=body.position.x,side=px<bx?-1:1,dest=px;bool block=false;
                if(boss.State=="Windup")
                {
                    float warning=boss.GetComponent<Health>().CurrentHealth<boss.GetComponent<Health>().MaxHealth*.5f?.85f:1.1f;
                    if(boss.CurrentMove==0){dest=bx+boss.Facing*2;block=age>warning-.12f;}
                    else if(boss.CurrentMove==1){dest=px;if(!jumped&&age>warning-.35f){control.TryJump();jumped=true;}}
                    else if(boss.CurrentMove==2){dest=boss.AimX<(boss.left+boss.right)*.5f?boss.AimX+5:boss.AimX-5;}
                    else{dest=boss.SafeSectorX;}
                }
                else if(boss.State=="Strike"){if(boss.CurrentMove==0)block=true;}
                else if(boss.State=="Recovery")
                {
                    dest=bx+side*1.6f;
                    if(Mathf.Abs(px-bx)<2.1f&&Mathf.Abs(body.position.y-1.33f)<1&&age<1.12f){defence.SetBlock(false);control.FaceDirection(-side);combat.RequestAttack();}
                }
                control.FaceDirection(px<bx?1:-1);defence.SetBlock(block);defence.RecoverGuard(Time.fixedDeltaTime);if(!control.HasForcedMotion)body.velocity=new Vector2(Mathf.Clamp((Mathf.Clamp(dest,boss.left+2,boss.right-2)-px)*9,-control.ActiveMoveSpeed,control.ActiveMoveSpeed),body.velocity.y);yield return new WaitForFixedUpdate();
            }
            results.Add("MEASURE "+boss.Title+" duration="+(Time.time-began).ToString("F1")+" hp="+hp.CurrentHealth+" boss="+boss.GetComponent<Health>().CurrentHealth+" parries="+defence.Parries+" attacks="+boss.Attacks);
            Check(boss.Finished&&!hp.IsDead,"Unupgraded heroine wins "+boss.Title+" using real melee, guard and movement; no immunity or mid-fight teleports");yield return Shot(battle==0?"marshal-duel-result":"widow-duel-result");
        }
    }
    IEnumerator WalkTo(float x,float minY=-20)
    {
        var control=player.GetComponent<PlayerController>();float until=Time.time+15,nextJump=0;
        while(Time.time<until&&(Mathf.Abs(body.position.x-x)>.45f||body.position.y<minY||minY>-19&&!control.IsGrounded))
        {
            float side=Mathf.Sign(x-body.position.x);if(!control.HasForcedMotion)body.velocity=new Vector2(Mathf.Clamp((x-body.position.x)*7,-control.ActiveMoveSpeed,control.ActiveMoveSpeed),body.velocity.y);
            if(control.IsGrounded&&Time.time>nextJump&&body.position.y<minY){control.TryJump();nextJump=Time.time+.4f;}
            yield return new WaitForFixedUpdate();
        }
        body.velocity=new Vector2(0,body.velocity.y);Check(Mathf.Abs(body.position.x-x)<1&&body.position.y>=minY-.1f,"Physical route reaches "+x+" height "+minY+" actual="+body.position.ToString("F2")+" grounded="+control.IsGrounded);
    }
    IEnumerator Route()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();yield return Load("CTown");hp.CanTakeDamage=false;var control=player.GetComponent<PlayerController>();control.enabled=false;
        foreach(var e in FindObjectsOfType<ClockEnemy>())Destroy(e.gameObject); // Geometry test only: combat is tested separately.
        yield return WalkTo(26);yield return WalkTo(31,3);yield return WalkTo(35,4.8f);yield return WalkTo(39,6.6f);yield return WalkTo(43,8.4f);yield return WalkTo(99,8.4f);Check(!AramaProgress.Has(AramaProgress.Hook)&&!AramaProgress.DoubleJumpUnlocked,"Roof route needs neither hook nor double jump");yield return Shot("roof-route");
        yield return WalkTo(109);yield return WalkTo(140,-6.8f);yield return Shot("crypt-route");yield return WalkTo(156,-4.8f);yield return WalkTo(161,-2.8f);yield return WalkTo(165,-.8f);yield return WalkTo(168,1.2f);yield return WalkTo(172,1.2f);yield return Shot("crypt-return-route");
    }
    IEnumerator Verification(){yield return Run();yield return Route();}
    IEnumerator All(){yield return Run();yield return Route();yield return Duel();}
    IEnumerator Run()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();Check(!ClockProgress.FinaleUnlocked,"Fresh profile keeps final chapter locked");
        yield return Load("Map");Check(!FindObjectOfType<FinaleMapReveal>().Portal,"No final portal before three completed chapters");Check(GameObject.Find("CTownMap").GetComponent<UnityEngine.UI.Button>().interactable,"CTown selectable without earlier chapters");Check(!GameObject.Find("Training chapter"),"Training excluded from campaign map");
        yield return Load("CTown");Check(!FindObjectOfType<ChapterPreview>()&&!Camera.main.GetComponent<BatavaBackdrop>(),"City has no old preview overlay or marsh backdrop");Check(player&&hp.MaxHealth==10&&!AramaProgress.Has(AramaProgress.Hook),"CTown first uses ordinary 10 HP and no imported hook");Check(FindObjectsOfType<ClockEnemy>().Length>=12&&FindObjectsOfType<ClockBoss>().Length==2,"City enemy and boss population authored");Check(ClockArt.Current.enemies.Length==16&&ClockArt.Current.bosses.Length==16&&ClockArt.Current.kit.Length==8,"New art resources and animation frames available");
        yield return Shot("city-arrival");
        var enemy=FindObjectsOfType<ClockEnemy>().First(e=>e.stableId=="market-1");float oldX=enemy.transform.position.x;yield return new WaitForSeconds(.5f);Check(Mathf.Abs(enemy.transform.position.x-oldX)>.1f,"Unseen watchman patrols before seeing player");
        Move(enemy.transform.position.x+2);hp.ResetToFull();yield return new WaitForSeconds(2);Check(enemy.Attacks>0&&hp.CurrentHealth<10,"Watchman pursues and deals real damage");hp.ResetToFull();enemy.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(.9f);Check(!enemy,"Enemy death removes painted silhouette and collider");
        Move(0);var npc=Item(ClockInteraction.Kind.Npc);Move(5);Check(npc.Use()&&AramaProgress.Has(LanternKeeper.Helped),"Safe clockmaker enables heroine healing on a first chapter");Move(0);yield return new WaitForSeconds(.3f);
        var rest=Item(ClockInteraction.Kind.Rest);hp.TryTakeDamage(1);Check(rest.Use(),"Quiet lantern accepts rest");yield return new WaitForSeconds(.9f);Check(hp.CurrentHealth==hp.MaxHealth&&ClockProgress.City.checkpoint==0,"Rest heals and persists chapter checkpoint");
        Move(34);Check(Item(ClockInteraction.Kind.Dial,"market").Use(),"Market dial starts without other chapter upgrades");
        Move(63,12);yield return new WaitForSeconds(.2f);var marshal=FindObjectsOfType<ClockBoss>().First(b=>!b.widow);var seal=marshal.GetComponent<BossArenaSeal>();Check(marshal.Engaged&&seal.Locked,"Marshal seals arena even on a high aerial approach");Move(50,9);yield return new WaitForSeconds(.2f);Check(player.transform.position.x>marshal.left,"Arena blocks roof escape");Move(70);hp.CanTakeDamage=false;yield return new WaitForSeconds(5);Check(marshal.Attacks>0&&marshal.transform.position.x!=75,"Marshal moves and executes telegraphed attacks");
        yield return Shot("marshal-fight");marshal.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(1.7f);Check(ClockProgress.City.marshal&&AramaProgress.Has("city.dial-pulse")&&marshal.DeathFinished&&!marshal.art.enabled&&!seal.Locked,"Marshal death fades completely, unlocks ability and releases arena");
        var ability=player.GetComponent<SecondHand>();var focus=player.GetComponent<PlayerAbilities>();focus.RefillFocus();Move(105);var hazard=FindObjectsOfType<ClockHazard>().OrderBy(h=>Vector2.Distance(h.transform.position,player.transform.position)).First();Check(ability.TryUse()&&focus.Focus==2&&hazard.FrozenUntil>Time.time,"Second Hand spends one focus and freezes nearby mechanism");Check(!ability.TryUse(),"Second Hand respects its cooldown");
        Check(!ClockProgress.GateOpen,"Cathedral remains sealed with missing roof and crypt dials");Move(99,8.53f);Check(Item(ClockInteraction.Kind.Dial,"roof").Use(),"Roof dial activates");Move(150,-6.67f);Check(!Item(ClockInteraction.Kind.Dial,"crypt").Use(),"Wrong hand alignment cannot activate crypt dial");
        for(int i=0;i<3;i++)for(int n=0;n<new[]{3,1,2}[i];n++)ClockProgress.Rotate(i);Check(ClockProgress.Calibrated&&Item(ClockInteraction.Kind.Dial,"crypt").Use()&&ClockProgress.GateOpen,"IX III VI puzzle unlocks cathedral after all dials");
        Move(157,-6.67f);Check(Item(ClockInteraction.Kind.Chest,"city.silver-thread").Use(),"Crypt secret persists as owned relic");Move(55,12.33f);Check(Item(ClockInteraction.Kind.Chest,"city.hourglass").Use(),"Belfry secret grants longer clock freeze");
        var world=FindObjectOfType<ClockWorld>();world.OpenMap();Check(ClockWorld.MapOpen&&Time.timeScale==0&&!player.GetComponent<InventoryUI>().Open(),"Geographic map pauses and excludes inventory");yield return Shot("city-map");world.CloseMap();Check(!ClockWorld.MapOpen&&Time.timeScale==1,"Closing map restores gameplay");
        Move(180);yield return new WaitForSeconds(.2f);var widow=FindObjectsOfType<ClockBoss>().First(b=>b.widow);Check(widow.Engaged&&widow.GetComponent<BossArenaSeal>().Locked,"Widow locks cathedral encounter");yield return new WaitForSeconds(4);Check(widow.Attacks>0,"Widow executes her attack cycle");yield return Shot("widow-fight");widow.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(1.7f);Check(widow.DeathFinished&&!widow.art.enabled&&AramaProgress.Has("city.retrograde"),"Widow death grants Retrograde and leaves no silhouette");
        yield return new WaitForSeconds(ability.Remaining+.05f);focus.RefillFocus();ClockShot.Spawn((Vector2)player.transform.position+Vector2.right*3,Vector2.left*5,hp,1);Check(ability.TryUse(),"Hourglass-enhanced Second Hand activates");var projectile=FindObjectsOfType<ClockShot>().First(s=>s.FrozenUntil>Time.time);Vector3 shotAt=projectile.transform.position;yield return new WaitForSeconds(.2f);Check(projectile&&Vector2.Distance(shotAt,projectile.transform.position)<.01f&&projectile.FrozenUntil-Time.time>1.7f,"Second Hand arrests clock projectiles for the improved duration");var guard=player.GetComponent<PlayerDefence>();guard.enabled=false;player.GetComponent<PlayerController>().FaceDirection(1);guard.SetBlock(true);Check(guard.TryGuard((Vector2)player.transform.position+Vector2.right*2),"A front parry succeeds");yield return null;Check(ability.Remaining==0,"Retrograde refreshes Second Hand after a parry");guard.SetBlock(false);guard.enabled=true;
        Check(world.Leave(),"City exit accepts completed boss");yield return null;yield return new WaitForSeconds(.3f);Check(ClockProgress.City.completed&&SceneManager.GetActiveScene().name=="Map"&&!ClockProgress.FinaleUnlocked,"City completion is saved without prematurely opening finale");
        yield return Load("Batava");Check(AramaProgress.Has("city.hourglass")&&AramaProgress.Has("city.silver-thread")&&AramaProgress.Has("city.dial-pulse"),"City items and abilities survive entering a different chapter");
        // Verify all six chapter orders without relying on an earlier chapter unlock.
        foreach(var order in new[]{"ABC","ACB","BAC","BCA","CAB","CBA"})
        {
            CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();for(int n=0;n<3;n++){char c=order[n];if(c=='A'){var d=new AramaProgress.Data{completed=true,finalBossDefeated=true};PlayerPrefs.SetString(AramaProgress.SaveKey,JsonUtility.ToJson(d));AramaProgress.Reload();}if(c=='B'){BatavaProgress.Current.completed=true;BatavaProgress.Save();}if(c=='C'){ClockProgress.City.completed=true;ClockProgress.Save();}Check(ClockProgress.FinaleUnlocked==(n==2),"Final unlock order "+order+" step "+n);}
        }
        yield return Load("Map");var reveal=FindObjectOfType<FinaleMapReveal>();Check(reveal.Revealing&&reveal.Portal&&!reveal.Portal.interactable,"Final portal reveals with converging seals and blocks early clicks");Check(!ClockProgress.Finale.revealSeen,"Interrupted reveal has not consumed the once-only flag");yield return Load("Map");reveal=FindObjectOfType<FinaleMapReveal>();Check(reveal.Revealing,"Interrupted reveal restarts on returning to map");yield return new WaitForSecondsRealtime(1);yield return Shot("final-reveal");yield return new WaitForSecondsRealtime(2.4f);Check(ClockProgress.Finale.revealSeen&&reveal.Portal.interactable&&!reveal.Revealing,"Reveal finishes and persists once-only flag");yield return Shot("final-map");yield return Load("Map");Check(!FindObjectOfType<FinaleMapReveal>().Revealing,"Returning to map does not replay final reveal");
        FindObjectOfType<FinaleMapReveal>().Portal.transform.Find("Name plate").GetComponent<UnityEngine.UI.Button>().onClick.Invoke();yield return new WaitForSecondsRealtime(1);Check(SceneManager.GetActiveScene().name=="ZeroHour","Final portal name plate uses the real loading flow");yield return Load("ZeroHour");Check(FindObjectsOfType<FinalEncounter>().Length==4&&!FindObjectsOfType<ClockBoss>().Any(),"Four authored encounters replace the final prototypes");Check(!ClockProgress.Finale.completed&&!ClockProgress.Finale.bossDefeated,"Arrival cannot falsely complete final chapter");yield return Shot("zero-arrival");
        ClockProgress.City.marshal=true;ClockProgress.City.widow=true;ClockProgress.Save();yield return Load("CTown");Check(FindObjectsOfType<ClockBoss>().All(b=>b.Finished&&!b.art.enabled),"Reentering city does not resurrect defeated bosses");
        BatavaProgress.Current.vesperSpared=true;BatavaProgress.Save();CharacterSelection.SelectVesper();yield return Load("CTown");Check(player.GetComponent<VesperPlayer>()&&!player.GetComponent<SecondHand>().TryUse(),"Vesper retains personal set and cannot use heroine Second Hand");CampaignProgress.CompleteTraining(player);Check(CharacterSelection.IsVesper,"Training completion preserves selected Vesper");
        // Recovery includes the two new chapter records and remains compatible with older journals.
        ClockProgress.City.phase=1;ClockProgress.Save();string good=PlayerPrefs.GetString(ClockProgress.Key);PlayerPrefs.SetString(ClockProgress.Key,"broken");ClockProgress.Reload();Check(ClockProgress.City.phase==1&&PlayerPrefs.GetString(ClockProgress.Key)==good,"Damaged CTown progress recovers from campaign journal");ClockProgress.Finale.checkpoint=2;ClockProgress.SaveFinal();PlayerPrefs.SetString(ClockProgress.FinalKey,"broken");ClockProgress.Reload();Check(ClockProgress.Finale.checkpoint==2,"Final chapter recovers from its own journal field");Check(!ClockProgress.Valid("{\"version\":1,\"hands\":[-1,0,0]}")&&!ClockProgress.ValidFinal("{\"version\":1,\"trials\":[0,0,1]}"),"Save validators reject bad hands and duplicate final seals");CampaignReset.ClearProgress();Check(!PlayerPrefs.HasKey(ClockProgress.Key)&&!PlayerPrefs.HasKey(ClockProgress.FinalKey)&&!ClockProgress.FinaleUnlocked,"Campaign reset clears both new chapters");
        yield return Load("ZeroHour");Check(SceneManager.GetActiveScene().name=="Map","Direct locked final scene redirects to chapter map");
    }
}
#endif
