using UnityEngine;
namespace Aterna.Arama
{
    [DefaultExecutionOrder(-50)]
    public sealed class AramaDepths : MonoBehaviour
    {
        public bool IsInside {get;private set;}
        AramaTraversal traversal;CameraFollow2D cameraFollow;
        void Awake(){traversal=GetComponent<AramaTraversal>();cameraFollow=Camera.main?Camera.main.GetComponent<CameraFollow2D>():null;}
        public void Enter(){IsInside=true;if(traversal)traversal.returnBelowY=-22f;}
        void Update(){
            if(transform.position.y>-6f)IsInside=false;
            // A saved subterranean lantern is also a valid entrance after restarting.
            if(!IsInside&&transform.position.y<-8f&&traversal&&traversal.SafePosition.y<-8f&&AramaProgress.RootStepUnlocked)Enter();
            if(traversal)traversal.returnBelowY=IsInside?-22f:-7.8f;
            if(cameraFollow)cameraFollow.AreaHeightOverride=IsInside?(float?)-9.8f:
                transform.position.x>18&&transform.position.x<35&&transform.position.y>2.3f?(float?)1.5f:null;
        }
        void OnDisable(){if(cameraFollow)cameraFollow.AreaHeightOverride=null;}
    }
}
