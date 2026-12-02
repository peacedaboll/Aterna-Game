using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaMechanicMotion:MonoBehaviour
    {
        public Sprite[] frames;SpriteRenderer art;Vector3 scale;float talking=-100;
        void Awake(){art=GetComponent<SpriteRenderer>();scale=transform.localScale;}
        public void Talk(){talking=Time.time;}
        void LateUpdate(){if(Time.timeScale<=0||frames==null||frames.Length<3)return;art.sprite=Time.time-talking<1.3f?frames[2]:frames[(int)Mathf.PingPong(Time.time*.7f,1.99f)];float breath=Mathf.Sin(Time.time*2);transform.localScale=Vector3.Scale(scale,new Vector3(1-breath*.006f,1+breath*.012f,1));}
    }
}
