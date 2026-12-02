using UnityEngine;
namespace Aterna.Arama
{
    public sealed class AramaArenaCamera:MonoBehaviour
    {
        Camera cameraView;CameraFollow2D follow;Transform player;float originalSize;bool owns;
        void Start(){cameraView=Camera.main;if(cameraView){follow=cameraView.GetComponent<CameraFollow2D>();originalSize=cameraView.orthographicSize;}var p=FindObjectOfType<PlayerController>();if(p)player=p.transform;}
        void Update(){if(!cameraView||!follow||!player)return;bool inside=player.position.x>=342&&player.position.x<=376&&player.position.y> -7.5f;if(inside){owns=true;follow.AreaXOverride=Mathf.Clamp(player.position.x+1.5f,352,365);float wanted=Mathf.Max(originalSize,13f/cameraView.aspect);cameraView.orthographicSize=Mathf.Lerp(cameraView.orthographicSize,wanted,1-Mathf.Exp(-5*Time.deltaTime));}else if(owns)Restore();}
        void Restore(){if(follow)follow.AreaXOverride=null;if(cameraView)cameraView.orthographicSize=originalSize;owns=false;}
        void OnDisable(){if(owns)Restore();}
    }
}
