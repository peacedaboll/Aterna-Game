using UnityEngine;
namespace Aterna.Arama
{
    [RequireComponent(typeof(PlayerController),typeof(Health),typeof(Rigidbody2D))]
    public sealed class AramaMastery : MonoBehaviour
    {
        PlayerController control;Health hp;Rigidbody2D body;PlayerAbilities abilities;PlayerCombat combat;
        float nextDash;int level;
        public float DashRemaining=>Mathf.Max(0,nextDash-Time.time);
        public float LastDashAt{get;private set;}=-100;
        void Awake(){control=GetComponent<PlayerController>();hp=GetComponent<Health>();body=GetComponent<Rigidbody2D>();abilities=GetComponent<PlayerAbilities>();combat=GetComponent<PlayerCombat>();}
        void Start(){level=AramaProgress.MasteryLevel;AramaProgress.Changed+=Changed;}
        void OnDestroy(){AramaProgress.Changed-=Changed;}
        void Changed(){int current=AramaProgress.MasteryLevel;if(current>level&&!VesperPlayer.Selected){var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(current>=3?RootwaysText.Pick(level<2?"Рывок · Ctrl\nЛечение усилено":"Лечение усилено",level<2?"Root dash · Ctrl\nHealing improved":"Healing improved"):RootwaysText.Pick("Корневой рывок · Ctrl","Root dash · Ctrl"));}level=current;}
        void Update(){if(Input.GetKeyDown(KeyCode.LeftControl))TryDash();}
        public bool TryDash(){if(VesperPlayer.Selected)return false;if(GetComponent<PlayerDefence>()&&GetComponent<PlayerDefence>().Blocking)return false;if(GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().Swimming)return false;if(!AramaProgress.DashUnlocked||hp.IsDead||control.IsControlLocked||Time.timeScale<=0||Time.time<nextDash||abilities&&abilities.IsBusy||combat&&combat.HasAttackPose||AramaSanctuaryZone.Contains(transform.position))return false;var grapple=GetComponent<PlayerGrapple>();if(grapple&&grapple.IsGrappling)return false;float direction=transform.localScale.x<0?-1:1;nextDash=Time.time+(AramaProgress.Has("city.silver-thread")?.85f:1.2f);LastDashAt=Time.time;DashRepulsion.Begin(control,new Vector2(direction*16,Mathf.Max(0,body.velocity.y)),.18f);BriarBurst.Spawn(transform.position,Vector2.right*-direction,7);return true;}
    }
}

