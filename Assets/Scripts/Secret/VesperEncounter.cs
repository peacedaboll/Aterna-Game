using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Aterna.Arama;
using Aterna.Batava;
using System.Collections.Generic;

public sealed class VesperEncounter:MonoBehaviour
{
    static VesperEncounter active;
    public static bool StoryActive=>active&&active.isActiveAndEnabled&&(active.AwaitingMercy||active.State=="Entrance"||active.State=="IntroDialogue"||active.State=="Departure"||active.State=="Execution");
    bool advanceIntro,skipIntro,storyLock;Canvas survey;
    public void AdvanceIntro(bool skip=false){advanceIntro=true;skipIntro=skip;}
    void LockStory(bool held){storyLock=held;if(player)player.GetComponent<PlayerController>().SetCinematicControl(held);}
    public SpriteRenderer art;public TMP_Text prompt;public float left=22,right=52,floor=-30;
    public bool Engaged{get;private set;}public bool AwaitingMercy{get;private set;}public string State{get;private set;}="Idle";
    public int Attacks{get;private set;}public int Interruptions{get;private set;}
    public int CurrentMove{get;private set;}public float AimX{get;private set;}
    Health hp,target;GameObject player;Vector3 home;Coroutine fight;Image bar;Canvas hud,dialogue;TMP_Text words;int pose;float hurtUntil;bool interrupted,resolved;Vector3 artScale;float facing=1;int proximity;bool pactBroken;PlayerController captive;readonly List<GameObject> warnings=new List<GameObject>();
    void Start(){active=this;var surveyObject=GameObject.Find("Batava live survey");if(surveyObject)survey=surveyObject.GetComponent<Canvas>();home=transform.position;hp=GetComponent<Health>();hp.SetBaseHealth(1200);hp.CanTakeDamage=false;hp.Died+=Defeated;hp.Damaged+=Hurt;player=GameObject.FindGameObjectWithTag("Player");if(player)target=player.GetComponent<Health>();artScale=art.transform.localScale;BuildHud();resolved=BatavaProgress.Current.vesperSpared||BatavaProgress.Current.vesperKilled;art.enabled=BatavaProgress.Current.vesperDefeated&&!resolved;if(resolved){GetComponent<Collider2D>().enabled=false;AramaProgress.AwardExperience("batava.vesper",150);}}
    void BuildHud(){hud=AternaUIStyle.Canvas("Vesper boss HUD",35);var panel=AternaUIStyle.Box(hud.transform,"Boss frame",new Vector2(0,445),new Vector2(1040,110),AternaUIStyle.Ink);AternaUIStyle.Frame(panel,null);AternaUIStyle.Label(panel.transform,"Name",new Vector2(0,25),new Vector2(970,40),27,null).gameObject.AddComponent<LocalizedText>().SetKey("boss.vesper");bar=AternaUIStyle.Meter(panel.transform,"Health",new Vector2(0,-20),new Vector2(940,16),AternaUIStyle.Blood);hud.gameObject.SetActive(false);}
    public bool Begin(){if(Time.timeScale<=0||BatavaProgress.Current.vesperDefeated||Engaged||resolved||AwaitingMercy||!target||target.IsDead)return false;Engaged=true;hp.CanTakeDamage=true;hp.IncomingDamageScale=.18f;hud.gameObject.SetActive(false);hp.CanTakeDamage=false;fight=StartCoroutine(Entrance());return true;}
    public bool ResumeJudgement(){if(!BatavaProgress.Current.vesperDefeated||resolved||Engaged||AwaitingMercy||!player||Vector2.Distance(player.transform.position,transform.position+Vector3.up)>5)return false;Defeated();return true;}
    void Update(){if(!player||!hp)return;if(target&&target.IsDead&&(Engaged||AwaitingMercy||storyLock)){ResetFight();return;}if(!survey){var o=GameObject.Find("Batava live survey");if(o)survey=o.GetComponent<Canvas>();}if(survey)survey.enabled=!StoryActive;if(State=="IntroDialogue"&&(Input.GetKeyDown(KeyCode.E)||Input.GetKeyDown(KeyCode.Space)))advanceIntro=true;if(!resolved)art.enabled=Engaged||AwaitingMercy||BatavaProgress.Current.vesperDefeated;if(prompt){prompt.gameObject.SetActive(BatavaProgress.Current.vesperDefeated&&!Engaged&&!resolved&&Time.timeScale>0&&Vector2.Distance(player.transform.position,transform.position+Vector3.up)<5);prompt.text=BatavaProgress.Text("E · Веспер","E · Vesper");}if(!Engaged&&!resolved&&!AwaitingMercy&&Vector2.Distance(player.transform.position,transform.position+Vector3.up)<11&&player.transform.position.y<floor+6&&player.transform.position.x>left+4&&player.transform.position.x<right&&(!BatavaProgress.Current.vesperDefeated||Input.GetKeyDown(KeyCode.E))){if(BatavaProgress.Current.vesperDefeated)ResumeJudgement();else Begin();}if(Engaged&&target.IsDead)ResetFight();if(bar)AternaUIStyle.Fill(bar,hp.CurrentHealth/hp.MaxHealth,940);if(!resolved&&art){var frames=VesperArt.Current?.frames;if(frames!=null&&frames.Length>=12){int index=AwaitingMercy||BatavaProgress.Current.vesperDefeated&&!resolved?11:Time.time<hurtUntil?10:State=="Advance"?1+(int)(Time.time*9)%3:pose;PoseArt(index);art.color=State=="Reckoning"?new Color(.65f,1,1):Color.white;}art.flipX=Engaged&&(State=="Windup"||State=="Reckoning"||State=="Strike"||State=="Advance"||State=="Grab"||State=="Entrance")?facing<0:player.transform.position.x<transform.position.x;}}
    void PoseArt(int index)
    {
        var revised=VesperMotionSet.Current;
        if(revised){int sheet=0,frame=(int)(Time.time*4)%4;
            if(AwaitingMercy){sheet=2;frame=6+(int)(Time.time*2)%2;}
            else if(State=="IntroDialogue"){sheet=2;frame=2+(int)(Time.time*2)%2;}
            else if(State=="Entrance"||State=="Advance")frame=4+(int)(Time.time*11)%6;
            else if(Time.time<hurtUntil){sheet=1;frame=14;}
            else if(State=="Windup"||State=="Reckoning"){sheet=1;frame=CurrentMove==4?15:Mathf.Min(2,CurrentMove)*4;}
            else if(State=="Strike"){sheet=1;frame=Mathf.Min(2,CurrentMove)*4+2;}
            else if(State=="Grab"||State=="Pact"){sheet=3;frame=1;}
            if(revised.Draw(art,sheet,frame,3.3f/Mathf.Abs(transform.lossyScale.y),0))return;}
        var set=VesperArt.Current;var motion=CombatMotionAssets.Current;bool special=index>=12&&motion;
        int cell=index==12?7:5;art.sprite=special?motion.frames[cell]:set.frames[Mathf.Min(index,11)];
        Bounds standing=special?motion.bounds[4]:set.paintBounds[0],paint=special?motion.bounds[cell]:set.paintBounds[Mathf.Min(index,11)];
        float scale=3.3f/(standing.size.y*Mathf.Abs(transform.lossyScale.y));art.transform.localScale=Vector3.one*scale;art.transform.localPosition=new Vector3(-standing.center.x*scale,-paint.min.y*scale,0);
    }
    IEnumerator Entrance()
    {
        CloseDialogue();DistinctEncounterAudio.Cue(false,"warn");State="Entrance";pose=3;LockStory(true);art.enabled=true;
        float from=right+1,to=Mathf.Clamp(player.transform.position.x+7,left+6,right-3);transform.position=new Vector3(from,floor);
        EncounterCameraShake.Play(1.3f,.08f);
        for(float t=0;t<1.2f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,t/1.2f)),floor);facing=-1;pose=1+(int)(t*12)%3;yield return null;}
        State="IntroDialogue";skipIntro=false;
        string[] lines={BatavaProgress.Text("Дальше не пройдёшь.","You go no further."),BatavaProgress.Text("Защищайся.","Defend yourself.")};
        foreach(var line in lines){advanceIntro=false;ShowDialogue(line,BatavaProgress.Text("ДАЛЕЕ · E","CONTINUE · E"),()=>AdvanceIntro(),BatavaProgress.Text("К БОЮ","TO BATTLE"),()=>AdvanceIntro(true));float until=Time.unscaledTime+3.2f;while(!advanceIntro&&Time.unscaledTime<until)yield return null;if(skipIntro)break;}
        CloseDialogue();LockStory(false);hud.gameObject.SetActive(true);hp.CanTakeDamage=true;hp.IncomingDamageScale=.75f;
        yield return Pattern();
    }
    IEnumerator Pattern()
    {
        int turn=0;
        while(Engaged)
        {
            bool phase=hp.CurrentHealth<hp.MaxHealth*.5f;
            int move=new[]{0,1,2,4,6,3,5}[turn++%7];
            if(Mathf.Abs(player.transform.position.x-transform.position.x)<2.2f)proximity++;else proximity=0;
            if(proximity>=2){move=4;proximity=0;}
            CurrentMove=move;float side=player.transform.position.x<transform.position.x?-1:1;facing=side;
            float aim=Mathf.Clamp(player.transform.position.x,left+2,right-2);AimX=aim;
            State=move==3?"Reckoning":move==5?"Pact":"Windup";pose=move>=2&&move!=4?9:4;
            interrupted=false;pactBroken=false;hp.IncomingDamageScale=move==3||move==5?1:.75f;
            float delay=move==3?1.4f:move==5?1.15f:phase?.7f:.9f;
            delay*=DifficultyRules.Tempo;float start=transform.position.x,end=Mathf.Clamp(aim-side*1.6f,left+2,right-2);
            if(move==0||move==4)Warn(start+side*2.3f,4.6f,delay,false);
            else if(move==1)Warn((start+end)*.5f,Mathf.Abs(end-start)+3,delay,false);
            else if(move!=5)Warn(aim,move==3?3.2f:2.8f,delay,true);
            if(move==4){art.color=new Color(1,.5f,.3f);pose=12;}
            DistinctEncounterAudio.Cue(false,"warn");yield return new WaitForSeconds(delay);
            if(interrupted||pactBroken){yield return Recover(1.4f);continue;}
            State="Strike";pose=move==1?7:move>=2?9:5;Attacks++;
            DistinctEncounterAudio.Cue(false,"strike");
            if(move==0)
            {
                for(int i=0;i<(DifficultyRules.Combat==GameDifficulty.Easy?2:3);i++)
                {
                    pose=5+i%2;float next=Mathf.Clamp(transform.position.x+side*.9f,left+2,right-2);
                    transform.position=new Vector3(next,floor);HitBox(next+side*2,4,2);
                    if(interrupted)break;
                    if(i<(DifficultyRules.Combat==GameDifficulty.Easy?1:2)){float beat=DifficultyRules.Combat==GameDifficulty.Easy?.65f:.72f;Warn(next+side*2,4,beat,false);yield return new WaitForSeconds(beat);}
                }
            }
            else if(move==1)
            {
                for(float t=0;t<.42f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(start,end,t/.42f),floor);HitBox(transform.position.x+side,3,3);if(interrupted)break;yield return null;}
            }
            else if(move==2)
            {
                for(int i=0;i<3;i++){Vector2 direction=new Vector2(side,Mathf.Lerp(-.15f,.4f,i/2f));VesperCrescent.Spawn(transform.position+Vector3.up*1.3f,direction,hp,2,this);yield return new WaitForSeconds(.22f);}
            }
            else if(move==3){VesperEclipsePulse.SpawnAt(new Vector2(aim,floor+1),1.6f);HitBox(aim,3.2f,Mathf.Max(0,target.CurrentHealth-1));BriarBurst.Spawn(new Vector2(aim,floor+1),Vector2.up,22,VesperPlayer.VoidTint);}
            else if(move==4)yield return Grab(side);
            else if(move==5){if(Vector2.Distance(player.transform.position,transform.position+Vector3.up)<6){VesperChainEcho.Spawn(transform.position+Vector3.up,player.transform.position);if(target.TryTakeDamageFrom(1,transform.position))hp.Heal(phase?50:30);}BriarBurst.Spawn(transform.position+Vector3.up,Vector2.up,12,VesperPlayer.VoidTint);}
            else
            {
                pose=8;float wall=side<0?left+1:right-1;
                for(float t=0;t<.4f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(start,wall,t/.4f),floor+Mathf.Sin(t/.4f*Mathf.PI*.5f)*4);yield return null;}
                aim=Mathf.Clamp(player.transform.position.x,left+3,right-3);AimX=aim;pose=13;facing=-side;Warn(aim,3,.8f,true);
                for(float t=0;t<.8f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(wall,aim,t/.8f),floor+4*Mathf.Sin((.5f+t/.8f*.5f)*Mathf.PI));yield return null;}
                transform.position=new Vector3(aim,floor);pose=5;VesperEclipsePulse.SpawnAt(new Vector2(aim,floor+.8f),1.5f);HitBox(aim,3,2);BriarBurst.Spawn(transform.position,Vector2.up,14,VesperPlayer.VoidTint);
            }
            yield return new WaitForSeconds(.18f);
            transform.position=new Vector3(Mathf.Clamp(transform.position.x,left+2,right-2),floor);
            yield return Recover(interrupted?1.5f:phase?1.05f:1.35f);
            State="Advance";pose=3;float to=Mathf.Clamp(player.transform.position.x-side*3.5f,left+2,right-2);start=transform.position.x;facing=Mathf.Sign(to-start);
            float pursuit=.35f*DifficultyRules.Tempo;for(float t=0;t<pursuit;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(start,to,t/pursuit),floor);yield return null;}
        }
    }
    IEnumerator Recover(float seconds){State="Recovery";pose=interrupted||pactBroken?10:0;hp.IncomingDamageScale=1;yield return new WaitForSeconds(seconds);}
    IEnumerator Grab(float side)
    {
        pose=12;
        if(Mathf.Abs(player.transform.position.x-(transform.position.x+side*2))>2.2f||player.transform.position.y>floor+2.5f)yield break;
        captive=player.GetComponent<PlayerController>();var hold=new Vector2(transform.position.x+side*1.5f,floor+2.5f);
        if(!captive.BeginBossGrab(hold)){captive=null;yield break;}
        State="Grab";DistinctEncounterAudio.Cue(false,"grab");VesperChainEcho.Spawn(transform.position+Vector3.up*2,hold);
        for(float t=0;t<.48f;t+=Time.deltaTime){if(!captive)yield break;captive.MoveDuringBossGrab(hold+Vector2.up*Mathf.Sin(t/.48f*Mathf.PI)*.5f);yield return new WaitForFixedUpdate();}
        // Throw toward the centre, never through the perimeter or into the floor.
        float launch=player.transform.position.x<(left+right)*.5f?1:-1;
        captive.ReleaseFromBoss(new Vector2(launch*(DifficultyRules.Combat==GameDifficulty.Easy?6:13),DifficultyRules.Combat==GameDifficulty.Easy?4:7),DifficultyRules.Combat==GameDifficulty.Easy?1:2,.32f);captive=null;pose=7;
    }
    void Warn(float x,float width,float duration,bool sky){warnings.RemoveAll(w=>!w);var go=new GameObject("Vesper committed warning");go.transform.SetParent(transform.parent,true);go.transform.position=new Vector3(x,floor);go.AddComponent<AramaBossTelegraph>().Setup(width,duration,sky);warnings.Add(go);}
    void ClearWarnings(){foreach(var warning in warnings)if(warning)Destroy(warning);warnings.Clear();}
    void HitBox(float x,float width,float damage){if(!Engaged||!target||target.IsDead||target.GetComponent<PlayerController>().IsControlLocked)return;Vector2 p=player.transform.position;if(Mathf.Abs(p.x-x)>width*.5f+.3f||p.y<floor-.5f||p.y>floor+2.7f)return;var guard=player.GetComponent<PlayerDefence>();int before=guard?guard.Parries:0;if(DifficultyRules.Combat==GameDifficulty.Easy)damage=Mathf.Min(2,damage*.65f);else if(CurrentMove==0&&!target.GetComponent<VesperPlayer>())damage=Mathf.Max(0,Mathf.Min(3.2f,(target.CurrentHealth-2)/1.25f));bool damaged=target.TryTakeDamageFrom(damage,transform.position);if(guard&&guard.Parries>before){if(CurrentMove==0&&DifficultyRules.Combat!=GameDifficulty.Easy)guard.BreakGuard(1.6f);else{interrupted=true;Interruptions++;hp.TryTakeDamage(65);}}
        if(damaged)player.GetComponent<PlayerController>().ApplyBossKnockback(new Vector2(Mathf.Sign(p.x-x)*6,3),.18f);}
    void Hurt(float damage){hurtUntil=Time.time+.12f;if(State=="Pact")pactBroken=true;if(State=="Reckoning"&&damage>=20&&!interrupted){interrupted=true;Interruptions++;}}
    void Defeated(){DistinctEncounterAudio.Cue(false,"death");if(captive){captive.CancelBossGrab();captive=null;}ClearWarnings();if(fight!=null)StopCoroutine(fight);fight=null;Engaged=false;AwaitingMercy=true;State="Defeated";hp.CanTakeDamage=false;hud.gameObject.SetActive(false);BatavaProgress.Current.vesperDefeated=true;BatavaProgress.Save();LockStory(true);ShowDialogue(BatavaProgress.Text("Он больше не сопротивляется.","He stops fighting."),BatavaProgress.Text("ПОЩАДИТЬ","SPARE"),()=>Resolve(true),BatavaProgress.Text("ДОБИТЬ","EXECUTE"),()=>Resolve(false));}
    public bool Resolve(bool spare){if(!AwaitingMercy||resolved)return false;BatavaProgress.Current.vesperSpared=spare;BatavaProgress.Current.vesperKilled=!spare;BatavaProgress.Save();if(!spare)AramaProgress.Collect("vesper.execution-relic");AwaitingMercy=false;resolved=true;CloseDialogue();GetComponent<Collider2D>().enabled=false;AramaProgress.AwardExperience("batava.vesper",150);ShowFarewell(spare);StartCoroutine(Fade(spare));return true;}
    IEnumerator Fade(bool spare)
    {
        State=spare?"Departure":"Execution";float start=transform.position.x;var revised=VesperMotionSet.Current;
        for(float t=0;t<2.5f;t+=Time.deltaTime){
            int frame=spare?8+Mathf.Min(3,(int)(t*2)):12+Mathf.Min(3,(int)(t*3));
            if(revised)revised.Draw(art,2,frame,3.3f/Mathf.Abs(transform.lossyScale.y),0);else art.sprite=VesperArt.Current.frames[spare?1:11];
            if(spare&&t>1.5f)transform.position=new Vector3(Mathf.Lerp(start,Mathf.Min(right-2,start+3),(t-1.5f)),floor);
            art.color=new Color(1,1,1,t<2.1f?1:Mathf.Clamp01((2.5f-t)/.4f));yield return null;
        }
        art.enabled=false;CloseDialogue();LockStory(false);State="Resolved";
        FindObjectOfType<PlayerHUD>()?.ShowNotification(spare?BatavaProgress.Text("Веспер открыт · выбор персонажа","Vesper unlocked · character selection"):BatavaProgress.Text("Осколок затмения · усиленная контратака","Eclipse Shard · empowered counterattack"));
    }
    public void ResetFight(){if(captive){captive.CancelBossGrab();captive=null;}LockStory(false);ClearWarnings();StopAllCoroutines();fight=null;Engaged=false;AwaitingMercy=false;proximity=0;CloseDialogue();transform.position=home;hp.ResetToFull();hp.CanTakeDamage=false;hp.IncomingDamageScale=.18f;State=resolved?"Resolved":"Idle";pose=0;if(art)art.enabled=false;if(hud)hud.gameObject.SetActive(false);}
    void ShowFarewell(bool spare){CloseDialogue();dialogue=AternaUIStyle.Canvas("Vesper farewell",85);var panel=AternaUIStyle.Box(dialogue.transform,"Farewell",new Vector2(0,300),new Vector2(1120,110),AternaUIStyle.Ink);AternaUIStyle.Frame(panel,null);AternaUIStyle.Label(panel.transform,"Words",Vector2.zero,new Vector2(1040,90),27,null).text=spare?BatavaProgress.Text("Моя жизнь: твой дар. Долг остаётся за мной.","My life is your gift. The debt remains mine."):BatavaProgress.Text("Пусть часы запомнят твоё имя.","Let the clocks remember your name.");}
    void OnDisable(){if(hp&&player&&!resolved)ResetFight();else LockStory(false);if(survey)survey.enabled=true;}
    void ShowDialogue(string message,string first,UnityEngine.Events.UnityAction yes,string second,UnityEngine.Events.UnityAction no){CloseDialogue();dialogue=AternaUIStyle.Canvas("Vesper dialogue",85);dialogue.gameObject.AddComponent<GraphicRaycaster>();var panel=AternaUIStyle.Box(dialogue.transform,"Conversation",new Vector2(0,300),new Vector2(1120,210),AternaUIStyle.Ink);AternaUIStyle.Frame(panel,null);words=AternaUIStyle.Label(panel.transform,"Words",new Vector2(0,35),new Vector2(1040,90),27,null);words.text=message;words.gameObject.AddComponent<DialogueMotion>();var firstButton=Button(panel.transform,-240,first,yes);Button(panel.transform,240,second,no);if(UnityEngine.EventSystems.EventSystem.current)UnityEngine.EventSystems.EventSystem.current.SetSelectedGameObject(firstButton.gameObject);}
    static Button Button(Transform parent,float x,string text,UnityEngine.Events.UnityAction action){var image=AternaUIStyle.Box(parent,text,new Vector2(x,-65),new Vector2(440,55),AternaUIStyle.Ink);AternaUIStyle.Frame(image,AternaUISkin.Current?AternaUISkin.Current.button:null);image.raycastTarget=true;var button=image.gameObject.AddComponent<Button>();button.onClick.AddListener(action);AternaUIStyle.Label(image.transform,"Label",Vector2.zero,new Vector2(410,48),24,null).text=text;return button;}
    void CloseDialogue(){if(dialogue)Destroy(dialogue.gameObject);dialogue=null;}
    void OnDestroy(){LockStory(false);if(survey)survey.enabled=true;if(active==this)active=null;ClearWarnings();if(hp){hp.Died-=Defeated;hp.Damaged-=Hurt;}if(hud)Destroy(hud.gameObject);CloseDialogue();}
}





