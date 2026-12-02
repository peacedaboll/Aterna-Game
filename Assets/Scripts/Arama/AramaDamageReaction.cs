using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaDamageReaction:MonoBehaviour
    {
        public SpriteRenderer visual;Health health;Vector3 homeScale;Color homeColor;float remaining;
        public bool Reacting=>remaining>0;
        void Awake(){health=GetComponent<Health>();if(!visual)visual=GetComponentInChildren<SpriteRenderer>();if(visual){homeScale=visual.transform.localScale;homeColor=visual.color;}health.Damaged+=Hit;}
        void Hit(float damage){remaining=.22f;if(visual)BriarBurst.Spawn(visual.bounds.center,Vector2.up,6);}
        void LateUpdate(){if(health&&health.IsDead){remaining=0;return;}if(!visual||remaining<=0)return;remaining=Mathf.Max(0,remaining-Time.deltaTime);float t=remaining/.22f;visual.transform.localScale=Vector3.Scale(homeScale,new Vector3(1+Mathf.Sin(t*Mathf.PI)*.12f,1-Mathf.Sin(t*Mathf.PI)*.1f,1));visual.color=remaining>0?Color.Lerp(Color.white,new Color(1,.25f,.23f),.55f*(1-t)):homeColor;}
        void OnDisable(){if(visual){visual.transform.localScale=homeScale;visual.color=homeColor;}remaining=0;}
        void OnDestroy(){if(health)health.Damaged-=Hit;}
    }
}
