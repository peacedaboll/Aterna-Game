using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Aterna.Arama;

[RequireComponent(typeof(Health),typeof(BoxCollider2D))]
public sealed class FinalEncounter:MonoBehaviour
{
    public int kind;public float left,right,floor;public SpriteRenderer art;public FinalTrial trial;
    public bool Engaged{get;private set;}public bool Finished{get;private set;}public bool DeathFinished{get;private set;}
    public string State{get;private set;}="Idle";public int Move{get;private set;}public int Attacks{get;private set;}public float AimX{get;private set;}public float SafeX{get;private set;}public float FrozenUntil;
    public float Facing=>side;public float WarningDuration{get;private set;}
    public bool RequiresSafeLane=>Engaged&&(State=="Windup"||State=="Strike")&&(Move==3||Move==9||Move==10);
    int phaseIndex=1;public int Phase=>phaseIndex;
    public float FullHealth{get;private set;}
    public bool ChangingPhase{get;private set;}
    public float LimitDamage(float amount)=>ChangingPhase?0:amount;
    public string Title=>RootwaysText.Pick(new[]{"ПЕВЧИЙ КОРНЯ","КОТЕЛЬНЫЙ СМОТРИТЕЛЬ","СЕРАФИМ СТРЕЛКИ","БЕЗЫМЯННЫЙ ЧАС"}[kind],new[]{"ROOT CANTOR","FURNACE WARDEN","DIAL SERAPH","THE NAMELESS HOUR"}[kind]);
    Health hp,target;PlayerController player;Vector3 home;Coroutine routine;Canvas hud;Image bar;TMPro.TMP_Text title;SpriteRenderer rim;float side=1,hurt,visualStateAt;string previousState="";int frame;bool interrupted;
    readonly List<GameObject> warnings=new List<GameObject>();
    void Awake(){hp=GetComponent<Health>();FullHealth=hp.MaxHealth;home=transform.position;hp.CanTakeDamage=false;hp.Died+=Death;hp.Damaged+=Hurt;}
    void Start()
    {
        player=FindObjectOfType<PlayerController>();if(player)target=player.GetComponent<Health>();Finished=kind==3?ClockProgress.Finale.bossDefeated:ClockProgress.Finale.trials.Contains(kind);
        var seal=gameObject.AddComponent<BossArenaSeal>();seal.Configure(left,right,floor,()=>Engaged);var pressure=gameObject.AddComponent<BossProximityPressure>();pressure.closeDistance=kind==3?2.4f:2.1f;pressure.repeatHealthFraction=.15f;
        hud=AternaUIStyle.Canvas("Final encounter health",36);var panel=AternaUIStyle.Box(hud.transform,"Frame",new Vector2(0,445),new Vector2(1040,110),AternaUIStyle.Ink);AternaUIStyle.Frame(panel,null);title=AternaUIStyle.Label(panel.transform,"Name",new Vector2(0,25),new Vector2(970,40),27,null);title.text=Title;bar=AternaUIStyle.Meter(panel.transform,"Health",new Vector2(0,-20),new Vector2(940,16),AternaUIStyle.Blood);hud.gameObject.SetActive(false);
        if(art){var glow=new GameObject("Final boss phase rim");glow.transform.SetParent(art.transform.parent,false);rim=glow.AddComponent<SpriteRenderer>();rim.sortingLayerID=art.sortingLayerID;rim.sortingOrder=art.sortingOrder-1;}
        if(Finished){DeathFinished=true;art.enabled=false;GetComponent<Collider2D>().enabled=false;}
    }
    public bool Begin()
    {
        if(Engaged||Finished||!player||target.IsDead||Time.timeScale<=0||!(kind==3?ClockProgress.Finale.trials.Count==3&&ClockProgress.Finale.convergence:trial&&trial.Ready))return false;
        Engaged=true;phaseIndex=1;hp.SetBaseHealth(FullHealth*.34f);hp.CanTakeDamage=true;hud.gameObject.SetActive(true);routine=StartCoroutine(Pattern());return true;
    }
    public bool BeginRage()
    {
        if(!Engaged||Finished||Phase>=3||ChangingPhase)return false;
        ReleaseCaptive();if(routine!=null)StopCoroutine(routine);ChangingPhase=true;hp.CanTakeDamage=false;hp.IncomingDamageScale=1;State="Rage";frame=13;ClearWarnings();
        foreach(var shot in FindObjectsOfType<ClockShot>())if(shot.Owner==hp)Destroy(shot.gameObject);
        routine=StartCoroutine(Rage());return true;
    }
    IEnumerator Rage()
    {
        EncounterCameraShake.Play(.65f,.08f);if(kind==3)DistinctEncounterAudio.Cue(true,"warn");else Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);
        yield return new WaitForSeconds(.7f);phaseIndex++;frame=9;
        BriarBurst.Spawn((Vector2)transform.position+Vector2.up*2,Vector2.up,30,kind==1?new Color(1,.4f,.12f):kind==2?new Color(.5f,.8f,1):new Color(.8f,.3f,.6f));
        hp.SetBaseHealth(FullHealth*.33f);hp.CanTakeDamage=false;
        yield return new WaitForSeconds(1.05f);ChangingPhase=false;hp.CanTakeDamage=true;routine=StartCoroutine(Pattern());
    }
    void Update()
    {
        if(Finished)return;if(!player)return;
        if(!Engaged&&player.transform.position.x>left+.5f&&player.transform.position.x<right-.5f&&Mathf.Abs(player.transform.position.y-floor)<12)Begin();
        if(Engaged&&target.IsDead){ResetFight();return;}
        if(State!=previousState){previousState=State;visualStateAt=Time.time;}float age=Time.time-visualStateAt;
        title.text=Title+" · "+(ChangingPhase?RootwaysText.Pick("ЯРОСТЬ","ENRAGED"):Phase+" / 3");AternaUIStyle.Fill(bar,hp.CurrentHealth/hp.MaxHealth,940);if(FinalArtSet.Current)FinalArtSet.Current.Draw(art,kind,Time.time<hurt?12:State=="Windup"?age>.4f?9:8:State=="Strike"?age>.15f?11:10:State=="Recovery"&&age<.2f?11:State=="Idle"||State=="Recovery"?kind==2?4+(int)(Time.time*7)%4:(int)(Time.time*4)%4:State=="Advance"?4+(int)(Time.time*9)%4:frame,kind==3?5.7f:kind==0?4.2f:4.5f);if(kind==2&&FinalArtSet.Current)art.transform.localPosition+=Vector3.up*(.65f+.12f*Mathf.Sin(Time.time*3));art.flipX=side<0;
        art.color=ChangingPhase?Color.Lerp(Color.white,new Color(1,.25f,.2f),.5f+.25f*Mathf.Sin(Time.time*12)):Phase==3?new Color(1,.68f,.65f):Phase==2?new Color(1,.86f,.75f):Color.white;
        if(hidden)art.color=new Color(1,1,1,0);if(rim&&art){rim.enabled=!hidden;rim.sprite=art.sprite;rim.flipX=art.flipX;rim.transform.localPosition=art.transform.localPosition;rim.transform.localScale=art.transform.localScale*1.075f;Color glow=kind==0?new Color(.44f,1,.48f):kind==1?new Color(1,.38f,.12f):kind==2?new Color(.38f,.8f,1):new Color(.75f,.3f,1);float intensity=ChangingPhase?.52f:Phase==3?.34f:Phase==2?.25f:.16f;rim.color=new Color(glow.r,glow.g,glow.b,intensity*(.88f+.12f*Mathf.Sin(Time.time*4)));}
    }
    IEnumerator Pattern()
    {
        int turn=0;yield return new WaitForSeconds(.8f);
        while(Engaged)
        {
            while(Time.time<FrozenUntil)yield return null;
            State="Advance";float gap=player.transform.position.x-transform.position.x;side=gap<0?-1:1;float to=Mathf.Clamp(player.transform.position.x-side*(kind==0?3.5f:5),left+3,right-3);
            for(float t=0;t<.55f;t+=Time.deltaTime){transform.position=Vector3.MoveTowards(transform.position,new Vector3(to,floor),Time.deltaTime*(kind==1?2.6f:3.7f)*PhaseTempo);yield return null;}
            side=player.transform.position.x<transform.position.x?-1:1;Move=SelectMove(turn++);
            if(player.transform.position.y>floor+4&&turn%2==0)Move=9;
            AimX=Mathf.Clamp(player.transform.position.x,left+2,right-2);float start=transform.position.x,end=Mathf.Clamp(AimX-side*1.5f,left+2,right-2);float warning=Move==3?Mathf.Max(1.4f,(right-left-4)/3/Mathf.Max(1,player.MoveSpeed)+.25f):Move==4?1.3f:kind==3&&Phase==3?.9f:1.1f;
            warning=Move>=5?Mathf.Max(1.15f,Move==9?1.6f:1.15f):warning;warning*=DifficultyRules.Tempo;
            if(Move==10){float edge=left+3+(right-left-4)/3;warning=Mathf.Max(warning,Mathf.Max(0,edge-player.transform.position.x)/Mathf.Max(1,player.MoveSpeed)+.3f);}
            float span=(right-left-4)/3;int zone=Mathf.Clamp((int)((AimX-left-2)/span),0,2),safe=zone==1?(AimX<(left+right)*.5f?0:2):1;WarningDuration=warning;SafeX=left+2+span*(safe+.5f);
            if(Move!=3&&Move!=10)warning=Mathf.Max(.85f,warning/Mathf.Sqrt(PhaseTempo));WarningDuration=warning;missedGrab=false;interrupted=false;State="Windup";frame=8;hp.IncomingDamageScale=.65f;
            if(Move>=5)SignatureWarning(Move,warning);else if(Move==0)Warn(start+side*3,6,warning,false);else if(Move==1)Warn((start+end)*.5f,Mathf.Abs(start-end)+4,warning,false);else if(Move==2){Warn(AimX,2.7f,warning,true);if(kind==3&&Phase==3){Warn(AimX-4,2.7f,warning,true);Warn(AimX+4,2.7f,warning,true);}}else if(Move==3){for(int z=0;z<3;z++)if(z!=safe)Warn(left+2+span*(z+.5f),span-.3f,warning,true);}else Warn((left+right)*.5f,right-left,warning,false);
            if(kind==3)DistinctEncounterAudio.Cue(true,"warn");else Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);yield return new WaitForSeconds(warning);while(Time.time<FrozenUntil)yield return null;
            if(!interrupted)
            {
                State="Strike";frame=10;Attacks++;if(kind==3)DistinctEncounterAudio.Cue(true,"strike");
                if(Move>=13)yield return NewSignature(Move);else if(Move>=5)yield return Signature(Move,start,end);else if(Move==0)Hit(start+side*3,6,2,3);
                else if(Move==1){for(float t=0;t<.45f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(start,end,t/.45f),floor);Hit(transform.position.x+side,3.5f,2,3);if(interrupted)break;yield return null;}}
                else if(Move==2){float sky=Mathf.Min(floor+13.5f,Mathf.Max(floor+8,player.transform.position.y+5));ClockShot.Spawn(new Vector2(AimX,sky),Vector2.down*10,hp,2);if(kind==3&&Phase==3){ClockShot.Spawn(new Vector2(AimX-4,sky),Vector2.down*10,hp,2);ClockShot.Spawn(new Vector2(AimX+4,sky),Vector2.down*10,hp,2);}}
                else if(Move==3){for(int z=0;z<3;z++)if(z!=safe){float x=left+2+span*(z+.5f);Hit(x,span-.3f,kind==3?Mathf.Max(2,target.MaxHealth*.15f):2,14);BriarBurst.Spawn(new Vector2(x,floor+1),Vector2.up,14,new Color(.8f,.6f,1));}}
                else{ClockShot.Spawn(new Vector2(left+1,floor+.65f),Vector2.right*8,hp,2);ClockShot.Spawn(new Vector2(right-1,floor+.65f),Vector2.left*8,hp,2);}
                // Pressure and root themes have a second, jumpable ground beat.
                if((kind==0||kind==1)&&Move==2){Warn((left+right)*.5f,right-left,.8f,false);yield return new WaitForSeconds(.8f);Hit((left+right)*.5f,right-left,2,2.7f);}
                // Falling rails are still an active attack until their travel time has elapsed.
                if(Move==9||Move==2&&kind>=2)yield return new WaitForSeconds(.85f);
                yield return new WaitForSeconds(.25f);
            }
            State="Recovery";frame=11;hp.IncomingDamageScale=missedGrab||interrupted?1.25f:1;yield return new WaitForSeconds((missedGrab?1.7f:interrupted?2.2f:kind==3?Phase==3?.8f:1.1f:1.25f)/PhaseTempo*DifficultyRules.Tempo);
        }
    }
    int SelectMove(int turn)
    {
        int[][] root={new[]{0,1,2},new[]{5,0,2,1},new[]{6,16,5,0}};
        int[][] copper={new[]{1,2,3},new[]{7,17,1,3},new[]{8,17,7,3}};
        int[][] dial={new[]{2,3,4},new[]{9,3,4,2},new[]{10,18,9,3}};
        int[][] hour={new[]{13,0,1,14},new[]{13,14,9,12,1},new[]{15,13,14,11,8}};
        var sequence=(kind==0?root:kind==1?copper:kind==2?dial:hour)[Phase-1];return sequence[turn%sequence.Length];
    }
    PlayerController captive;bool hidden,missedGrab;GameObject weakPoint;public int Teleports{get;private set;}public int Grabs{get;private set;}
    public float PhaseTempo=>Phase==1?1:Phase==2?1.16f:1.32f;
    void ReleaseCaptive(){if(captive)captive.CancelBossGrab();captive=null;hidden=false;if(weakPoint)Destroy(weakPoint);weakPoint=null;}
    void PlaceWeakPoint()
    {
        if(kind==3||weakPoint||Phase==1)return;float x=Mathf.Clamp(transform.position.x+(player.transform.position.x<transform.position.x?-5:5),left+3,right-3);weakPoint=new GameObject("Exposed encounter mechanism");weakPoint.layer=gameObject.layer;weakPoint.transform.position=new Vector3(x,floor+(kind==2?3:1));weakPoint.AddComponent<CircleCollider2D>().isTrigger=true;weakPoint.GetComponent<CircleCollider2D>().radius=.65f;var h=weakPoint.AddComponent<Health>();h.SetBaseHealth(24);var drawing=new GameObject("Exposed mechanism art");drawing.transform.SetParent(weakPoint.transform,false);var sr=drawing.AddComponent<SpriteRenderer>();sr.sprite=FinalArtSet.Current.memories[kind%FinalArtSet.Current.memories.Length];sr.sortingOrder=12;sr.color=kind==0?new Color(.4f,1,.6f):kind==1?new Color(1,.6f,.2f):new Color(.4f,.8f,1);sr.transform.localScale=Vector3.one*(1.4f/sr.sprite.bounds.size.y);var p=weakPoint.AddComponent<FinalWeakPoint>();p.owner=this;h.Died+=()=>{if(!Engaged||ChangingPhase)return;interrupted=true;FrozenUntil=Time.time+2.2f;var point=h.transform.position;Destroy(h.gameObject);BriarBurst.Spawn(point,Vector2.up,22);hp.TryTakeDamage(FullHealth*.045f);};
    }
    public void DamageMechanism(float amount){if(weakPoint)weakPoint.GetComponent<Health>().TryTakeDamage(amount);}
    IEnumerator WarpGrab(bool teleport)
    {
        float land=Mathf.Clamp(AimX+(AimX<(left+right)*.5f?3.5f:-3.5f),left+3,right-3);
        if(teleport){DistinctEncounterAudio.Cue(true,"cast");State="Blink";hidden=true;BriarBurst.Spawn((Vector2)transform.position+Vector2.up*2,Vector2.up,20,new Color(.5f,.2f,1));yield return new WaitForSeconds(.18f);transform.position=new Vector3(land,floor);hidden=false;Teleports++;}
        side=player.transform.position.x<transform.position.x?-1:1;float catchX=teleport?transform.position.x+side*2:AimX;
        Warn(catchX,5.2f,.85f,true);State="Snare";frame=9;if(kind==3)DistinctEncounterAudio.Cue(true,"warn");else Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike);yield return new WaitForSeconds(.85f);
        if(!Engaged||ChangingPhase||target.IsDead)yield break;
        if(Mathf.Abs(player.transform.position.x-catchX)<2.6f&&player.transform.position.y<floor+5&&player.BeginBossGrab(new Vector2(player.transform.position.x,floor+2.5f))){
            captive=player;Grabs++;if(kind==3)DistinctEncounterAudio.Cue(true,"grab");State="Grab";frame=10;Vector2 from=player.transform.position,to=(Vector2)transform.position+new Vector2(side*2,3);
            for(float t=0;t<.5f;t+=Time.deltaTime){if(!captive||target.IsDead)break;captive.MoveDuringBossGrab(Vector2.Lerp(from,to,t/.5f));yield return null;}
            if(captive)captive.ReleaseFromBoss(new Vector2(side*11,6),2,.25f);captive=null;
        }else missedGrab=true;
        State="Strike";
    }
    IEnumerator NewSignature(int move)
    {
        if(move==13||move==16){yield return WarpGrab(move==13);}
        else if(move==14){float mirror=left+right-AimX;Hit(AimX,3.2f,2,4);Warn(mirror,3.2f,.9f,true);BriarBurst.Spawn(new Vector2(AimX,floor),Vector2.up,22,new Color(.5f,.2f,1));yield return new WaitForSeconds(.9f);if(!interrupted)Hit(mirror,3.2f,2,4);}
        else if(move==15){Hit((left+right)*.5f,right-left,2,2.4f);yield return new WaitForSeconds(.65f);yield return WarpGrab(true);}
        else if(move==17){PlaceWeakPoint();for(int i=0;i<4;i++){ClockShot.Spawn((Vector2)transform.position+new Vector2(side*2,1.3f),new Vector2(side*8,i%2==0?0:3),hp,2);yield return new WaitForSeconds(.38f);if(interrupted)yield break;}}
        else if(move==18){PlaceWeakPoint();foreach(float offset in new[]{-6f,6f,-3f,3f}){float x=Mathf.Clamp(AimX+offset,left+1,right-1);ClockShot.Spawn(new Vector2(x,floor+10),new Vector2(offset<0?3:-3,-8),hp,2);yield return new WaitForSeconds(.35f);if(interrupted)yield break;}}
    }

    void SignatureWarning(int move,float delay)
    {
        if(move==13||move==16)Warn(AimX,5.2f,delay,true);else if(move==14){Warn(AimX,3.2f,delay,true);Warn(left+right-AimX,3.2f,delay+.9f,true);}else if(move==15)Warn((left+right)*.5f,right-left,delay,false);else if(move==5)Warn(AimX,3,delay,false);
        else if(move==18){foreach(float offset in new[]{-6f,6f,-3f,3f})Warn(Mathf.Clamp(AimX+offset,left+1,right-1),2.2f,delay,true);}
        else if(move==9){foreach(float offset in new[]{-4f,0f,4f})Warn(Mathf.Clamp(AimX+offset,left+1,right-1),2.2f,delay,true);}
        else if(move==10)Warn(left+2+(right-left-4)/6,(right-left-4)/3-.4f,delay,true);
        else if(move==12||move==11)Warn(transform.position.x+side*2,4,delay,false);
        else Warn((left+right)*.5f,right-left,delay,false);
    }
    IEnumerator Signature(int move,float start,float end)
    {
        if(move==5){PlaceWeakPoint();Hit(AimX,3,2,4);BriarBurst.Spawn(new Vector2(AimX,floor),Vector2.up,16,new Color(.3f,.85f,.55f));if(Phase==3){float x=Mathf.Clamp(AimX+(AimX<(left+right)*.5f?4:-4),left+2,right-2);Warn(x,3,.9f,false);yield return new WaitForSeconds(.9f);Hit(x,3,2,4);BriarBurst.Spawn(new Vector2(x,floor),Vector2.up,16,new Color(.3f,.85f,.55f));}}
        else if(move==6){PlaceWeakPoint();for(int i=0;i<Phase+2;i++){ClockShot.Spawn(new Vector2(transform.position.x+side*2,floor+.65f),Vector2.right*side*7*PhaseTempo,hp,2);yield return new WaitForSeconds(.24f);}}
        else if(move==7||move==11){for(int pass=0;pass<2;pass++){if(pass>0){side=player.transform.position.x<transform.position.x?-1:1;start=transform.position.x;end=Mathf.Clamp(player.transform.position.x-side*1.5f,left+2,right-2);Warn((start+end)*.5f,Mathf.Abs(end-start)+3,1,false);yield return new WaitForSeconds(1);}for(float t=0;t<.4f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(start,end,t/.4f),floor);Hit(transform.position.x+side,3,2,3);if(interrupted)yield break;yield return null;}}}
        else if(move==8){PlaceWeakPoint();for(int beat=0;beat<3;beat++){if(interrupted)yield break;Hit((left+right)*.5f,right-left,2,2.4f);BriarBurst.Spawn(new Vector2(transform.position.x,floor),Vector2.up,20,new Color(1,.45f,.15f));if(beat<2){Warn((left+right)*.5f,right-left,1.65f,false);yield return new WaitForSeconds(1.65f);}}}
        else if(move==9){float sky=Mathf.Min(floor+13,Mathf.Max(floor+8,player.transform.position.y+5));foreach(float offset in new[]{-4f,0f,4f})ClockShot.Spawn(new Vector2(Mathf.Clamp(AimX+offset,left+1,right-1),sky),Vector2.down*9,hp,2);}
        else if(move==10){PlaceWeakPoint();float width=(right-left-4)/3;for(int z=0;z<3;z++){float x=left+2+width*(z+.5f);if(z>0){float delay=Mathf.Max(.9f,width/player.MoveSpeed+.15f);Warn(x,width-.4f,delay,true);yield return new WaitForSeconds(delay);}if(interrupted)yield break;Hit(x,width-.4f,2,14);BriarBurst.Spawn(new Vector2(x,floor),Vector2.up,16,new Color(.5f,.7f,1));}}
        else if(move==12){if(Mathf.Abs(player.transform.position.x-transform.position.x)<3.5f&&player.transform.position.y<floor+2.5f&&player.BeginBossGrab((Vector2)transform.position+Vector2.up*2+Vector2.right*side)){captive=player;State="Grab";yield return new WaitForSeconds(.5f);player.ReleaseFromBoss(new Vector2(side*(DifficultyRules.Combat==GameDifficulty.Easy?6:11),6),2,.25f);captive=null;State="Strike";}}
    }
    void Warn(float x,float width,float duration,bool sky){warnings.RemoveAll(w=>!w);var go=new GameObject("Final committed warning");go.transform.position=new Vector3(x,sky&&player.transform.position.y>floor+4?player.transform.position.y-1.33f:floor);go.AddComponent<AramaBossTelegraph>().Setup(width,duration,sky);warnings.Add(go);}
    void Hit(float x,float width,float damage,float height)
    {
        if(!Engaged||target.IsDead||player.IsControlLocked)return;Vector2 p=player.transform.position;if(Mathf.Abs(p.x-x)>width*.5f+.25f||p.y>floor+height||p.y<floor-.5f)return;
        var guard=player.GetComponent<PlayerDefence>();int before=guard?guard.Parries:0;bool hit=target.TryTakeDamageFrom(damage,transform.position);if(guard&&guard.Parries>before){interrupted=true;hp.TryTakeDamage(35);}if(hit)player.ApplyBossKnockback(new Vector2(Mathf.Sign(p.x-transform.position.x)*6,3),.15f);
    }
    public void Interrupt(){if(Engaged&&State=="Windup"){interrupted=true;FrozenUntil=Time.time+.5f;}}
    void Hurt(float amount){hurt=Time.time+.16f;}
    public void ResetFight(){ReleaseCaptive();if(routine!=null)StopCoroutine(routine);routine=null;Engaged=false;ChangingPhase=false;phaseIndex=1;hp.SetBaseHealth(FullHealth);hp.CanTakeDamage=false;hp.IncomingDamageScale=1;transform.position=home;State="Idle";FrozenUntil=0;if(art)art.color=Color.white;if(hud)hud.gameObject.SetActive(false);ClearWarnings();}
    void Death()
    {
        if(routine!=null)StopCoroutine(routine);Engaged=false;Finished=true;State="Death";GetComponent<Collider2D>().enabled=false;hud.gameObject.SetActive(false);ClearWarnings();
        if(kind==3){ClockProgress.Finale.bossDefeated=true;ClockProgress.SaveFinal();AramaProgress.AwardExperience("zero.nameless-hour",160);}
        else{if(!ClockProgress.Finale.prepared.Contains(kind))ClockProgress.Finale.prepared.Add(kind);if(!ClockProgress.Finale.trials.Contains(kind))ClockProgress.Finale.trials.Add(kind);ClockProgress.SaveFinal();AramaProgress.AwardExperience("zero.trial."+kind,70);}
        StartCoroutine(Collapse());
    }
    IEnumerator Collapse(){ReleaseCaptive();if(rim)rim.enabled=false;if(kind==3)DistinctEncounterAudio.Cue(true,"death");else Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossDeath);for(float t=0;t<1.6f;t+=Time.deltaTime){if(FinalArtSet.Current)FinalArtSet.Current.Draw(art,kind,13+Mathf.Min(2,(int)(t*2)),kind==3?5.7f:4.4f);art.color=new Color(1,1,1,Mathf.Clamp01((1.6f-t)/.5f));yield return null;}art.enabled=false;DeathFinished=true;if(kind==3)FindObjectOfType<FinalEnding>()?.Begin();}
    void ClearWarnings(){foreach(var w in warnings)if(w)Destroy(w);warnings.Clear();}
    void OnDestroy(){ReleaseCaptive();ClearWarnings();if(hp){hp.Died-=Death;hp.Damaged-=Hurt;}if(hud)Destroy(hud.gameObject);}
}
