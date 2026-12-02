using UnityEngine;
namespace Aterna.Arama
{
    [RequireComponent(typeof(Health),typeof(Rigidbody2D),typeof(BoxCollider2D))]
    public sealed class RootGuard : MonoBehaviour
    {
        public SpriteRenderer visual;public Sprite[] frames;public float floorY=-12f;
        Health health,target;Transform player;Rigidbody2D body;Collider2D shape;float home,facing=-1,clock,turnClock;int phase;bool dead;
        AramaDamageReaction reaction;Vector3 visualPosition,visualScale;Quaternion visualRotation;float deathAt,hitUntil,lastStrikeAt=-100,gait;
        public bool IsBraced=>phase==0&&!dead;
        public float WindupProgress=>phase==1?Mathf.Clamp01(1-clock/.9f):0;
        public float LastStrikeAt=>lastStrikeAt;
        public string State=>phase==0?"Brace":phase==1?"Windup":"Recovery";
        void Awake(){health=GetComponent<Health>();body=GetComponent<Rigidbody2D>();shape=GetComponent<Collider2D>();home=transform.position.x;health.Died+=Die;health.Damaged+=Hurt;reaction=GetComponent<AramaDamageReaction>();visualPosition=visual.transform.localPosition;visualScale=visual.transform.localScale;visualRotation=visual.transform.localRotation;}
        void Start(){var p=GameObject.FindGameObjectWithTag("Player");if(p){player=p.transform;target=p.GetComponent<Health>();}}
        void Die(){dead=true;deathAt=Time.time;shape.enabled=false;body.velocity=Vector2.zero;body.simulated=false;BriarBurst.Spawn(visual.bounds.center,Vector2.up,8);Destroy(gameObject,.7f);}
        void Hurt(float amount){hitUntil=Time.time+.16f;if(phase==1&&amount>=36){phase=2;clock=.5f;}}
        void FixedUpdate(){
            if(dead){visual.color=new Color(1,1,1,Mathf.Max(0,visual.color.a-Time.fixedDeltaTime*3));return;}
            bool alive=player&&target&&!target.IsDead;float delta=alive?player.position.x-transform.position.x:99;float distance=alive?Vector2.Distance(player.position,shape.bounds.center):99;
            bool protectedTarget=alive&&AramaSanctuaryZone.Contains(player.position);
            bool visible=alive&&!protectedTarget&&!Physics2D.Linecast(shape.bounds.center,player.position,1<<3);
            if(protectedTarget&&phase==1){phase=2;clock=.5f;}
            health.IncomingDamageScale=IsBraced&&visible&&Mathf.Sign(delta)==facing?.2f:1f;
            if(phase==1){body.velocity=new Vector2(0,body.velocity.y);clock-=Time.fixedDeltaTime;visual.sprite=frames[2];visual.color=Color.Lerp(Color.white,new Color(1,.6f,.25f),.45f);if(clock<=0){
                var area=new Vector2(transform.position.x+facing*1.7f,floorY+1.2f);
                lastStrikeAt=Time.time;
                foreach(var hit in Physics2D.OverlapBoxAll(area,new Vector2(2.2f,2.4f),0)){var hp=hit.GetComponentInParent<Health>();if(hp!=target||!visible||!CombatVisibility.Clear(shape.bounds.center,hit.bounds.center))continue;if(hp.TryTakeDamageFrom(2,transform.position)){var control=hp.GetComponent<PlayerController>();if(control)control.ApplyBossKnockback(new Vector2(facing*6,3));}break;}
                Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.BossStrike,transform.position);phase=2;clock=1.25f;visual.sprite=frames[3];}return;}
            if(phase==2){clock-=Time.fixedDeltaTime;body.velocity=new Vector2(0,body.velocity.y);visual.color=Color.white;if(clock<=0){phase=0;health.IncomingDamageScale=visible&&Mathf.Sign(delta)==facing?.2f:1;}return;}
            if(visible&&distance<7&&Mathf.Abs(delta)>.3f&&Mathf.Sign(delta)!=facing){body.velocity=new Vector2(0,body.velocity.y);turnClock+=Time.fixedDeltaTime;visual.sprite=frames[0];if(turnClock>=.65f){facing=Mathf.Sign(delta);turnClock=0;}return;}
            turnClock=0;
            if(visible&&distance<3.1f&&Mathf.Abs(player.position.y-(floorY+1.3f))<1.6f){phase=1;clock=.9f;health.IncomingDamageScale=1;visual.flipX=facing>0;return;}
            bool chasing=visible&&distance<7&&Mathf.Abs(player.position.x-home)<8;float move=0;
            if(chasing){move=Mathf.Abs(delta)>.3f?Mathf.Sign(delta):0;}
            else{if(Mathf.Abs(transform.position.x-home)>2)facing=transform.position.x>home?-1:1;move=facing;}
            if(move!=0){var b=shape.bounds;bool floor=Physics2D.Raycast(new Vector2(b.center.x+move*(b.extents.x+.15f),b.min.y+.12f),Vector2.down,.5f,1<<3);bool wall=Physics2D.Raycast(b.center,Vector2.right*move,b.extents.x+.2f,1<<3);if(!floor||wall){move=0;if(!chasing)facing=-facing;}}
            if(move!=0&&AramaSanctuaryZone.Contains((Vector2)shape.bounds.center+Vector2.right*move*(shape.bounds.extents.x+.2f)))move=0;
            if(move!=0)facing=move;body.velocity=new Vector2(move*.8f,body.velocity.y);visual.flipX=facing>0;visual.sprite=frames[(int)(Time.time*2)%2];visual.color=Color.white;
        }
        void LateUpdate(){if(!visual||frames==null||frames.Length<4)return;
            if(dead){float t=Mathf.Clamp01((Time.time-deathAt)/.65f);visual.sprite=frames.Length>=8?frames[4+Mathf.Min(3,(int)(t*4))]:frames[3];visual.color=new Color(1,1,1,1-t);visual.transform.localScale=visualScale;visual.transform.localRotation=visualRotation;return;}
            gait+=Mathf.Abs(body.velocity.x)*Time.deltaTime*5;bool walking=Mathf.Abs(body.velocity.x)>.1f;float wind=WindupProgress;bool strike=Time.time-lastStrikeAt<.2f;
            int frame=strike?3:phase==1?(wind<.2f?0:2):phase==2?(clock>.75f?2:0):walking?(int)gait%2:(int)(Time.time*1.5f)%2;visual.sprite=frames[frame];visual.flipX=facing>0;
            float step=walking?Mathf.Sin(gait*Mathf.PI):0;float lean=phase==1?-facing*wind*5:strike?facing*6:turnClock>0?-facing*Mathf.Sin(turnClock/.65f*Mathf.PI)*3:step*1.1f;
            visual.transform.localPosition=visualPosition+new Vector3(strike?facing*.13f:0,Mathf.Abs(step)*.035f,0);visual.transform.localRotation=visualRotation*Quaternion.Euler(0,0,lean);
            if(!reaction||!reaction.Reacting){visual.transform.localScale=Vector3.Scale(visualScale,new Vector3(1+wind*.025f,1-wind*.04f,1));visual.color=Time.time<hitUntil?new Color(1,.55f,.5f):phase==1?Color.Lerp(Color.white,new Color(1,.65f,.3f),wind*.5f):Color.white;}
        }
        void OnDestroy(){if(health){health.Died-=Die;health.Damaged-=Hurt;}}
    }
}

