using UnityEngine;
using Aterna.Arama;

// Chooses an action; Animator is the sole writer of the displayed sprite.
[DefaultExecutionOrder(250)]
public sealed class PlayerTechniqueVisual : MonoBehaviour
{
    public Sprite[] frames;
    public Sprite[] walkFrames;
    public PlayerAnimationSet animationSet;
    public bool IsUsingArmedRun {get;private set;}
    public int CurrentFrame {get;private set;}=-1;
    public string CurrentState {get;private set;}="";
    public float StateStartedAt {get;private set;}
    SpriteRenderer visual;Animator animator;Rigidbody2D body;Health health;
    PlayerEquipment equipment;PlayerAbilities abilities;PlayerGrapple grapple;PlayerShooting shooting;PlayerController control;PlayerCombat combat;AramaRootStep rootStep;AramaMastery mastery;
    float hurtUntil,airStartedAt,landUntil;bool wasGrounded,wasLeft,reactionLeft;int actionId=-1;
    static readonly int VisualState=Animator.StringToHash("VisualState");
    public void ApplyAnimationSet(PlayerAnimationSet replacement)
    {
        if(!replacement)return;animationSet=replacement;CurrentState="";actionId=-1;
        if(animator)animator.runtimeAnimatorController=replacement.controller;
        if(visual&&replacement.material)visual.sharedMaterial=replacement.material;
    }
    void Awake()
    {
        visual=GetComponent<SpriteRenderer>();animator=GetComponent<Animator>();body=GetComponent<Rigidbody2D>();health=GetComponent<Health>();
        equipment=GetComponent<PlayerEquipment>();abilities=GetComponent<PlayerAbilities>();grapple=GetComponent<PlayerGrapple>();shooting=GetComponent<PlayerShooting>();control=GetComponent<PlayerController>();combat=GetComponent<PlayerCombat>();rootStep=GetComponent<AramaRootStep>();mastery=GetComponent<AramaMastery>();
        wasLeft=transform.localScale.x<0;
        if(!animationSet)animationSet=Resources.Load<PlayerAnimationSet>("PlayerAnimation/WandererSet");
        if(animationSet&&animator){animator.runtimeAnimatorController=animationSet.controller;animator.applyRootMotion=false;animator.cullingMode=AnimatorCullingMode.AlwaysAnimate;animator.updateMode=AnimatorUpdateMode.Normal;if(visual&&animationSet.material)visual.sharedMaterial=animationSet.material;}
    }
    void OnEnable(){if(health){health.Damaged+=Hurt;health.Died+=Died;}}
    void OnDisable(){if(health){health.Damaged-=Hurt;health.Died-=Died;}if(visual)visual.flipX=false;if(animator)animator.speed=1;CurrentState="";actionId=-1;}
    void Hurt(float damage){hurtUntil=Time.time+.22f;reactionLeft=wasLeft;}
    void Died(){reactionLeft=wasLeft;}
    void LateUpdate()
    {
        if(!animationSet||!animator||!visual)return;
        bool grounded=control&&control.IsGrounded;
        if(!grounded&&wasGrounded)airStartedAt=Time.time;
        if(grounded&&!wasGrounded&&Time.time-airStartedAt>.08f)landUntil=Time.time+.10f;
        wasGrounded=grounded;
        string desired=Choose(grounded);
        var action=animationSet.Get(desired);if(action==null)return;
        bool weaponAim=desired.StartsWith("Gun")&&shooting;
        Vector2 aim=shooting?(Time.time-shooting.LastShotAt<.18f?shooting.LastShotDirection:shooting.AimDirection):Vector2.right;
        bool facingLeft=weaponAim&&Mathf.Abs(aim.x)>.1f?aim.x<0:transform.localScale.x<0;
        if(desired=="Hurt"||desired=="Death")facingLeft=reactionLeft;
        if(desired=="HookCast"||desired=="HookPull")facingLeft=grapple.GrapplePoint.x<transform.position.x;
        if(desired=="WallSlide")facingLeft=GetComponent<PlayerDefence>().WallSide<0;
        visual.flipX=facingLeft!=(transform.localScale.x<0);wasLeft=facingLeft;
        IsUsingArmedRun=desired=="HookRun"||desired=="GunRun";
        animator.speed=desired.EndsWith("Run")?Mathf.Clamp(Mathf.Abs(body.velocity.x)/5f,.65f,1.8f):1;
        int nextId=System.Array.IndexOf(animationSet.actions,action);
        if(desired!=CurrentState){
            CurrentState=desired;StateStartedAt=Time.time;actionId=nextId;animator.SetInteger(VisualState,actionId);
            animator.ResetTrigger("Attack");animator.ResetTrigger("Damage");animator.ResetTrigger("Death");
            animator.Play(desired,0,0);animator.Update(0);
        }
        CurrentFrame=-1;
        if(desired=="HookIdle"||desired=="HookRun")CurrentFrame=0;
        else if(desired=="HookCast")CurrentFrame=Time.time-grapple.StartedAt<.12f?1:2;
        else if(desired=="HookPull")CurrentFrame=3;
        else if(desired.StartsWith("Gun")&&desired!="GunFire")CurrentFrame=4;
        else if(desired=="GunFire")CurrentFrame=5;
        else if(desired=="Heal")CurrentFrame=Time.time-StateStartedAt<.4f?6:7;
        else if(desired=="Heavy")CurrentFrame=8+Mathf.Min(3,(int)((Time.time-abilities.CastStartedAt)/.12f));
        else if(desired=="Rootstep")CurrentFrame=7;
    }
    string Choose(bool grounded)
    {
        if(health&&health.IsDead)return "Death";
        if(control&&control.IsCinematicControlLocked){string held=GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().SpearHeld?"Spear":equipment&&equipment.currentItem==PlayerEquipment.EquippedItem.GrappleHook?"Hook":equipment&&equipment.currentItem==PlayerEquipment.EquippedItem.Gun?"Gun":"Sword";return held+(grounded?"Idle":"Fall");}
        if(control&&control.IsControlLocked)return "Captured";
        if(Time.time<hurtUntil&&(!abilities||!abilities.IsBusy))return "Hurt";
        if(abilities&&abilities.IsBusy)return abilities.IsHealing?"Heal":GetComponent<Aterna.Batava.BatavaArms>()&&GetComponent<Aterna.Batava.BatavaArms>().SpearHeld?(animationSet.Get("SpearHeavy")!=null?"SpearHeavy":"SpearAttack"):"Heavy";
        var defence=GetComponent<PlayerDefence>();if(defence&&animationSet.Get("Guard")!=null){if(defence.Blocking)return Time.time-defence.LastParryAt<.28f?"Parry":"Guard";if(!grounded&&(!combat||!combat.HasAttackPose)){if(Time.time-defence.LastWallJump<.22f)return "WallJump";if(defence.WallSide!=0&&body.velocity.y<=0)return "WallSlide";}}
        var batava=GetComponent<Aterna.Batava.BatavaArms>();if(batava&&batava.Swimming&&animationSet.Get("Dive")!=null)return "Dive";
        if(batava&&batava.SpearHeld&&animationSet.Get("SpearIdle")!=null){if(combat&&combat.HasAttackPose)return "SpearAttack";if(!grounded)return body.velocity.y<0?"SpearFall":"SpearRise";return Mathf.Abs(body.velocity.x)>.3f?"SpearRun":"SpearIdle";}
        if(LanternRest.IsRestingAt(control))return "Heal";
        if(rootStep&&Time.time-rootStep.LastStepAt<.3f)return "Rootstep";
        if(mastery&&Time.time-mastery.LastDashAt<.22f){if(equipment&&equipment.currentItem==PlayerEquipment.EquippedItem.Gun)return "GunRun";if(equipment&&equipment.currentItem==PlayerEquipment.EquippedItem.GrappleHook)return "HookRun";return animationSet.Get("Dash")!=null?"Dash":"Rootstep";}
        if(grapple&&grapple.IsGrappling)return Time.time-grapple.StartedAt<.26f?"HookCast":"HookPull";
        string item=equipment&&equipment.currentItem==PlayerEquipment.EquippedItem.GrappleHook?"Hook":equipment&&equipment.currentItem==PlayerEquipment.EquippedItem.Gun?"Gun":"Sword";
        if(item=="Gun"&&shooting&&Time.time-shooting.LastShotAt<.18f){string pose=shooting.LastShotDirection.y>.55f?"GunUpFire":shooting.LastShotDirection.y<-.45f?"GunDownFire":"GunFire";return animationSet.Get(pose)!=null?pose:"GunFire";}
        if(item=="Sword"&&combat&&combat.HasAttackPose)return "SwordAttack";
        if(item=="Sword"&&control&&Time.time-control.LastAirJumpAt<.26f&&animationSet.Get("Sprout")!=null)return "Sprout";
        if(item=="Gun"&&shooting&&grounded&&Mathf.Abs(body.velocity.x)<.3f){string pose=shooting.AimDirection.y>.55f?"GunUpIdle":shooting.AimDirection.y<-.45f?"GunDownIdle":null;if(pose!=null&&animationSet.Get(pose)!=null)return pose;}
        if(!grounded)return item+(body.velocity.y>1?"Rise":body.velocity.y< -1?"Fall":"Apex");
        if(Time.time<landUntil)return item+"Land";
        return item+(Mathf.Abs(body.velocity.x)>.3f?"Run":"Idle");
    }
}
