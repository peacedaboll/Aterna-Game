using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaGroundWave:MonoBehaviour
    {
        int revision;BatavaBoss owner;SpriteRenderer art;float origin,floor,side,age;bool damaging;
        public static void Spawn(BatavaBoss boss,float direction,float floor,bool canDamage)
        {
            var go=new GameObject("Ferryman bell-driven water surge");go.transform.SetParent(boss.transform.parent,true);var wave=go.AddComponent<BatavaGroundWave>();wave.owner=boss;wave.revision=boss.EncounterRevision;wave.side=direction;wave.floor=floor;wave.origin=boss.transform.position.x;wave.damaging=canDamage;wave.art=go.AddComponent<SpriteRenderer>();wave.art.sortingOrder=12;
        }
        void Update(){Advance(Time.deltaTime);}
        void Advance(float step)
        {
            if(!owner||!owner.Engaged||owner.Finished||owner.EncounterRevision!=revision){Destroy(gameObject);return;}if(Time.timeScale<=0)return;
            float previous=origin+side*Mathf.Lerp(BatavaAttackGeometry.WaveStart,BatavaAttackGeometry.WaveEnd,age/.5f);age=Mathf.Min(.5f,age+step);
            var frames=MarshWaterAssets.Current.surge;art.sprite=frames[Mathf.Min(3,(int)(age/.5f*4))];art.flipX=side<0;art.transform.localScale=new Vector3(2/art.sprite.bounds.size.x,.95f/art.sprite.bounds.size.y,1);float x=origin+side*Mathf.Lerp(BatavaAttackGeometry.WaveStart,BatavaAttackGeometry.WaveEnd,age/.5f);transform.position=new Vector3(x,floor);art.color=new Color(.9f,1,.94f,Mathf.Clamp01((.5f-age)/.12f));
            var player=BatavaWorld.Player;if(damaging&&player&&player.transform.position.x>=Mathf.Min(previous,x)-BatavaAttackGeometry.WaveRadius&&player.transform.position.x<=Mathf.Max(previous,x)+BatavaAttackGeometry.WaveRadius&&player.transform.position.y>floor-1&&player.transform.position.y<floor+2.1f&&owner.WaveHit(side))damaging=false;
            if(age>=.5f)Destroy(gameObject);
        }
    }
}
