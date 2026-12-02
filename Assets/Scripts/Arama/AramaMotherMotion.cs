using UnityEngine;
namespace Aterna.Arama
{
    [DefaultExecutionOrder(150)]
    [RequireComponent(typeof(AramaFinalBoss))]
    public sealed class AramaMotherMotion:MonoBehaviour
    {
        public Sprite[] frames;
        AramaFinalBoss owner;SpriteRenderer art;Vector3 scale,position;Quaternion rotation;
        public int Frame{get;private set;}
        void Awake(){owner=GetComponent<AramaFinalBoss>();art=owner.visual;scale=art.transform.localScale;position=art.transform.localPosition;rotation=art.transform.localRotation;}
        void LateUpdate(){if(!art||owner.IsDefeated||frames==null||frames.Length<12)return;float age=Time.time-owner.StateStartedAt;int frame;float bend=0,reach=0;
            if(!owner.IsEngaged){frame=(int)Mathf.PingPong(Time.time*3,2);}
            else if(owner.CurrentAttack=="Recovery"){frame=9+(int)Mathf.PingPong(age*5,2);bend=Mathf.Sin(age*5)*.5f;}
            else if(!owner.IsStriking){float t=Mathf.Clamp01(age/owner.WarningSeconds);frame=3+Mathf.Min(2,(int)(t*3));bend=-Mathf.SmoothStep(0,1,t)*3;reach=-Mathf.Sin(t*Mathf.PI)*.08f;}
            else{float t=Mathf.Clamp01((Time.time-owner.StrikeStartedAt)/.32f);frame=(owner.CurrentAttack=="Seeds"||owner.CurrentAttack=="BlossomRain"?9:6)+Mathf.Min(2,(int)(t*3));reach=Mathf.Sin(t*Mathf.PI)*.2f;bend=Mathf.Sin(t*Mathf.PI)*4;}
            Frame=frame;art.sprite=owner.HurtRemaining>0&&owner.poses.Length>4?owner.poses[4]:frames[frame];float side=art.flipX?1:-1;float stride=owner.IsAdvancing?Mathf.Sin(Time.time*9):0;float breath=Mathf.Sin(Time.time*(owner.Phase>1?3:2));art.transform.localPosition=position+new Vector3(side*reach,Mathf.Abs(stride)*.055f,0);art.transform.localScale=Vector3.Scale(scale,new Vector3(1-breath*.006f,1+breath*.012f,1));art.transform.localRotation=rotation*Quaternion.Euler(0,0,-side*bend+stride*1.2f);}
    }
}
