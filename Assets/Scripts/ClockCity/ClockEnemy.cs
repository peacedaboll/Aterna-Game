using System.Collections;
using UnityEngine;
using Aterna.Arama;

[RequireComponent(typeof(Health),typeof(Rigidbody2D))]
public sealed class ClockEnemy:MonoBehaviour
{
    public bool moth,shield,hunter;public string stableId;public SpriteRenderer art;public float patrol=2.5f;
    public string State{get;private set;}="Patrol";public int Attacks{get;private set;}public float FrozenUntil;
    Health hp,target;PlayerController player;Rigidbody2D body;Vector3 home;float side=1,nextAttack,hurt,recoveryAt;bool busy;
    void Awake(){hp=GetComponent<Health>();body=GetComponent<Rigidbody2D>();home=transform.position;hp.Died+=Death;hp.Damaged+=Hurt;}
    void Start(){player=FindObjectOfType<PlayerController>();if(player){target=player.GetComponent<Health>();foreach(var a in GetComponents<Collider2D>())foreach(var b in player.GetComponents<Collider2D>())Physics2D.IgnoreCollision(a,b);}}
    void Update()
    {
        if(hp.IsDead||Time.timeScale<=0)return;
        hp.IncomingDamageScale=shield&&(State=="Patrol"||State=="Chase")?.35f:1;
        if(Time.time<FrozenUntil){body.velocity=Vector2.zero;Draw(5);return;}
        float gap=player?player.transform.position.x-transform.position.x:100;
        bool sees=player&&target&&!target.IsDead&&!AramaSanctuaryZone.Contains(player.transform.position)&&Mathf.Abs(gap)<(hunter?13:9)&&Mathf.Abs(player.transform.position.y-transform.position.y)<(hunter?12:moth?6:3)&&CombatVisibility.Clear(transform.position,player.transform.position);
        if(!busy&&Time.time>=hurt)
        {
            if(sees&&(hunter?Vector2.Distance(player.transform.position,transform.position)<6:Mathf.Abs(gap)<(moth?8:2.8f))&&Time.time>=nextAttack){side=gap<0?-1:1;StartCoroutine(Strike());}
            else if(hunter&&player&&target&&!target.IsDead&&!AramaSanctuaryZone.Contains(player.transform.position)&&Mathf.Abs(gap)<13&&Mathf.Abs(player.transform.position.y-transform.position.y)<12){State="Pursuit";float away=Mathf.Abs(gap)>.5f?-Mathf.Sign(gap):-side;Vector2 goal=new Vector2(Mathf.Clamp(player.transform.position.x+away*4,home.x-8,home.x+8),Mathf.Clamp(player.transform.position.y+3,home.y-10,home.y+10));var speed=Vector2.ClampMagnitude((goal-(Vector2)transform.position)*2,2.5f);var wall=Physics2D.CircleCast(body.position,.4f,speed.normalized,speed.magnitude*Time.deltaTime+.12f,1<<3);body.velocity=wall&&!wall.collider.usedByEffector?Vector2.zero:speed;if(Mathf.Abs(gap)>.5f)side=Mathf.Sign(gap);}
            else if(moth){State="Patrol";body.velocity=Vector2.ClampMagnitude((home+Vector3.up*Mathf.Sin(Time.time*1.7f)*.35f-transform.position)*3,2);}
            else
            {
                State=sees?"Chase":"Patrol";
                if(sees&&Mathf.Abs(gap)>.3f)side=Mathf.Sign(gap);else if(Mathf.Abs(transform.position.x-home.x)>patrol)side=transform.position.x>home.x?-1:1;
                var b=GetComponent<Collider2D>().bounds;bool ground=Physics2D.Raycast(new Vector2(b.center.x+side*(b.extents.x+.2f),b.min.y+.15f),Vector2.down,.8f,1<<3);
                bool wall=Physics2D.Raycast(b.center,Vector2.right*side,b.extents.x+.25f,1<<3);
                bool refuge=AramaSanctuaryZone.Contains((Vector2)transform.position+Vector2.right*side*1.5f,.5f);
                if(!ground||wall||refuge){if(!sees)side=-side;body.velocity=new Vector2(0,body.velocity.y);}else body.velocity=new Vector2(side*(sees?(DifficultyRules.Combat==GameDifficulty.Trial?3.6f:DifficultyRules.Combat==GameDifficulty.Normal?2.4f:2):1.2f),body.velocity.y);
            }
        }
        Draw(Time.time<hurt?5:State=="Windup"?3:State=="Strike"?4:State=="Recovery"&&Time.time-recoveryAt<.24f?3:Mathf.Abs(body.velocity.x)>.1f||moth?1+(int)(Time.time*7)%2:0);
        if(transform.position.y<home.y-12){body.position=home;body.velocity=Vector2.zero;}
    }
    IEnumerator Strike()
    {
        Vector2 aim=player?((Vector2)player.transform.position-(Vector2)transform.position).normalized:Vector2.right*side;busy=true;State="Windup";body.velocity=new Vector2(0,moth?0:body.velocity.y);
        yield return new WaitForSeconds((moth?.9f:.75f)*DifficultyRules.Tempo);
        while(Time.time<FrozenUntil)yield return null;
        if(hp.IsDead){busy=false;yield break;}State="Strike";Attacks++;
        if(player&&target&&!target.IsDead&&!player.IsControlLocked&&!AramaSanctuaryZone.Contains(player.transform.position))
        {
            if(moth)ClockShot.Spawn(transform.position,aim*7,hp,1);
            else if((player.transform.position.x-transform.position.x)*side>=-.25f&&Mathf.Abs(player.transform.position.x-transform.position.x)<3&&Mathf.Abs(player.transform.position.y-transform.position.y)<2&&CombatVisibility.Clear(transform.position,player.transform.position)&&target.TryTakeDamageFrom(shield?2:1,transform.position))player.ApplyBossKnockback(new Vector2(side*5,3),.15f);
        }
        yield return new WaitForSeconds(.25f);State="Recovery";recoveryAt=Time.time;yield return new WaitForSeconds(.8f*DifficultyRules.Tempo);busy=false;nextAttack=Time.time+.6f;
    }
    void Draw(int frame){var set=ClockArt.Current;if(!set||set.enemies.Length<16)return;int id=(moth?8:0)+frame;art.sprite=set.enemies[id];bool specialist=(shield||hunter)&&set.specialists!=null&&set.specialists.Length==16&&set.specialistBounds!=null&&set.specialistBounds.Length==16;if(specialist)art.sprite=set.specialists[id];var reference=specialist?set.specialistBounds[moth?8:0]:set.enemyBounds[moth?8:0];var b=specialist?set.specialistBounds[id]:set.enemyBounds[id];float s=(moth?1.5f:2.7f)/reference.size.y*(1+.006f*Mathf.Sin(Time.time*3));art.transform.localScale=Vector3.one*s;art.transform.localPosition=new Vector3(-reference.center.x*s,-(moth?.7f:1.3f)-b.min.y*s);art.flipX=side<0;art.color=Time.time<FrozenUntil?new Color(.65f,.75f,1):Time.time<hurt?new Color(1,.55f,.5f):Color.white;}
    void Hurt(float amount){hurt=Time.time+.18f;if(shield&&amount<36)return;if(!moth&&State=="Windup"){StopAllCoroutines();busy=false;State="Recovery";nextAttack=Time.time+.7f;}}
    void Death(){StopAllCoroutines();body.simulated=false;foreach(var c in GetComponents<Collider2D>())c.enabled=false;AramaProgress.AwardExperience("city.enemy."+stableId,moth?6:8);StartCoroutine(Collapse());}
    IEnumerator Collapse(){State="Death";Draw(6);yield return new WaitForSeconds(.22f);Draw(7);for(float t=0;t<.6f;t+=Time.deltaTime){art.color=new Color(1,1,1,1-t/.6f);yield return null;}Destroy(gameObject);}
    void OnDestroy(){if(hp){hp.Died-=Death;hp.Damaged-=Hurt;}}
}
