using UnityEngine;
using TMPro;
using Aterna.Arama;

public sealed class LanternRest:MonoBehaviour
{
    public TextMeshPro hint;
    public float duration=.75f;
    public bool IsResting {get;private set;}
    public string LastFailure {get;private set;}
    PlayerController player;LanternKeeper keeper;Health health;PlayerAbilities abilities;
    Rigidbody2D body;PlayerCombat combat;PlayerGrapple grapple;PlayerShooting shooting;
    float started,healthAtStart,shotAtStart;Vector2 origin;
    static LanternRest active;
    public event System.Action RestCompleted;
    public static bool IsRestingAt(PlayerController actor)=>active&&active.IsResting&&active.player==actor;
    void Start(){player=FindObjectOfType<PlayerController>();keeper=FindObjectOfType<LanternKeeper>();if(!player)return;if(!CampaignDifficulty.RestAvailable(this)){Cancel();if(hint)hint.gameObject.SetActive(false);return;}health=player.GetComponent<Health>();abilities=player.GetComponent<PlayerAbilities>();body=player.GetComponent<Rigidbody2D>();combat=player.GetComponent<PlayerCombat>();grapple=player.GetComponent<PlayerGrapple>();shooting=player.GetComponent<PlayerShooting>();}
    string Reason()
    {
        if(!CampaignDifficulty.RestAvailable(this))return RootwaysText.Pick("Фонарь погас","The lantern is cold");
        if(!player||!health||health.IsDead||player.IsControlLocked||Time.timeScale<=0)return RootwaysText.Pick("Сейчас нельзя отдыхать","Cannot rest now");
        if(Vector2.Distance(player.transform.position,transform.position+Vector3.up)>2.8f)return RootwaysText.Pick("Подойди к фонарю","Approach the lantern");
        if(!player.IsGrounded||Mathf.Abs(body.velocity.y)>.2f)return RootwaysText.Pick("Нужна опора","Stand on solid ground");
        if(abilities.IsBusy||combat&&combat.HasAttackPose||grapple&&grapple.IsGrappling)return RootwaysText.Pick("Заверши действие","Finish your action");
        foreach(var boss in FindObjectsOfType<AramaBoss>())if(boss.IsEngaged&&!boss.IsDefeated)return RootwaysText.Pick("Сначала закончи бой","Finish the encounter first");
        foreach(var boss in FindObjectsOfType<AramaFinalBoss>())if(boss.IsEngaged&&!boss.IsDefeated)return RootwaysText.Pick("Сначала закончи бой","Finish the encounter first");
        foreach(var boss in FindObjectsOfType<Aterna.Batava.BatavaBoss>())if(boss.Engaged&&!boss.Finished)return RootwaysText.Pick("Сначала закончи бой","Finish the encounter first");
        foreach(var boss in FindObjectsOfType<ClockBoss>())if(boss.Engaged)return RootwaysText.Pick("Сначала закончи бой","Finish the encounter first");
        foreach(var shape in Physics2D.OverlapCircleAll(player.transform.position,6)){
            var enemy=shape.GetComponentInParent<Health>();if(enemy&&!enemy.IsDead&&(enemy.GetComponent<ClockEnemy>()||enemy.GetComponent<ClockBoss>()||enemy.GetComponent<AramaEnemy>()||enemy.GetComponent<RootGuard>()||enemy.GetComponent<AramaBoss>()||enemy.GetComponent<Aterna.Batava.BatavaActor>())&&CombatVisibility.Clear(player.transform.position,shape.bounds.center))return RootwaysText.Pick("Рядом опасность","Danger nearby");
        }
        return null;
    }
    public bool Rest()
    {
        LastFailure=Reason();if(LastFailure!=null||IsResting)return false;
        if(active&&active!=this)active.Cancel();active=this;IsResting=true;started=Time.time;origin=body.position;healthAtStart=health.CurrentHealth;shotAtStart=shooting?shooting.LastShotAt:-100;return true;
    }
    void Cancel(){IsResting=false;if(active==this)active=null;}
    void Update()
    {
        if(!player)return;if(!CampaignDifficulty.RestAvailable(this)){Cancel();if(hint)hint.gameObject.SetActive(false);return;}
        if(IsResting&&Time.timeScale>0){
            bool interrupted=Reason()!=null||health.CurrentHealth<healthAtStart||Vector2.Distance(body.position,origin)>.12f||Mathf.Abs(body.velocity.x)>.2f||Mathf.Abs(Input.GetAxisRaw("Horizontal"))>.01f||Input.GetKeyDown(KeyCode.Space)||shooting&&shooting.LastShotAt!=shotAtStart;
            if(interrupted)Cancel();
            else if(Time.time-started>=duration){health.Heal(1000);abilities.RefillFocus();player.GetComponent<VesperPlayer>()?.RestorePower();CampaignDifficulty.Remember(player);RestCompleted?.Invoke();Cancel();var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(RootwaysText.Pick("",""));}
        }
        bool near=!health.IsDead&&Vector2.Distance(player.transform.position,transform.position+Vector3.up)<2.8f&&Time.timeScale>0;
        if(near&&keeper&&Vector2.Distance(player.transform.position,keeper.transform.position+Vector3.up)<2.8f)near=false;
        if(hint){hint.gameObject.SetActive(near);if(near)hint.text=IsResting?RootwaysText.Pick("Отдых… стой спокойно","Resting… stay still"):RootwaysText.Pick("E · отдых","E · rest");}
        if(near&&!GetComponent<ClockInteraction>()&&!GetComponent<Aterna.Batava.BatavaInteraction>()&&Input.GetKeyDown(KeyCode.E)&&!IsResting&&!Rest()){var hud=FindObjectOfType<PlayerHUD>();if(hud)hud.ShowNotification(LastFailure);}
    }
    void OnDisable(){Cancel();}
}
