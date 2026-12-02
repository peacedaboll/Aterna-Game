using UnityEngine;
namespace Aterna.Batava
{
    [DefaultExecutionOrder(-10)] public sealed class BatavaCamera:MonoBehaviour
    {
        Camera view;CameraFollow2D follow;float size;BatavaBoss[] bosses;
        void Start(){view=Camera.main;follow=view.GetComponent<CameraFollow2D>();size=view.orthographicSize;bosses=FindObjectsOfType<BatavaBoss>();}
        void Update(){BatavaBoss active=null;foreach(var boss in bosses)if(boss&&(boss.Engaged||boss.Finished&&!boss.DeathFinished)){active=boss;break;}if(active){follow.AreaXOverride=(active.left+active.right)*.5f;follow.AreaHeightOverride=active.floor+3;view.orthographicSize=Mathf.Max(size,(active.right-active.left+3)/(2*view.aspect));}else{follow.AreaXOverride=null;follow.AreaHeightOverride=null;view.orthographicSize=size;}}
        void OnDisable(){if(follow){follow.AreaXOverride=null;follow.AreaHeightOverride=null;}if(view)view.orthographicSize=size;}
    }
}
