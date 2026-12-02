using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaBellShot:MonoBehaviour
    {
        int revision;BatavaBoss owner;Vector2 velocity;float age;SpriteRenderer art;
        public static void Spawn(BatavaBoss source,Vector2 origin,Vector2 aim)
        {
            var go=new GameObject("Abbot committed bell spray");go.transform.position=origin;var shot=go.AddComponent<BatavaBellShot>();shot.owner=source;shot.revision=source.EncounterRevision;shot.velocity=aim*6.5f;shot.art=go.AddComponent<SpriteRenderer>();shot.art.sprite=MarshWaterAssets.Current.surge[0];shot.art.sortingOrder=12;shot.transform.localScale=new Vector3(.85f/shot.art.sprite.bounds.size.x,.45f/shot.art.sprite.bounds.size.y,1);go.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);
        }
        void FixedUpdate()
        {
            if(!owner||owner.Finished||!owner.Engaged||owner.EncounterRevision!=revision){Destroy(gameObject);return;}
            float dt=Time.fixedDeltaTime;foreach(var hit in Physics2D.CircleCastAll(transform.position,.2f,velocity.normalized,velocity.magnitude*dt))
            {if(!hit.collider||hit.collider.transform.IsChildOf(owner.transform))continue;var hp=hit.collider.GetComponentInParent<Health>();if(hp&&hp.CompareTag("Player")){owner.WaveHit(Mathf.Sign(velocity.x));Destroy(gameObject);return;}if(hit.collider.gameObject.layer==3&&!hit.collider.isTrigger&&!hit.collider.usedByEffector){Destroy(gameObject);return;}}
            transform.position+=(Vector3)(velocity*dt);age+=dt;if(age>5)Destroy(gameObject);
        }
    }
}

