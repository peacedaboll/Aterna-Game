using UnityEngine;
namespace Aterna.Arama
{
    // Secondary motion and a connected death sequence; never animates the hitbox.
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(AramaEnemy),typeof(Health))]
    public sealed class AramaEnemyMotion:MonoBehaviour
    {
        public Sprite[] frames;
        AramaEnemy ai;Health hp;SpriteRenderer art;Rigidbody2D body;AramaDamageReaction reaction;
        Vector3 position,scale;Quaternion rotation;Color color;bool dead,winding;float windupAt,deathAt,gait;
        public int Frame{get;private set;}
        void Awake(){ai=GetComponent<AramaEnemy>();hp=GetComponent<Health>();body=GetComponent<Rigidbody2D>();reaction=GetComponent<AramaDamageReaction>();art=ai.visual;if(art){position=art.transform.localPosition;scale=art.transform.localScale;rotation=art.transform.localRotation;color=art.color;}}
        void OnEnable(){if(hp)hp.Died+=Die;}
        void OnDisable(){if(hp)hp.Died-=Die;}
        void Die(){if(dead)return;dead=true;deathAt=Time.time;ai.enabled=false;foreach(var c in GetComponents<Collider2D>())c.enabled=false;body.velocity=Vector2.zero;body.simulated=false;Aterna.Arama.BriarBurst.Spawn(art.bounds.center,Vector2.up,8);Destroy(gameObject,.7f);}
        void LateUpdate()
        {
            if(!art)return;
            bool crawler=ai.kind==AramaEnemy.Kind.ThornCrawler;bool drawn=frames!=null&&frames.Length>=(crawler?8:4);
            if(dead){float t=Mathf.Clamp01((Time.time-deathAt)/.65f);if(drawn){Frame=crawler?7:3;art.sprite=frames[Frame];}art.color=new Color(color.r,color.g,color.b,1-Mathf.SmoothStep(0,1,t));art.transform.localScale=Vector3.Scale(scale,new Vector3(1+t*.08f,1-t*.25f,1));art.transform.localPosition=position+Vector3.down*(t*.08f);art.transform.localRotation=rotation*Quaternion.Euler(0,0,(crawler?-5:24)*t);return;}
            if(ai.IsWindingUp&&!winding)windupAt=Time.time;winding=ai.IsWindingUp;
            float side=art.flipX?-1:1,stretch=0,bob=0,tilt=0;
            float strikeAge=Time.time-ai.LastStrikeAt;
            gait+=Mathf.Abs(body.velocity.x)*Time.deltaTime*4;
            if(drawn){Frame=reaction&&reaction.Reacting?(crawler?6:1):strikeAge<.18f?(crawler?5:2):winding?(crawler?4:1):crawler&&Mathf.Abs(body.velocity.x)>.1f?(int)gait%4:0;art.sprite=frames[Frame];}
            if(!reaction||!reaction.Reacting)art.color=winding?Color.Lerp(color,new Color(1,.6f,.25f),.5f):color;
            if(winding){float t=Mathf.Clamp01((Time.time-windupAt)/Mathf.Max(.1f,ai.windup));stretch=-.12f*Mathf.Sin(t*Mathf.PI*.8f);tilt=-side*8*t;}
            else if(ai.kind==AramaEnemy.Kind.ThornCrawler){float pace=Time.time*9;float movement=Mathf.Clamp01(Mathf.Abs(body.velocity.x));stretch=Mathf.Sin(pace)*.035f*movement;bob=Mathf.Abs(Mathf.Sin(pace))*.035f*movement;tilt=side*Mathf.Cos(pace)*1.5f*movement;}
            else{stretch=Mathf.Sin(Time.time*3)*.025f;bob=Mathf.Sin(Time.time*3)*.12f;tilt=Mathf.Sin(Time.time*2)*3;}
            float lunge=strikeAge<.18f?Mathf.Sin(strikeAge/.18f*Mathf.PI)*.18f:0;
            art.transform.localPosition=position+Vector3.up*bob+Vector3.right*side*lunge;art.transform.localRotation=rotation*Quaternion.Euler(0,0,tilt);
            if(!reaction||!reaction.Reacting)art.transform.localScale=Vector3.Scale(scale,new Vector3(1-stretch*.6f,1+stretch,1));
        }
    }
}
