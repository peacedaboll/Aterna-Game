using System.Collections;
using UnityEngine;
namespace Aterna.Arama
{
    // An attack the player can dismantle: closing distance becomes an intentional counter.
    public sealed class MotherBloom:MonoBehaviour
    {
        AramaFinalBoss owner;Health hp;SpriteRenderer art;bool broken;
        public static GameObject Create(AramaFinalBoss mother,Vector2 at,Sprite sprite)
        {
            var go=new GameObject("Mother's exposed seed heart");go.transform.position=at;
            var hp=go.AddComponent<Health>();hp.SetBaseHealth(25);var c=go.AddComponent<CircleCollider2D>();c.isTrigger=true;c.radius=.65f;
            var bloom=go.AddComponent<MotherBloom>();bloom.owner=mother;bloom.hp=hp;var drawing=new GameObject("Seed heart drawing");drawing.transform.SetParent(go.transform,false);bloom.art=drawing.AddComponent<SpriteRenderer>();bloom.art.sprite=sprite;bloom.art.sortingOrder=8;if(sprite)bloom.art.transform.localScale=Vector3.one*(1.3f/sprite.bounds.size.y);hp.Died+=bloom.Broken;return go;
        }
        IEnumerator Start()
        {
            for(float t=0;t<2;t+=Time.deltaTime){if(!owner||!owner.IsEngaged){Destroy(gameObject);yield break;}art.color=Color.Lerp(new Color(.4f,.8f,.65f),new Color(1,.3f,.3f),t/2);yield return null;}
            if(!broken&&owner)owner.BloomBurst(transform.position);Destroy(gameObject);
        }
        void Broken(){if(broken)return;broken=true;owner.BreakBloom();BriarBurst.Spawn(transform.position,Vector2.up,12);Destroy(gameObject);}
        void OnDestroy(){if(hp)hp.Died-=Broken;}
    }
}
