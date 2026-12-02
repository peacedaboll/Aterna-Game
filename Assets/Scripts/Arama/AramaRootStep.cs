using UnityEngine;
namespace Aterna.Arama
{
    [RequireComponent(typeof(PlayerController),typeof(AramaDepths))]
    public sealed class AramaRootStep : MonoBehaviour
    {
        RootPassage[] passages;Health health;PlayerController control;float nextUse;bool announced;
        public float LastStepAt {get;private set;}=-100;
        public bool TryStep(RootPassage passage){if(VesperPlayer.Selected)return false;if(!passage||!AramaProgress.RootStepUnlocked||!health||health.IsDead||control.IsControlLocked||Time.timeScale<=0||Time.time<nextUse||GetComponent<PlayerAbilities>()&&GetComponent<PlayerAbilities>().IsBusy)return false;if(!passage.TryTraverse(this))return false;LastStepAt=Time.time;nextUse=Time.time+.8f;return true;}
        void Start(){health=GetComponent<Health>();control=GetComponent<PlayerController>();passages=FindObjectsOfType<RootPassage>();AramaProgress.Changed+=Changed;Changed();}
        void Changed(){AnnounceReward();}
        public void AnnounceReward(){if(VesperPlayer.Selected)return;if(announced||AramaProgress.RootStepSeen||!AramaProgress.RootStepUnlocked)return;var boss=FindObjectOfType<AramaBoss>();if(boss&&!boss.DeathAnimationFinished)return;announced=true;AramaProgress.MarkRootStepSeen();var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick("Корневой шаг · Shift","Rootstep · Shift"));}
        void Update(){if(Input.GetKeyDown(KeyCode.LeftShift)||Input.GetKeyDown(KeyCode.RightShift)){RootPassage nearest=null;float d=2.6f;foreach(var p in passages){if(!p)continue;float delta=Vector2.Distance(transform.position,p.transform.position);if(delta<d){d=delta;nearest=p;}}if(nearest)TryStep(nearest);}}
        void OnDestroy(){AramaProgress.Changed-=Changed;}
    }
}
