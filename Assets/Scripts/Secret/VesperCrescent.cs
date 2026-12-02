using UnityEngine;
public sealed class VesperCrescent:MonoBehaviour
{
    Health owner;Vector2 velocity;float damage,age;VesperEncounter boss;
    public static void Spawn(Vector2 at,Vector2 direction,Health source,float amount,VesperEncounter encounter=null)
    {
        var go=new GameObject("Void crescent");go.transform.position=at;var shot=go.AddComponent<VesperCrescent>();shot.owner=source;shot.velocity=direction.normalized*(encounter?10:17);shot.damage=amount;shot.boss=encounter;
        var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=13;line.startWidth=.12f;line.endWidth=.025f;line.material=new Material(Shader.Find("Sprites/Default"));line.startColor=new Color(.6f,.9f,1);line.endColor=new Color(.3f,.3f,1,.1f);line.sortingOrder=10;
        for(int i=0;i<13;i++){float a=Mathf.Lerp(-1.3f,1.3f,i/12f);line.SetPosition(i,new Vector3(Mathf.Cos(a)*.4f,Mathf.Sin(a)*.65f));}
    }
    void FixedUpdate()
    {
        if(!owner||owner.IsDead||boss&&!boss.Engaged){Destroy(gameObject);return;}
        var from=(Vector2)transform.position;float length=velocity.magnitude*Time.fixedDeltaTime;
        foreach(var h in Physics2D.CircleCastAll(from,.22f,velocity.normalized,length))
        {
            if(!h.collider||h.collider.transform.IsChildOf(owner.transform))continue;
            var bramble=h.collider.GetComponentInParent<TechniqueBramble>();if(bramble&&!boss){bramble.Break();Destroy(gameObject);return;}
            var hp=h.collider.GetComponentInParent<Health>();
            if(hp&&hp!=owner&&(!boss||hp.CompareTag("Player"))){if(!boss)VesperDamage.Hit(hp,damage,VesperDamage.Kind.Blade,from);else hp.TryTakeDamageFrom(damage,from);Destroy(gameObject);return;}
            if(!hp&&h.collider.gameObject.layer==3&&!h.collider.isTrigger&&!h.collider.usedByEffector){Destroy(gameObject);return;}
        }
        transform.position+=(Vector3)(velocity*Time.fixedDeltaTime);age+=Time.fixedDeltaTime;if(age>3)Destroy(gameObject);
    }
    void OnDestroy(){var line=GetComponent<LineRenderer>();if(line&&line.sharedMaterial)Destroy(line.sharedMaterial);}
}
