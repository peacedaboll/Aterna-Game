using System.Linq;
using UnityEngine;
// Backgrounds follow the camera, preserving their aspect; gameplay geometry remains authored.
[DefaultExecutionOrder(900)]
public sealed class ShowcaseBackdrop:MonoBehaviour
{
    Sprite[] rooms;SpriteRenderer image;ClockWorld world;Camera view;FinalEncounter[] encounters;int current=-1;
    void Start(){encounters=FindObjectsOfType<FinalEncounter>();rooms=Resources.LoadAll<Sprite>("Showcase/FinalAtmospheres").OrderBy(s=>s.name).ToArray();world=FindObjectOfType<ClockWorld>();view=Camera.main;var child=new GameObject("Regional atmosphere");child.transform.SetParent(transform);image=child.AddComponent<SpriteRenderer>();var old=FindObjectOfType<ClockBackdrop>();image.sortingOrder=old&&old.sky?old.sky.sortingOrder+1:-90;}
    void LateUpdate()
    {
        if(!world||!world.Player||!view||rooms==null||rooms.Length!=4)return;
        var p=world.Player.transform.position;int region=world.finale?(p.x>=254?3:p.x>=188?2:p.x>=119?1:0):p.y< -7?0:-1;
        image.enabled=region>=0&&!FinalEnding.Active&&!(world.finale&&ClockProgress.Finale.completed);if(!image.enabled)return;
        if(current!=region){current=region;image.sprite=rooms[region];}
        var b=image.sprite.bounds;float height=view.orthographicSize*2.1f,width=height*view.aspect,scale=Mathf.Max(width/b.size.x,height/b.size.y);image.transform.localScale=Vector3.one*scale;image.transform.position=new Vector3(view.transform.position.x-b.center.x*scale,view.transform.position.y-b.center.y*scale,10);
        bool duel=encounters.Any(e=>e&&e.Engaged);image.color=duel?new Color(.7f,.72f,.78f):Color.white;
    }
}
