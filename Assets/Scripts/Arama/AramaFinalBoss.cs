using System.Collections;
using System.Collections.Generic;
using UnityEngine;
namespace Aterna.Arama
{
    [RequireComponent(typeof(Health),typeof(BoxCollider2D))]
    public sealed class AramaFinalBoss : MonoBehaviour
    {
        public SpriteRenderer visual;
        public Sprite[] poses;
        public Sprite seedSprite;
        public float arenaLeft=342,arenaRight=374,floorY=-4.4f;
        public bool IsEngaged{get;private set;}
        public bool IsDefeated{get;private set;}
        public bool DeathFinished{get;private set;}
        public int AttacksPerformed{get;private set;}
        public string CurrentAttack{get;private set;}="Dormant";
        public int Phase=>hp.CurrentHealth<=hp.MaxHealth*.25f?3:hp.CurrentHealth<=hp.MaxHealth*.6f?2:1;
        public bool HeartExposed=>CurrentAttack=="Recovery"||Time.time<exposedUntil;
        float exposedUntil;int intrusions;
        public float WarningSeconds=>Phase==3?.8f:Phase==2?.95f:1.15f;
        public float StateStartedAt{get;private set;}
        public float StrikeStartedAt{get;private set;}
        public bool IsStriking{get;private set;}
        public bool IsAdvancing{get;private set;}
        public float HurtRemaining=>flash;
        Health hp,target;PlayerController player;Collider2D shape;Coroutine pattern;
        readonly List<GameObject> attacks=new List<GameObject>();
        Vector3 baseScale,basePosition,encounterHome;float flash,contactAt;int poseIndex;AramaMotherMotion drawing;
        void Awake(){hp=GetComponent<Health>();shape=GetComponent<Collider2D>();shape.isTrigger=true;hp.CanTakeDamage=false;hp.Died+=Defeat;hp.Damaged+=Hurt;baseScale=visual.transform.localScale;basePosition=visual.transform.localPosition;encounterHome=transform.position;drawing=GetComponent<AramaMotherMotion>();}
        void Start(){player=FindObjectOfType<PlayerController>();if(player)target=player.GetComponent<Health>();if(AramaProgress.FinalBossDefeated)HideSaved();}
        void Update()
        {
            if(IsDefeated)return;
            bool inside=player&&target&&!target.IsDead&&player.transform.position.x>=arenaLeft&&player.transform.position.x<=arenaRight&&player.transform.position.y> -7.5f&&AramaProgress.BossDefeated&&AramaProgress.CleansedNodes==3;
            inside=inside||(IsEngaged&&target&&!target.IsDead);hp.CanTakeDamage=inside;hp.IncomingDamageScale=HeartExposed?1:.65f;
            if(inside&&!IsEngaged){IsEngaged=true;pattern=StartCoroutine(Pattern());}
            else if(!inside&&IsEngaged)ResetEncounter();
            flash=Mathf.Max(0,flash-Time.deltaTime);visual.color=flash>0?new Color(1,.35f,.4f):Color.white;
            if(!IsEngaged){Pose(0);visual.color=AramaProgress.CleansedNodes==3?Color.white:new Color(.42f,.48f,.65f);}
            if(!drawing||!drawing.enabled){float breath=Mathf.Sin(Time.time*2)*.015f;visual.transform.localScale=Vector3.Scale(baseScale,new Vector3(1-breath*.4f,1+breath,1));if(poses!=null&&poses.Length>4)visual.sprite=poses[flash>0?4:poseIndex];visual.transform.localPosition=basePosition+(flash>0?Vector3.right*Mathf.Sin(Time.time*65)*.04f:Vector3.zero);}
            if(IsEngaged&&!IsStriking&&Time.time>=contactAt){var p=player.GetComponent<Collider2D>();if(p&&shape.Distance(p).isOverlapped){if(Hit(1,new Vector2(Mathf.Sign(player.transform.position.x-transform.position.x)*9,4)))contactAt=Time.time+.9f;}}
        }
        void SetAttack(string name){CurrentAttack=name;StateStartedAt=Time.time;if(hp)hp.IncomingDamageScale=name=="Recovery"?1:.65f;}
        void Pose(int index){poseIndex=index;if((!drawing||!drawing.enabled||IsDefeated)&&poses!=null&&index<poses.Length&&poses[index])visual.sprite=poses[index];}
        IEnumerator Pattern()
        {
            yield return new WaitForSeconds(1);
            int turn=0;
            while(IsEngaged&&!IsDefeated)
            {
                int attack=turn++%5;if(Mathf.Abs(player.transform.position.x-transform.position.x)<2.2f)intrusions++;else intrusions=0;if(intrusions>=2){attack=3;intrusions=0;}SetAttack(attack==0?"Wave":attack==1?"Seeds":attack==2?"BlossomRain":attack==4?"SeedHearts":"RootLunge");Pose(1);
                float side=player.transform.position.x<transform.position.x?-1:1;
                visual.flipX=side>0;
                Vector2 aim=((Vector2)player.transform.position-(Vector2)(transform.position+Vector3.up*2.2f)).normalized;
                float rain=Mathf.Clamp(player.transform.position.x,arenaLeft+2,arenaRight-2);
                float lungeTarget=PlannedLunge(side);if(attack==0)Marker(transform.position.x+side*3,WarningSeconds,false,5);if(attack==3){float a=transform.position.x-side*.3f,b=lungeTarget+side*4.3f;Marker((a+b)*.5f,WarningSeconds,false,Mathf.Abs(b-a));}
                if(attack==2){Marker(rain,WarningSeconds,true,2.4f);if(Phase>1){Marker(rain-4,WarningSeconds,true,2);Marker(rain+4,WarningSeconds,true,2);}}
                Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossWarning);
                yield return new WaitForSeconds(WarningSeconds);if(Time.time<exposedUntil){SetAttack("Recovery");yield return new WaitForSeconds(1.4f);continue;}IsStriking=true;StrikeStartedAt=Time.time;Pose(attack==1?3:2);
                Aterna.Audio.AternaAudio.Play(Aterna.Audio.SoundCue.BossStrike);
                if(attack==0){Shot(new Vector2(transform.position.x+side*2.2f,floorY+.55f),new Vector2(side*(Phase==3?9:7),0),2);if(Phase>1)Shot(new Vector2(transform.position.x-side*2.2f,floorY+.55f),new Vector2(-side*7,0),2);}
                else if(attack==1){int count=Phase==1?3:5;for(int i=0;i<count;i++){float angle=(i-(count-1)*.5f)*18;Vector2 direction=Quaternion.Euler(0,0,angle)*aim;Shot(transform.position+Vector3.up*2.2f,direction*6.5f,2);}}
                else if(attack==2){Rain(rain);if(Phase>1){Rain(rain-4);Rain(rain+4);}}
                else if(attack==3)yield return RootLunge(side,lungeTarget);
                else{foreach(float offset in new[]{-5f,5f})attacks.Add(MotherBloom.Create(this,new Vector2(Mathf.Clamp(transform.position.x+offset,arenaLeft+2,arenaRight-2),floorY+1),seedSprite));yield return new WaitForSeconds(2.2f);}
                AttacksPerformed++;yield return new WaitForSeconds(.35f);
                IsStriking=false;SetAttack("Recovery");Pose(3);
                float recovery=Phase==3?1.35f:1.8f;
                for(float elapsed=0;elapsed<recovery;elapsed+=Time.deltaTime){
                    float gap=player.transform.position.x-transform.position.x;
                    IsAdvancing=elapsed>.35f&&elapsed<recovery-.2f&&Mathf.Abs(gap)>5.5f;
                    if(IsAdvancing){float destination=Mathf.Clamp(player.transform.position.x-Mathf.Sign(gap)*5.5f,encounterHome.x-8,encounterHome.x+8);float x=Mathf.MoveTowards(transform.position.x,destination,(Phase>1?3.5f:2.6f)*Time.deltaTime);IsAdvancing=Mathf.Abs(x-transform.position.x)>.0001f;transform.position=new Vector3(x,encounterHome.y,encounterHome.z);}
                    yield return null;
                }
                IsAdvancing=false;Pose(0);
            }
        }
        float PlannedLunge(float side){float from=transform.position.x;return Mathf.Clamp(from+side*Mathf.Clamp(Mathf.Abs(player.transform.position.x-from)-4,0,3.2f),encounterHome.x-8,encounterHome.x+8);}
        IEnumerator RootLunge(float side,float destination){float from=transform.position.x;for(float t=0;t<.32f;t+=Time.deltaTime){transform.position=new Vector3(Mathf.Lerp(from,destination,Mathf.SmoothStep(0,1,t/.32f)),encounterHome.y,encounterHome.z);yield return null;}Vector2 center=new Vector2(transform.position.x+side*2,floorY+.8f);foreach(var c in Physics2D.OverlapBoxAll(center,new Vector2(4.6f,1.6f),0)){if(c.GetComponentInParent<Health>()!=target)continue;Hit(2,new Vector2(side*8,4));break;}BriarBurst.Spawn(center,Vector2.right*side,10);}
        void Marker(float x,float seconds,bool sky,float span){x=Mathf.Clamp(x,arenaLeft+.8f,arenaRight-.8f);var go=new GameObject("Mother warning");go.transform.position=new Vector3(x,floorY,0);go.AddComponent<AramaBossTelegraph>().Setup(span,seconds,sky);attacks.Add(go);}
        void Rain(float x){x=Mathf.Clamp(x,arenaLeft+.8f,arenaRight-.8f);Shot(new Vector2(x,floorY+7.5f),Vector2.down*11,2);}
        void Shot(Vector2 origin,Vector2 speed,float damage){var go=new GameObject("Mother thorn");go.transform.position=origin;go.AddComponent<AramaFinalShot>().Launch(this,seedSprite,speed,damage);attacks.Add(go);attacks.RemoveAll(a=>!a);}
        public bool Hit(float damage,Vector2 knockback){if(Time.timeScale<=0||!IsEngaged||IsDefeated||!target||target.IsDead||player.IsControlLocked||!target.TryTakeDamageFrom(damage,transform.position))return false;if(knockback!=Vector2.zero)player.ApplyBossKnockback(knockback);return true;}
        public void BreakBloom(){exposedUntil=Time.time+2.4f;hp.TryTakeDamage(25);FindObjectOfType<PlayerHUD>()?.ShowNotification(RootwaysText.Pick("Сердце открыто","Heart exposed"));}
        public void BloomBurst(Vector2 at){for(int i=0;i<5;i++){float angle=25+i*32;Vector2 v=new Vector2(Mathf.Cos(angle*Mathf.Deg2Rad),Mathf.Sin(angle*Mathf.Deg2Rad));Shot(at,v*7,1);}}
        void Hurt(float amount){flash=.16f;}
        void ClearAttacks(){foreach(var a in attacks)if(a)Destroy(a);attacks.Clear();}
        void ResetEncounter(){if(pattern!=null)StopCoroutine(pattern);pattern=null;IsEngaged=false;IsStriking=false;IsAdvancing=false;ClearAttacks();if(!hp.IsDead){hp.ResetToFull();transform.position=encounterHome;}hp.CanTakeDamage=false;SetAttack("Dormant");contactAt=0;Pose(0);}
        void Defeat(){IsDefeated=true;ResetEncounter();shape.enabled=false;AramaProgress.DefeatFinalBoss();StartCoroutine(Wither());}
        IEnumerator Wither(){CurrentAttack="Death";Pose(4);yield return new WaitForSeconds(.5f);Pose(5);BriarBurst.Spawn(transform.position+Vector3.up*2,Vector2.up,24);for(float t=0;t<2;t+=Time.deltaTime){visual.color=new Color(1,1,1,1-t/2);visual.transform.localPosition=basePosition+Vector3.down*t*.15f;yield return null;}visual.enabled=false;DeathFinished=true;CurrentAttack="Defeated";var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick("Росток · второй прыжок","Sprout · double jump"));}
        void HideSaved(){IsDefeated=true;DeathFinished=true;shape.enabled=false;visual.enabled=false;hp.CanTakeDamage=false;CurrentAttack="Defeated";}
        void OnDisable(){if(!IsDefeated)ResetEncounter();else if(visual){visual.enabled=false;DeathFinished=true;}ClearAttacks();}
        void OnDestroy(){if(hp){hp.Died-=Defeat;hp.Damaged-=Hurt;}}
    }
    public sealed class AramaFinalShot:MonoBehaviour
    {
        AramaFinalBoss owner;Vector2 velocity;float damage,age;
        public void Launch(AramaFinalBoss source,Sprite sprite,Vector2 speed,float value){owner=source;velocity=speed;damage=value;var art=gameObject.AddComponent<SpriteRenderer>();art.sprite=sprite;art.sortingOrder=8;transform.localScale=Vector3.one*(.8f/Mathf.Max(sprite.bounds.size.x,sprite.bounds.size.y));transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(speed.y,speed.x)*Mathf.Rad2Deg);}
        void FixedUpdate(){if(!owner||!owner.IsEngaged||owner.IsDefeated){Destroy(gameObject);return;}float distance=velocity.magnitude*Time.fixedDeltaTime;foreach(var hit in Physics2D.CircleCastAll(transform.position,.25f,velocity.normalized,distance)){if(!hit.collider||hit.collider.transform.IsChildOf(owner.transform))continue;var hp=hit.collider.GetComponentInParent<Health>();if(hp&&hp.CompareTag("Player")){owner.Hit(damage,Vector2.zero);Destroy(gameObject);return;}if(!hit.collider.isTrigger&&!hp&&!hit.collider.usedByEffector){Destroy(gameObject);return;}}transform.position+=(Vector3)(velocity*Time.fixedDeltaTime);age+=Time.fixedDeltaTime;if(age>6)Destroy(gameObject);}
    }
}

