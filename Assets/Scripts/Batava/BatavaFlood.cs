using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaFlood:MonoBehaviour
    {
        BatavaBoss owner;float left,right,floor,age;MarshWaterView water;
        public void Setup(BatavaBoss boss,float a,float b,float y){owner=boss;left=a;right=b;floor=y;transform.position=new Vector3((a+b)*.5f,y+.6f);water=gameObject.AddComponent<MarshWaterView>();water.dimensions=new Vector2(b-a,1.2f);water.surge=true;}
        void Update(){if(!owner||!owner.Engaged||owner.Finished){Destroy(gameObject);return;}if(Time.timeScale<=0)return;age+=Time.deltaTime;if(age>2.8f){Destroy(gameObject);return;}water.opacity=Mathf.Clamp01((2.8f-age)/.5f);water.fill=.72f+Mathf.Sin(Mathf.Clamp01(age/2.8f)*Mathf.PI)*.28f;var player=BatavaWorld.Player;if(player&&player.transform.position.x>left&&player.transform.position.x<right&&player.transform.position.y<floor+1.8f)owner.FloodHit();}
    }
}
