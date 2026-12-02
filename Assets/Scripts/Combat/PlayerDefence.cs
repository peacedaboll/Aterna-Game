using UnityEngine;

// Available from character selection: neither defence nor wall movement requires chapter rewards.
[DefaultExecutionOrder(-40)]
[RequireComponent(typeof(PlayerController), typeof(Health))]
public sealed class PlayerDefence : MonoBehaviour
{
    public bool Blocking { get; private set; }
    public bool Parried { get; private set; }
    public int Parries { get; private set; }
    public float LastParryAt {get;private set;}=-100;
    public float Guard { get; private set; } = 3;
    public float LastWallJump { get; private set; } = -100;
    public float WallJumpDirection { get; private set; }
    public int WallSide { get; private set; }
    public float CounterUntil { get; private set; }
    public float HeldSince { get; private set; }
    public bool GuardBroken=>Time.time<brokenUntil;
    public void BreakGuard(float seconds){Guard=0;Blocking=false;brokenUntil=Time.time+seconds;BossChallengeDefence.PlayClang(transform.position);}
    float brokenUntil, lastHit=-100, reboundUntil;int lastWall;
    PlayerController control; Health hp; Rigidbody2D body; Collider2D shape;
    void Awake(){control=GetComponent<PlayerController>();hp=GetComponent<Health>();body=GetComponent<Rigidbody2D>();shape=GetComponent<Collider2D>();}
    public bool SetBlock(bool held)
    {
        var attack=GetComponent<PlayerCombat>();
        if(held&&attack&&!attack.IsAttacking&&attack.HasAttackPose)attack.CancelForEquipmentChange();
        bool ready=held&&hp&&!hp.IsDead&&Time.timeScale>0&&!control.IsControlLocked&&Time.time>=brokenUntil&&
            (!GetComponent<PlayerAbilities>()||!GetComponent<PlayerAbilities>().IsBusy)&&
            (!GetComponent<VesperPlayer>()||!GetComponent<VesperPlayer>().IsEclipsing)&&
            (!GetComponent<PlayerGrapple>()||!GetComponent<PlayerGrapple>().IsGrappling)&&
            (!GetComponent<PlayerCombat>()||!GetComponent<PlayerCombat>().HasAttackPose);
        if(ready&&!Blocking)HeldSince=Time.time;
        Blocking=ready;if(!held)Parried=false;return Blocking;
    }
    public bool TryGuard(Vector2 source)
    {
        Parried=false;
        if(!Blocking||hp.IsDead||control.IsControlLocked||Time.timeScale<=0)return false;
        float side=transform.localScale.x<0?-1:1;
        if((source.x-transform.position.x)*side<-.25f)return false;
        if(Time.time-lastHit<.22f)return true;
        Parried=Time.time-HeldSince<=.18f;
        if(!Parried&&Guard<1){Blocking=false;brokenUntil=Time.time+1.1f;return false;}
        lastHit=Time.time;
        if(Parried){LastParryAt=Time.time;Parries++;CounterUntil=Time.time+1.1f;Guard=Mathf.Min(3,Guard+(!VesperPlayer.Selected&&Aterna.Arama.AramaProgress.Has("arama.wall-cache")?1:.5f));}
        else Guard-=1;
        Aterna.Arama.BriarBurst.Spawn(transform.position,Vector2.right*side,Parried?12:5);
        BossChallengeDefence.PlayClang(transform.position);
        return true;
    }
    public void RecoverGuard(float delta){if(delta>0&&Time.timeScale>0&&hp&&!hp.IsDead&&!control.IsControlLocked&&!Blocking&&Time.time-lastHit>.85f)Guard=Mathf.Min(3,Guard+delta*(!VesperPlayer.Selected&&Aterna.Arama.AramaProgress.Has("batava.wall-cache")?2:1.5f));}
    void Update()
    {
        RefreshWallJumpContact();
        SetBlock(Input.GetMouseButton(1));
        RecoverGuard(Time.deltaTime);
        WallSide=FindWall();
        if(!control.IsGrounded&&!control.HasForcedMotion&&WallSide!=0&&Input.GetAxisRaw("Horizontal")*WallSide>0&&body.velocity.y< -3)
            body.velocity=new Vector2(body.velocity.x,-3);
    }
    int FindWall()
    {
        if(!shape||control.IsGrounded)return 0;
        var b=shape.bounds;
        foreach(int side in new[]{-1,1})foreach(var hit in Physics2D.BoxCastAll(b.center,new Vector2(b.size.x*.82f,b.size.y*.65f),0,Vector2.right*side,.25f,1<<3))
            if(hit.collider&&!hit.collider.isTrigger&&!hit.collider.usedByEffector&&Mathf.Abs(hit.normal.x)>.6f)return side;
        return 0;
    }
    void RefreshWallJumpContact()
    {
        if(control.IsGrounded){lastWall=0;return;}
        if(lastWall==0||!shape)return;
        // A real departure rearms this wall; landing or touching the opposite wall is not required.
        // The wider probe prevents contact jitter from granting several impulses in one rebound.
        var b=shape.bounds;
        foreach(var hit in Physics2D.BoxCastAll(b.center,new Vector2(b.size.x*.82f,b.size.y*.65f),0,Vector2.right*lastWall,.45f,1<<3))
            if(hit.collider&&!hit.collider.isTrigger&&!hit.collider.usedByEffector&&Mathf.Abs(hit.normal.x)>.6f)return;
        lastWall=0;
    }
    public bool TryWallJump()
    {
        int wall=FindWall();
        RefreshWallJumpContact();
        if(wall==0||wall==lastWall||control.IsControlLocked||hp.IsDead||control.HasForcedMotion||Time.timeScale<=0||Time.time<reboundUntil||GetComponent<PlayerAbilities>()&&GetComponent<PlayerAbilities>().IsBusy)return false;
        LastWallJump=Time.time;WallJumpDirection=-wall;reboundUntil=Time.time+.18f;Blocking=false;
        lastWall=wall;control.ApplyTraversalMotion(new Vector2(-wall*6,7),.12f);
        control.FaceDirection(-wall);
        Aterna.Arama.BriarBurst.Spawn(transform.position,Vector2.right*-wall,7);
        return true;
    }
}
