using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using Aterna.Arama;

[RequireComponent(typeof(Health),typeof(BoxCollider2D))]
public sealed class ClockBoss:MonoBehaviour
{
    public SpriteRenderer art;public bool widow,prototype;public int trial;public float left,right,floor;
    public bool Engaged{get;private set;}public bool Finished{get;private set;}public bool DeathFinished{get;private set;}
    public string State{get;private set;}="Idle";public int Attacks{get;private set;}public float FrozenUntil;
    public float SafeSectorX{get;private set;}public float WarningDuration{get;private set;}
    public int CurrentMove{get;private set;}public float AimX{get;private set;}public float Facing=>side;
    Health hp,target;PlayerController player;Vector3 home;Coroutine pattern;Canvas hud;Image bar;int pose;float side=1,hurt;bool stagger;
    public string Title=>prototype?RootwaysText.Pick(new[]{"СТРАЖ КОРНЯ","СТРАЖ МЕДИ","СТРАЖ СТРЕЛКИ"}[Mathf.Clamp(trial,0,2)],new[]{"ROOT WARDEN","COPPER WARDEN","DIAL WARDEN"}[Mathf.Clamp(trial,0,2)]):widow?RootwaysText.Pick("ВДОВА ЦИФЕРБЛАТА","WIDOW OF THE DIAL"):RootwaysText.Pick("КОЛОКОЛЬНЫЙ МАРШАЛ","BELL MARSHAL");
    void Awake(){hp=GetComponent<Health>();home=transform.position;hp.CanTakeDamage=false;hp.Died+=Death;hp.Damaged+=Hurt;GetComponent<BoxCollider2D>().isTrigger=true;}
    void Start()
    {
        player=FindObjectOfType<PlayerController>();if(player)target=player.GetComponent<Health>();
        Finished=prototype?ClockProgress.Finale.trials.Contains(trial):widow?ClockProgress.City.widow:ClockProgress.City.marshal;
        if(Finished){DeathFinished=true;art.enabled=false;GetComponent<Collider2D>().enabled=false;}
        var seal=gameObject.AddComponent<BossArenaSeal>();seal.Configure(left,right,floor,()=>Engaged);gameObject.AddComponent<BossProximityPressure>();
        hud=AternaUIStyle.Canvas("Clock encounter HUD",36);var panel=AternaUIStyle.Box(hud.transform,"Frame",new Vector2(0,445),new Vector2(1040,110),AternaUIStyle.Ink);AternaUIStyle.Frame(panel,null);var name=AternaUIStyle.Label(panel.transform,"Title",new Vector2(0,25),new Vector2(970,40),27,null);name.text=Title;bar=AternaUIStyle.Meter(panel.transform,"Health",new Vector2(0,-20),new Vector2(940,16),AternaUIStyle.Blood);hud.gameObject.SetActive(false);
    }
    public bool Begin(){if(Engaged||Finished||!target||target.IsDead||Time.timeScale<=0)return false;Engaged=true;hp.CanTakeDamage=true;hud.gameObject.SetActive(true);pattern=StartCoroutine(Pattern());return true;}
    void Update()
    {
        if(Finished)return;
        bool inside=player&&target&&!target.IsDead&&player.transform.position.x>left+.4f&&player.transform.position.x<right-.4f&&player.transform.position.y>floor-3&&player.transform.position.y<floor+18;
        bool allowed=prototype||(widow?ClockProgress.GateOpen:ClockProgress.City.dials.Contains("market"));
        if(!Engaged&&inside&&allowed)Begin();if(Engaged&&target.IsDead)ResetFight();
        if(bar)AternaUIStyle.Fill(bar,hp.CurrentHealth/hp.MaxHealth,940);
        if(Engaged)art.flipX=side<0;else if(player)art.flipX=player.transform.position.x<transform.position.x;
        Draw(Time.time<hurt?5:Time.time<FrozenUntil?5:pose);
    }
    void Draw(int frame){var set=ClockArt.Current;if(!set||set.bosses.Length<16)return;int start=widow?8:0;art.sprite=set.bosses[start+frame];var reference=set.bossBounds[start];var b=set.bossBounds[start+frame];float scale=(widow?4.3f:3.8f)/reference.size.y;art.transform.localScale=Vector3.one*scale;art.transform.localPosition=new Vector3(-reference.center.x*scale,-b.min.y*scale);art.color=Time.time<FrozenUntil?new Color(.6f,.7f,1):Time.time<hurt?new Color(1,.55f,.6f):prototype?new Color(.8f,.78f,1):Color.white;}
    IEnumerator Pattern()
    {
        yield return new WaitForSeconds(.65f);int turn=0;
        while(Engaged)
        {
            while(Time.time<FrozenUntil)yield return null;
            State="Advance";pose=1;float gap=player.transform.position.x-transform.position.x;side=gap<0?-1:1;
            float dest=Mathf.Clamp(player.transform.position.x-side*(widow?5:3.7f),left+3,right-3);
            for(float t=0;t<.45f;t+=Time.deltaTime){if(Time.time>=FrozenUntil)transform.position=Vector3.MoveTowards(transform.position,new Vector3(dest,floor),Time.deltaTime*(widow?4:3));pose=1+(int)(Time.time*8)%2;yield return null;}
            side=player.transform.position.x<transform.position.x?-1:1;
            bool phase=hp.CurrentHealth<hp.MaxHealth*.5f;int move=turn++%(widow?4:3);if(player.transform.position.y>floor+4)move=2;float warning=widow&&move==3?Mathf.Max(1.4f,(right-left-4)/3/Mathf.Max(1,player.MoveSpeed)+.25f):phase?.85f:1.1f;
            float aim=Mathf.Clamp(player.transform.position.x,left+2,right-2),start=transform.position.x,end=Mathf.Clamp(aim-side*2,left+2,right-2);
            float skyY=Mathf.Min(floor+13.5f,Mathf.Max(floor+8,player.transform.position.y+5));
            float sector=(right-left-4)/3;int current=Mathf.Clamp((int)((player.transform.position.x-left-2)/sector),0,2),safe=current==1?(player.transform.position.x<(left+right)*.5f?0:2):1;WarningDuration=warning;SafeSectorX=left+2+sector*(safe+.5f);
            CurrentMove=move;AimX=aim;State="Windup";pose=3;stagger=false;hp.IncomingDamageScale=.65f;
            if(move==0)Warn(start+side*2.5f,5,warning,false);else if(move==1)Warn((start+end)*.5f,Mathf.Abs(start-end)+4,warning,false);else if(move==2){Warn(aim,2.4f,warning,true);if(phase)Warn(aim-side*4,2.4f,warning,true);}else{for(int z=0;z<3;z++)if(z!=safe)Warn(left+2+sector*(z+.5f),sector-.25f,warning,true);}
            Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);yield return new WaitForSeconds(warning);
            while(Time.time<FrozenUntil)yield return null;
            if(!stagger)
            {
                State="Strike";pose=4;Attacks++;
                if(move==0){Hit(start+side*2.5f,5,2,3);if(widow&&!stagger)for(int i=-1;i<=1;i++)ClockShot.Spawn(transform.position+Vector3.up*2,Quaternion.Euler(0,0,i*18)*(Vector2.right*side*8),hp,1);}
                else if(move==1){for(float t=0;t<.35f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(start,end,t/.35f),floor);Hit(transform.position.x+side,3,2,3);yield return null;}}
                else if(move==2){ClockShot.Spawn(new Vector2(aim,skyY),Vector2.down*11,hp,2);if(phase)ClockShot.Spawn(new Vector2(aim-side*4,skyY),Vector2.down*11,hp,2);}
                else{for(int z=0;z<3;z++)if(z!=safe){float centre=left+2+sector*(z+.5f);Hit(centre,sector-.25f,2,14);Aterna.Arama.BriarBurst.Spawn(new Vector2(centre,floor+1),Vector2.up,14,new Color(.8f,.65f,1));}}
                yield return new WaitForSeconds(.25f);
            }
            State="Recovery";pose=stagger?5:0;hp.IncomingDamageScale=1;yield return new WaitForSeconds(stagger?1.7f:phase?1.3f:1.7f);
        }
    }
    void Warn(float x,float width,float time,bool sky){var go=new GameObject("Clock committed warning");go.transform.position=new Vector3(x,sky&&player&&player.transform.position.y>floor+4?player.transform.position.y-1.33f:floor);go.transform.SetParent(transform);go.AddComponent<AramaBossTelegraph>().Setup(width,time,sky);}
    void Hit(float x,float width,float damage,float height){if(!Engaged||!player||player.IsControlLocked||target.IsDead)return;Vector2 p=player.transform.position;if(Mathf.Abs(p.x-x)>width*.5f+.3f||p.y>floor+height||p.y<floor-.5f)return;int before=player.GetComponent<PlayerDefence>()?player.GetComponent<PlayerDefence>().Parries:0;bool hit=target.TryTakeDamageFrom(damage,transform.position);if(player.GetComponent<PlayerDefence>()&&player.GetComponent<PlayerDefence>().Parries>before){stagger=true;FrozenUntil=Time.time+.3f;}if(hit)player.ApplyBossKnockback(new Vector2(Mathf.Sign(p.x-transform.position.x)*8,4),.18f);}
    public void Interrupt(){if(!Engaged||State!="Windup")return;stagger=true;FrozenUntil=Time.time+.5f;}
    void Hurt(float amount){hurt=Time.time+.15f;}
    public void ResetFight(){if(pattern!=null)StopCoroutine(pattern);Engaged=false;hp.ResetToFull();hp.CanTakeDamage=false;transform.position=home;pose=0;State="Idle";if(hud)hud.gameObject.SetActive(false);foreach(var s in GetComponentsInChildren<AramaBossTelegraph>())Destroy(s.gameObject);}
    void Death()
    {
        if(pattern!=null)StopCoroutine(pattern);Engaged=false;Finished=true;State="Death";GetComponent<Collider2D>().enabled=false;if(hud)hud.gameObject.SetActive(false);
        if(prototype){if(!ClockProgress.Finale.trials.Contains(trial))ClockProgress.Finale.trials.Add(trial);ClockProgress.SaveFinal();AramaProgress.AwardExperience("zero.warden."+trial,60);}
        else{if(widow){ClockProgress.City.widow=true;AramaProgress.Collect("city.retrograde");}else{ClockProgress.City.marshal=true;AramaProgress.Collect("city.dial-pulse");}ClockProgress.Save();AramaProgress.AwardExperience(widow?"city.widow":"city.marshal",widow?90:35);FindObjectOfType<PlayerHUD>()?.ShowNotification(widow&&VesperPlayer.Selected?RootwaysText.Pick("Эхо стрелки · парирование возвращает натиск","Hand Echo · parries restore onslaught"):widow?RootwaysText.Pick("Обратный ход · парирование возвращает Секунду","Retrograde · parries refresh Second Hand"):VesperPlayer.Selected?RootwaysText.Pick("Механизм маршала остановлен","The Marshal's mechanism is silent"):RootwaysText.Pick("Секунда · G","Second Hand · G"));}
        StartCoroutine(Collapse());
    }
    IEnumerator Collapse(){Draw(6);yield return new WaitForSeconds(.35f);Draw(7);for(float t=0;t<1.2f;t+=Time.deltaTime){art.color=new Color(1,1,1,Mathf.Clamp01((1.2f-t)/.7f));yield return null;}art.enabled=false;DeathFinished=true;}
    void OnDestroy(){if(hp){hp.Died-=Death;hp.Damaged-=Hurt;}if(hud)Destroy(hud.gameObject);}
}
