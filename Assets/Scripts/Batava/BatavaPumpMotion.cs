using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaPumpMotion:MonoBehaviour
    {
        BatavaInteraction pump;SpriteRenderer art;Quaternion initial;Vector3 scale;
        void Awake(){pump=GetComponent<BatavaInteraction>();art=GetComponent<SpriteRenderer>();initial=transform.localRotation;scale=transform.localScale;}
        void Update(){bool running=BatavaProgress.Bell(pump.id);art.color=running?new Color(.72f,.95f,.81f):Color.white;float swing=running?Mathf.Sin(Time.time*2.4f+pump.id)*2:0;transform.localRotation=initial*Quaternion.Euler(0,0,swing);transform.localScale=Vector3.Scale(scale,new Vector3(1,1+(running?Mathf.Sin(Time.time*4)*.008f:0),1));}
    }
}
