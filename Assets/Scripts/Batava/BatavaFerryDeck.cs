using System.Collections;
using UnityEngine;
namespace Aterna.Batava
{
    public sealed class BatavaFerryDeck:MonoBehaviour
    {
        public int FlipCount{get;private set;}
        Collider2D floor;Transform[] drawings;Quaternion[] rotations;Coroutine flip;
        void Awake(){floor=GetComponent<Collider2D>();var renderers=GetComponentsInChildren<SpriteRenderer>();drawings=new Transform[renderers.Length];rotations=new Quaternion[renderers.Length];for(int i=0;i<renderers.Length;i++){drawings[i]=renderers[i].transform;rotations[i]=drawings[i].localRotation;}}
        public void Flip(){if(flip!=null)return;FlipCount++;flip=StartCoroutine(Turn());}
        IEnumerator Turn(){floor.enabled=false;for(float t=0;t<.4f;t+=Time.deltaTime){for(int i=0;i<drawings.Length;i++)drawings[i].localRotation=rotations[i]*Quaternion.Euler(0,0,t/.4f*180);yield return null;}yield return new WaitForSeconds(.8f);for(float t=0;t<.4f;t+=Time.deltaTime){for(int i=0;i<drawings.Length;i++)drawings[i].localRotation=rotations[i]*Quaternion.Euler(0,0,180+t/.4f*180);yield return null;}ResetDeck();}
        public void ResetDeck(){if(flip!=null)StopCoroutine(flip);flip=null;if(floor)floor.enabled=true;if(drawings!=null)for(int i=0;i<drawings.Length;i++)if(drawings[i])drawings[i].localRotation=rotations[i];}
        void OnDisable(){ResetDeck();}
    }
}
