using UnityEngine;
public sealed class ClockShot:MonoBehaviour
{
    public Vector2 Velocity=>velocity;
    public Health Owner=>source;
    public float FrozenUntil;
    Vector2 velocity;Health source;float damage,age;LineRenderer line;Material material;
    public static void Spawn(Vector2 at,Vector2 speed,Health owner,float amount)
    {
        var go=new GameObject("Silver clock hand");go.transform.position=at;var shot=go.AddComponent<ClockShot>();shot.velocity=speed;shot.source=owner;shot.damage=amount;shot.line=go.AddComponent<LineRenderer>();shot.material=new Material(Shader.Find("Sprites/Default"));shot.line.sharedMaterial=shot.material;shot.line.useWorldSpace=false;shot.line.positionCount=2;shot.line.SetPosition(0,-speed.normalized*.35f);shot.line.SetPosition(1,speed.normalized*.35f);shot.line.startWidth=.12f;shot.line.endWidth=.015f;shot.line.startColor=new Color(.95f,.75f,.4f);shot.line.endColor=new Color(.7f,.6f,1);shot.line.sortingOrder=9;
    }
    void FixedUpdate()
    {
        if(!source||source.IsDead||(source.GetComponent<BossArenaSeal>()&&!source.GetComponent<BossArenaSeal>().Locked)||(source.GetComponent<FinalEncounter>()&&!source.GetComponent<FinalEncounter>().Engaged)||(source.GetComponent<ClockBoss>()&&!source.GetComponent<ClockBoss>().Engaged)){Destroy(gameObject);return;}
        if(Time.time<FrozenUntil){line.startColor=line.endColor=new Color(.5f,.75f,1);return;}line.startColor=new Color(.95f,.75f,.4f);line.endColor=new Color(.7f,.6f,1);
        Vector2 from=transform.position;
        foreach(var hit in Physics2D.CircleCastAll(from,.16f,velocity.normalized,velocity.magnitude*Time.fixedDeltaTime))
        {
            if(!hit.collider||hit.collider.transform.IsChildOf(source.transform))continue;var hp=hit.collider.GetComponentInParent<Health>();
            if(hp&&hp.CompareTag("Player")){if(!hp.GetComponent<PlayerController>().IsControlLocked&&!Aterna.Arama.AramaSanctuaryZone.Contains(hp.transform.position))hp.TryTakeDamageFrom(damage,from);Destroy(gameObject);return;}
            if(hit.collider.gameObject.layer==3&&!hit.collider.isTrigger&&!hit.collider.usedByEffector){Destroy(gameObject);return;}
        }
        transform.position+=(Vector3)(velocity*Time.fixedDeltaTime);age+=Time.fixedDeltaTime;if(age>5)Destroy(gameObject);
    }
    void OnDestroy(){if(material)Destroy(material);}
}
