using UnityEngine;
namespace Aterna.Batava
{
    [DefaultExecutionOrder(300)]
    public sealed class BatavaBossAnimator:MonoBehaviour
    {
        public Animator animator;
        BatavaBoss boss;string state;
        public string CurrentState=>state;
        void Awake(){boss=GetComponent<BatavaBoss>();}
        void LateUpdate()
        {
            if(!animator||!animator.runtimeAnimatorController)return;
            string desired=boss.Finished?"Death":boss.ContactReaction?"Sweep":boss.State=="Move"?"Walk":boss.State=="Windup"?"Windup":boss.State=="Strike"?boss.IsCastingTide?"Tide":boss.CurrentMove==1?"Thrust":"Sweep":boss.State=="Recovery"?"Recovery":"Idle";
            if(desired==state)return;state=desired;animator.Play(desired,0,0);animator.Update(0);
        }
    }
}

