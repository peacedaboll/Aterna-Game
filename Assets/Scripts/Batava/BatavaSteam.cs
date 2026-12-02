using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaSteam:MonoBehaviour
    {
        public SpriteRenderer art;public Sprite[] frames;public float offset;public Vector2 area=new Vector2(2,3);
        public bool Active=>Mathf.Repeat(Time.time+offset,5)>3.4f;
        void Update(){if(Time.timeScale<=0)return;float cycle=Mathf.Repeat(Time.time+offset,5);if(frames!=null&&frames.Length>=3)art.sprite=frames[Active?1+(int)(Time.time*7)%2:0];art.color=cycle>2.3f&&!Active?new Color(1,.79f,.58f):Color.white;if(!Active)return;foreach(var c in Physics2D.OverlapBoxAll((Vector2)transform.position+Vector2.up*1.5f,area,0)){var hp=c.GetComponentInParent<Health>();if(hp&&hp.CompareTag("Player")&&!hp.GetComponent<PlayerController>().IsControlLocked)DifficultyRules.Hazard(hp);}}
    }
}
