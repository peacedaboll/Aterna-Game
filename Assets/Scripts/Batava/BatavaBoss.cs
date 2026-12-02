using System.Collections;
using UnityEngine;
using TMPro;
using Aterna.Arama;
namespace Aterna.Batava
{
    public sealed class BatavaBoss:MonoBehaviour
    {
        public bool abbot;public SpriteRenderer art;public Sprite[] frames;public TMP_Text title;
        public float left,right,floor;public bool Engaged{get;private set;}public bool Finished{get;private set;}public string State{get;private set;}="Idle";public int Attacks{get;private set;}
        public bool DeathFinished{get;private set;}
        public int CurrentMove{get;private set;} public int EncounterRevision{get;private set;} public bool IsCastingTide=>casting||abbot&&CurrentMove==0;
        BossHealthView sharedHealth;float contactPoseUntil;public bool ContactReaction=>Time.time<contactPoseUntil;
        string DisplayName=>abbot?BatavaProgress.Text("АББАТ РЖАВОГО КОЛОКОЛА","ABBOT OF THE RUSTED BELL"):BatavaProgress.Text("ПЕРЕВОЗЧИК ТРЯСИНЫ","MARSH FERRYMAN");
        void LateUpdate(){if(!sharedHealth)sharedHealth=gameObject.AddComponent<BossHealthView>();if(title)title.gameObject.SetActive(false);sharedHealth.Present(hp,DisplayName,abbot&&hp.CurrentHealth<hp.MaxHealth*.6f?BatavaProgress.Text("Прилив","Rising tide"):"",Engaged&&!Finished);}
        readonly System.Collections.Generic.List<GameObject> cues=new System.Collections.Generic.List<GameObject>();
        void ClearCues(){foreach(var cue in cues)if(cue)Destroy(cue);cues.Clear();}
        Health hp;PlayerController player;Vector3 home,artHome,scale;Coroutine pattern;float side=-1,stateAt,hurtUntil,contactAt;int turn,pressure;bool casting;
        void Awake(){hp=GetComponent<Health>();home=transform.position;artHome=art.transform.localPosition;scale=art.transform.localScale;hp.IncomingDamageScale=.8f;hp.CanTakeDamage=false;hp.Died+=Death;hp.Damaged+=Hurt;GetComponent<Collider2D>().isTrigger=true;}
        void Start(){player=FindObjectOfType<PlayerController>();if(abbot?BatavaProgress.Current.abbot:BatavaProgress.Current.ferryman){Finished=true;DeathFinished=true;art.enabled=false;GetComponent<Collider2D>().enabled=false;}}
        void Set(string state){State=state;stateAt=Time.time;}
        void Update(){if(Finished||Time.timeScale<=0)return;bool inside=player&&!player.GetComponent<Health>().IsDead&&player.transform.position.x>left&&player.transform.position.x<right&&Mathf.Abs(player.transform.position.y-floor)<8&&(!abbot?BatavaProgress.Bell(0):BatavaProgress.CanFightAbbot);inside=inside||(Engaged&&player&&!player.GetComponent<Health>().IsDead);hp.CanTakeDamage=inside;if(inside&&!Engaged){Engaged=true;pattern=StartCoroutine(Pattern());}else if(!inside&&Engaged)ResetFight();
            art.flipX=side>0;art.color=Time.time<hurtUntil?new Color(1,.65f,.5f):Color.white;art.transform.localScale=scale;art.transform.localPosition=artHome;art.transform.localRotation=Quaternion.identity;
            if(title){title.gameObject.SetActive(Engaged);title.text=(abbot?BatavaProgress.Text("АББАТ РЖАВОГО КОЛОКОЛА","ABBOT OF THE RUSTED BELL"):BatavaProgress.Text("ПЕРЕВОЗЧИК ТРЯСИНЫ","MARSH FERRYMAN"))+"  "+Mathf.CeilToInt(hp.CurrentHealth)+" / "+hp.MaxHealth;}
            if(Engaged&&Time.time>=contactAt&&Mathf.Abs(player.transform.position.x-transform.position.x)<1.4f&&Mathf.Abs(player.transform.position.y-floor)<4){if(Damage(pressure>0?2:1,Mathf.Sign(player.transform.position.x-transform.position.x)*10)){pressure++;contactAt=Time.time+1.2f;contactPoseUntil=Time.time+.22f;}}
        }
        IEnumerator Pattern(){yield return new WaitForSeconds(.8f);while(Engaged){side=player.transform.position.x<transform.position.x?-1:1;Set("Move");float destination=Mathf.Clamp(player.transform.position.x-side*4,home.x-4,home.x+4);for(float t=0;t<.6f;t+=Time.deltaTime){transform.position=Vector3.MoveTowards(transform.position,new Vector3(destination,home.y,0),Time.deltaTime*(abbot?1.5f:2.5f));yield return null;}
                Set("Windup");bool flood=abbot&&hp.CurrentHealth<hp.MaxHealth*.6f&&turn%3==2;casting=flood;float warning=flood?1.4f:hp.CurrentHealth<hp.MaxHealth*.4f?.75f:1;float marked=player.transform.position.x;int move=turn++%3;CurrentMove=move;Vector2 castOrigin=(Vector2)transform.position+Vector2.up*3;Vector2 aim=((Vector2)player.transform.position+Vector2.up*.4f-castOrigin).normalized;if(move==2)Warning(marked,warning,2.5f);else if(!abbot||move!=0){float travel=move==1?Mathf.Abs(Mathf.Clamp(transform.position.x+side*2,left+3,right-3)-transform.position.x):0;var span=BatavaAttackGeometry.WarnedInterval(transform.position.x,side,travel);Warning((span.x+span.y)*.5f,warning,span.y-span.x);}Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.BossWarning,transform.position);if(abbot&&move==2){Warning(marked-3,warning,2.4f);Warning(marked+3,warning,2.4f);}if(flood)Warning((left+right)*.5f,warning,right-left);if(!abbot&&move==2)foreach(var deck in FindObjectsOfType<BatavaFerryDeck>())Warning(deck.transform.position.x,warning,3);yield return new WaitForSeconds(warning);Set("Strike");Attacks++;Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.BossStrike,transform.position);
                if(flood){var water=new GameObject("Abbot warned flood");water.AddComponent<BatavaFlood>().Setup(this,left,right,floor);}if(move==2){if(!abbot)foreach(var deck in FindObjectsOfType<BatavaFerryDeck>())deck.Flip();for(int i=0;i<(abbot?3:1);i++){float x=marked+(i-1)*(abbot?3:0);MarshWaterBurst.Spawn(new Vector2(x,floor),2.4f,.55f,false,3.2f);}yield return new WaitForSeconds(.14f);for(int i=0;i<(abbot?3:1);i++){float x=marked+(i-1)*(abbot?3:0);if(Mathf.Abs(player.transform.position.x-x)<1.25f&&player.transform.position.y<floor+3.3f)Damage(2,side*7);}}
                else if(abbot&&move==0){int count=hp.CurrentHealth<hp.MaxHealth*.6f?5:3;for(int i=0;i<count;i++)BatavaBellShot.Spawn(this,castOrigin,Quaternion.Euler(0,0,(i-(count-1)*.5f)*13)*aim);Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.BossWave,castOrigin);}
                else{if(move==1){float stop=Mathf.Clamp(transform.position.x+side*2,left+3,right-3);for(float t=0;t<.25f;t+=Time.deltaTime){transform.position=Vector3.MoveTowards(transform.position,new Vector3(stop,home.y,0),Time.deltaTime*8);yield return null;}}var delta=player.transform.position-transform.position;bool closeHit=delta.x*side>=0&&Mathf.Abs(delta.x)<BatavaAttackGeometry.CloseReach&&player.transform.position.y<floor+2.1f&&Damage(2,side*8);BatavaGroundWave.Spawn(this,side,floor,!closeHit);}
                yield return new WaitForSeconds(.25f);Set("Recovery");hp.IncomingDamageScale=1;yield return new WaitForSeconds(abbot?1.3f:1.6f);hp.IncomingDamageScale=.8f;
            }}
        void Warning(float x,float seconds,float width){var go=MarshWaterBurst.Spawn(new Vector2(x,floor+.025f),width,seconds,true);if(!go)return;go.transform.SetParent(transform.parent,true);cues.RemoveAll(c=>!c);cues.Add(go);}
        bool Damage(float amount,float knock){if(!Engaged||Finished||Time.timeScale<=0||!player||player.IsControlLocked)return false;if(!player.GetComponent<Health>().TryTakeDamageFrom(amount,transform.position))return false;player.ApplyBossKnockback(new Vector2(knock,4),.2f);return true;}
        public void FloodHit(){Damage(1,0);} public bool WaveHit(float direction)=>Damage(2,direction*8);
        void Hurt(float damage){hurtUntil=Time.time+.15f;}
        void ResetFight(){EncounterRevision++;ClearCues();foreach(var flood in FindObjectsOfType<BatavaFlood>())Destroy(flood.gameObject);foreach(var deck in FindObjectsOfType<BatavaFerryDeck>())deck.ResetDeck();if(pattern!=null)StopCoroutine(pattern);pattern=null;Engaged=false;transform.position=home;hp.ResetToFull();hp.CanTakeDamage=false;hp.IncomingDamageScale=.8f;pressure=0;turn=0;Set("Idle");}
        void Death(){EncounterRevision++;ClearCues();foreach(var flood in FindObjectsOfType<BatavaFlood>())Destroy(flood.gameObject);foreach(var deck in FindObjectsOfType<BatavaFerryDeck>())deck.ResetDeck();Finished=true;Engaged=false;if(pattern!=null)StopCoroutine(pattern);GetComponent<Collider2D>().enabled=false;if(title)title.gameObject.SetActive(false);if(abbot)BatavaProgress.Current.abbot=true;else {BatavaProgress.Current.ferryman=true;AramaProgress.Collect(AramaProgress.CleaveRune);}BatavaProgress.Save();AramaProgress.AwardExperience(abbot?"batava.boss.abbot":"batava.boss.ferryman",abbot?75:25);StartCoroutine(Wither());}
        IEnumerator Wither(){Set("Death");if(!GetComponent<BatavaBossAnimator>())art.sprite=frames[7];for(float t=0;t<1.8f;t+=Time.deltaTime){art.color=new Color(1,1,1,1-t/1.8f);art.transform.localPosition=artHome+Vector3.down*t*.15f;yield return null;}art.enabled=false;DeathFinished=true;var world=FindObjectOfType<BatavaWorld>();if(world)world.Notify(abbot?BatavaProgress.Text("Погружение получено · WASD в воде","Dive acquired · WASD in water"):BatavaProgress.Text("Якорь прилива · тяжёлые кольца\nРазмах · R","Tide Anchor · heavy rings\nCleave · R"));}
        void OnDisable(){if(pattern!=null)StopCoroutine(pattern);if(!Finished&&hp)ResetFight();}
        void OnDestroy(){if(hp){hp.Died-=Death;hp.Damaged-=Hurt;}}
    }
}



