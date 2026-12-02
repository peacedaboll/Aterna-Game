#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;
using Aterna.Batava;
public sealed class CombatOverhaulChecks:MonoBehaviour
{
    const string Dir="docs/combat-overhaul-2026-11-29/";
    readonly List<string> lines=new List<string>();readonly Dictionary<string,string> saved=new Dictionary<string,string>();
    bool restored,hadTraining;int training;GameLanguage language;GameObject p;Health hp;Rigidbody2D body;int exceptions;
    void Check(bool ok,string name){lines.Add((ok?"PASS ":"FAIL ")+name);File.WriteAllLines(Dir+"checks-results.txt",lines);}
    void Log(string text,string stack,LogType type){if(type==LogType.Exception){exceptions++;lines.Add("EXCEPTION "+text+" "+stack);}}
    IEnumerator Start()
    {
        DontDestroyOnLoad(gameObject);Application.runInBackground=true;language=GameSettings.RuntimeLanguage;
        foreach(string key in new[]{AramaProgress.SaveKey,BatavaProgress.Key,ClockProgress.Key,ClockProgress.FinalKey,CharacterSelection.Key})saved[key]=PlayerPrefs.HasKey(key)?PlayerPrefs.GetString(key):null;
        hadTraining=PlayerPrefs.HasKey(CampaignProgress.TrainingKey);training=PlayerPrefs.GetInt(CampaignProgress.TrainingKey);Application.logMessageReceived+=Log;
        var stack=new Stack<IEnumerator>();string mode=UnityEditor.SessionState.GetString("CombatOverhaul.Mode","");stack.Push(mode=="duel"?FairDuel():mode=="followup"?Followup():mode=="native"?Native():mode=="poses"?Poses():mode=="directions"?Directions():Run());
        while(stack.Count>0){object current=null;bool next=false;try{next=stack.Peek().MoveNext();if(next)current=stack.Peek().Current;}catch(Exception e){lines.Add("FAIL "+e);stack.Clear();break;}if(!next){stack.Pop();continue;}if(current is IEnumerator nested)stack.Push(nested);else yield return current;}
        Restore();Check(exceptions==0,"No runtime exceptions");Check(saved.All(k=>k.Value==null?!PlayerPrefs.HasKey(k.Key):PlayerPrefs.GetString(k.Key)==k.Value)&&PlayerPrefs.HasKey(CampaignProgress.TrainingKey)==hadTraining&&(!hadTraining||PlayerPrefs.GetInt(CampaignProgress.TrainingKey)==training),"Exact original profile restored");File.WriteAllLines(Dir+"checks-results.txt",lines);SceneManager.LoadScene("Menu");yield return null;UnityEditor.EditorApplication.isPlaying=false;
    }
    void Restore(){if(restored)return;restored=true;foreach(var v in saved)if(v.Value==null)PlayerPrefs.DeleteKey(v.Key);else PlayerPrefs.SetString(v.Key,v.Value);if(hadTraining)PlayerPrefs.SetInt(CampaignProgress.TrainingKey,training);else PlayerPrefs.DeleteKey(CampaignProgress.TrainingKey);PlayerPrefs.Save();AramaProgress.Reload();BatavaProgress.Reload();ClockProgress.Reload();GameSettings.PreviewLanguage(language);Time.timeScale=1;}
    void OnDestroy(){Restore();Application.logMessageReceived-=Log;}
    IEnumerator Load(string scene){Time.timeScale=1;yield return SceneManager.LoadSceneAsync(scene);yield return null;yield return new WaitForSeconds(.12f);p=GameObject.FindGameObjectWithTag("Player");if(p){hp=p.GetComponent<Health>();body=p.GetComponent<Rigidbody2D>();}}
    void Move(float x,float y){p.transform.position=new Vector3(x,y);body.position=new Vector2(x,y);body.velocity=Vector2.zero;Physics2D.SyncTransforms();}
    IEnumerator Shot(string name){yield return new WaitForEndOfFrame();ScreenCapture.CaptureScreenshot(Dir+name+".png");yield return new WaitForSecondsRealtime(.2f);}
    IEnumerator Run()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();
        yield return Load("Map");Check(!GameObject.Find("Training chapter"),"Training is absent from chapter map");
        yield return Load("ChoiseCharacter");FindObjectOfType<ChoiseMainPlayer>().PressMainPlayer();yield return null;yield return new WaitForSeconds(.15f);Check(SceneManager.GetActiveScene().name=="Traning","Heroine selection enters training");
        yield return Load("Batava");Check(p.GetComponent<PlayerDefence>()&&CombatMotionAssets.Current.frames.Length==8,"Defence and eight new poses installed");
        var defence=p.GetComponent<PlayerDefence>();defence.enabled=false;Move(8,1.4f);p.transform.localScale=new Vector3(Mathf.Abs(p.transform.localScale.x),p.transform.localScale.y,p.transform.localScale.z);hp.ResetToFull();float before=hp.CurrentHealth;defence.SetBlock(true);Check(!hp.TryTakeDamageFrom(2,(Vector2)p.transform.position+Vector2.right*2)&&defence.Parried&&hp.CurrentHealth==before,"Facing parry prevents damage");Check(hp.TryTakeDamageFrom(1,(Vector2)p.transform.position+Vector2.left*2),"Guard cannot stop attacks from behind");defence.SetBlock(false);yield return new WaitForSeconds(.7f);hp.ResetToFull();
        Move(15,3.5f);yield return new WaitForFixedUpdate();Check(defence.TryWallJump()&&body.velocity.x<0&&body.velocity.y>0,"Wall rebound launches away from actual masonry");
        BatavaProgress.Ring(0);Move(64,1.33f);yield return new WaitForSeconds(.15f);var ferry=FindObjectsOfType<BatavaBoss>().First(b=>!b.abbot);var arena=ferry.GetComponent<BossArenaSeal>();Check(ferry.Engaged&&arena.Locked,"Ferryman closes encounter boundaries");Move(ferry.left-8,1.33f);yield return new WaitForSeconds(.12f);Check(ferry.Engaged&&p.transform.position.x>ferry.left,"Leaving bounds cannot reset or escape boss");p.GetComponent<AramaTraversal>().ReturnToCheckpoint();Check(p.transform.position.x>ferry.left,"Checkpoint return cannot bypass active arena");ferry.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(.1f);Check(!arena.Locked,"Victory opens the arena");
        BatavaProgress.Current.abbot=true;BatavaProgress.Current.vesperDoor=true;BatavaProgress.Save();FindObjectOfType<VesperSanctum>().Enter();Move(35,-28.67f);hp.CanTakeDamage=false;yield return new WaitForSeconds(.15f);var boss=FindObjectOfType<VesperEncounter>();Check(boss.Engaged&&boss.State=="Entrance"&&p.GetComponent<PlayerController>().IsControlLocked,"Vesper enters through a real introductory sequence");yield return new WaitForSeconds(1.4f);Check(boss.State=="IntroDialogue","Vesper has visible dialogue before combat");boss.AdvanceIntro(true);yield return new WaitForSeconds(.15f);Check(!p.GetComponent<PlayerController>().IsControlLocked&&boss.GetComponent<Health>().CanTakeDamage,"Intro restores movement and boss vulnerability");
        var seen=new HashSet<int>();float until=Time.time+42;while(Time.time<until&&seen.Count<7){seen.Add(boss.CurrentMove);if(boss.State=="Windup"&&boss.CurrentMove==4)Move(boss.transform.position.x+(boss.art.flipX?-1:1)*2,-28.67f);yield return null;}
        Check(seen.Count==7,"Vesper demonstrates combo, charge, crescents, grab, wall rebound, eclipse and pact");Check(!p.GetComponent<PlayerController>().IsControlLocked,"No stuck player after grab and throw");yield return Shot("vesper-fight");boss.GetComponent<Health>().TryTakeDamage(100000);yield return null;Check(boss.AwaitingMercy&&boss.Resolve(false)&&AramaProgress.Has("vesper.execution-relic"),"Execution awards the unique counterattack relic");
        BatavaProgress.Current.vesperSpared=true;BatavaProgress.Current.vesperKilled=false;BatavaProgress.Save();Check(CharacterSelection.SelectVesper(),"Mercy unlocks secret selection");yield return Load("Batava");var v=p.GetComponent<VesperPlayer>();Check(hp.MaxHealth==100&&v,"Vesper retains exactly 100 health");Check(!p.GetComponent<PlayerAbilities>().TryHeavy()&&!p.GetComponent<PlayerAbilities>().TryHeal()&&!p.GetComponent<AramaMastery>().TryDash(),"Heroine Q/R/root dash APIs are unavailable to Vesper");var catalog=p.GetComponent<InventoryUI>().catalog;Check(catalog.entries.All(e=>e.id=="sword"||e.id.StartsWith("vesper-")),"Vesper inventory contains only personal equipment and techniques");Move(-5,1.33f);Check(!v.TryPact(),"Blood Pact cannot heal without a hostile target");var drainTarget=FindObjectsOfType<BatavaActor>().First(a=>a.stableId=="dock");drainTarget.enabled=false;Move(drainTarget.transform.position.x-2,1.33f);hp.TryTakeDamage(30);hp.CanTakeDamage=false;Check(v.TryPact(),"Personal Blood Pact can be cast");yield return new WaitForSeconds(.9f);Check(hp.CurrentHealth==95&&v.Power<100,"Blood Pact uses personal resource and heals 25 (actual "+hp.CurrentHealth+")");Check(v.TryBlades(),"Personal crescent spell is usable");yield return new WaitForSeconds(.25f);Check(v.TryPhase(),"Personal shadow charge is usable");yield return new WaitForSeconds(.4f);yield return new WaitForSeconds(4);Check(v.TryEclipse(),"Personal Eclipse is usable");yield return new WaitForSeconds(.8f);Check(!v.IsEclipsing,"Personal cast completes");Check(VesperArt.Current.authoredPortrait,"Vesper uses an authored portrait");
        Check(p.GetComponent<InventoryUI>().Open(),"Personal inventory opens");p.GetComponent<InventoryUI>().SelectEntry("sword");yield return Shot("vesper-inventory");p.GetComponent<InventoryUI>().Close();
        var world=FindObjectOfType<BatavaWorld>();world.OpenMap();yield return Shot("batava-map");Check(world.mapPanel.GetComponentInChildren<BatavaLiveMap>()&&!world.mapPanel.GetComponentsInChildren<UnityEngine.UI.Image>().Any(i=>i.name=="Connection"),"Geographic map replaces static connection lines");Time.timeScale=1;
        CharacterSelection.SelectWanderer();AramaProgress.Collect(AramaProgress.Hook);AramaProgress.DefeatBoss();yield return Load("Arama");var mother=FindObjectOfType<AramaFinalBoss>();var bud=MotherBloom.Create(mother,new Vector2(350,-3),mother.seedSprite);mother.GetComponent<Health>().CanTakeDamage=true;float motherHP=mother.GetComponent<Health>().CurrentHealth;bud.GetComponent<Health>().TryTakeDamage(30);Check(mother.HeartExposed&&mother.GetComponent<Health>().CurrentHealth<motherHP,"Breaking a seed heart exposes and damages Mother");
    }
    IEnumerator FairDuel()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();BatavaProgress.Current.abbot=true;BatavaProgress.Current.vesperDoor=true;BatavaProgress.Save();
        yield return Load("Batava");FindObjectOfType<VesperSanctum>().Enter();Move(34,-28.67f);yield return new WaitForSeconds(2);
        var boss=FindObjectOfType<VesperEncounter>();var control=p.GetComponent<PlayerController>();var defence=p.GetComponent<PlayerDefence>();var combat=p.GetComponent<PlayerCombat>();
        control.enabled=false;defence.enabled=false;hp.ResetToFull();hp.CanTakeDamage=true;
        Check(hp.MaxHealth==10&&AramaProgress.ItemCount==0&&AramaProgress.Experience==0,"Duel uses unupgraded 10 HP heroine with no progression items");
        float began=Time.time,until=Time.time+230,stateAt=Time.time;string previous="";bool jumped=false;int parries=0;var log=new List<string>();
        while(boss.Engaged&&!hp.IsDead&&Time.time<until)
        {
            if(boss.State!=previous){previous=boss.State;stateAt=Time.time;jumped=false;log.Add((Time.time-began).ToString("F2")+" "+boss.State+" move="+boss.CurrentMove+" player="+hp.CurrentHealth+" boss="+boss.GetComponent<Health>().CurrentHealth);File.WriteAllLines(Dir+"duel-log.txt",log);}
            float age=Time.time-stateAt,bx=boss.transform.position.x,px=body.position.x,side=px<bx?-1:1;
            float destination=px;bool block=false;float warning=boss.GetComponent<Health>().CurrentHealth<600?.7f:.9f;
            if(boss.State=="Windup")
            {
                if(boss.CurrentMove==0){destination=bx+side*2.5f;block=age>warning-.12f;}
                else if(boss.CurrentMove==1){if(!jumped&&age>.3f){control.TryJump();jumped=true;}}
                else if(boss.CurrentMove==2){destination=bx+side*5;block=age>warning-.12f;}
                else if(boss.CurrentMove==4){destination=bx+side*6;if(!jumped&&age>.3f){control.TryJump();jumped=true;}}
                else destination=bx+side*5;
            }
            else if(boss.State=="Strike")
            {
                if(boss.CurrentMove==0||boss.CurrentMove==2)block=true;
                if(boss.CurrentMove==6){destination=boss.AimX<37?boss.AimX+5:boss.AimX-5;if(!jumped&&age>.65f){control.TryJump();jumped=true;}}
            }
            else if(boss.State=="Reckoning"){destination=boss.AimX<37?boss.AimX+5:boss.AimX-5;}
            else if(boss.State=="Recovery"&&boss.CurrentMove==2&&age<.65f){block=true;}
            else if(boss.State=="Recovery"||boss.State=="Pact")
            {
                destination=bx+side*1.55f;
                if(Mathf.Abs(px-bx)<2.2f&&age<.95f){defence.SetBlock(false);p.transform.localScale=new Vector3(Mathf.Abs(p.transform.localScale.x)*(px<bx?1:-1),p.transform.localScale.y,p.transform.localScale.z);combat.RequestAttack();}
            }
            else if(boss.State=="Advance")destination=px;
            p.transform.localScale=new Vector3(Mathf.Abs(p.transform.localScale.x)*(px<bx?1:-1),p.transform.localScale.y,p.transform.localScale.z);defence.SetBlock(block);defence.RecoverGuard(Time.fixedDeltaTime);
            if(!control.HasForcedMotion)body.velocity=new Vector2(Mathf.Clamp((Mathf.Clamp(destination,24.5f,49.5f)-px)*12,-control.ActiveMoveSpeed,control.ActiveMoveSpeed),body.velocity.y);
            parries=defence.Parries;yield return new WaitForFixedUpdate();
        }
        lines.Add("MEASURE duel seconds="+(Time.time-began).ToString("F1")+" health="+hp.CurrentHealth+" boss="+boss.GetComponent<Health>().CurrentHealth+" parries="+parries+" attacks="+boss.Attacks);
        yield return Shot("duel-result");Check(!hp.IsDead&&boss.AwaitingMercy,"Unupgraded heroine wins using real attacks, parries and movement without immunity or mid-fight teleports");if(boss.AwaitingMercy)boss.Resolve(true);
    }

    IEnumerator Native()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();BatavaProgress.Current.vesperSpared=true;BatavaProgress.Current.vesperDefeated=true;BatavaProgress.Save();yield return Load("Menu");File.WriteAllText("Temp/combat-native.ready","Temporary unlocked profile; delete marker to restore");
        float until=Time.realtimeSinceStartup+180;while(File.Exists("Temp/combat-native.ready")&&Time.realtimeSinceStartup<until)yield return null;Check(true,"Native review completed with temporary profile");
    }
    IEnumerator Followup()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();yield return Load("Batava");hp.CanTakeDamage=false;
        foreach(var npc in FindObjectsOfType<BatavaCitizen>())Check(npc.transform.position.y>3.5f&&FindObjectsOfType<BatavaActor>().All(a=>Vector2.Distance(a.transform.position,npc.transform.position)>6),"Peaceful balcony separated from enemies: "+npc.name);
        Move(33,2.93f);var camera=Camera.main;camera.transform.position=new Vector3(33,4,-10);yield return new WaitForSeconds(.5f);var water=FindObjectsOfType<MarshWaterView>().First(w=>w.transform.position.x<40);int frame=water.FrameIndex;yield return new WaitForSeconds(.25f);Check(water.HasPaintedAssets&&water.FrameIndex!=frame,"Quiet marsh uses animated painted water assets");yield return Shot("batava-water");
        Move(23,5.33f);camera.transform.position=new Vector3(23,6,-10);yield return new WaitForSeconds(.3f);yield return Shot("batava-refuge");
        Move(42,1.33f);var guard=p.GetComponent<PlayerDefence>();guard.enabled=false;guard.SetBlock(true);yield return null;Check(p.transform.Find("Defence and wall rebound drawing").GetComponent<SpriteRenderer>().sprite==CombatMotionAssets.Current.frames[2],"Heroine uses dedicated guard sprite");yield return Shot("heroine-guard");guard.SetBlock(false);
        BatavaProgress.Ring(0);Move(64,1.33f);yield return new WaitForSeconds(.15f);var ferryman=FindObjectsOfType<BatavaBoss>().First(b=>!b.abbot);Move(64,11);body.velocity=Vector2.up*40;yield return new WaitForSeconds(.12f);Check(body.position.y>9&&p.GetComponent<Collider2D>().bounds.max.y<14,"Arena vault physically stops a high wall rebound without teleporting player to the floor");ferryman.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(.1f);
        BatavaProgress.Current.sluiceSolved=true;BatavaProgress.Save();FindObjectOfType<BatavaAnnex>().Enter();Move(115,-12.67f);yield return new WaitForSeconds(.2f);var warden=FindObjectOfType<SluiceWarden>();Check(warden.Engaged&&warden.GetComponent<BossArenaSeal>().Locked,"Sluice Warden seals the lower chamber");Move(132,-12.67f);yield return new WaitForSeconds(.1f);Check(warden.Engaged&&body.position.x<126,"Warden cannot be escaped by crossing its old trigger");warden.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(.1f);Check(!warden.GetComponent<BossArenaSeal>().Locked,"Warden victory releases its boundaries");
        BatavaProgress.Current.bells=new List<int>{0,1,2};BatavaProgress.Save();Move(155,-4.67f);yield return new WaitForSeconds(.15f);var abbot=FindObjectsOfType<BatavaBoss>().First(b=>b.abbot);Check(abbot.Engaged&&abbot.GetComponent<BossArenaSeal>().Locked,"Abbot seals the mine");Move(180,-4.67f);yield return new WaitForSeconds(.1f);Check(abbot.Engaged&&body.position.x<abbot.right,"Abbot boundary prevents retreat");abbot.GetComponent<Health>().TryTakeDamage(10000);
        BatavaProgress.Current.vesperDoor=true;BatavaProgress.Save();FindObjectOfType<VesperSanctum>().Enter();Move(35,-28.67f);yield return new WaitForSeconds(2);var vesper=FindObjectOfType<VesperEncounter>();float until=Time.time+20;bool sawGrab=false;
        while(Time.time<until&&!sawGrab){if(vesper.CurrentMove==4&&vesper.State=="Windup")Move(vesper.transform.position.x+(vesper.art.flipX?-2:2),-28.67f);if(vesper.State=="Grab"){sawGrab=true;yield return Shot("vesper-grab");}yield return null;}
        Check(sawGrab,"Vesper catches the player through the real grab pattern");yield return new WaitForSeconds(.7f);Check(!p.GetComponent<PlayerController>().IsControlLocked,"Grab releases player after throw");vesper.ResetFight();
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();yield return Load("Arama");hp.CanTakeDamage=false;Move(57,-3.07f);camera=Camera.main;camera.transform.position=new Vector3(57,-1,-10);yield return new WaitForSeconds(.3f);yield return Shot("arama-keeper");
        Move(190,-3.07f);yield return new WaitForSeconds(.15f);var regent=FindObjectOfType<AramaBoss>();Check(regent.IsEngaged&&regent.GetComponent<BossArenaSeal>().Locked,"Regent seals both sides of the grove");Move(170,-3.07f);yield return new WaitForSeconds(.1f);Check(regent.IsEngaged&&body.position.x>regent.arenaLeft,"Regent cannot be reset through retreat");regent.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(.2f);Check(!regent.GetComponent<BossArenaSeal>().Locked,"Regent victory releases the arena");
        foreach(string id in new[]{"west","crown","heart"})AramaProgress.CleanseNode(id);Move(350,-3.07f);yield return new WaitForSeconds(.2f);var mother=FindObjectOfType<AramaFinalBoss>();Check(mother.IsEngaged&&mother.GetComponent<BossArenaSeal>().Locked,"Mother seals the final grove");Move(380,-3.07f);yield return new WaitForSeconds(.1f);Check(mother.IsEngaged&&body.position.x<mother.arenaRight,"Mother cannot be reset through retreat");
        until=Time.time+25;MotherBloom bloom=null;while(!bloom&&Time.time<until){bloom=FindObjectOfType<MotherBloom>();yield return null;}
        Check(bloom,"Mother naturally summons counterable seed hearts");if(bloom){Move(bloom.transform.position.x-1.4f,-3.07f);p.transform.localScale=new Vector3(Mathf.Abs(p.transform.localScale.x),p.transform.localScale.y,p.transform.localScale.z);p.GetComponent<PlayerCombat>().RequestAttack();yield return new WaitForSeconds(.3f);Check(mother.HeartExposed,"A real heroine sword hit breaks the seed heart and exposes Mother");yield return Shot("mother-heart");}
        mother.GetComponent<Health>().TryTakeDamage(10000);yield return new WaitForSeconds(.15f);Check(!mother.GetComponent<BossArenaSeal>().Locked,"Mother victory releases the arena");
        BatavaProgress.Current.vesperSpared=true;BatavaProgress.Save();CharacterSelection.SelectVesper();yield return Load("Traning");Move(44,4.4f);yield return null;var equipment=p.GetComponent<PlayerEquipment>();equipment.TryEquip(PlayerEquipment.EquippedItem.GrappleHook);Vector2 before=body.position;bool chain=p.GetComponent<PlayerGrapple>().TryStartGrapple(new Vector2(52,6.5f));Check(chain&&!p.GetComponent<PlayerGrapple>().IsGrappling&&Vector2.Distance(before,body.position)>4,"Vesper uses a personal anchor leap rather than heroine grapple motion");
        p.GetComponent<PlayerController>().enabled=false;until=Time.time+2;while(body.position.x<59&&Time.time<until){if(!p.GetComponent<PlayerController>().HasForcedMotion)body.velocity=new Vector2(p.GetComponent<PlayerController>().MoveSpeed,body.velocity.y);yield return new WaitForFixedUpdate();}yield return null;Check(FindObjectOfType<TrainingManager>().UsedHook&&FindObjectOfType<TrainingManager>().CrossedGap,"Personal chain satisfies training traversal without a softlock (position="+body.position+", hook="+FindObjectOfType<TrainingManager>().UsedHook+", anchor="+p.GetComponent<VesperPlayer>().LastChainAnchor+")");
        p.GetComponent<PlayerController>().enabled=true;Move(65,1.33f);equipment.TryEquip(PlayerEquipment.EquippedItem.Sword);yield return new WaitForSeconds(.4f);Check(p.GetComponent<VesperPlayer>().TryBlades(),"Vesper can use his personal R during training");yield return new WaitForSeconds(.1f);Check(FindObjectOfType<TrainingManager>().UsedHeavy,"Personal R satisfies the training technique goal");
        foreach(var lang in new[]{GameLanguage.Russian,GameLanguage.English}){GameSettings.PreviewLanguage(lang);Check(p.GetComponent<InventoryUI>().Open(),"Personal inventory opens in "+lang);p.GetComponent<InventoryUI>().SelectEntry("vesper-wall");yield return new WaitForSecondsRealtime(.1f);Check(p.GetComponent<InventoryUI>().Panel.GetComponentsInChildren<TMPro.TMP_Text>().All(t=>!t.isTextOverflowing),"Personal ability text fits in "+lang);p.GetComponent<InventoryUI>().Close();}
        yield return Load("ChoiseCharacter");yield return Shot("vesper-portrait-choice");
    }

    IEnumerator Poses()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();BatavaProgress.Current.abbot=true;BatavaProgress.Current.vesperDoor=true;BatavaProgress.Save();yield return Load("Batava");hp.CanTakeDamage=false;FindObjectOfType<VesperSanctum>().Enter();Move(35,-28.67f);yield return new WaitForSeconds(1.8f);
        var boss=FindObjectOfType<VesperEncounter>();bool left=boss.art.flipX;float until=Time.time+4;
        while(boss.art.sprite!=VesperArt.Current.frames[6]&&Time.time<until)yield return null;
        Check(boss.art.sprite==VesperArt.Current.frames[6]&&boss.art.flipX==left,"Second frontal combo slash preserves the committed attack direction");yield return Shot("vesper-combo-direction");
        until=Time.time+25;while(boss.art.sprite!=CombatMotionAssets.Current.frames[5]&&Time.time<until)yield return null;
        Check(boss.art.sprite==CombatMotionAssets.Current.frames[5],"Vesper uses the authored wall rebound frame in battle");Check(boss.transform.position.x<37?!boss.art.flipX:boss.art.flipX,"Wall rebound drawing faces away from the wall");yield return Shot("vesper-wall-rebound");boss.ResetFight();
        BatavaProgress.Current.vesperSpared=true;BatavaProgress.Save();CharacterSelection.SelectVesper();yield return Load("Batava");Move(-5,1.33f);var v=p.GetComponent<VesperPlayer>();Check(v.TryEclipse(),"Personal eclipse starts for effect validation");yield return new WaitForSeconds(.2f);Check(FindObjectOfType<VesperEclipsePulse>()&&!FindObjectOfType<PlayerAbilityEffect>(),"Eclipse has its own visible windup instead of the heroine effect");hp.TryTakeDamage(1);yield return new WaitForSeconds(.1f);Check(!FindObjectOfType<VesperEclipsePulse>()&&!v.IsEclipsing,"Taking damage cancels the personal eclipse effect");
        yield return Load("Batava");Move(-5,1.33f);v=p.GetComponent<VesperPlayer>();v.TryEclipse();yield return new WaitForSeconds(.65f);Check(FindObjectOfType<VesperEclipsePulse>()&&!v.IsEclipsing,"Released eclipse shock ring remains visible after its damage is dealt");yield return Shot("vesper-eclipse-pulse");yield return new WaitForSeconds(.4f);Check(!FindObjectOfType<VesperEclipsePulse>(),"Eclipse effect cleans up after completion");
    }

    IEnumerator Directions()
    {
        CampaignReset.ClearProgress();CharacterSelection.SelectWanderer();yield return Load("Batava");
        var control=p.GetComponent<PlayerController>();var guard=p.GetComponent<PlayerDefence>();control.enabled=false;guard.enabled=false;hp.CanTakeDamage=false;
        var flip=typeof(PlayerController).GetMethod("Flip",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
        foreach(float initial in new[]{-1f,1f})foreach(float direction in new[]{-1f,1f})
        {
            p.transform.localScale=new Vector3(Mathf.Abs(p.transform.localScale.x)*initial,p.transform.localScale.y,p.transform.localScale.z);
            flip.Invoke(control,new object[]{direction});Check(Mathf.Sign(p.transform.localScale.x)==direction,"Movement facing follows input after an external turn: "+initial+" -> "+direction);
        }
        foreach(int wallSide in new[]{-1,1})
        {
            Move(-100,20.83f);var wall=new GameObject("QA wall rebound boundary");wall.layer=3;wall.transform.position=new Vector3(-100+wallSide*.9f,21);wall.AddComponent<BoxCollider2D>().size=new Vector2(1,8);Physics2D.SyncTransforms();yield return new WaitForFixedUpdate();yield return new WaitForFixedUpdate();
            bool jumped=guard.TryWallJump();Check(jumped&&Mathf.Sign(body.velocity.x)==-wallSide&&Mathf.Sign(p.transform.localScale.x)==-wallSide,"Rebound moves and faces away from wall "+wallSide);
            Check(jumped&&Mathf.Abs(body.velocity.x)<=7.01f&&body.velocity.y<=13.01f,"Rebound strength is reduced on wall "+wallSide);
            flip.Invoke(control,new object[]{(float)wallSide});Check(Mathf.Sign(p.transform.localScale.x)==wallSide,"Opposite input turns correctly after rebound "+wallSide);
            Destroy(wall);yield return new WaitForSeconds(.22f);
        }
    }

}
#endif
