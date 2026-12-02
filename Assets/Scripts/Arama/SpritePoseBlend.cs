using UnityEngine;
namespace Aterna.Arama
{
    // Short drawing-to-drawing overlap. Does not touch the owning renderer's alpha.
    [DefaultExecutionOrder(400)]
    public sealed class SpritePoseBlend:MonoBehaviour
    {
        public float seconds=.035f;
        SpriteRenderer source,trail;Sprite previous;float changedAt;Vector3 lastPosition;
        void Awake(){source=GetComponent<SpriteRenderer>();var go=new GameObject("Pose follow-through");go.transform.SetParent(transform,false);trail=go.AddComponent<SpriteRenderer>();trail.enabled=false;previous=source.sprite;lastPosition=transform.position;}
        void LateUpdate(){bool fast=Vector3.Distance(transform.position,lastPosition)>.065f;lastPosition=transform.position;if(!source.enabled||!source.gameObject.activeInHierarchy){trail.enabled=false;previous=source.sprite;return;}if(source.sprite!=previous){trail.sprite=fast?previous:null;previous=source.sprite;changedAt=Time.time;}float alpha=1-(Time.time-changedAt)/Mathf.Max(.01f,seconds);trail.enabled=trail.sprite&&alpha>0;trail.forceRenderingOff=source.forceRenderingOff;trail.sharedMaterial=source.sharedMaterial;trail.sortingLayerID=source.sortingLayerID;trail.sortingOrder=source.sortingOrder+1;trail.flipX=source.flipX;trail.flipY=source.flipY;var color=source.color;color.a*=Mathf.Clamp01(alpha)*.25f;trail.color=color;}
        void OnDisable(){if(trail)trail.enabled=false;}
    }
}
