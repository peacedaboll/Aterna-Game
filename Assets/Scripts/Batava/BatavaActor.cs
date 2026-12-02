using System.Collections;
using UnityEngine;
using Aterna.Arama;
namespace Aterna.Batava
{
    [RequireComponent(typeof(Health),typeof(Rigidbody2D))]
    public sealed class BatavaActor:MonoBehaviour
    {
        public enum Kind{Jumper,Leech,Sentinel}
        public Kind kind;public SpriteRenderer art;public Sprite[] frames;public string stableId;
        public Sprite[] deathFrames;public float deathScale=1;
        public string State{get;private set;}="Patrol";
        public int Attacks{get;private set;}
        Health hp;Rigidbody2D body;PlayerController player;Vector3 home,artHome;Vector3 artScale;float side=1,hurtUntil,nextAttack,recoveryAt;bool busy;Coroutine attack;
        void Awake(){hp=GetComponent<Health>();body=GetComponent<Rigidbody2D>();home=transform.position;if(kind==Kind.Leech)body.gravityScale=0;artHome=art.transform.localPosition;artScale=art.transform.localScale;hp.Died+=Death;hp.Damaged+=Hurt;}
        void Start(){player=FindObjectOfType<PlayerController>();if(player)foreach(var own in GetComponents<Collider2D>())foreach(var other in player.GetComponents<Collider2D>())Physics2D.IgnoreCollision(own,other);}
        bool Ground(float direction)=>Physics2D.Raycast((Vector2)transform.position+new Vector2(direction*.9f,.2f),Vector2.down,1.7f,1<<3)&&!Physics2D.Raycast(transform.position,Vector2.right*direction,1,1<<3);
        void Update(){if(hp.IsDead||Time.timeScale<=0)return;var target=player?player.GetComponent<Health>():null;float gap=player?player.transform.position.x-transform.position.x:100;bool sees=player&&target&&!target.IsDead&&!AramaSanctuaryZone.Contains(player.transform.position)&&Mathf.Abs(gap)<9&&Mathf.Abs(player.transform.position.y-transform.position.y)<3&&CombatVisibility.Clear(transform.position,player.transform.position);
            hp.IncomingDamageScale=kind==Kind.Sentinel&&State!="Windup"&&State!="Recovery"?.5f:1;
            if(kind==Kind.Leech&&!busy){Vector2 back=home-transform.position;if(back.magnitude>.12f){State="Cling";body.velocity=Vector2.ClampMagnitude(back*6,3);}else{body.velocity=Vector2.zero;State="Cling";if(sees&&Mathf.Abs(gap)<4.5f&&Time.time>=nextAttack&&Time.time>=hurtUntil){side=Mathf.Sign(gap);attack=StartCoroutine(Strike());}}}
            else if(!busy&&Time.time>=hurtUntil){if(sees&&Mathf.Abs(gap)<(kind==Kind.Leech?5:3.2f)&&Time.time>=nextAttack){side=Mathf.Sign(gap);attack=StartCoroutine(Strike());}else{State=sees?"Chase":"Patrol";if(sees&&Mathf.Abs(gap)>.3f)side=Mathf.Sign(gap);else if(!sees&&Mathf.Abs(transform.position.x-home.x)>3.5f)side=transform.position.x>home.x?-1:1;bool ground=Ground(side)&&!AramaSanctuaryZone.Contains((Vector2)transform.position+Vector2.right*side*1.5f,.7f);if(!ground&&!sees)side=-side;float speed=(kind==Kind.Sentinel?.8f:1.5f)*(DifficultyRules.Combat==GameDifficulty.Trial?1.7f:DifficultyRules.Combat==GameDifficulty.Normal?1.2f:1);body.velocity=new Vector2(ground?side*speed:0,body.velocity.y);}}
            else if(!busy)body.velocity=new Vector2(0,body.velocity.y);
            art.transform.localScale=Vector3.Scale(artScale,new Vector3(1+.01f*Mathf.Sin(Time.time*3),1-.01f*Mathf.Sin(Time.time*3),1));art.flipX=side<0;float walk=Mathf.Abs(body.velocity.x)>.1f?Mathf.Sin(Time.time*9):0;int f=State=="Windup"?2:State=="Strike"?3:State=="Recovery"&&Time.time-recoveryAt<.25f?2:Mathf.Abs(walk)>.55f?1:0;if(kind==Kind.Leech)f=State=="Windup"?1:State=="Strike"?2:0;art.sprite=frames[Mathf.Min(f,frames.Length-1)];art.color=Time.time<hurtUntil?new Color(1,.5f,.3f):State=="Windup"?new Color(1,.8f,.45f):Color.white;art.transform.localPosition=artHome+Vector3.up*Mathf.Abs(walk)*.06f;art.transform.localRotation=Quaternion.Euler(0,0,State=="Windup"?-side*7:walk*2);
        }
        IEnumerator Strike(){busy=true;State="Windup";body.velocity=new Vector2(0,body.velocity.y);yield return new WaitForSeconds((kind==Kind.Sentinel?.95f:.7f)*DifficultyRules.Tempo);if(!player||player.GetComponent<Health>().IsDead){Finish();yield break;}State="Strike";Attacks++;if(kind==Kind.Jumper)body.velocity=new Vector2(side*5.5f,5.5f);else if(kind==Kind.Leech)body.velocity=new Vector2(side*8,0);
            for(float t=0;t<.3f;t+=Time.deltaTime){Hit(kind==Kind.Sentinel?2:1,kind==Kind.Sentinel?3:2);yield return null;}body.velocity=new Vector2(0,body.velocity.y);State="Recovery";recoveryAt=Time.time;yield return new WaitForSeconds((kind==Kind.Sentinel?1.1f:.65f)*DifficultyRules.Tempo);Finish();}
        void Finish(){busy=false;State="Patrol";nextAttack=Time.time+.7f*DifficultyRules.Tempo;attack=null;}
        void LateUpdate(){if(!hp||hp.IsDead||transform.position.y>home.y-12)return;if(attack!=null)StopCoroutine(attack);Finish();body.velocity=Vector2.zero;body.position=home;transform.position=home;}
        void Hit(float damage,float reach){if(Time.timeScale<=0||!player||player.IsControlLocked||AramaSanctuaryZone.Contains(player.transform.position))return;Vector2 delta=player.transform.position-transform.position;if(delta.x*side<0||Mathf.Abs(delta.x)>reach||Mathf.Abs(delta.y)>1.8f||!CombatVisibility.Clear(transform.position,player.transform.position))return;if(player.GetComponent<Health>().TryTakeDamageFrom(damage,transform.position))player.ApplyBossKnockback(new Vector2(side*6,3),.15f);}
        void Hurt(float amount){hurtUntil=Time.time+.2f;if(kind==Kind.Sentinel&&amount<36)return;if(attack!=null)StopCoroutine(attack);Finish();body.velocity=new Vector2(0,body.velocity.y);}
        void Death(){if(attack!=null)StopCoroutine(attack);State="Death";body.simulated=false;foreach(var c in GetComponents<Collider2D>())c.enabled=false;AramaProgress.AwardExperience("batava.enemy."+stableId,kind==Kind.Sentinel?10:5);StartCoroutine(Collapse());}
        IEnumerator Collapse(){bool drawn=deathFrames!=null&&deathFrames.Length==4;art.transform.localRotation=Quaternion.identity;art.transform.localScale=artScale*(drawn?deathScale:1);for(float t=0;t<.65f;t+=Time.deltaTime){if(drawn)art.sprite=deathFrames[Mathf.Min(3,(int)(t/.65f*4))];else if(kind==Kind.Leech){art.sprite=frames[3];art.transform.localPosition=artHome+Vector3.down*Mathf.Min(1.4f,t*t*7);}art.color=new Color(1,1,1,Mathf.Clamp01((.65f-t)/.2f));yield return null;}Destroy(gameObject);}
        void OnDisable(){if(attack!=null)StopCoroutine(attack);attack=null;busy=false;if(body)body.velocity=Vector2.zero;}
        void OnDestroy(){hp.Died-=Death;hp.Damaged-=Hurt;}
    }
}
