#if UNITY_EDITOR
using UnityEngine;

// Deterministic fixture, created only by editor checks outside campaign geometry.
// Never saved into a level or included in the player build.
public static class CampaignMovementRoom1130
{
    public static GameObject Build()
    {
        var root=new GameObject("Movement regression room — editor only");
        Solid(root,"Floor",new Vector2(-200,19.5f),new Vector2(40,1));
        Solid(root,"Right wall",new Vector2(-198.8f,35),new Vector2(.6f,30));
        Solid(root,"Opposite wall",new Vector2(-203.8f,35),new Vector2(.6f,30));
        Solid(root,"Low ceiling",new Vector2(-214,24.8f),new Vector2(5,.5f));
        Solid(root,"Landing ledge",new Vector2(-220,21.8f),new Vector2(3,.4f));
        foreach(var at in new[]{new Vector2(-210,27),new Vector2(-214,23),new Vector2(-218,22)})
        {
            var anchor=new GameObject("Test grapple anchor");anchor.transform.SetParent(root.transform);
            anchor.transform.position=at;anchor.layer=7;anchor.AddComponent<CircleCollider2D>().isTrigger=true;
        }
        return root;
    }
    static void Solid(GameObject root,string name,Vector2 at,Vector2 size)
    {
        var go=new GameObject(name);go.transform.SetParent(root.transform);go.layer=3;go.tag="Ground";
        go.transform.position=at;go.AddComponent<BoxCollider2D>().size=size;
    }
}
#endif
