using UnityEngine;
namespace Aterna.Arama
{
    public sealed class ThornSeed:MonoBehaviour
    {
        Vector2 direction;Collider2D owner;float age;bool spent;readonly RaycastHit2D[] hits=new RaycastHit2D[32];
        public void Launch(Vector2 aim,Collider2D source){direction=aim;owner=source;transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(aim.y,aim.x)*Mathf.Rad2Deg);gameObject.AddComponent<BriarVisual>();}
        void Update()
        {
            if(spent||Time.timeScale<=0)return;float distance=14*Time.deltaTime;age+=Time.deltaTime;
            var filter=new ContactFilter2D();filter.useTriggers=true;filter.SetLayerMask(~0);
            int count=Physics2D.Raycast(transform.position,direction,filter,hits,distance+.15f);
            for(int i=0;i<count;i++)
            {
                var shape=hits[i].collider;if(!shape||owner&&shape.transform.root==owner.transform.root)continue;
                var health=shape.GetComponentInParent<Health>();var wall=shape.GetComponentInParent<DestructibleWall>();if(shape.isTrigger&&!health&&!wall)continue;
                spent=true;Aterna.Audio.AternaAudio.At(Aterna.Audio.SoundCue.ThornHit,hits[i].point);if(wall)wall.HitBySeed();else if(health)BossChallengeDefence.Hit(health,15,true,false,transform.position);BriarBurst.Spawn(hits[i].point,-direction,9);Destroy(gameObject);return;
            }
            transform.position+=(Vector3)(direction*distance);if(age>2)Destroy(gameObject);
        }
    }
    public sealed class BriarBurst:MonoBehaviour
    {
        Vector3 velocity;float age;LineRenderer line;Material material;Color tint=new Color(.4f,1,.8f);
        public static void Spawn(Vector2 position,Vector2 direction,int count,Color? color=null){for(int i=0;i<count;i++){var go=new GameObject("Thorn splinter");go.transform.position=position;var p=go.AddComponent<BriarBurst>();p.tint=color??new Color(.4f,1,.8f);p.velocity=Quaternion.Euler(0,0,(i-(count-1)*.5f)*20)*(Vector3)direction*(1.5f+i%3);}}
        void Awake(){material=new Material(Shader.Find("Sprites/Default"));line=gameObject.AddComponent<LineRenderer>();line.sharedMaterial=material;line.useWorldSpace=false;line.positionCount=2;line.SetPosition(1,new Vector3(.07f,.04f));line.startWidth=.035f;line.endWidth=0;line.sortingOrder=13;}
        void Update(){age+=Time.deltaTime;transform.position+=velocity*Time.deltaTime;velocity+=Vector3.down*Time.deltaTime*3;line.startColor=new Color(tint.r,tint.g,tint.b,1-age/.25f);line.endColor=line.startColor;if(age>.25f)Destroy(gameObject);}
        void OnDestroy(){if(material)Destroy(material);}
    }
}
