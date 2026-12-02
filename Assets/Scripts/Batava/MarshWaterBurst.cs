using UnityEngine;
namespace Aterna.Batava
{
    public sealed class MarshWaterBurst:MonoBehaviour
    {
        SpriteRenderer art;float age,life;bool warning;float width,height;
        public static GameObject Spawn(Vector2 at,float width=1.7f,float life=.55f,bool warning=false,float height=.85f)
        {
            if(!MarshWaterAssets.Current)return null;var go=new GameObject(warning?"Painted tide warning":"Marsh splash");go.transform.position=at;var effect=go.AddComponent<MarshWaterBurst>();effect.art=go.AddComponent<SpriteRenderer>();effect.art.sortingOrder=warning?11:12;if(warning&&MarshWaterAssets.Current.warningMaterial)effect.art.sharedMaterial=MarshWaterAssets.Current.warningMaterial;effect.life=life;effect.warning=warning;effect.width=width;effect.height=warning?.23f:height;return go;
        }
        void Update()
        {
            age+=Time.deltaTime;if(age>=life){Destroy(gameObject);return;}var frames=MarshWaterAssets.Current.splash;int i=warning?frames.Length-1:Mathf.Min(frames.Length-1,(int)(age/life*frames.Length));art.sprite=frames[i];art.transform.localScale=new Vector3(width/art.sprite.bounds.size.x,height/art.sprite.bounds.size.y,1);
            art.color=warning?new Color(1,.88f,.5f,.75f+Mathf.Sin(age*12)*.15f):new Color(.85f,.95f,.9f,Mathf.Clamp01((life-age)/.18f));
        }
    }
}
