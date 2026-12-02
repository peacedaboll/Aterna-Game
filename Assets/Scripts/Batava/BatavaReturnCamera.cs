using UnityEngine;
namespace Aterna.Batava
{
    [DefaultExecutionOrder(100)] public sealed class BatavaReturnCamera:MonoBehaviour
    {
        CameraFollow2D follow;Transform player;bool owns;
        void Start(){follow=Camera.main.GetComponent<CameraFollow2D>();player=GameObject.FindGameObjectWithTag("Player").transform;}
        void Update(){if(player.position.x>383&&player.position.x<392&&player.position.y>0){follow.AreaHeightOverride=3.2f;owns=true;}else if(owns){follow.AreaHeightOverride=null;owns=false;}}
        void OnDisable(){if(owns&&follow)follow.AreaHeightOverride=null;}
    }
}
