using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
// Reversible art dressing: never alters colliders, routes or encounter triggers.
public sealed class ShowcaseScenery:MonoBehaviour
{
    ShowcaseProps set;
    SpriteRenderer Picture(int id,Vector2 feet,float height,int order,float width=0)
    {
        var b=set.bounds[id];var go=new GameObject("Showcase grounded prop "+id);go.transform.SetParent(transform);var r=go.AddComponent<SpriteRenderer>();r.sprite=set.sprites[id];r.sortingOrder=order;float sy=height/b.size.y,sx=width>0?width/b.size.x:sy;go.transform.localScale=new Vector3(sx,sy,1);go.transform.position=new Vector3(feet.x-b.center.x*sx,feet.y-b.min.y*sy,0);return r;
    }
    void Start()
    {
        set=ShowcaseProps.Current;if(!set||set.sprites.Length!=4)return;
        foreach(var rest in FindObjectsOfType<LanternRest>()){
            var hit=Physics2D.Raycast((Vector2)rest.transform.position+Vector2.up*2,Vector2.down,8,1<<3);if(!hit||hit.collider.isTrigger)continue;var old=rest.GetComponent<SpriteRenderer>();if(!old)old=rest.GetComponentInChildren<SpriteRenderer>();if(!old)continue;old.enabled=false;var shrine=Picture(0,new Vector2(rest.transform.position.x,hit.point.y),2.6f,old.sortingOrder);if(!CampaignDifficulty.RestAvailable(rest))shrine.color=new Color(.32f,.35f,.43f);if(rest.hint)rest.hint.transform.position=new Vector3(rest.transform.position.x,hit.point.y+3,0);
        }
        string scene=SceneManager.GetActiveScene().name;
        if(scene=="Batava")for(int i=0;i<17;i++){float x=6+i*12;var hit=Physics2D.Raycast(new Vector2(x,2),Vector2.down,5,1<<3);if(hit&&!hit.collider.isTrigger&&hit.normal.y>.7f)Picture(1,new Vector2(x,hit.point.y-5.5f),5.3f,-1,1.4f);}
        if(scene=="Arama"){
            foreach(var old in FindObjectsOfType<SpriteRenderer>().Where(r=>r.sprite&&r.sortingOrder>=-1&&r.sprite.name.ToLowerInvariant().Contains("fence")&&!r.GetComponentInParent<Collider2D>()&&!r.GetComponentInParent<Health>()).ToArray()){var hit=Physics2D.Raycast((Vector2)old.bounds.center+Vector2.up*2,Vector2.down,8,1<<3);if(!hit||hit.collider.isTrigger)continue;old.enabled=false;Picture(2,new Vector2(old.bounds.center.x,hit.point.y),1,old.sortingOrder);}
            foreach(float x in new[]{14f,132,262}){var hit=Physics2D.Raycast(new Vector2(x,2),Vector2.down,8,1<<3);if(hit&&!hit.collider.isTrigger)Picture(3,hit.point,1.1f,-1);}
        }
    }
}
