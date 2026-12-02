using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using Aterna.Arama;
using Aterna.Batava;

// Collision and an early frame clamp close the same boundary, including grapple/forced motion.
[DefaultExecutionOrder(-900)]
public sealed class BossArenaSeal : MonoBehaviour
{
    public float left,right,floor;
    public bool Locked {get;private set;}
    Sprite ember;Func<bool> engaged; GameObject gates; PlayerController player; Collider2D shape;
    public void Configure(float a,float b,float y,Func<bool> active){left=a;right=b;floor=y;engaged=active;}
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]static void Boot(){SceneManager.sceneLoaded-=Loaded;SceneManager.sceneLoaded+=Loaded;}
    static void Loaded(Scene s,LoadSceneMode m)
    {
        var p=GameObject.FindGameObjectWithTag("Player");if(p&&!p.GetComponent<PlayerDefence>())p.AddComponent<PlayerDefence>();if(p&&!p.GetComponent<PlayerDefenceDrawing>())p.AddComponent<PlayerDefenceDrawing>();
        foreach(var boss in FindObjectsOfType<AramaBoss>())Add(boss.gameObject,boss.arenaLeft,boss.arenaRight,boss.floorY,()=>boss.IsEngaged);
        foreach(var boss in FindObjectsOfType<AramaFinalBoss>())Add(boss.gameObject,boss.arenaLeft,boss.arenaRight,boss.floorY,()=>boss.IsEngaged);
        foreach(var boss in FindObjectsOfType<BatavaBoss>())Add(boss.gameObject,boss.left,boss.right,boss.floor,()=>boss.Engaged);
        foreach(var boss in FindObjectsOfType<SluiceWarden>())Add(boss.gameObject,103,126,boss.floor,()=>boss.Engaged);
        foreach(var boss in FindObjectsOfType<VesperEncounter>())Add(boss.gameObject,boss.left,boss.right,boss.floor,()=>boss.Engaged||boss.AwaitingMercy);
    }
    static void Add(GameObject go,float a,float b,float y,Func<bool> active){var seal=go.GetComponent<BossArenaSeal>();if(!seal)seal=go.AddComponent<BossArenaSeal>();seal.Configure(a,b,y,active);if(!go.GetComponent<VesperEncounter>()&&!go.GetComponent<AramaBoss>()&&!go.GetComponent<BossProximityPressure>())go.AddComponent<BossProximityPressure>();}
    void Start(){player=FindObjectOfType<PlayerController>();if(player)shape=player.GetComponent<Collider2D>();}
    void Update(){Tick();}void FixedUpdate(){Tick();}
    void Tick()
    {
        bool active=engaged!=null&&engaged()&&player&&!player.GetComponent<Health>().IsDead;
        if(active!=Locked){Locked=active;if(active&&!gates)Build();if(gates)gates.SetActive(active);}
        if(!active||!shape)return;
        var b=shape.bounds;float x=Mathf.Clamp(player.transform.position.x,left+.4f+b.extents.x,right-.4f-b.extents.x);
        float y=player.transform.position.y;bool below=b.min.y<floor-1,above=b.max.y>floor+14;
        if(below)y=floor+.05f-(b.min.y-player.transform.position.y);
        if(above)y=floor+13.95f-(b.max.y-player.transform.position.y);
        if(Mathf.Abs(x-player.transform.position.x)>.001f||Mathf.Abs(y-player.transform.position.y)>.001f)
        {
            var grapple=player.GetComponent<PlayerGrapple>();if(grapple&&grapple.IsGrappling)grapple.StopGrapple();
            var rb=player.GetComponent<Rigidbody2D>();bool horizontal=Mathf.Abs(x-player.transform.position.x)>.001f;var velocity=rb.velocity;
            rb.position=new Vector2(x,y);player.transform.position=new Vector3(x,y,player.transform.position.z);
            rb.velocity=new Vector2(horizontal?0:velocity.x,above?Mathf.Min(0,velocity.y):below?Mathf.Max(0,velocity.y):velocity.y);
        }
    }
    void Build()
    {
        gates=new GameObject("Sealed encounter boundaries");gates.transform.SetParent(transform.parent,true);
        var roof=new GameObject("Sealed arena vault");roof.transform.SetParent(gates.transform);roof.layer=3;roof.transform.position=new Vector3((left+right)*.5f,floor+14.2f);roof.AddComponent<BoxCollider2D>().size=new Vector2(right-left+.65f,.6f);
        ember=Sprite.Create(Texture2D.whiteTexture,new Rect(0,0,2,2),new Vector2(.5f,.5f),2);
        foreach(float x in new[]{left,right})
        {
            var go=new GameObject("Arena seal — wall rebound");go.transform.SetParent(gates.transform);go.layer=3;go.transform.position=new Vector3(x,floor+7);
            go.AddComponent<BoxCollider2D>().size=new Vector2(.65f,14);
            var column=CombatMotionAssets.Current?CombatMotionAssets.Current.arenaColumn:null;
            for(int tier=0;tier<2;tier++){var visual=new GameObject("Sealed masonry pier");visual.transform.SetParent(go.transform,false);visual.transform.localPosition=new Vector3(0,-7+tier*7);var r=visual.AddComponent<SpriteRenderer>();r.sprite=column;r.color=new Color(.7f,.8f,.85f);r.sortingOrder=7;if(column)visual.transform.localScale=new Vector3(1.25f/column.bounds.size.x,7/column.bounds.size.y,1); }
            for(int i=0;i<12;i++){var rune=new GameObject("Quiet seal ember");rune.transform.SetParent(go.transform,false);rune.transform.localPosition=new Vector3(0,-6+i*1.1f);var sr=rune.AddComponent<SpriteRenderer>();sr.sprite=ember;sr.sortingOrder=8;sr.color=new Color(.8f,.6f,.25f,.7f);rune.transform.localScale=new Vector3(.07f,.16f,1);rune.transform.localRotation=Quaternion.Euler(0,0,35);}

        }
    }
    void OnDestroy(){if(gates)Destroy(gates);if(ember)Destroy(ember);}
}
