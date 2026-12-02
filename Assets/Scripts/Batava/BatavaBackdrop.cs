using UnityEngine;
namespace Aterna.Batava
{
    [ExecuteAlways,RequireComponent(typeof(Camera))]
    public sealed class BatavaBackdrop:MonoBehaviour
    {
        public Sprite picture;
        SpriteRenderer art;Camera view;
        void OnEnable(){Ensure();}
        void Ensure(){if(art||!picture)return;view=GetComponent<Camera>();var forest=GetComponent<AramaParallax>();if(Application.IsPlaying(gameObject)&&forest)forest.enabled=false;var go=new GameObject("Copper marsh distant vista");go.hideFlags=HideFlags.HideAndDontSave;go.transform.SetParent(transform,false);art=go.AddComponent<SpriteRenderer>();art.sprite=picture;art.sortingOrder=-80;art.color=new Color(.68f,.78f,.74f);}
        void LateUpdate(){Ensure();if(!art||!picture)return;float h=view.orthographicSize*2,w=h*view.aspect;float scale=Mathf.Max(w/picture.bounds.size.x,h/picture.bounds.size.y)*1.3f;art.transform.localScale=Vector3.one*scale;art.transform.localPosition=new Vector3(-picture.bounds.center.x*scale+Mathf.Sin(transform.position.x*.004f)*w*.04f,-picture.bounds.center.y*scale-h*.08f,20);}
        void OnDisable(){if(art){if(Application.IsPlaying(gameObject))Destroy(art.gameObject);else DestroyImmediate(art.gameObject);}art=null;}
    }
}
