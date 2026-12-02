using UnityEngine;
public sealed class ClockBackdrop:MonoBehaviour
{
    public SpriteRenderer sky;public bool finale;Camera view;CameraFollow2D follow;float size;ClockBoss[] bosses;FinalEncounter[] finalBosses;
    void Start(){view=Camera.main;follow=view.GetComponent<CameraFollow2D>();size=view.orthographicSize;bosses=FindObjectsOfType<ClockBoss>();finalBosses=FindObjectsOfType<FinalEncounter>();if(finale&&ClockProgress.Finale.completed&&FinalArtSet.Current&&FinalArtSet.Current.dawn)sky.sprite=FinalArtSet.Current.dawn;}
    void LateUpdate()
    {
        if(!view)return;
        ClockBoss active=null;foreach(var b in bosses)if(b.Engaged||b.Finished&&!b.DeathFinished){active=b;break;}
        var finalEncounter=System.Array.Find(finalBosses,b=>b.Engaged||b.Finished&&!b.DeathFinished||FinalEnding.Active&&b.kind==3);if(finalEncounter){if(finale&&sky)sky.color=Color.Lerp(sky.color,new Color(.62f,.65f,.75f),Time.deltaTime*3);follow.AreaXOverride=(finalEncounter.left+finalEncounter.right)*.5f;follow.AreaHeightOverride=finalEncounter.floor+3;view.orthographicSize=Mathf.Max(size,(finalEncounter.right-finalEncounter.left+2)/(2*view.aspect));PlaceSky();return;}
        follow.AreaXOverride=active?(float?)((active.left+active.right)*.5f):null;follow.AreaHeightOverride=active?(float?)(active.floor+3):null;
        view.orthographicSize=active?Mathf.Max(size,(active.right-active.left+2)/(2*view.aspect)):size;
        if(finale&&sky)sky.color=Color.Lerp(sky.color,Color.white,Time.deltaTime*3);PlaceSky();
    }
    void PlaceSky(){if(!sky||!sky.sprite)return;if(!finale){sky.transform.position=new Vector3(view.transform.position.x*.94f+3,view.transform.position.y*.15f-10.5f,-1);return;}var b=sky.sprite.bounds;float height=Mathf.Max(22,view.orthographicSize*2+4),width=Mathf.Max(60,height*b.size.x/b.size.y);sky.transform.localScale=new Vector3(width/b.size.x,height/b.size.y,1);sky.transform.position=new Vector3(view.transform.position.x*.95f+1-b.center.x*sky.transform.localScale.x,view.transform.position.y-b.center.y*sky.transform.localScale.y,-1);}
    void OnDisable(){if(follow){follow.AreaXOverride=null;follow.AreaHeightOverride=null;}if(view)view.orthographicSize=size;}
}
