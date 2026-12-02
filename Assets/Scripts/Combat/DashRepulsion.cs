using UnityEngine;
public sealed class DashRepulsion:MonoBehaviour
{
    PlayerController actor;Health health;Collider2D shape;float until;Vector2 speed;
    public int Repulsions{get;private set;}
    public static bool Hostile(Health h)=>h&&!h.IsDead&&(VesperDamage.IsBoss(h)||h.GetComponent<EnemyAI>()||h.GetComponent<Aterna.Arama.AramaEnemy>()||h.GetComponent<Aterna.Arama.RootGuard>()||h.GetComponent<ClockEnemy>()||h.GetComponent<Aterna.Batava.BatavaActor>());
    public static void Begin(PlayerController p,Vector2 velocity,float duration){var d=p.GetComponent<DashRepulsion>();if(!d)d=p.gameObject.AddComponent<DashRepulsion>();d.actor=p;d.health=p.GetComponent<Health>();d.shape=p.GetComponent<Collider2D>();d.speed=velocity;d.until=Time.time+duration;if(!d.Check())p.ApplyTraversalMotion(velocity,duration);}
    bool Check()
    {
        if(!shape)return false;var b=shape.bounds;float side=Mathf.Sign(speed.x);
        foreach(var hit in Physics2D.BoxCastAll(b.center,new Vector2(b.size.x*.85f,b.size.y*.8f),0,Vector2.right*side,Mathf.Abs(speed.x)*Time.fixedDeltaTime+.12f)){
            var h=hit.collider?hit.collider.GetComponentInParent<Health>():null;if(!Hostile(h)||h==health)continue;
            until=0;Repulsions++;health.TryTakeDamageFrom(1,h.transform.position);actor.ApplyTraversalMotion(new Vector2(-side*7,3),.2f);Aterna.Arama.BriarBurst.Spawn(b.center,Vector2.right*-side,10);return true;
        }return false;
    }
    void FixedUpdate(){if(Time.time>=until||!actor||health.IsDead||actor.IsControlLocked)return;Check();}
}

